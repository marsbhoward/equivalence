using System;
using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.WreatheLook;

namespace Convergence.Bosses
{
    /// <summary>
    /// The Wreathe painted at the player's density (the Vestment, the user's redesign signed off 2026-12-07; the mock's
    /// painter, scratchpad wreathe-look/wreathe.js, ported). Every part is a height field (h &gt; 0 inside) lit from the
    /// upper left; the ember ring behind the hood lights the edges facing up or sideways from behind (never a lower
    /// edge: a lit lower rim under the hood reads as a mouth).
    ///
    /// Local coordinates are the old figure's body texels: lx right of the centre line, ly DOWN from the hood's peak (0)
    /// to the hem (46), the hem hovering 5 over the shadow. Four texels to each (<see cref="S"/>): 112.5 a unit.
    ///
    /// Painted ONCE and cached (a whole repaint at this density is far too slow a frame): the stole, the sleeves and
    /// clasp, the mantle, the hood (its opening, and its back for the turned-away tell), the ring of light (two pulse
    /// frames), the heart (resting and beating), the shadow, the strands it unravels into, and the robe's sway in
    /// <see cref="T.RobeFrames"/> frames (the first with the rest, then one a frame). Every sprite shares one pivot -
    /// the shadow's centre, the boss's root - so the rig only moves groups. What moves every frame (the guard, the
    /// peeling smoke, the streamers, the prelude's rings) is drawn into an <see cref="Plane"/> overlay by the rig.
    /// </summary>
    public static class WreathePainter
    {
        public const int S = 4, W = 340, H = 300, CX = 170, TOP = 80, Height = 46, Hover = 5;
        public const int Bands = 10;
        /// <summary>The overlays' strip of the frame: lx -22 .. 22, the full height.</summary>
        public const int OverX0 = 82, OverW = 176;
        const float AnchorUp = H - (TOP + (Height + Hover) * S);   // the shadow's centre, in rows from the bottom (16)

        public static float PX(float lx) => CX + lx * S;
        public static float PY(float ly) => TOP + ly * S;
        static float LX(int x) => (x + 0.5f - CX) / S;
        static float LY(int y) => (y + 0.5f - TOP) / S;
        /// <summary>Old body texels to world units (28.125 a unit).</summary>
        public static float Units(float texels) => texels * S / T.Ppu;

        // ------------------------------------------------------------------ noise (the mock's, bit for bit)

        public static float Hash(int x, int y, int s = 0)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 1442695041;
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                h ^= (int)((uint)h >> 16);
                return (uint)h / 4294967296f;
            }
        }
        public static float Vn(float x, float y, int s = 0)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v;
        }
        public static float Sm(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static int Round(float v) => Mathf.FloorToInt(v + 0.5f);   // JS Math.round, never banker's

        // ------------------------------------------------------------------ colour

        static Color Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16) / 255f, Convert.ToByte(h.Substring(2, 2), 16) / 255f, Convert.ToByte(h.Substring(4, 2), 16) / 255f, 1f);
        /// <summary>A ramp of key colours, light to dark; <see cref="At"/> is a tone between them in 12 steps.</summary>
        public sealed class Ramp
        {
            readonly Color[] _k;
            public Ramp(params string[] hs) { _k = new Color[hs.Length]; for (int i = 0; i < hs.Length; i++) _k[i] = Hex(hs[i]); }
            public Color this[int i] => _k[i];
            public Color At(float v)
            {
                v = Mathf.Floor(Mathf.Clamp(v, 0f, 0.999f) * 12f + 0.5f) / 12f * (_k.Length - 1);
                int i = Mathf.Min(_k.Length - 2, Mathf.FloorToInt(v));
                return Color.LerpUnclamped(_k[i], _k[i + 1], v - i);
            }
        }
        public static readonly Ramp Smoke = new("aaa3b6", "75707f", "4a4555", "2a2732", "141219");
        public static readonly Ramp Gold = new("fff6c8", "f6d360", "d89a28", "8a5412", "3a1e08");
        public static readonly Color[] Ember = { Hex("fff4d6"), Hex("ffd65a"), Hex("ff8a1f"), Hex("d8401a"), Hex("8a1d10") };
        static readonly Color Lining = Hex("0b0a0e"), Out = Hex("0d0b0e"), Void = Hex("050408"), RimC = new(140 / 255f, 146 / 255f, 196 / 255f, 1f);
        static readonly Vector3 Light = new Vector3(-0.55f, 0.65f, 0.55f).normalized;

        // ------------------------------------------------------------------ a plane to paint on

        /// <summary>Straight colour + alpha and a part id per texel, over a strip of the frame.</summary>
        public sealed class Plane
        {
            public readonly int X0, Wd, Ht;
            public readonly Color[] C; public readonly float[] A; public readonly byte[] L;
            public Plane(int x0, int w, int h) { X0 = x0; Wd = w; Ht = h; C = new Color[w * h]; A = new float[w * h]; L = new byte[w * h]; }
            public void Clear() { Array.Clear(A, 0, A.Length); Array.Clear(L, 0, L.Length); }
            public void Put(float fx, float fy, Color c, float a = 1f, byte l = 0)
            {
                int x = Round(fx) - X0, y = Round(fy);
                if (x < 0 || y < 0 || x >= Wd || y >= Ht || a <= 0.004f) return;
                int i = y * Wd + x; float o = A[i];
                if (a >= 1f || o <= 0f) { C[i] = c; A[i] = a >= 1f ? 1f : a; }
                else { float na = o + a * (1f - o), k = a / na; C[i] = Color.LerpUnclamped(C[i], c, k); A[i] = na; }
                if (l != 0) L[i] = l;
            }
            /// <summary>A texel in body units, at its centre.</summary>
            public void At(float lx, float ly, Color c, float a = 1f, byte l = 0) => Put(PX(lx) - 0.5f, PY(ly) - 0.5f, c, a, l);
            public void Glow(float lx, float ly, float r, Color c, float a)
            {
                float R = r * S, px = PX(lx), py = PY(ly);
                for (int y = Mathf.FloorToInt(py - R); y <= py + R; y++)
                    for (int x = Mathf.FloorToInt(px - R); x <= px + R; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - px) * (x + 0.5f - px) + (y + 0.5f - py) * (y + 0.5f - py)) / R;
                        if (d < 1f) Put(x, y, c, a * (1f - d) * (1f - d));
                    }
            }
            /// <summary>A stroke through body points, <paramref name="w"/> texels wide; colour and alpha along it.</summary>
            public void Stroke(List<Vector2> pts, Func<float, float> w, Func<float, Color> col, Func<float, float> alpha)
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
                                if (dx * dx + dy * dy <= R * R + 0.3f) Put(PX(x) + dx - 0.5f, PY(y) + dy - 0.5f, c, a);
                    }
                }
            }
            public bool Solid(int x, int y) { x -= X0; return x >= 0 && y >= 0 && x < Wd && y < Ht && A[y * Wd + x] >= 0.5f; }
        }

        // ------------------------------------------------------------------ a lit mass

        public struct Info { public float Lx, Ly, H, Nx, Ny, Nz, Lam, Val; }
        public delegate float Field(float lx, float ly);
        static float[] _f = new float[0];
        static readonly List<int> _painted = new();

        static float Pillow(float sd, float r, float top) => sd >= 0f ? -sd : top * Mathf.Sqrt(Mathf.Clamp01(-sd / r));

        static void Mass(Plane B, byte id, float bx0, float by0, float bx1, float by1, Field field, Func<Info, Color> shade, float k = 1f, float contact = 0.55f)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(PX(bx0)) - 3, 2, W - 3), x1 = Mathf.Clamp(Mathf.CeilToInt(PX(bx1)) + 3, 2, W - 3);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(PY(by0)) - 3, 2, H - 3), y1 = Mathf.Clamp(Mathf.CeilToInt(PY(by1)) + 3, 2, H - 3);
            int w = x1 - x0 + 5, hh = y1 - y0 + 5;
            if (_f.Length < w * hh) _f = new float[w * hh];
            var F = _f;
            for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) F[y * w + x] = field(LX(x0 - 2 + x), LY(y0 - 2 + y));
            float Hc(int i) => Mathf.Max(0f, F[i]);
            _painted.Clear();
            for (int y = 2; y < hh - 2; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    int i = y * w + x; float h = F[i]; if (h <= 0f) continue;
                    float gx = (Hc(i + 2) + Hc(i + 1) - Hc(i - 1) - Hc(i - 2)) / 1.5f, gy = (Hc(i + 2 * w) + Hc(i + w) - Hc(i - w) - Hc(i - 2 * w)) / 1.5f;
                    var n = new Vector3(-gx * k, gy * k, 1f).normalized;
                    float lam = Vector3.Dot(n, Light);
                    int X = x0 - 2 + x, Y = y0 - 2 + y;
                    var info = new Info { Lx = LX(X), Ly = LY(Y), H = h, Nx = n.x, Ny = n.y, Nz = n.z, Lam = lam, Val = 1.12f - lam * 1.1f };
                    B.Put(X, Y, shade(info), 1f, id); _painted.Add(Y * B.Wd + X - B.X0);
                }
            // a contact line where this part lies over one painted before it
            if (contact > 0f)
                foreach (int i in _painted)
                {
                    if (B.L[i] != id) continue;
                    bool Under(int j) => j >= 0 && j < B.A.Length && B.A[j] > 0.5f && B.L[j] != 0 && B.L[j] != id && B.L[j] < id;
                    if (Under(i - 1) || Under(i + 1) || Under(i - B.Wd) || Under(i + B.Wd)) B.C[i] = Color.LerpUnclamped(B.C[i], Out, contact);
                }
        }

        /// <summary>The ember ring behind the hood catches the edges that face it from behind - up or sideways only.</summary>
        static Color Backlit(Info i, Color c, float power = 0.6f)
        {
            float edge = 1f - i.Nz, dx = i.Lx, dy = -(i.Ly - 2f), d = Mathf.Sqrt(dx * dx + dy * dy); if (d == 0f) d = 1f;
            float nl = Mathf.Sqrt(i.Nx * i.Nx + i.Ny * i.Ny);
            float facing = nl > 0f ? Mathf.Clamp01((i.Nx * dx + i.Ny * dy) / d / nl) : 0f;
            float k = edge * facing * Mathf.Clamp01(1f - (d - 7f) / 12f) * power * Sm((i.Ny + 0.25f) / 0.5f);
            return k > 0.02f ? Color.LerpUnclamped(c, k > 0.35f ? Ember[1] : Ember[2], Mathf.Min(0.8f, k)) : c;
        }

        // ------------------------------------------------------------------ the parts (the Vestment)

        static readonly float[] HoodRows = { 3, 4, 5, 5.5f, 6, 6.5f, 6.5f, 7, 7, 7, 7, 7, 7, 6.5f, 6 };
        const float HoodTop = -4f;
        static float HoodHW(float ly)
        {
            if (ly < 0f) return ly < HoodTop ? -1f : 1f + (ly - HoodTop) / -HoodTop * 2f;
            int a = Mathf.Clamp(Mathf.FloorToInt(ly), 0, 14), b = Mathf.Min(14, a + 1);
            return HoodRows[a] + (HoodRows[b] - HoodRows[a]) * (ly - Mathf.Floor(ly));
        }
        public static float HoodLean(float ly) => ly < 4f ? (4f - ly) * 0.22f : 0f;
        static float RobeHW(float ly) => 7.5f + (ly - 18f) * 0.24f;
        static float MantleHW(float ly) => Mathf.Min(10f, 6.5f + (ly - 11f) * 0.9f);
        static float Rag(float t, float ly, float side, float amt = 2f) => (Vn(ly * 0.45f + t * 0.9f, side) - 0.5f) * amt;
        static float Mb(float t, float lx) => 27f - Mathf.Abs((lx + 44f) % 8f - 4f) * 1.1f + Rag(t, lx, 23, 1.2f) - Mathf.Abs(lx) * 0.15f;

        const byte RobeId = 1, StoleId = 2, SleeveId = 3, MantleId = 4, HoodId = 6;

        /// <summary>Pleated cloth to the knee, breaking below it into tongues of smoke that lick downward and sway.</summary>
        static void Robe(Plane B, float t)
        {
            float HemAt(float lx) => 42f + 5f * Vn(lx * 0.35f + 3f, t * 1.2f, 2) + 2f * Mathf.Sin(t * 2.2f + lx * 0.6f);
            Mass(B, RobeId, -16, 17, 16, 50, (lx, ly) =>
            {
                if (ly < 17.5f) return -1f;
                float hw = RobeHW(ly) + Rag(t, ly, lx > 0 ? 11 : 17, 1.2f), sd = Mathf.Abs(lx) - hw;
                const float t0 = 33f;
                if (ly > t0)
                {
                    int k = Mathf.FloorToInt((lx + 20f) / 4.4f);
                    float c = (k + 0.5f) * 4.4f - 20f + Mathf.Sin(ly * 0.3f + t * 2f + k) * 0.9f, tip = HemAt(c) + Hash(k, 3) * 3f;
                    float wt = 2.4f * Mathf.Pow(Mathf.Clamp01((tip - ly) / (tip - t0)), 0.7f);
                    sd = Mathf.Max(sd, Mathf.Abs(lx - c) - wt);
                }
                float cyl = Mathf.Sqrt(Mathf.Clamp01(1f - (lx / (hw + 0.5f)) * (lx / (hw + 0.5f)))) * 3f, pleat = 0.55f * Mathf.Sin(lx * 1.25f + Mathf.Sin(ly * 0.15f) * 0.6f);
                return sd >= 0f ? -sd : Mathf.Min(cyl + pleat * Sm((ly - 19f) / 4f), 3f) * Mathf.Sqrt(Mathf.Clamp01(-sd / 1.6f)) + 0.01f;
            }, i => Backlit(i, Smoke.At(i.Val + 0.05f)), 1.2f);
        }

        /// <summary>Two bands from under the hood to the knee, a thread of its light worked down each.</summary>
        static void Stole(Plane B)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s;
                float C(float ly) => side * (2.1f + (ly - 14f) * 0.05f);
                Mass(B, StoleId, -6, 14, 6, 44, (lx, ly) =>
                {
                    float c = C(ly), len = 37.5f + (side > 0 ? 1f : 0f), d = Mathf.Abs(lx - c);
                    float sd = Mathf.Max(Mathf.Max(d - 1.25f, ly - len + Mathf.Abs(d - 0.6f) * 1.4f), 14f - ly);
                    return Pillow(sd, 0.9f, 1.6f) + (sd < 0f ? 0.25f * Mathf.Sin(ly * 0.9f) : 0f);
                }, i =>
                {
                    float d = Mathf.Abs(i.Lx - C(i.Ly));
                    if (Mathf.Abs(d - 0.85f) < 0.13f && i.Ly > 16f && i.Ly < 35.5f) return Ember[i.Ly < 22f ? 2 : 3];
                    return Backlit(i, Smoke.At(i.Val + 0.48f));
                }, 1f, 0.7f);
            }
        }

        /// <summary>The sleeves, belled, clasped in front; where the bells meet, one dark crescent.</summary>
        static void Sleeves(Plane B)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float sx = s * 8f, sy = 20f, hx = s * 2f, hy = 30f, vx = hx - sx, vy = hy - sy, L2 = vx * vx + vy * vy;
                float Cap(float lx, float ly, out float u)
                {
                    u = Mathf.Clamp01(((lx - sx) * vx + (ly - sy) * vy) / L2);
                    float dx = lx - sx - vx * u, dy = ly - sy - vy * u;
                    return Mathf.Sqrt(dx * dx + dy * dy) - (1.6f + u * u * 3.4f);
                }
                Mass(B, SleeveId, Mathf.Min(sx, hx) - 6f, 15, Mathf.Max(sx, hx) + 6f, 36, (lx, ly) =>
                {
                    float sd = Cap(lx, ly, out float u);
                    return Pillow(sd, 1.8f, 2.6f) + 0.45f * Mathf.Sin(u * 11f + 1f) * Sm(u * 3f);
                }, i => Backlit(i, Smoke.At(i.Val + 0.08f)), 1.1f);
            }
            for (float ly = 30f; ly <= 35f; ly += 0.25f)
                for (float lx = -4f; lx <= 4f; lx += 0.25f)
                {
                    float q = (lx / 3.4f) * (lx / 3.4f), e = (ly - 32.8f + q * 0.9f) / 0.95f, d = q + e * e;
                    if (d < 1f) B.At(lx, ly, d > 0.5f ? Smoke[4] : Lining, 1f, SleeveId);
                }
        }

        /// <summary>Over the shoulders, open down the front, its edge torn into points at the sides.</summary>
        static void Mantle(Plane B, float t)
        {
            Mass(B, MantleId, -14, 10, 14, 30, (lx, ly) =>
            {
                float hw = MantleHW(ly) + Rag(t, ly, lx > 0 ? 31 : 37) * 0.6f, mb = Mb(t, lx), front = 17f + Mathf.Abs(lx) * 2.6f;
                float sd = Mathf.Max(Mathf.Max(Mathf.Abs(lx) - hw, ly - mb), Mathf.Max(11f - ly, ly - front));
                float a = Mathf.Atan2(lx, ly - 7f), folds = 0.5f * Mathf.Sin(a * 13f) * Sm((ly - 15f) / 5f);
                return sd >= 0f ? -sd : (Mathf.Sqrt(Mathf.Clamp01(1f - (lx / (hw + 1f)) * (lx / (hw + 1f)))) * 2.6f + folds) * Mathf.Sqrt(Mathf.Clamp01(-sd / 1.4f)) + 0.01f;
            }, i =>
            {
                float mb = Mathf.Min(Mb(t, i.Lx), 17f + Mathf.Abs(i.Lx) * 2.6f);
                if (i.Ly > mb - 0.5f) return Smoke[4];
                if (i.Ly > mb - 1.4f) return Smoke.At(i.Val + 0.3f);
                return Backlit(i, Smoke.At(i.Val + 0.06f));
            }, 1.2f);
        }

        /// <summary>The hood, peaked, its lower edge curving onto the chest. Facing: the opening, only dark (the brim's
        /// under-lip on its TOP half - never a lit lower rim). Turned away: the back, a seam down it.</summary>
        static void Hood(Plane B, bool away)
        {
            Mass(B, HoodId, -10, HoodTop - 1f, 10, 17, (lx, ly) =>
            {
                float hw = HoodHW(Mathf.Min(ly, 14f)); if (hw < 0f || ly > 16f) return -1f;
                float c = HoodLean(ly), bottom = 12.2f + 3.4f * Mathf.Sqrt(Mathf.Clamp01(1f - (lx / 7.5f) * (lx / 7.5f)));
                float sd = Mathf.Max(Mathf.Abs(lx - c) - hw, ly - bottom);
                float dome = Mathf.Sqrt(Mathf.Clamp01(1f - ((lx - c) / (hw + 0.6f)) * ((lx - c) / (hw + 0.6f)))) * 2.4f;
                float folds = 0.35f * Mathf.Sin((lx - c) / Mathf.Max(1f, hw) * 5.5f + ly * 0.1f) * Sm((ly - 3f) / 4f);
                return sd >= 0f ? -sd : (dome + folds) * Mathf.Sqrt(Mathf.Clamp01(-sd / 1.2f)) + 0.01f;
            }, i => Backlit(i, Smoke.At(i.Val - 0.04f), 0.75f), 1.2f);
            if (away)
            {
                for (float ly = 0.5f; ly <= 13.5f; ly += 0.25f)
                {
                    float x = Mathf.Sin(ly * 0.55f) * 0.5f + HoodLean(ly);
                    B.At(x, ly, Smoke.At(0.82f), 1f, HoodId); B.At(x + 0.25f, ly, Smoke.At(0.68f), 0.8f, HoodId); B.At(x - 0.25f, ly, Smoke.At(0.5f), 0.6f, HoodId);
                }
                for (int k = -1; k <= 1; k += 2) for (float ly = 9f; ly <= 14f; ly += 0.25f) B.At(k * (2.4f + (ly - 9f) * 0.35f), ly, Smoke.At(0.78f), 0.7f, HoodId);
                return;
            }
            const float oy = 8.8f, ry = 5.2f;
            for (float ly = oy - ry - 1.5f; ly <= oy + ry + 1.5f; ly += 0.25f)
                for (float lx = -6.5f; lx <= 6.5f; lx += 0.25f)
                {
                    float a = (lx - 0.5f) / 4.6f, b = (ly - oy) / ry, d = Mathf.Sqrt(a * a + b * b);
                    if (d < 1f) B.At(lx, ly, Void, 1f, HoodId);
                    else if (d < 1.14f && ly < oy - 1f) B.At(lx, ly, Smoke.At(0.62f), 1f, HoodId);
                    else if (d < 1.1f) B.At(lx, ly, Smoke[4], 1f, HoodId);
                }
        }

        /// <summary>A clean nimbus behind the hood: a thin ring, three tapered rays, a faint light.</summary>
        static void Halo(Plane B, bool bright)
        {
            B.Glow(0, 2, 14, Ember[3], 0.22f);
            for (float a = 0f; a < 6.283f; a += 0.004f)
                for (float r = 10.4f; r <= 11.6f; r += 0.2f)
                {
                    float e = Mathf.Abs(r - 11f) / 0.6f;
                    B.At(Mathf.Cos(a) * r, 2f + Mathf.Sin(a) * r, e < 0.4f ? Ember[bright ? 0 : 1] : Ember[2]);
                }
            foreach (var (ax, ay) in new[] { (-1, 0), (1, 0), (0, -1) })
                for (float k = 0f; k <= 5f; k += 0.1f)
                {
                    float w = 0.7f * (1f - k / 5.5f);
                    for (float e = -w; e <= w; e += 0.2f) B.At(ax * (11.8f + k) - ay * e, 2f + ay * (11.8f + k) + ax * e, k < 1.5f ? Ember[1] : Ember[2]);
                }
        }

        /// <summary>The gold heart, a cut gem (four lit facets, a bright table), its light round it.</summary>
        static void Heart(Plane B, float size)
        {
            B.Glow(0, 24, 10, Ember[1], 0.5f);
            for (float ly = 24f - size - 1f; ly <= 24f + size + 1f; ly += 0.25f)
                for (float lx = -size - 1f; lx <= size + 1f; lx += 0.25f)
                {
                    float m = Mathf.Abs(lx) + Mathf.Abs(ly - 24f);
                    if (m > size + 0.5f) continue;
                    if (m > size) { B.At(lx, ly, Out); continue; }
                    float facet = lx < 0 ? (ly < 24 ? 0.08f : 0.42f) : (ly < 24 ? 0.25f : 0.7f);
                    B.At(lx, ly, m < size * 0.35f ? Gold.At(0f) : Gold.At(facet + m / size * 0.15f));
                }
        }

        static void Shadow(Plane B)
        {
            for (float y = -2.2f; y <= 2.2f; y += 0.25f) for (float x = -9f; x <= 9f; x += 0.25f) if (x * x / 64f + y * y / 4f <= 1f) B.At(x, Height + Hover + y, Out, 0.45f);
        }

        /// <summary>A cool rim on the edges turned from the light (right and below) of the solid texels <paramref name="take"/> keeps.</summary>
        static void Rim(Plane B, Func<int, bool> solidAt, Func<int, bool> take)
        {
            for (int i = 0; i < B.A.Length - B.Wd - 1; i++)
                if (take(i) && solidAt(i) && (!solidAt(i + 1) || !solidAt(i + B.Wd))) B.C[i] = Color.LerpUnclamped(B.C[i], RimC, 0.22f);
        }
        static readonly List<int> _ring = new();
        /// <summary>The outline: every empty texel beside a solid one, dark.</summary>
        static void Outline(Plane B, Func<int, bool> solidAt, byte id)
        {
            int w = B.Wd;
            _ring.Clear();   // found first, laid after: laid as found, each would count as solid for the next
            for (int i = w; i < B.A.Length - w; i++)
            {
                if (solidAt(i)) continue;
                if (solidAt(i - 1) || solidAt(i + 1) || solidAt(i - w) || solidAt(i + w)) _ring.Add(i);
            }
            foreach (int i in _ring) { B.C[i] = Out; B.A[i] = 0.95f; B.L[i] = id; }
        }

        /// <summary>The texels <paramref name="take"/> keeps, cropped, as a sprite pivoted on the shadow's centre.</summary>
        static Sprite Extract(Plane B, Func<int, bool> take, string name)
        {
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int i = 0; i < B.A.Length; i++)
            {
                if (B.A[i] <= 0f || !take(i)) continue;
                int x = i % B.Wd, y = i / B.Wd;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            if (maxX < 0) return null;
            int w = maxX - minX + 1, h = maxY - minY + 1;
            var px = new Color32[w * h];
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    int i = y * B.Wd + x; if (B.A[i] <= 0f || !take(i)) continue;
                    var c = B.C[i]; c.a = B.A[i];
                    px[(maxY - y) * w + (x - minX)] = c;   // rows bottom up
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "wreathe." + name };
            tex.SetPixels32(px); tex.Apply(false);
            // the pivot: the shadow's centre (CX, AnchorUp rows from the frame's bottom), in this crop
            float bottomRow = H - 1 - maxY;
            var pivot = new Vector2((CX - B.X0 - minX) / (float)w, (AnchorUp - bottomRow) / h);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, T.Ppu, 0, SpriteMeshType.FullRect);
            s.name = "wreathe." + name;
            return s;
        }

        // ------------------------------------------------------------------ the cache

        public sealed class Set
        {
            public Sprite Stole, Sleeves, Mantle, HoodFront, HoodBack, Shadow;
            public Sprite[] Halo = new Sprite[2], Heart = new Sprite[2], Strands = new Sprite[Bands];
            public Sprite[] Robe = new Sprite[T.RobeFrames];
            /// <summary>Where the robe ends under each streamer's column, per robe frame (body texels down).</summary>
            public float[][] Hem = new float[T.RobeFrames][];
            public bool[] StaticMask;
            /// <summary>The whole body (robe's first frame, stole, sleeves, mantle) kept until its strands are cut.</summary>
            public Color[] BodyC; public float[] BodyA;
            /// <summary>Which bands are cut (an empty band has no sprite).</summary>
            public bool[] StrandDone = new bool[Bands];
        }
        static Set _set;            // non-readonly: re-made after a domain reload
        /// <summary>How long the last full paint took, step by step (ms).</summary>
        public static string Timings = "";
        static Plane _p;
        static int _paintedFrame = -1;
        public static readonly int[] StreamerX = { -10, -6, -2, 2, 6, 10 };   // -12 + round((k + 0.5) / 6 * 24)

        static Plane P() => _p ??= new Plane(0, W, H);
        /// <summary>The robe's clock for frame <paramref name="k"/> (the mock's t at 2.3 for the first).</summary>
        static float RobeClock(int k) => 2.3f + k * T.RobeFrameClock;

        /// <summary>Everything painted once (about a dozen milliseconds), the robe's first frame with it.</summary>
        public static Set Pieces()
        {
            if (_set != null && _set.Stole != null && _set.Robe[0] != null) return _set;
            var set = new Set(); var B = P(); float t0 = RobeClock(0);
            var sw = System.Diagnostics.Stopwatch.StartNew(); var log = new System.Text.StringBuilder();
            void Lap(string what) { log.Append(what).Append(' ').Append(sw.ElapsedMilliseconds).Append("; "); sw.Restart(); }

            // the body as one: robe, stole, sleeves and clasp, mantle (the contact lines between them land here)
            B.Clear();
            Robe(B, t0); Lap("robe"); Stole(B); Lap("stole"); Sleeves(B); Lap("sleeves"); Mantle(B, t0); Lap("mantle");
            bool Solid(int i) => B.A[i] >= 0.5f;
            Rim(B, Solid, i => B.L[i] != RobeId);
            set.StaticMask = new bool[B.A.Length];
            for (int i = 0; i < B.A.Length; i++) set.StaticMask[i] = B.A[i] >= 0.5f && B.L[i] != RobeId && B.L[i] != 0;
            set.Stole = Extract(B, i => B.L[i] == StoleId, "stole");
            set.Sleeves = Extract(B, i => B.L[i] == SleeveId, "sleeves");
            set.Mantle = Extract(B, i => B.L[i] == MantleId, "mantle");
            set.BodyC = (Color[])B.C.Clone(); set.BodyA = (float[])B.A.Clone(); Lap("extract");

            B.Clear(); Hood(B, false); Rim(B, Solid, _ => true); Outline(B, Solid, HoodId); set.HoodFront = Extract(B, _ => true, "hood");
            B.Clear(); Hood(B, true); Rim(B, Solid, _ => true); Outline(B, Solid, HoodId); set.HoodBack = Extract(B, _ => true, "hood.back"); Lap("hoods");
            for (int k = 0; k < 2; k++) { B.Clear(); Halo(B, k == 0); set.Halo[k] = Extract(B, _ => true, "halo" + k); }
            B.Clear(); Heart(B, 3.4f); set.Heart[0] = Extract(B, _ => true, "heart");
            B.Clear(); Heart(B, 4.2f); set.Heart[1] = Extract(B, _ => true, "heart.beat");
            B.Clear(); Shadow(B); set.Shadow = Extract(B, _ => true, "shadow"); Lap("rest");
            _set = set;
            RobeFrame(set, 0); Lap("robe0");
            Timings = log.ToString();
            return set;
        }

        /// <summary>One robe frame: the robe alone, rimmed and outlined against the whole body's silhouette.</summary>
        static void RobeFrame(Set set, int k)
        {
            var B = P(); B.Clear();
            Robe(B, RobeClock(k));
            var mask = set.StaticMask;
            bool Union(int i) => B.A[i] >= 0.5f || mask[i];
            Rim(B, Union, i => B.A[i] >= 0.5f);
            Outline(B, Union, RobeId);
            set.Robe[k] = Extract(B, i => B.L[i] == RobeId, "robe" + k);
            var hem = new float[StreamerX.Length];
            for (int s = 0; s < StreamerX.Length; s++)
            {
                hem[s] = -1f;
                for (float y = Height + 4; y > 30; y -= 0.25f) { int x = Round(PX(StreamerX[s])), yy = Round(PY(y)); if (yy >= 0 && yy < H && Union(yy * W + x)) { hem[s] = y; break; } }
            }
            set.Hem[k] = hem;
        }

        /// <summary>Paints the next missing robe frame - at most one a frame, whoever asks.</summary>
        public static void PaintAhead()
        {
            if (_set == null || Time.frameCount == _paintedFrame) return;
            for (int k = 1; k < T.RobeFrames; k++)
                if (_set.Robe[k] == null) { _paintedFrame = Time.frameCount; RobeFrame(_set, k); return; }
            for (int b = 0; b < Bands; b++)
                if (!_set.StrandDone[b] && _set.BodyA != null) { _paintedFrame = Time.frameCount; StrandBand(_set, b, RobeClock(0)); _set.StrandDone[b] = true; if (b == Bands - 1) { _set.BodyC = null; _set.BodyA = null; } return; }
        }

        /// <summary>DEV/tests: everything PaintAhead would paint over the coming frames, now.</summary>
        public static void PaintAllNow() { Pieces(); for (int i = 0; i < T.RobeFrames + Bands; i++) { _paintedFrame = -1; PaintAhead(); } }

        /// <summary>The robe frame to show at clock <paramref name="t"/>, played forward and back; the nearest painted one.</summary>
        public static int RobeIndex(Set set, float t)
        {
            int n = T.RobeFrames, cyc = 2 * n - 2, p = Mathf.FloorToInt(t / T.RobeFrameSeconds) % cyc; if (p < 0) p += cyc;
            int k = p < n ? p : cyc - p;
            while (k > 0 && set.Robe[k] == null) k--;
            return k;
        }

        /// <summary>The strands it unravels into: the body cut into bands, each narrowing into its top and its foot,
        /// swaying down its length, its edges that face the heart lit gold, outlined on its own. The spread and the bob
        /// are the rig's (the band's offset).</summary>
        static Plane _sp;
        static void StrandBand(Set set, int band, float t)
        {
            var src = set.BodyC; var srcA = set.BodyA;
            var B = _sp ??= new Plane(0, W, H);
            bool Solid(int i) => B.A[i] >= 0.5f;
            {
                B.Clear();
                float spread = (band - Bands / 2 + 0.5f) * T.StrandSpread;
                for (int i = 0; i < srcA.Length; i++)
                {
                    float a = srcA[i]; if (a <= 0f) continue;
                    int x = i % W, y = i / W; float lx = LX(x), ly = LY(y);
                    if (Mathf.FloorToInt((lx + 20f) / 4f) != band || ly < 11f) continue;
                    float f = (lx + 20f) / 4f - band;
                    float kw = 0.55f * (0.35f + 0.65f * Sm((ly - 11f) / 6f)) * (1f - 0.4f * Sm((ly - 38f) / 8f)), off = Mathf.Abs(f - 0.5f);
                    if (off > kw / 2f) continue;
                    float sway = Mathf.Sin(ly * 0.25f + band * 1.7f + t * 2f) * 0.7f * Sm((ly - 18f) / 10f);
                    float edge = off / (kw / 2f), ox = lx + spread + sway, hd = Mathf.Sqrt(ox * ox + (ly - 24f) * (ly - 24f));
                    var c = src[i];
                    if (edge > 0.45f && (f - 0.5f) * -ox > 0f && hd < 9f) c = Color.LerpUnclamped(c, Gold.At(edge > 0.8f ? 0.05f : 0.3f), Mathf.Min(0.9f, (1f - hd / 9f) * 1.6f) * Mathf.Min(1f, (edge - 0.45f) * 3f));
                    else if (edge > 0.7f) c = Color.LerpUnclamped(c, Out, (edge - 0.7f) * 1.3f);
                    B.Put(x + Round(sway * S), y, c, a, 1);
                }
                Outline(B, Solid, 1);
                set.Strands[band] = Extract(B, _ => true, "strand" + band);
            }
        }

        // ------------------------------------------------------------------ what moves every frame (the rig's overlays)

        static readonly Vector2[] Peel = { new(-7, 3), new(7, 4), new(-12, 13), new(12, 14), new(-14, 19), new(14, 20), new(-5, 0), new(9, 9) };
        static readonly List<Vector2> _pts = new();

        /// <summary>Smoke peeling off the shoulders and hood: fine curls rising behind it.</summary>
        public static void Peels(Plane B, float t, float alpha)
        {
            for (int k = 0; k < Peel.Length; k++)
            {
                float P = 1.6f + Hash(k, 41) * 0.8f, ph = Mathf.Repeat(t + Hash(k, 42) * P, P) / P, sx = Mathf.Sign(Peel[k].x);
                _pts.Clear();
                for (int i = 0; i <= 24; i++)
                {
                    float u = i / 24f, life = ph - u * 0.6f;
                    if (life < 0f || life > 0.75f) continue;
                    _pts.Add(new Vector2(Peel[k].x + sx * (u * 3f + Mathf.Sin(u * 5f + t * 2f + k) * 1.6f), Peel[k].y - u * 14f - ph * 4f));
                }
                if (_pts.Count > 1) B.Stroke(_pts, u => 0.6f - u * 0.35f, u => Smoke.At(0.15f + u * 0.55f), u => 0.9f * (1f - u) * alpha);
            }
        }

        /// <summary>The guard: a ring of smoke per note, four or five tapering wisps each, drifting round; the near half
        /// in front. A cut ring snaps open, falls and is gone.</summary>
        public static void Guard(Plane B, float t, int rings, Func<int, float> cutSince, bool frontHalf, float alpha)
        {
            float step = Mathf.Min(6f, 26f / Mathf.Max(1, rings - 1));
            const float W0 = 0.3f;
            for (int i = 0; i < rings; i++)
            {
                float since = cutSince != null ? cutSince(i) : -1f;
                if (since > 0.3f) continue;
                float fall = since >= 0f ? since * 20f : 0f, gone = since >= 0f ? 1f - since * 3f : 1f;
                float ly = 16f + i * step + fall, rx = 13f + (i % 2), ry = 4.2f, tilt = i % 2 == 0 ? 1f : -1f;
                int nArc = 4 + (i % 2);
                for (int k = 0; k < nArc; k++)
                {
                    float a0 = (k + Hash(k, i, 7) * 0.3f) / nArc * 6.283f + t * 0.7f + i, len = (0.62f + Hash(k, i, 8) * 0.25f) / nArc * 6.283f;
                    for (int j = 0; j <= 90; j++)
                    {
                        float u = j / 90f, a = a0 + len * u, sn = Mathf.Sin(a), c = Mathf.Cos(a);
                        if ((sn > 0f) != frontHalf) continue;
                        if (since >= 0f && Mathf.Abs(c) < since * 3f) continue;   // the cut: it snaps open at the sides
                        float x = c * rx, y = ly + sn * ry + c * tilt, fade = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.8f), w = W0 * (0.5f + 0.5f * fade) + 0.12f, depth = frontHalf ? 0f : 0.3f;
                        float fa = (frontHalf ? 0.9f : 0.6f) * Mathf.Min(1f, fade * 1.6f) * gone * alpha;
                        for (float dy = -w; dy <= w; dy += 0.25f)
                            for (float dx = -w; dx <= w; dx += 0.25f)
                                if (dx * dx + dy * dy <= w * w) B.At(x + dx, y + dy, Smoke.At(0.08f + depth + (dy < 0f ? 0.1f : 0.4f)), fa);
                        if (j % 2 == 0) B.At(x, y + w + 0.4f, Smoke.At(0.55f + depth), 0.45f * Mathf.Sin(Mathf.PI * u) * gone * alpha);
                    }
                }
            }
        }

        /// <summary>Streamers trailing off the hem, from where the robe ends under each.</summary>
        public static void Streamers(Plane B, float t, float[] hem, float alpha)
        {
            if (hem == null) return;
            for (int k = 0; k < StreamerX.Length; k++)
            {
                float ly0 = hem[k]; if (ly0 < 0f) continue;
                _pts.Clear();
                for (float i = 0f; i <= 18f; i += 0.5f)
                {
                    float u = i / 18f;
                    _pts.Add(new Vector2(StreamerX[k] + i * 0.45f * (k < 3 ? -1 : 1) + Mathf.Sin(i * 0.35f - t * 5f + k) * 1.1f * u, ly0 - 0.5f + Mathf.Min(i, 6f) * 0.45f + Mathf.Sin(i * 0.3f + k) * u * 0.8f));
                }
                B.Stroke(_pts, u => 0.8f * (1f - u) + 0.25f, u => Smoke.At(0.45f + u * 0.35f), u => (0.85f - u * 0.65f) * alpha);
            }
        }

        /// <summary>The prelude: two rings rising out of the hood - the phrase is about to begin.</summary>
        public static void Prelude(Plane B, float u0)
        {
            for (int k = 0; k < 2; k++)
            {
                float u = u0 * 1.6f - k * 0.35f; if (u < 0f || u > 1f) continue;
                float r = 3f + u * 9f, cy = 6f - u * 10f; var c = Ember[1 + Mathf.FloorToInt(u * 2.99f)];
                for (float a = 0f; a < 6.283f; a += 0.01f)
                    if (Mathf.Sin(a) < 0.2f || u < 0.3f)
                        for (float e = 0f; e < 0.5f; e += 0.25f) B.At(1f + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r * 0.35f + e, c, 1f - u * 0.5f);
            }
        }

        /// <summary>Its light winking out at its chest, the end of its death.</summary>
        public static void Wink(Plane B, float k)
        {
            float a = Mathf.Clamp01(1f - (k - 0.85f) / 0.15f);
            B.At(0f, 24f, Ember[0], a);
            for (int i = 1; i <= 6; i++) { var c = Ember[Mathf.Min(4, (i + 1) / 2)]; float d = i * 0.25f; B.At(d, 24f, c, a); B.At(-d, 24f, c, a); B.At(0f, 24f + d, c, a); B.At(0f, 24f - d, c, a); }
        }
    }
}
