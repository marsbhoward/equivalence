using System;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Alkahest;

namespace Convergence.Bosses
{
    /// <summary>A painted body: straight-alpha texels, rows bottom-up, the body's base at (<see cref="BaseX"/>, <see cref="BaseY"/>).</summary>
    public sealed class AlkahestCanvas
    {
        public int W, H, BaseX, BaseY;
        public Color32[] Px = Array.Empty<Color32>();

        public void Size(int w, int h, int bx, int by)
        {
            if (w != W || h != H) { W = w; H = h; Px = new Color32[w * h]; }
            else Array.Clear(Px, 0, Px.Length);
            BaseX = bx; BaseY = by;
        }
    }

    /// <summary>What a body looks like this frame - everything the painter reads.</summary>
    public struct AlkahestPose
    {
        public Alkahest.Shape Shape;
        public float R, Reach, Time, Tint, InsideK, Flash, Crack, SpikeGrow;
        public ElementType Show, From;
        /// <summary>0..1 through a drain-and-fill flourish; at or above 1 none.</summary>
        public float Fill;
        /// <summary>0..1 through the ripples of a blow that fed it; below 0 none. HitU/HitV where it landed.</summary>
        public float Ripple, HitU, HitV;
        public int Seed;
    }

    /// <summary>
    /// THE ALKAHEST'S LOOK, the look-3 page ported (signed off 2026-12-03): a clear GEL skin (a thin milky rim, the
    /// middle clearer - the user's note), and inside it the element it is - EARTH faceted rocks turning in a silty
    /// haze, WATER filling the lower half with a lit waterline, light patterns and rising bubbles, FIRE tongues of
    /// flame from the bottom with sparks rising into smoke, AIR gusts sweeping round with leaves and dust. It changes
    /// element by DRAINING and FILLING, ripples where a wrong-quarter blow feeds it, and bristles with spikes when a
    /// slam is spiked. Deterministic: hashed from its seed and the clock, never UnityEngine.Random.
    /// </summary>
    public static class AlkahestPainter
    {
        public static float U => T.Ppu;

        static Color32 Hex(string h) => new((byte)Convert.ToInt32(h.Substring(0, 2), 16), (byte)Convert.ToInt32(h.Substring(2, 2), 16), (byte)Convert.ToInt32(h.Substring(4, 2), 16), 255);
        public static Color32 Of(ElementType e) => Hex(T.Hex[(int)e]);
        public static Color32 DarkOf(ElementType e) => Hex(T.HexDark[(int)e]);

        static readonly Color32 Milk = new(236, 232, 244, 255), White = new(255, 255, 255, 255);

        // ------------------------------------------------------------------ noise

        static float Hash(int x, int y, int s = 0)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 1442695041;
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                h ^= (int)((uint)h >> 16);
                return (uint)h / 4294967296f;
            }
        }

        static float Vn(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi, u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float Fbm(float x, float y, int s) => Vn(x, y, s) * 0.55f + Vn(x * 2.1f, y * 2.1f, s + 7) * 0.3f + Vn(x * 4.3f, y * 4.3f, s + 13) * 0.15f;

        static Color Mix(Color a, Color b, float t) => Color.LerpUnclamped(a, b, Mathf.Clamp01(t));

        // ------------------------------------------------------------------ the outline

        public static bool Inside(float u, float v, float wob, Alkahest.Shape shape)
        {
            if (v > 1.02f) return false;
            if (shape == Alkahest.Shape.Sphere) { float y = v * 2f - 1f; return u * u + y * y <= 1f + 0.03f * wob; }
            if (shape == Alkahest.Shape.Club)
            {
                // a stamp as wide as its reach (the user's notes), a little wider at its striking face
                if (v < 0f) return false;
                float w = (1f - 0.12f * v + (v < 0.06f ? 0.04f : 0f)) * (1f + 0.02f * wob);
                if (v > 0.82f) { float c = (v - 0.82f) / 0.18f; return Mathf.Abs(u) <= w * Mathf.Sqrt(Mathf.Max(0f, 1f - c * c)); }
                return Mathf.Abs(u) <= w;
            }
            if (v < 0f) return false;
            float bw = Mathf.Sqrt(Mathf.Max(0f, 1f - (v * 0.95f) * (v * 0.95f))) * (0.92f + 0.08f * (1f - v));
            return Mathf.Abs(u) <= bw * (1f + 0.05f * wob);
        }

        public static Vector2 HalfSize(Alkahest.Shape shape, float r, float reach) => shape switch
        {
            Alkahest.Shape.Sphere => new Vector2(r * 0.85f, r * 1.7f),
            Alkahest.Shape.Club => new Vector2(reach, r * 1.4f),
            _ => new Vector2(r, r * 1.25f),
        };

        // ------------------------------------------------------------------ painting

        struct Rock { public float X, Y, R, C, S; public int K; }
        struct Dot { public float X, Y, R, C, S; public int K; }
        static Rock[] _rocks = new Rock[7];
        static Dot[] _bub = new Dot[8], _spk = new Dot[10], _leaf = new Dot[7];
        static byte[] _mask = Array.Empty<byte>();

        /// <summary>The skin's density is <see cref="U"/>; the inside is painted at half of it and drawn under the skin.</summary>
        public static float UInside => T.Ppu / 2f;
        const int RimW = 5;

        /// <summary>THE SKIN, painted once per shape, size and element (the view caches it): the dark outline, the thin
        /// milky rim, the clear middle, the soft highlight, and the spikes when a slam bristles. <paramref name="flash"/>
        /// gets the same silhouette in white, for the hit flash laid over it.</summary>
        public static void PaintSkin(AlkahestCanvas cv, AlkahestCanvas flash, Alkahest.Shape shape, float r, float reach, bool spikes, ElementType show)
        {
            var hs = HalfSize(shape, r, reach);
            float wR = hs.x * U, hR = hs.y * U;
            int margin = spikes ? Mathf.CeilToInt(110f * U / 75f) : 3;
            int bw = Mathf.CeilToInt(wR * 1.06f) + 3, bh = Mathf.CeilToInt(hR * 1.04f) + 3;
            int W = Round32(bw * 2 + 1 + margin * 2), H = Round32(bh + 4 + margin);
            cv.Size(W, H, W / 2, 2);
            flash.Size(W, H, W / 2, 2);
            int MW = bw * 2 + 1, MH = bh + 2;
            Mask(MW, MH, bw, wR, hR, shape);

            Color el = Of(show), dark = DarkOf(show), skin = Mix(el, Color.white, 0.15f), milk = Milk;
            Color rimC = Mix(milk, skin, 0.3f), innerC = Mix(milk, skin, 0.22f);
            for (int my = 0; my < MH; my++)
                for (int mx = 0; mx < MW; mx++)
                {
                    int d = _mask[my * MW + mx]; if (d == 0) continue;
                    float X = mx - bw, Y = my, u = X / wR, v = Y / hR;
                    Color c; float a;
                    if (d == 1) { c = dark; a = 1f; }
                    else if (d <= RimW)
                    {
                        float shade = Mathf.Clamp01(0.55f - u * 0.35f + (v - 0.5f) * 0.4f);
                        c = Mix(rimC, Color.black, 0.25f * (1f - shade));
                        a = 0.8f - 0.42f * (d - 2) / 3f;
                    }
                    else { c = innerC; a = 0.18f; }
                    if (d > 2)
                    {
                        float hx = (u + 0.42f) / 0.22f, hy = (v - 0.74f) / 0.12f, q = hx * hx + hy * hy;
                        if (q < 1f) { c = Mix(c, Color.white, 0.5f * (1f - q)); a = Mathf.Max(a, 0.5f * (1f - q)); }
                    }
                    int x = cv.BaseX + (int)X, y = cv.BaseY + my;
                    Set(cv, x, y, c, a);
                    Set(flash, x, y, Color.white, 1f);
                }
            if (spikes && shape == Alkahest.Shape.Club) Bristle(cv, wR, hR, 1f, show);
        }

        /// <summary>The outline as a mask, then the distance in from the edge (chamfer, capped): the rim reads it.</summary>
        static void Mask(int MW, int MH, int bw, float wR, float hR, Alkahest.Shape shape)
        {
            if (_mask.Length < MW * MH) _mask = new byte[MW * MH * 2];
            for (int my = 0; my < MH; my++)
            {
                float v = my / hR;
                for (int mx = 0; mx < MW; mx++)
                    _mask[my * MW + mx] = (byte)(mx > 0 && mx < MW - 1 && my < MH - 1 && Inside((mx - bw) / wR, v, 0f, shape) ? 30 : 0);
            }
            for (int my = 0; my < MH; my++) for (int mx = 1; mx < MW; mx++)
            {
                int i = my * MW + mx; if (_mask[i] == 0) continue;
                int down = my > 0 ? _mask[i - MW] + 1 : 1;
                _mask[i] = (byte)Mathf.Min(_mask[i], Mathf.Min(_mask[i - 1] + 1, down));
            }
            for (int my = MH - 2; my >= 0; my--) for (int mx = MW - 2; mx >= 0; mx--)
            {
                int i = my * MW + mx; if (_mask[i] == 0) continue;
                _mask[i] = (byte)Mathf.Min(_mask[i], Mathf.Min(_mask[i + 1] + 1, _mask[i + MW] + 1));
            }
        }

        /// <summary>
        /// THE INSIDE, painted at half density a few rows a frame (<see cref="StepInside"/>, within a budget) so its
        /// element moves without a frame ever paying for the whole: what it is (or, flourishing, the old draining
        /// out and the new rising), the ripples where a fed blow landed, the cracks as it dies. Coordinates are the
        /// skin's texels, so every size in it matches the look.
        /// </summary>
        public sealed class InsideJob
        {
            public readonly AlkahestCanvas Cv = new();
            AlkahestPose _p;
            float _wR, _hR;
            int _row, _bw, _bh;
            byte[] _in = Array.Empty<byte>();
            public bool Busy { get; private set; }

            public void Begin(in AlkahestPose p)
            {
                _p = p;
                var hs = HalfSize(p.Shape, p.R, p.Reach);
                _wR = hs.x * U; _hR = hs.y * U;
                float k = UInside / U;
                _bw = Mathf.CeilToInt(_wR * k) + 2; _bh = Mathf.CeilToInt(_hR * k) + 2;
                int W = Round32(_bw * 2 + 1), H = Round32(_bh + 3);
                Cv.Size(W, H, W / 2, 1);
                Prepare(p, _wR, _hR);
                _row = 0; Busy = true;
                // inside the skin's rim, at this density - the same shape and size as last time keeps its mask
                if (p.Shape == _maskShape && Mathf.Abs(_wR - _maskW) < 0.5f && Mathf.Abs(_hR - _maskH) < 0.5f) return;
                _maskShape = p.Shape; _maskW = _wR; _maskH = _hR;
                int n = W * H;
                if (_in.Length < n) _in = new byte[n];
                Array.Clear(_in, 0, n);
                float inset = (RimW + 0.5f) / U;   // world units
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float X = (x - Cv.BaseX) / k, Y = (y - Cv.BaseY) / k;
                        float u = X / _wR, v = Y / _hR;
                        if (!Inside(u, v, 0f, p.Shape)) continue;
                        float du = inset * U / _wR, dv = inset * U / _hR;
                        if (Inside(u + du, v, 0f, p.Shape) && Inside(u - du, v, 0f, p.Shape) && Inside(u, v + dv, 0f, p.Shape) && Inside(u, v - dv, 0f, p.Shape))
                            _in[y * W + x] = 1;
                    }
            }

            Alkahest.Shape _maskShape = (Alkahest.Shape)(-1);
            float _maskW, _maskH;

            /// <summary>Paint rows until <paramref name="budgetMs"/> is spent; true once the picture is whole.</summary>
            public bool StepInside(float budgetMs)
            {
                if (!Busy) return true;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Prepare(_p, _wR, _hR);   // the shared scratch may have been used by another body since
                var cv = Cv;
                float k = UInside / U, t = _p.Time;
                Color el = Of(_p.Show);
                Color ringC = Mix(Color.white, el, 0.4f), lineC = Mix(Color.white, el, 0.3f);
                float lvl = 2f; ElementType below = _p.Show;
                if (_p.Fill < 1f)
                {
                    float cap0 = _p.From == ElementType.Water ? 0.5f : 1f, cap1 = _p.Show == ElementType.Water ? 0.5f : 1f;
                    lvl = _p.Fill < 0.5f ? cap0 * (1f - _p.Fill * 2f) : cap1 * Mathf.Min(1f, (_p.Fill - 0.5f) * 2.1f);
                    if (_p.Fill < 0.5f) below = _p.From;
                }
                while (_row < cv.H)
                {
                    int y = _row++;
                    float Y = (y - cv.BaseY) / k, v = Y / _hR;
                    for (int x = 0; x < cv.W; x++)
                    {
                        if (_in[y * cv.W + x] == 0) continue;
                        float X = (x - cv.BaseX) / k, u = X / _wR;
                        Color c = default; float a = 0f;
                        if (lvl < 2f && Mathf.Abs(v - lvl) * _hR < 2f && lvl > 0.02f && lvl < 0.98f) { c = lineC; a = 0.9f; }
                        else if (v < lvl)
                        {
                            a = Interior(below, u, v, X, Y, t, _wR, _hR, _p.Seed, out c) * _p.InsideK;
                        }
                        if (_p.Ripple >= 0f)
                        {
                            float dx = X - _p.HitU * _wR, dy = Y - _p.HitV * _hR, dist = Mathf.Sqrt(dx * dx + dy * dy);
                            for (int lag = 0; lag < 2; lag++)
                            {
                                float r = (_p.Ripple - lag * 0.18f) * _wR * 2.4f;
                                if (r > 0f && Mathf.Abs(dist - r) < 3f) { c = a > 0f ? Mix(c, ringC, 0.7f * (1f - _p.Ripple)) : ringC; a = Mathf.Max(a, 0.8f * (1f - _p.Ripple)); }
                            }
                        }
                        if (_p.Crack > 0f)
                        {
                            float n = Mathf.Abs(Fbm(u * 3f + 11f, v * 3f, 87) - 0.5f);
                            if (n < 0.02f * _p.Crack + 0.002f) { c = Color.white; a = 1f; }
                        }
                        if (a > 0f) Set(cv, x, y, c, a);
                    }
                    if (sw.Elapsed.TotalMilliseconds >= budgetMs) return false;
                }
                Busy = false;
                return true;
            }
        }

        static int Round32(int n) => (n + 31) & ~31;

        static void Set(AlkahestCanvas cv, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= cv.W || y >= cv.H || a <= 0f) return;
            cv.Px[y * cv.W + x] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), (byte)(Mathf.Clamp01(a) * 255f));
        }

        static void Prepare(in AlkahestPose p, float wR, float hR)
        {
            int s = p.Seed; float t = p.Time;
            for (int k = 0; k < 8; k++)
                _bub[k] = new Dot { X = (Hash(k, 1, s) - 0.5f) * 1.4f * wR + Mathf.Sin(t * 3f + k) * 4f, Y = (t * (0.16f + 0.1f * Hash(k, 2, s)) + Hash(k, 3, s)) % 1f, R = 2f + Hash(k, 4, s) * 3.5f };
            for (int k = 0; k < 10; k++)
                _spk[k] = new Dot { X = (Hash(k, 7, s) - 0.5f) * wR * 1.2f + Mathf.Sin(t * 4f + k) * 5f, Y = (t * (0.3f + 0.2f * Hash(k, 5, s)) + Hash(k, 6, s)) % 1f * hR };
            for (int k = 0; k < 7; k++)
            {
                int lane = k % 4;
                float ph = (t * 0.22f * (1f + 0.4f * Hash(k, 8, s)) + Hash(k, 9, s)) % 1f, lu = ph * 2f - 1f, ang = t * (2 + k) + k;
                _leaf[k] = new Dot { K = k, X = lu * wR * 0.85f, Y = (0.25f + lane * 0.17f + 0.06f * Mathf.Sin(lu * 3f + t * 1.5f + lane)) * hR, C = Mathf.Cos(ang), S = Mathf.Sin(ang) };
            }
            for (int k = 0; k < 7; k++)
            {
                float rot = t * (Hash(k, 14, s) - 0.5f) * 1.2f + k;
                _rocks[k] = new Rock
                {
                    K = k, X = (Hash(k, 11, s) - 0.5f) * 1.35f * wR, Y = (0.18f + 0.62f * Hash(k, 12, s)) * hR + 6f * Mathf.Sin(t * 0.9f + k * 2),
                    R = (0.09f + 0.08f * Hash(k, 13, s)) * Mathf.Min(wR * 2f, hR), C = Mathf.Cos(rot), S = Mathf.Sin(rot),
                };
            }
        }

        static readonly Color[] RockTones = { C(66, 56, 40), C(96, 84, 60), C(132, 117, 85), C(170, 155, 116) };
        static Color C(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);

        /// <summary>The element inside at a texel: its colour and alpha (0 = clear).</summary>
        static float Interior(ElementType el, float u, float v, float X, float Y, float t, float wR, float hR, int s, out Color ic)
        {
            ic = default;
            switch (el)
            {
                case ElementType.Water:
                {
                    float line = 0.5f + 0.035f * Mathf.Sin(u * 6f + t * 2.4f) + 0.015f * Mathf.Sin(u * 15f - t * 4f);
                    if (v > line) return 0f;
                    if ((line - v) * hR < 2.5f) { ic = C(215, 242, 255); return 0.92f; }
                    float depth = Mathf.Clamp01((line - v) / Mathf.Max(0.05f, line));
                    var c = Mix(C(88, 172, 238), C(24, 66, 150), depth);
                    float ca = Mathf.Sin(X * 0.11f + t * 1.3f + Mathf.Sin(Y * 0.09f - t)) * Mathf.Sin(Y * 0.13f - t * 0.9f + X * 0.05f);
                    if (ca > 0.7f) c = Mix(c, Color.white, 0.3f);
                    for (int k = 0; k < _bub.Length; k++)
                    {
                        var q = _bub[k];
                        float dx = X - q.X, dy = Y - q.Y * line * hR, dd = Mathf.Sqrt(dx * dx + dy * dy);
                        if (Mathf.Abs(dd - q.R) < 0.9f) { ic = C(222, 246, 255); return 0.9f; }
                        if (dd < q.R) c = Mix(c, Color.white, 0.18f);
                    }
                    ic = c; return 0.74f;
                }
                case ElementType.Fire:
                {
                    for (int k = 0; k < _spk.Length; k++)
                        if (Mathf.Abs(X - _spk[k].X) < 1.3f && Mathf.Abs(Y - _spk[k].Y) < 1.3f) { ic = C(255, 214, 120); return 1f; }
                    float f = Fbm(u * 4.5f + 3f, v * 2.2f - t * 2.4f, s % 97);
                    float tongue = Mathf.Sin(u * 9f + Mathf.Sin(v * 4f - t * 5f) * 1.5f + t * 1.3f) * 0.18f;
                    float h = (1f - v * 1.9f) + (f - 0.5f) * 1.1f + tongue * Mathf.Clamp01(v * 3f) - Mathf.Abs(u) * 0.3f;
                    if (h > 0.72f) { ic = C(255, 240, 180); return 0.9f; }
                    if (h > 0.5f) { ic = C(255, 166, 64); return 0.85f; }
                    if (h > 0.3f) { ic = C(218, 74, 32); return 0.78f; }
                    if (h > 0.16f) { ic = C(120, 32, 22); return 0.55f; }
                    if (v > 0.5f)
                    {
                        float sm = Fbm(u * 2f + t * 0.25f, v * 2.8f - t * 0.5f, 41);
                        if (sm > 0.5f) { ic = C(92, 86, 90); return 0.55f * Mathf.Clamp01((sm - 0.5f) * 4f) * Mathf.Clamp01((v - 0.5f) * 3f); }
                    }
                    return 0f;
                }
                case ElementType.Air:
                {
                    for (int k = 0; k < _leaf.Length; k++)
                    {
                        var q = _leaf[k];
                        float dx = X - q.X, dy = Y - q.Y; if (dx * dx + dy * dy > 120f) continue;
                        float rx = dx * q.C + dy * q.S, ry = -dx * q.S + dy * q.C;
                        if (rx * rx / 90f + ry * ry / 16f < 1f)
                        {
                            ic = q.K % 3 == 2 ? C(196, 150, 70) : C(112, 168, 72);
                            if (Mathf.Abs(ry) < 0.6f) ic *= 0.65f;
                            ic.a = 1f; return 1f;
                        }
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float yy = 0.25f + k * 0.17f + 0.06f * Mathf.Sin(u * 3f + t * 1.5f + k);
                        float ph = Mathf.Repeat((u + 1f) * 0.5f - t * 0.5f * (1f + 0.2f * k) + k * 0.37f, 1f);
                        if (Mathf.Abs(v - yy) * hR < 2.2f && ph < 0.5f) { ic = C(242, 250, 255); return 0.8f * Mathf.Sin(ph / 0.5f * Mathf.PI); }
                    }
                    if (Hash(Mathf.FloorToInt((X - t * 50f) / 2f), Mathf.FloorToInt((Y + Mathf.Sin(X * 0.05f + t) * 6f) / 2f), 77) < 0.012f) { ic = C(205, 190, 160); return 0.85f; }
                    ic = C(220, 236, 246); return 0.05f;
                }
                default:
                {
                    for (int k = 0; k < _rocks.Length; k++)
                    {
                        var q = _rocks[k];
                        float dx = X - q.X, dy = Y - q.Y;
                        if (Mathf.Abs(dx) > q.R * 1.4f || Mathf.Abs(dy) > q.R * 1.4f) continue;
                        float rx = dx * q.C + dy * q.S, ry = -dx * q.S + dy * q.C;
                        float th = Mathf.Atan2(ry, rx), rr = q.R * (1f + 0.16f * Mathf.Sin(3f * th + k) + 0.09f * Mathf.Sin(5f * th + 2 * k)), dist = Mathf.Sqrt(rx * rx + ry * ry);
                        if (dist > rr) continue;
                        if (rr - dist < 1.6f) { ic = C(40, 33, 24); return 1f; }
                        float rot = Mathf.Atan2(q.S, q.C);
                        int facet = (Mathf.FloorToInt((th + Mathf.PI) / (Mathf.PI * 2f) * 5f) + k) % 5;
                        float light = -Mathf.Cos(th + rot - 2.3f) * 0.5f + 0.5f;
                        int L = Mathf.Clamp(Mathf.FloorToInt(light * 3f + (facet == 0 ? 0.6f : 0f) + (dist < rr * 0.45f ? 0.4f : 0f)), 0, 3);
                        ic = RockTones[L]; return 1f;
                    }
                    if (v < 0.16f && Hash((int)X >> 1, (int)Y >> 1, 23) < 0.3f) { ic = C(120, 102, 72); return 0.6f; }
                    if (Hash(Mathf.FloorToInt(X / 2f), Mathf.FloorToInt((Y + t * 4f) / 2f), 29) < 0.01f) { ic = C(150, 132, 96); return 0.7f; }
                    ic = C(128, 110, 80); return 0.12f;
                }
            }
        }

        // ------------------------------------------------------------------ the spikes on the bludgeon

        static void Bristle(AlkahestCanvas cv, float wR, float hR, float grow, ElementType el)
        {
            float len = 96f * grow * U / 75f, half = 22f * grow * U / 75f;
            foreach (var v in new[] { 0.22f, 0.62f })
                for (int side = -1; side <= 1; side += 2)
                    Cone(cv, cv.BaseX + side * wR * (1f - 0.12f * v), cv.BaseY + v * hR, side, 0.25f, len, half, el);
            foreach (var f in new[] { -0.7f, -0.35f, 0f, 0.35f, 0.7f })
                Cone(cv, cv.BaseX + wR * 0.88f * f, cv.BaseY + hR * (1f - 0.18f * f * f), f, 1f, len, half, el);
        }

        /// <summary>A cone from (x, y) along (dx, dy): lit on one side, dark on the other, the tip bone-white.</summary>
        public static void Cone(AlkahestCanvas cv, float x, float y, float dx, float dy, float len, float half, ElementType el)
        {
            if (len < 1f) return;
            float L = Mathf.Sqrt(dx * dx + dy * dy); dx /= L; dy /= L;
            float nx = -dy, ny = dx;
            Color e = Of(el), lit = Mix(e, Color.white, 0.35f), dk = DarkOf(el), tip = C(243, 239, 230);
            int R = Mathf.CeilToInt(len + half);
            for (int yy = -R; yy <= R; yy++)
                for (int xx = -R; xx <= R; xx++)
                {
                    float along = xx * dx + yy * dy, across = xx * nx + yy * ny;
                    if (along < -2f || along > len) continue;
                    float w = half * (1f - along / len); if (Mathf.Abs(across) > w) continue;
                    bool edge = Mathf.Abs(across) > w - 1.2f || along > len - 2f;
                    Color c = along > len - 8f ? tip : across * (dx < 0f ? -1f : 1f) > 0f ? lit : dk;
                    Set(cv, Mathf.RoundToInt(x + xx), Mathf.RoundToInt(y + yy), edge ? Mix(c, Color.black, 0.35f) : c, 1f);
                }
        }
    }

    /// <summary>
    /// One body on screen, in three layers on sprites pivoted at its base: THE INSIDE (half density, repainted a few
    /// rows a frame within <see cref="Tuning.Alkahest.PaintBudgetMs"/>, a fresh picture every
    /// <see cref="Tuning.Alkahest.PaintEvery"/> or so), THE SKIN over it (painted once per shape, size and element and
    /// kept in <see cref="Skins"/>), and the white silhouette of a hit's FLASH over both. Squash, the morph's pop and
    /// the wear's shrink are the sprites' scale. Fixed under the player's depth band (nothing lies over the player).
    /// </summary>
    public sealed class AlkahestBodyView : MonoBehaviour
    {
        public SpriteRenderer Inside, Skin, Flash;
        readonly AlkahestPainter.InsideJob _job = new();
        Texture2D _insideTex;
        float _since = 99f;
        SkinKey _key; bool _hasKey;
        Alkahest.Shape _insideShape; bool _insideShown;

        public struct SkinKey : IEquatable<SkinKey>
        {
            public Alkahest.Shape Shape; public int R, Reach; public bool Spikes; public ElementType El;
            public bool Equals(SkinKey o) => Shape == o.Shape && R == o.R && Reach == o.Reach && Spikes == o.Spikes && El == o.El;
            public override int GetHashCode() => ((((int)Shape * 31 + R) * 31 + Reach) * 31 + (Spikes ? 1 : 0)) * 31 + (int)El;
            public static SkinKey Of(Alkahest.Shape s, float r, float reach, bool spikes, ElementType el)
                => new() { Shape = s, R = Mathf.RoundToInt(r * 100f), Reach = s == Alkahest.Shape.Club ? Mathf.RoundToInt(reach * 20f) : 0, Spikes = spikes && s == Alkahest.Shape.Club, El = el };
        }

        /// <summary>The skins painted so far this fight, shared by the bodies; <see cref="Clear"/> frees them.</summary>
        public static class Skins
        {
            static Dictionary<SkinKey, (Sprite skin, Sprite flash)> _map;
            static readonly AlkahestCanvas Cv = new(), Fl = new();

            public static bool Has(SkinKey k) => _map != null && _map.ContainsKey(k);

            public static (Sprite skin, Sprite flash) Get(SkinKey k)
            {
                _map ??= new Dictionary<SkinKey, (Sprite, Sprite)>();
                if (_map.TryGetValue(k, out var got) && got.skin != null) return got;
                AlkahestPainter.PaintSkin(Cv, Fl, k.Shape, k.R / 100f, k.Reach / 20f, k.Spikes, k.El);
                var made = (Make(Cv), Make(Fl));
                _map[k] = made;
                return made;
            }

            static Sprite Make(AlkahestCanvas cv)
            {
                var tex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                tex.SetPixels32(cv.Px);
                tex.Apply(false, true);
                return Sprite.Create(tex, new Rect(0, 0, cv.W, cv.H), new Vector2((cv.BaseX + 0.5f) / cv.W, cv.BaseY / (float)cv.H), AlkahestPainter.U, 0, SpriteMeshType.FullRect);
            }

            public static void Clear()
            {
                if (_map == null) return;
                foreach (var v in _map.Values)
                {
                    if (v.skin != null) { Destroy(v.skin.texture); Destroy(v.skin); }
                    if (v.flash != null) { Destroy(v.flash.texture); Destroy(v.flash); }
                }
                _map.Clear();
            }
        }

        public static AlkahestBodyView Make(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<AlkahestBodyView>();
            v.Inside = Layer(go.transform, "inside", SortingOrders.DepthBase - 4);
            v.Skin = Layer(go.transform, "skin", SortingOrders.DepthBase - 3);
            v.Flash = Layer(go.transform, "flash", SortingOrders.DepthBase - 2);
            return v;
        }

        static SpriteRenderer Layer(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        /// <summary>Show the pose at <paramref name="at"/> (its base, lifted by <paramref name="z"/>); <paramref name="force"/>
        /// starts a fresh inside whatever the clock says.</summary>
        public void Show(in AlkahestPose pose, Vector2 at, float z, Vector2 scale, bool force = false)
        {
            _since += Time.deltaTime;
            var key = SkinKey.Of(pose.Shape, pose.R, pose.Reach, pose.SpikeGrow > 0f, pose.Show);
            bool reshaped = !_hasKey || key.Shape != _key.Shape || key.R != _key.R || key.Reach != _key.Reach;
            if (!_hasKey || !key.Equals(_key))
            {
                var got = Skins.Get(key);
                Skin.sprite = got.skin; Flash.sprite = got.flash;
                _key = key; _hasKey = true;
            }
            // the inside: a fresh picture on its clock, at once when the shape or element changed
            bool changed = reshaped || pose.Show != _lastShow;
            if (changed || force || (!_job.Busy && _since >= T.PaintEvery))
            {
                _job.Begin(pose); _since = 0f; _lastShow = pose.Show;
                if (reshaped) _insideShown = false;
            }
            if (_job.Busy && _job.StepInside(changed ? T.PaintBudgetMs * 3f : T.PaintBudgetMs)) Upload();

            transform.SetPositionAndRotation(new Vector3(at.x, at.y + z, 0f), Quaternion.identity);
            transform.localScale = new Vector3(scale.x, scale.y, 1f);
            Skin.enabled = true;
            Inside.enabled = _insideShown && _insideShape == pose.Shape;
            Flash.enabled = pose.Flash > 0.01f;
            Flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(pose.Flash));
        }

        ElementType _lastShow;

        public void Hide() { if (Skin != null) { Skin.enabled = false; Inside.enabled = false; Flash.enabled = false; } }

        void Upload()
        {
            var cv = _job.Cv;
            if (_insideTex == null || _insideTex.width != cv.W || _insideTex.height != cv.H)
            {
                if (Inside.sprite != null) Destroy(Inside.sprite);
                if (_insideTex != null) Destroy(_insideTex);
                _insideTex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                Inside.sprite = Sprite.Create(_insideTex, new Rect(0, 0, cv.W, cv.H), new Vector2((cv.BaseX + 0.5f) / cv.W, cv.BaseY / (float)cv.H), AlkahestPainter.UInside, 0, SpriteMeshType.FullRect);
            }
            _insideTex.SetPixels32(cv.Px);
            _insideTex.Apply();
            _insideShown = true; _insideShape = _key.Shape;
        }

        void OnDestroy()
        {
            if (Inside != null && Inside.sprite != null) Destroy(Inside.sprite);
            if (_insideTex != null) Destroy(_insideTex);
        }
    }
}
