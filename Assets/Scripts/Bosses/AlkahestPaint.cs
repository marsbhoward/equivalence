using System;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Alkahest;

namespace Convergence.Bosses
{
    /// <summary>
    /// THE ALKAHEST'S LOOK at the player's density (redesign signed off 2026-12-12, artifact WxCVwencuTfGYxy1fDDDD2):
    /// THE DROP - a heavy drop of clear gel, the milk only at its rim, beads on its skin, volume from an ellipsoid
    /// normal (light from the upper left, a cool rim on the far edges, gloss, the element's light focused low inside).
    /// A port of Tools/boss-art/alkahest/alkahest.js + designs1-4.js (the Drop's parts). Patterns are laid out at
    /// <see cref="G"/> whatever density a layer samples them at, so the half-density inside keeps the mock's sizes.
    /// Deterministic: hashed from seeds and the clock, never UnityEngine.Random.
    /// </summary>
    public static partial class AlkahestPainter
    {
        /// <summary>The look's density: patterns are sized in its texels.</summary>
        public const float G = 112.5f;
        public static float U => T.Ppu;
        public static float UInside => T.Ppu / T.InsideDiv;
        const float KZ = 0.3f;

        static Color32 Hex(string h) => new((byte)Convert.ToInt32(h.Substring(0, 2), 16), (byte)Convert.ToInt32(h.Substring(2, 2), 16), (byte)Convert.ToInt32(h.Substring(4, 2), 16), 255);
        public static Color32 Of(ElementType e) => Hex(T.Hex[(int)e]);
        public static Color32 DarkOf(ElementType e) => Hex(T.HexDark[(int)e]);
        static Vector3 V(Color32 c) => new(c.r, c.g, c.b);
        static Vector3 El(ElementType e) => V(Of(e));
        static Vector3 ElD(ElementType e) => V(DarkOf(e));

        static readonly Vector3 Milk = new(236, 232, 244), White = new(255, 255, 255), Cool = new(196, 222, 255), Ink = new(10, 10, 16);
        static readonly Vector3 Light = N3(-0.45f, 0.6f, 0.66f), Half = N3(-0.45f, 0.6f, 1.66f), Half2 = N3(1.05f, -0.35f, 1.3f);

        // ------------------------------------------------------------------ maths and noise (alkahest.js)

        static float Clamp(float v, float a = 0f, float b = 1f) => v < a ? a : v > b ? b : v;
        static float SStep(float a, float b, float v) { float t = Clamp((v - a) / (b - a)); return t * t * (3f - 2f * t); }
        static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        static Vector3 N3(float x, float y, float z) { float l = Mathf.Sqrt(x * x + y * y + z * z); if (l < 1e-9f) l = 1f; return new Vector3(x / l, y / l, z / l); }
        static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 1442695041;
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                h ^= (int)((uint)h >> 16);
                return (uint)h / 4294967296f;
            }
        }
        static int Fl(float v) => (int)Mathf.Floor(v);
        static float Vn(float x, float y, int s)
        {
            int xi = Fl(x), yi = Fl(y); float xf = x - xi, yf = y - yi, u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }
        static float Fbm(float x, float y, int s) => Vn(x, y, s) * 0.55f + Vn(x * 2.1f, y * 2.1f, s + 7) * 0.3f + Vn(x * 4.3f, y * 4.3f, s + 13) * 0.15f;
        static void Cells(float x, float y, int s, out float f1, out float f2)
        {
            int xi = Fl(x), yi = Fl(y); f1 = 9f; f2 = 9f;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                float px = xi + i + Hash(xi + i, yi + j, s), py = yi + j + Hash(xi + i, yi + j, s + 1), d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
            }
        }
        static void CellsId(float x, float y, int s, out float f1, out float f2, out int ix, out int iy)
        {
            int xi = Fl(x), yi = Fl(y); f1 = 9f; f2 = 9f; ix = 0; iy = 0;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                float px = xi + i + 0.2f + 0.6f * Hash(xi + i, yi + j, s), py = yi + j + 0.2f + 0.6f * Hash(xi + i, yi + j, s + 1), d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (d < f1) { f2 = f1; f1 = d; ix = xi + i; iy = yi + j; } else if (d < f2) f2 = d;
            }
        }
        static Vector3 Ramp(Vector3[] stops, float t)
        {
            t = Clamp(t) * (stops.Length - 1); int i = Mathf.Min(stops.Length - 2, Fl(t));
            return Mix(stops[i], stops[i + 1], t - i);
        }

        // ------------------------------------------------------------------ the shapes (designs1.js: dropRest, dropSphere, dropStamp)

        static float Ell(float x, float y, float a, float b) => (Mathf.Sqrt((x / a) * (x / a) + (y / b) * (y / b)) - 1f) * Mathf.Min(a, b);
        static float SMin(float a, float b, float k) { float h = Clamp(0.5f + 0.5f * (b - a) / k); return b + (a - b) * h - k * h * (1f - h); }
        static Vector3 RadialN(float X, float Y, bool cyl = false) { float q = X * X + Y * Y, nz = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Min(1f, q))); return N3(X * 0.95f, Y * (cyl ? 0.6f : 0.95f), nz + 0.04f); }

        /// <summary>The bounds a shape needs (units, relative to its base): x0, x1, y0, y1.</summary>
        public static Vector4 Bounds(Alkahest.Shape s, float r, float reach) => s switch
        {
            Alkahest.Shape.Sphere => new Vector4(-0.95f * r, 0.95f * r, -0.25f * r, 1.725f * r + 0.06f),
            Alkahest.Shape.Club => new Vector4(-reach - 0.15f, reach + 0.15f, -KZ * reach - 0.12f, 1.4f * r + 0.06f),
            _ => new Vector4(-1.15f * r, 1.15f * r, -0.35f * r, 1.3f * r),
        };

        /// <summary>One shape at one size: its outline, the inside's box, its normal. The fight's sizes: R at rest (the
        /// body's half-width), the sphere 0.85 R round, the stamp as wide as its reach and 1.4 R tall.</summary>
        public sealed class Form
        {
            public Alkahest.Shape Shape; public float R, Reach;
            // the inside's box: base (ox, oy), half-width, height
            public float Ox, Oy, IwR, IhR; public bool Sphere;
            // the stamp's top face
            public bool HasTop; public float TopCy, TopRx, TopRy, W0, Hs;
            public float Round, Cyl, Hw;
            float _wR, _hR, _a0, _sph, _cy;

            public Form(Alkahest.Shape s, float r, float reach)
            {
                Shape = s; R = r; Reach = reach;
                if (s == Alkahest.Shape.Sphere)
                {
                    _sph = 0.85f * r; _cy = _sph; Round = 1.5f * r / 2f;
                    Ox = 0f; Oy = _cy - _sph; IwR = _sph * 0.96f; IhR = 2f * _sph * 0.97f; Sphere = true;
                }
                else if (s == Alkahest.Shape.Club)
                {
                    W0 = reach; Hs = 1.4f * r; float wT = W(Hs);
                    HasTop = true; TopRx = wT; TopRy = KZ * wT; TopCy = Hs - KZ * wT;
                    Round = 0.55f; Cyl = 0.9f; Hw = reach;
                    Ox = 0f; Oy = 0f; IwR = reach * 0.97f; IhR = Hs * 0.96f;
                }
                else
                {
                    _wR = r; _hR = 1.25f * r; _a0 = A(0f); Round = 1.7f * r / 2f;
                    Ox = 0f; Oy = 0f; IwR = _wR * 0.97f; IhR = _hR * 0.96f;
                }
            }

            float A(float y) => _wR * (1f + 0.06f * Clamp(1f - y / _hR));
            public float W(float y) => W0 * (1f - 0.1f * Clamp(y / Hs));

            public float F(float x, float y)
            {
                switch (Shape)
                {
                    case Alkahest.Shape.Sphere:
                    {
                        float k = R / 2f;
                        return SMin(Ell(x, y - _cy, _sph, _sph * 1.02f), Ell(x, y - (_cy - _sph - 0.05f * k), 0.2f * k, 0.32f * k), 0.4f * k);
                    }
                    case Alkahest.Shape.Club:
                    {
                        float box = Mathf.Max(Mathf.Abs(x) - W(y), Mathf.Max(-y, y - TopCy));
                        return SMin(SMin(box, Ell(x, y, W0, KZ * W0), 0.1f), Ell(x, y - TopCy, TopRx, TopRy), 0.1f);
                    }
                    default:
                    {
                        float a = A(y);
                        return SMin(Mathf.Max(Ell(x * _wR / a, y, _wR, _hR), -y), Ell(x, y, _a0, KZ * _a0), 0.12f);
                    }
                }
            }

            /// <summary>The analytic normal where the shape has one (no ridges where the dome meets its foot).</summary>
            public bool Nrm(float x, float y, out Vector3 n)
            {
                n = default;
                switch (Shape)
                {
                    case Alkahest.Shape.Sphere:
                        if (y <= _cy - _sph * 0.92f) return false;
                        n = RadialN(x / _sph, (y - _cy) / (_sph * 1.02f)); return true;
                    case Alkahest.Shape.Club: return false;
                    default:
                        n = RadialN(x / A(Mathf.Max(0f, y)), y >= 0f ? y / _hR : y / (KZ * _a0)); return true;
                }
            }
        }

        static void Sdg(Form f, float x, float y, out float sd, out float gx, out float gy)
        {
            float e = 1f / G, v = f.F(x, y);
            gx = (f.F(x + e, y) - f.F(x - e, y)) / (2f * e); gy = (f.F(x, y + e) - f.F(x, y - e)) / (2f * e);
            float l = Mathf.Sqrt(gx * gx + gy * gy); if (l < 1e-9f) l = 1f;
            sd = v / l; gx /= l; gy /= l;
        }
        static Vector3 VolumeN(float d, float gx, float gy, float round, float x, float hw, float cyl)
        {
            float t = Clamp(d / round), s = Mathf.Min(6f, (1f - t) / Mathf.Sqrt(Mathf.Max(1e-4f, 1f - (1f - t) * (1f - t))));
            float cx = cyl != 0f ? cyl * Mathf.Clamp(x / hw, -0.97f, 0.97f) : 0f;
            return N3(gx * s + cx, gy * s, 1f);
        }

        /// <summary>
        /// A shape's geometry sampled at full density, once per shape and size: how far in each texel is (units; below
        /// zero outside) and its normal. The skins of all four elements and every inside read it, so the costly part -
        /// the outline's distance and slope - is paid once. Built a few rows at a time (<see cref="Step"/>).
        /// </summary>
        public sealed class Geo
        {
            public readonly Form Form;
            public readonly int W, H, BaseX, BaseY;
            public readonly float[] D;
            public readonly Vector3[] N;
            int _row;
            public bool Ready => _row >= H;

            public Geo(Form f)
            {
                Form = f;
                var b = Bounds(f.Shape, f.R, f.Reach);
                BaseX = Mathf.CeilToInt(-b.x * G) + 2; BaseY = Mathf.CeilToInt(-b.z * G) + 2;
                W = BaseX + Mathf.CeilToInt(b.y * G) + 3; H = BaseY + Mathf.CeilToInt(b.w * G) + 3;
                D = new float[W * H]; N = new Vector3[W * H];
            }

            public float X(int i) => (i - BaseX) / G;
            public float Y(int j) => (j - BaseY + 0.5f) / G;

            public bool Step(float budgetMs)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var f = Form;
                while (_row < H)
                {
                    int j = _row++;
                    float y = Y(j);
                    for (int i = 0; i < W; i++)
                    {
                        float x = X(i);
                        // most of the box is well outside or well inside: the raw field says which, cheaply
                        float raw = f.F(x, y);
                        int k = j * W + i;
                        if (raw > 0.05f) { D[k] = -raw; continue; }
                        Sdg(f, x, y, out float sd, out float gx, out float gy);
                        float d = -sd; D[k] = d;
                        if (d < 0f) continue;
                        Vector3 n = f.Nrm(x, y, out var an) ? an : VolumeN(d, gx, gy, f.Round, x, f.Hw == 0f ? 1f : f.Hw, f.Cyl);
                        if (d * G < 6f)
                        {
                            var v = VolumeN(d, gx, gy, f.Round, x, f.Hw == 0f ? 1f : f.Hw, f.Cyl); float bl = 1f - d * G / 6f;
                            n = N3(n.x + (v.x - n.x) * bl, n.y + (v.y - n.y) * bl, n.z + (v.z - n.z) * bl);
                        }
                        if (f.HasTop)
                        {
                            float q = Mathf.Sqrt((x / f.TopRx) * (x / f.TopRx) + ((y - f.TopCy) / f.TopRy) * ((y - f.TopCy) / f.TopRy));
                            if (q < 1f) { float bl = SStep(1f, 0.8f, q); n = N3(n.x * (1f - bl), n.y * (1f - bl) + 0.75f * bl, n.z * (1f - bl) + 0.66f * bl); }
                        }
                        N[k] = n;
                    }
                    if (sw.Elapsed.TotalMilliseconds >= budgetMs) return Ready;
                }
                return true;
            }

            /// <summary>Distance in at a point (units), from the nearest texel; negative outside.</summary>
            public float DAt(float x, float y, out Vector3 n)
            {
                int i = BaseX + Mathf.RoundToInt(x * G), j = BaseY + Fl(y * G);
                n = new Vector3(0f, 0f, 1f);
                if (i < 0 || j < 0 || i >= W || j >= H) return -1f;
                int k = j * W + i; n = N[k]; return D[k];
            }
        }

        // ------------------------------------------------------------------ the gel (alkahest.js gel)

        /// <summary>One texel of skin, everything but what is inside: the tint, the milk thickening to the rim, the
        /// inner focus, the cool rim, the gloss, the outline - composed in order, straight alpha.</summary>
        static void Gel(ElementType e, float d, Vector3 n, out Vector3 col, out float a)
        {
            Vector3 el = El(e), eld = ElD(e);
            float nz = n.z, fres = Mathf.Pow(1f - nz, 2.2f), dT = d * G;
            float lam = Mathf.Max(0f, Dot(n, Light));
            var tint = Mix(Milk, el, 0.3f);
            col = Mix(tint * (0.5f + 0.55f * lam), eld, 0.25f * (1f - lam)); a = T.GelClear + T.GelMilk * fres;
            if (dT < 4.5f) { a = Mathf.Max(a, 0.62f - 0.08f * dT); col = Mix(col, tint, 0.4f); }
            float foc = Clamp(n.x * 0.55f - n.y * 0.8f) * fres;
            Over(ref col, ref a, Mix(el, White, 0.35f), 0.45f * foc);
            float back = Clamp(-(n.x * Light.x + n.y * Light.y) * 1.6f);
            if (dT > 1.2f && dT < 4.2f) Over(ref col, ref a, Cool, 0.55f * back);
            float h1 = Mathf.Max(0f, Dot(n, Half)), h2 = Mathf.Max(0f, Dot(n, Half2));
            float sp = Mathf.Pow(h1, 700f) * 1.4f + Mathf.Pow(h1, 60f) * 0.22f + Mathf.Pow(h1, 8f) * 0.08f, sp2 = Mathf.Pow(h2, 55f) * 0.4f;
            Over(ref col, ref a, White, Clamp(sp));
            Over(ref col, ref a, Mix(el, White, 0.5f), Clamp(sp2) * 0.8f);
            if (dT < 1.25f) { col = Mix(eld, Ink, 0.35f); a = 1f; }
        }
        static void Over(ref Vector3 col, ref float a, Vector3 c, float ca)
        {
            if (ca <= 0f) return; ca = Mathf.Min(1f, ca);
            float o = ca + a * (1f - ca); col = (c * ca + col * a * (1f - ca)) / o; a = o;
        }

        static void Put(AlkahestCanvas cv, int x, int y, Vector3 c, float a)
        {
            if (x < 0 || y < 0 || x >= cv.W || y >= cv.H || a <= 0f) return;
            int k = y * cv.W + x; var b = cv.Px[k];
            if (a >= 1f || b.a == 0) { cv.Px[k] = C32(c, a); return; }
            Vector3 bc = new(b.r, b.g, b.b); float ba = b.a / 255f, o = a + ba * (1f - a);
            cv.Px[k] = C32((c * a + bc * ba * (1f - a)) / o, o);
        }
        static Color32 C32(Vector3 c, float a) => new((byte)Mathf.Clamp(c.x, 0f, 255f), (byte)Mathf.Clamp(c.y, 0f, 255f), (byte)Mathf.Clamp(c.z, 0f, 255f), (byte)(Mathf.Clamp01(a) * 255f));

        // ------------------------------------------------------------------ the skin, a few rows a frame

        /// <summary>Paints one skin (shape, size, element, spikes) into a canvas with its base at (BaseX, BaseY): the gel
        /// over the geometry, the top face's rim line on the stamp, beads of moisture, and the spikes of the worked matter.
        /// The flash canvas gets the silhouette in white.</summary>
        public sealed class SkinJob
        {
            public readonly AlkahestCanvas Cv = new(), Flash = new();
            readonly Geo _g; readonly ElementType _el; readonly bool _spikes;
            int _row, _ox, _oy, _stage;
            public bool Done => _stage >= 2;

            public SkinJob(Geo g, ElementType el, bool spikes)
            {
                _g = g; _el = el; _spikes = spikes && g.Form.Shape == Alkahest.Shape.Club;
                int m = _spikes ? Mathf.CeilToInt(1.45f * G) : 2;
                int W = Round32(g.W + 2 * m), H = Round32(g.H + m + 2);
                Cv.Size(W, H, g.BaseX + (W - g.W) / 2, g.BaseY + 1);
                Flash.Size(W, H, Cv.BaseX, Cv.BaseY);
                _ox = Cv.BaseX - g.BaseX; _oy = Cv.BaseY - g.BaseY;
            }

            public bool Step(float budgetMs)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                if (!_g.Ready) { _g.Step(budgetMs); if (!_g.Ready) return false; }
                var f = _g.Form;
                while (_stage == 0 && _row < _g.H)
                {
                    int j = _row++;
                    float y = _g.Y(j);
                    for (int i = 0; i < _g.W; i++)
                    {
                        int k = j * _g.W + i; float d = _g.D[k]; if (d < 0f) continue;
                        Gel(_el, d, _g.N[k], out var c, out float a);
                        int x = i + _ox, yy = j + _oy;
                        Put(Cv, x, yy, c, a);
                        if (f.HasTop)
                        {
                            float xx = _g.X(i), q = Mathf.Sqrt((xx / f.TopRx) * (xx / f.TopRx) + ((y - f.TopCy) / f.TopRy) * ((y - f.TopCy) / f.TopRy));
                            if (Mathf.Abs(q - 1f) * f.TopRy * G < 1.1f && y < f.TopCy && d * G > 1.3f) Put(Cv, x, yy, Mix(Milk, White, 0.5f), 0.6f);
                        }
                        Flash.Px[yy * Flash.W + x] = new Color32(255, 255, 255, 255);
                    }
                    if (sw.Elapsed.TotalMilliseconds >= budgetMs) return false;
                }
                if (_stage == 0) _stage = 1;
                if (_stage == 1)
                {
                    Beads();
                    if (_spikes) Spikes();
                    _stage = 2;
                }
                return true;
            }

            void Beads()
            {
                var b = Bounds(_g.Form.Shape, _g.Form.R, _g.Form.Reach);
                float y0 = Mathf.Max(b.z, 0.35f);
                for (int k = 0; k < T.Beads; k++)
                {
                    float x = b.x + (b.y - b.x) * Hash(k, 1, 1237), y = y0 + (b.w - y0) * Hash(k, 2, 1237), r = (1.6f + 2.2f * Hash(k, 3, 1237)) / G;
                    if (_g.DAt(x, y, out _) < 0.08f) continue;
                    Dome(Cv, x, y, r, Mix(Milk, El(_el), 0.2f), 0.55f, false, G);
                }
            }

            void Spikes()
            {
                var f = _g.Form;
                int q = 0;
                foreach (float v in new[] { 0.22f, 0.62f })
                    for (int side = -1; side <= 1; side += 2)
                        Cone(Cv, G, side * f.W(v * f.Hs) * 0.98f, v * f.Hs, side, 0.25f, _el, q++, 0f, false);
                foreach (float fr in new[] { -0.7f, -0.35f, 0f, 0.35f, 0.7f })
                    Cone(Cv, G, f.TopRx * 0.9f * fr, f.TopCy + f.TopRy * 0.6f * (1f - fr * fr) + 0.05f, fr, 1f, _el, q++, 0f, false);
                // the spikes' texels in the flash too
                for (int k = 0; k < Cv.Px.Length; k++) if (Cv.Px[k].a > 0) Flash.Px[k] = new Color32(255, 255, 255, 255);
            }
        }

        static int Round32(int n) => (n + 31) & ~31;

        /// <summary>A little lit sphere (beads, bubbles, sparks, splash): <paramref name="col"/> its body; rimOnly a bubble.
        /// (x, y) in units from the canvas's base, <paramref name="ppu"/> the canvas's density.</summary>
        static void Dome(AlkahestCanvas cv, float cx, float cy, float r, Vector3 col, float a, bool rimOnly, float ppu, byte[] clip = null)
        {
            int i0 = Fl((cx - r) * ppu) + cv.BaseX, i1 = Mathf.CeilToInt((cx + r) * ppu) + cv.BaseX, j0 = Fl((cy - r) * ppu) + cv.BaseY, j1 = Mathf.CeilToInt((cy + r) * ppu) + cv.BaseY;
            for (int j = Mathf.Max(0, j0); j <= Mathf.Min(cv.H - 1, j1); j++)
                for (int i = Mathf.Max(0, i0); i <= Mathf.Min(cv.W - 1, i1); i++)
                {
                    if (clip != null && clip[j * cv.W + i] == 0) continue;
                    float dx = ((i - cv.BaseX) / ppu - cx) / r, dy = ((j - cv.BaseY + 0.5f) / ppu - cy) / r, q = dx * dx + dy * dy; if (q > 1f) continue;
                    float nz = Mathf.Sqrt(1f - q); var n = new Vector3(dx, dy, nz); float lam = Mathf.Max(0f, Dot(n, Light));
                    float h = Mathf.Pow(Mathf.Max(0f, Dot(n, Half)), 30f), edge = (1f - nz) * (1f - nz);
                    var c = Mix(col * (0.55f + 0.6f * lam), White, Clamp(h * 1.2f));
                    float al = rimOnly ? Clamp(edge * 1.4f + h) * a : Clamp(a * (0.45f + 0.55f * edge) + h);
                    if (q > 0.78f && r * G > 2.5f) { c = Mix(c, col * 0.4f, 0.5f); al = Mathf.Max(al, a * 0.8f); }
                    Put(cv, i, j, c, al);
                }
        }

        // ------------------------------------------------------------------ spikes of the worked matter (designs3.js cone3)

        static readonly Vector3[] Rock = { new(52, 44, 32), new(92, 80, 58), new(138, 122, 90), new(184, 168, 128) };
        static readonly Vector3[] Fire = { new(40, 8, 6), new(120, 26, 14), new(214, 70, 28), new(250, 140, 52), new(255, 206, 110), new(255, 246, 210) };

        /// <summary>One spike from (bx, by) along (dx, dy): icicle (water), stone shard (earth), dust-glass needle (air),
        /// molten glass with a flame on its tip (fire). <paramref name="shard"/> a splinter's shard (shorter, thinner);
        /// <paramref name="crack"/> white cracks across it (about to splinter).</summary>
        public static void Cone(AlkahestCanvas cv, float ppu, float bx, float by, float dx, float dy, ElementType el, int seed, float lenOverride, bool crack, bool shard = false)
        {
            float L = Mathf.Sqrt(dx * dx + dy * dy); dx /= L; dy /= L; float nx = -dy, ny = dx;
            float len = el == ElementType.Air ? 1.4f : el == ElementType.Earth ? 1.2f : 1.28f, half = el == ElementType.Air ? 0.16f : el == ElementType.Earth ? 0.33f : 0.27f;
            if (shard) { half *= 0.11f / 0.27f; len = 0.5f; }
            if (lenOverride > 0f) len = lenOverride;
            float ext = len + half + 0.3f;
            int i0 = Fl((bx - ext) * ppu) + cv.BaseX, i1 = Mathf.CeilToInt((bx + ext) * ppu) + cv.BaseX, j0 = Fl((by - ext) * ppu) + cv.BaseY, j1 = Mathf.CeilToInt((by + ext) * ppu) + cv.BaseY;
            var E = El(el); var Ed = ElD(el);
            for (int j = Mathf.Max(0, j0); j <= Mathf.Min(cv.H - 1, j1); j++)
                for (int i = Mathf.Max(0, i0); i <= Mathf.Min(cv.W - 1, i1); i++)
                {
                    float x = (i - cv.BaseX) / ppu - bx, y = (j - cv.BaseY + 0.5f) / ppu - by, al = x * dx + y * dy, s = al / len;
                    if (el == ElementType.Fire && !shard && s > 0.96f && s < 1.25f)
                    {
                        float fw = 0.1f * Mathf.Sin(Mathf.PI * Clamp((s - 0.96f) / 0.29f)) * (1f + 0.3f * Mathf.Sin(s * 30f)), ac0 = (x * nx + y * ny) / Mathf.Max(1e-3f, fw);
                        if (Mathf.Abs(ac0) < 1f) { Put(cv, i, j, Ramp(Fire, 0.95f - 0.6f * Mathf.Abs(ac0) - 0.5f * (s - 0.96f)), 0.9f); continue; }
                    }
                    if (al < -0.03f || al > len) continue;
                    float w = half * (1f - s);
                    if (el == ElementType.Earth) w *= 1f + 0.35f * (Vn(s * 7f, seed, 91) - 0.5f) + (s < 0.5f && Mathf.Abs(s - 0.3f) < 0.05f ? 0.15f : 0f);
                    float ac = (x * nx + y * ny) / w; if (Mathf.Abs(ac) > 1f) continue;
                    float edgeT = (1f - Mathf.Abs(ac)) * w * ppu; bool side = (ac < 0f) == (dx < 0f);
                    Vector3 c; float a = 1f;
                    if (el == ElementType.Water) { c = side ? new Vector3(222, 244, 255) : new Vector3(140, 196, 232); if (Mathf.Abs(ac) < 0.08f) c = White; c = Mix(c, White, s * s * 0.5f); a = 0.88f; }
                    else if (el == ElementType.Earth) { c = Ramp(Rock, (side ? 0.75f : 0.3f) + (Fbm(al * 30f, ac * 3f, seed) - 0.5f) * 0.3f); if (Mathf.Abs(ac) < 0.06f) c = Rock[3]; }
                    else if (el == ElementType.Air) { c = Mix(new Vector3(200, 186, 150), new Vector3(246, 240, 222), side ? 0.7f : 0.2f); a = 0.62f; if (Hash(i, j, 92) < 0.06f) { c = new Vector3(150, 130, 96); a = 0.9f; } if (Mathf.Abs(ac) < 0.1f) { c = White; a = 0.85f; } }
                    else { bool core = Mathf.Abs(ac) < 0.28f; c = core ? Ramp(Fire, 0.55f + 0.4f * (1f - Mathf.Abs(ac) / 0.28f)) : side ? new Vector3(70, 56, 66) : new Vector3(28, 20, 26); if (!core && Mathf.Abs(ac) > 0.85f && side) c = new Vector3(140, 120, 132); }
                    if (crack && ac > -0.9f && ac < 0.9f && (Mathf.Abs(ac - Mathf.Sin(al * 14f) * 0.4f) * w * ppu < 1.1f || (Mathf.Abs(ac + Mathf.Sin(al * 9f + 1f) * 0.5f) * w * ppu < 0.9f && al > 0.4f))) { c = White; a = 1f; }
                    if (edgeT < 1.3f || (len - al) * ppu < 1.2f) { c = Mix(Ed, Ink, 0.3f); a = 1f; }
                    Put(cv, i, j, c, a);
                }
        }

        /// <summary>A curved sliver of the burst skin, lit on its outer face (designs4.js burstPic), pointing up from its centre.</summary>
        public static void Sliver(AlkahestCanvas cv, float ppu, float len, ElementType el)
        {
            float wd = 0.07f; var E = ElD(el);
            for (int j = 0; j < cv.H; j++)
                for (int i = 0; i < cv.W; i++)
                {
                    float x = (i - cv.BaseX) / ppu, y = (j - cv.BaseY + 0.5f) / ppu, al = y, ac = x - al * al * 0.6f;
                    float w = wd * (1f - Mathf.Abs(al) / len); if (Mathf.Abs(al) > len || Mathf.Abs(ac) > w) continue;
                    float edge = (w - Mathf.Abs(ac)) * ppu;
                    Put(cv, i, j, edge < 1.2f ? Mix(E, Ink, 0.3f) : ac > 0f ? Mix(Milk, White, 0.6f) : Mix(Milk, Cool, 0.4f), edge < 1.2f ? 1f : 0.75f);
                }
        }
    }
}
