using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Alkahest;

namespace Convergence.Bosses
{
    public static partial class AlkahestPainter
    {
        static readonly Vector3[] Sand = { new(96, 76, 48), new(146, 120, 80), new(192, 166, 116), new(226, 206, 160) };

        struct Stone { public float X, Y, R, C, S; public int K; public bool Vein; public Vector2[] Vx; }
        struct Leaf { public float X, Y, R, C, S; public int K; }

        /// <summary>What the inside reads at a texel (alkahest.js's ctx): where it is, the state the fight gives it,
        /// the rocks and leaves laid out for this picture.</summary>
        sealed class Ctx
        {
            public float x, y, u, v, d, t, wR, hR, ox, oy, level = 0.5f, levelOf = float.NaN, atk, open, feed, thin = 1f, hitX = -1f, heapK = float.NaN, gustK = float.NaN;
            public int s; public bool sphere, trans, inT;
            public ElementType from, to; public float k;
            public readonly float[] thinOf = new float[4];
            public readonly List<Stone> rocks = new(); public readonly List<Leaf> leaves = new();
            public float ThinOf(ElementType e) => float.IsNaN(thinOf[(int)e]) ? thin : thinOf[(int)e];
        }

        static Vector3 C(int r, int g, int b) => new(r, g, b);

        // ------------------------------------------------------------------ water (alkahest.js insideWater + the round-3 wrapper)

        static bool Water(Ctx c, out Vector3 col, out float a)
        {
            if (c.trans && !c.inT) return Trans(c, out col, out a);
            if (!float.IsNaN(c.levelOf)) c.level = c.levelOf;
            bool hit = WaterBase(c, out col, out a);
            if (c.open > 0f)
            {
                float ly = c.y - c.oy, top = (c.level + 0.06f) * c.hR;
                if (ly > top || !hit)
                {
                    float b = Fbm(c.u * 2.2f, c.v * 2.6f - c.t * 0.3f, 71), k = Clamp((b - 0.36f) * 3.2f) * Clamp((ly - top + 0.1f) * 4f) * c.open;
                    if (k > 0.02f) { float lit = Clamp(0.55f + (c.v - 0.5f) * 0.6f - c.u * 0.3f + (b - 0.5f)); col = Mix(C(170, 182, 196), C(246, 250, 255), lit); a = 0.62f * k; return true; }
                }
            }
            if (c.feed > 0f && hit)
            {
                float fx = c.ox + c.hitX * c.wR * 0.55f, sy = c.y - c.oy - c.level * c.hR, q = Mathf.Sqrt((c.x - fx) * (c.x - fx) + (sy / 0.3f) * (sy / 0.3f));
                if (Mathf.Abs(sy) < 0.2f && (Mathf.Abs(q - 0.32f) < 0.025f || Mathf.Abs(q - 0.6f) < 0.02f)) { col = White; a = 0.85f * c.feed; return true; }
            }
            return hit;
        }

        static bool WaterBase(Ctx c, out Vector3 col, out float a)
        {
            col = default; a = 0f;
            float u = c.u, s = c.s, wR = c.wR, hR = c.hR, lvl = c.level, x = c.x - c.ox, y = c.y - c.oy, atk = c.atk, t = c.t * (1f - atk);
            float fr = atk >= 1f ? 9f : atk * 1.7f + (Vn(c.x * 7f, c.y * 7f, 12) - 0.5f) * 0.25f * atk - c.d; bool ice = atk > 0f && fr > 0f;
            float yL = lvl * hR, wL = wR * Mathf.Sqrt(Mathf.Max(0f, 1f - (c.sphere ? (2f * lvl - 1f) * (2f * lvl - 1f) : lvl * lvl))) * 0.97f;
            float across = Mathf.Clamp(x / Mathf.Max(1e-4f, wL), -1f, 1f), half = KZ * wL * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
            float wave = (1f - atk) * 0.03f * Mathf.Sin(x * 5f + t * 2.4f) + 0.012f * Mathf.Sin(x * 13f - t * 4f);
            float front = yL - half + wave, back = yL + half + wave * 0.5f;
            if (y > back) return false;
            if (y > front + 1.6f / G)
            {
                float q = (y - front) / Mathf.Max(1e-3f, back - front);
                if (ice)
                {
                    float g = Fbm(x * 9f, y * 18f, 31); CellsId(x * 1.1f + 3f, y * 2.2f, c.s + 9, out float f1, out float f2, out int ix, out int iy);
                    col = Mix(C(200, 232, 246), C(244, 252, 255), 0.3f + 0.5f * q + 0.3f * (g - 0.5f));
                    if (f2 - f1 < 0.03f && Hash(ix, iy, 61) < 0.55f) col = Mix(col, C(150, 196, 226), 0.6f);
                    a = 0.9f; return true;
                }
                if (atk > 0f && fr > -0.05f) { col = C(236, 250, 255); a = 0.9f; return true; }
                float rip = Mathf.Sin(x * 9f + y * 22f - t * 3f) * 0.5f + 0.5f;
                col = Mix(C(120, 196, 246), C(206, 236, 255), 0.35f + 0.4f * q + 0.2f * rip);
                float gx = (x + wL * 0.35f) / (wL * 0.18f), gq = (q - 0.6f) / 0.25f, gl = Mathf.Exp(-gx * gx - gq * gq);
                col = Mix(col, White, 0.6f * gl * (0.6f + 0.4f * rip)); a = 0.78f; return true;
            }
            if (y > front - 1.2f / G) { col = C(224, 246, 255); a = 0.95f; return true; }
            float depth = Clamp((front - y) / Mathf.Max(0.2f, front + 0.3f));
            if (ice)
            {
                col = Mix(C(176, 224, 244), C(86, 150, 206), Mathf.Pow(depth, 0.9f));
                CellsId(x * 1.1f + 3f, y * 1.1f, c.s + 9, out float f1, out float f2, out int ix, out int iy);
                if (f2 - f1 < 0.025f && Hash(ix, iy, 61) < 0.55f) col = Mix(col, White, 0.8f);
                else if (f2 - f1 < 0.06f && Hash(ix, iy, 61) < 0.55f) col = Mix(col, C(214, 240, 252), 0.3f);
                col = Mix(col, C(236, 248, 255), Clamp(0.6f - c.d * 3f) * (0.6f + 0.4f * Fbm(x * 12f, y * 12f, 3)));
                if (Mathf.Sin(x * 3f + y * 5f) > 0.6f) col = Mix(col, White, 0.12f);
                a = 0.9f; return true;
            }
            if (atk > 0f && fr > -0.06f) { col = Mix(C(214, 240, 252), White, 0.4f); a = 0.85f + 0.1f * Vn(c.x * 20f, c.y * 20f, 2); return true; }
            col = Mix(C(84, 168, 236), C(18, 52, 128), Mathf.Pow(depth, 0.8f));
            col = Mix(col, C(10, 30, 80), 0.45f * Mathf.Pow(Mathf.Abs(u), 3f));
            Cells(x * 2.6f + Mathf.Sin(y * 5f + t) * 0.18f + Vn(x * 6f, y * 6f, 4) * 0.25f, y * 2.6f - t * 0.4f + Mathf.Sin(x * 4f) * 0.1f, c.s, out float c1, out float c2);
            float net = SStep(0.06f, 0f, c2 - c1) * (1f - depth * 0.8f) * (0.5f + 0.5f * Vn(x * 3f, y * 3f - t, 8));
            col = Mix(col, C(190, 236, 255), 0.38f * net);
            float shaft = Mathf.Max(0f, Mathf.Sin(x * 4f + 1.3f) * Mathf.Sin(x * 1.7f - t * 0.3f)) * (1f - depth);
            col = Mix(col, C(160, 214, 250), 0.25f * shaft);
            a = 0.8f; return true;
        }

        // ------------------------------------------------------------------ fire

        static bool FireIn(Ctx c, out Vector3 col, out float a)
        {
            if (c.trans && !c.inT) return Trans(c, out col, out a);
            float th = c.ThinOf(ElementType.Fire), open = c.open;
            float bu = (c.x - c.ox) / c.wR - c.hitX * 0.55f, boost = 1f + 0.35f * c.feed * Mathf.Exp(-bu * bu / 0.12f);
            float k = Mathf.Max(0.08f, th * (1f - open * 0.92f)) * boost, v0 = c.v; c.v = v0 / k;
            bool hit = FireBase(c, out col, out a); c.v = v0;
            if (th < 0.04f && open <= 0f) hit = false;
            if (open > 0f)
            {
                float ly = c.y - c.oy, u = c.u, bed = (0.17f * (1f - u * u) + (Fbm(c.x * 5f, 0f, 61) - 0.5f) * 0.06f) * c.hR * open;
                if (ly < bed)
                {
                    CellsId(c.x * 4f, c.y * 5.5f, 62, out float f1, out float f2, out int ix, out int iy);
                    float e = f2 - f1, lit = Clamp(0.35f + (ly - bed + 0.12f) * 3f), hot = Hash(ix, iy, 69); a = 1f;
                    if (e < 0.05f && hot < 0.6f) { col = Ramp(Fire, 0.45f + 0.5f * (1f - e / 0.05f) * (0.5f + hot) - 0.3f * (ly / Mathf.Max(0.01f, bed))); return true; }
                    if (e < 0.03f) { col = C(22, 16, 14); return true; }
                    if (hot > 0.88f) { col = Ramp(Fire, 0.15f + 0.55f * Clamp(1f - f1 * 1.8f)); return true; }
                    col = Mix(C(34, 24, 22), C(92, 72, 64), lit * (0.5f + 0.5f * (1f - f1))); return true;
                }
                float wisp = Mathf.Sin(c.x * 9f + Mathf.Sin(c.y * 5f - c.t) * 1.6f) * Mathf.Sin(c.x * 3.3f + 1.2f);
                if (wisp > 0.82f && c.v > 0.12f) { col = C(150, 144, 146); a = 0.32f * open * Clamp(1f - c.v); return true; }
                if (hit && a > 0.3f) { a = 0f; return false; }   // the mock's: what is left of the flame above the bed is gone
                col = C(255, 120, 50); a = 0.12f * open * Clamp(1f - ly / (bed + 0.4f)); return a > 0f;
            }
            return hit;
        }

        static bool FireBase(Ctx c, out Vector3 col, out float a)
        {
            col = default; a = 0f;
            float u = c.u, v = c.v, t = c.t, atk = c.atk;
            float f = Fbm(u * 4.5f + 3f, v * 2.2f - t * 2.4f, ((c.s % 97) + 97) % 97), tongue = Mathf.Sin(u * 9f + Mathf.Sin(v * 4f - t * 5f) * 1.5f + t * 1.3f) * (0.18f + 0.14f * atk);
            float h = (1f - v * (1.75f - 0.5f * atk)) + (f - 0.5f) * (1.15f + 0.5f * atk) + tongue * Clamp(v * 3f) - Mathf.Abs(u) * 0.35f;
            if (h > 0.12f) { col = Ramp(Fire, (h - 0.12f) / (0.78f + 0.25f * atk)); a = Clamp(0.55f + h * 0.6f); return true; }
            float sv = 0.38f + 0.12f * atk;
            if (v > sv)
            {
                float sm = Fbm(u * 2f + t * 0.25f, v * 2.8f - t * 0.5f, 41), k = Clamp((sm - 0.42f + 0.3f * atk) * 3f) * Clamp((v - sv) * 3f);
                if (k > 0f)
                {
                    float lit = Clamp(1f - (v - sv) * 1.6f) * (0.6f + 0.4f * (1f - sm));
                    col = Mix(Mix(C(70, 66, 72), C(24, 20, 22), atk), Mix(C(176, 108, 72), C(210, 90, 40), atk), lit * (0.7f - 0.2f * atk)); a = (0.62f + 0.3f * atk) * k; return true;
                }
            }
            float gl = Clamp(h + 0.25f) * 0.35f; if (gl > 0f) { col = C(255, 150, 70); a = gl; return true; }
            return false;
        }

        // ------------------------------------------------------------------ earth

        static bool EarthIn(Ctx c, out Vector3 col, out float a)
        {
            if (c.trans && !c.inT) return Trans(c, out col, out a);
            float th = c.ThinOf(ElementType.Earth);
            if (c.open > 0f)
            {
                float ly = c.y - c.oy, u = c.u, top = (0.3f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.7f) + (Fbm(c.x * 4f, 0f, 63) - 0.5f) * 0.05f) * c.hR * c.open;
                if (ly < top)
                {
                    float g = Hash(Fl(c.x * G), Fl(c.y * G), 64), lit = Clamp(0.5f - u * 0.3f + (ly - top) * 1.5f); a = 1f;
                    if (Hash(Fl(c.x * G / 9f), Fl(c.y * G / 9f), 65) < 0.05f && (ly - top) > -0.12f) { col = Ramp(Rock, 0.3f + 0.5f * lit); return true; }
                    col = Ramp(Sand, lit * 0.9f + (g - 0.5f) * 0.35f); return true;
                }
                foreach (float sx in Streams)
                {
                    float dx = (c.x - c.ox) / c.wR - sx;
                    if (Mathf.Abs(dx) < 0.012f + 0.012f * (0.8f - c.v) && c.v < 0.8f && Hash(Fl(c.x * G), Fl((c.y * G + c.t * 200f) / 3f), 66) < 0.45f) { col = Ramp(Sand, 0.75f); a = 0.7f; return true; }
                }
                if (Hash(Fl(c.x * G / 2f), Fl(c.y * G / 2f), 67) < 0.006f) { col = Ramp(Sand, 0.8f); a = 0.8f; return true; }
                col = C(196, 170, 120); a = 0.06f; return true;
            }
            c.heapK = 0.2f + 0.8f * th + 0.4f * c.feed;
            bool hit = EarthBase(c, out col, out a);
            if (c.feed > 0f)
            {
                float fx = c.ox + c.hitX * c.wR * 0.62f, fy = c.oy + 0.55f * c.hR, dx = c.x - fx, dy = c.y - fy;
                if (dx * c.hitX > 0f && Mathf.Abs(dy - dx * 0.15f) < 0.12f * Mathf.Abs(dx) + 0.04f && Mathf.Abs(dx) < 0.9f && Hash(Fl(c.x * G / 2f), Fl(c.y * G / 2f), 68) < 0.35f)
                { col = C(180, 160, 120); a = 0.6f * (1f - Mathf.Abs(dx) / 0.9f) * c.feed; return true; }
            }
            return hit;
        }
        static readonly float[] Streams = { -0.55f, 0.12f, 0.6f };

        static bool EarthBase(Ctx c, out Vector3 col, out float a)
        {
            col = default; a = 0f;
            float x = c.x, y = c.y, u = c.u, v = c.v, t = c.t, hR = c.hR, wR = c.wR;
            for (int q = 0; q < c.rocks.Count; q++)
            {
                var R = c.rocks[q];
                float dx = x - R.X, dy = y - R.Y; if (Mathf.Abs(dx) > R.R * 1.3f || Mathf.Abs(dy) > R.R * 1.3f) continue;
                float rx = dx * R.C + dy * R.S, ry = -dx * R.S + dy * R.C, th = Mathf.Atan2(ry, rx); int n6 = R.Vx.Length;
                int fi = Fl((th + Mathf.PI) / (2f * Mathf.PI) * n6) % n6; var A = R.Vx[fi]; var B = R.Vx[(fi + 1) % n6];
                float ex = B.x - A.x, ey = B.y - A.y, cross = ex * ry - ey * rx - (ex * A.y - ey * A.x), elen = Mathf.Sqrt(ex * ex + ey * ey), inward = cross / elen;
                if (inward < 0f) continue;
                a = 1f;
                if (inward * G < 1.3f) { col = C(30, 25, 18); return true; }
                bool crown = inward > R.R * 0.3f; Vector3 n;
                if (crown) n = N3(-0.15f, 0.2f, 1f);
                else { float ox = ey / elen, oy = -ex / elen, wx = ox * R.C - oy * R.S, wy = ox * R.S + oy * R.C; n = N3(wx * 0.85f, wy * 0.85f, 0.55f); }
                float lam = Mathf.Max(0f, Dot(n, Light)), grain = Fbm(rx * 40f, ry * 40f, R.K) - 0.5f;
                col = Ramp(Rock, lam * 1.05f - 0.2f + grain * 0.25f);
                if (Mathf.Abs(inward - R.R * 0.3f) * G < 0.8f) col = Mix(col, lam > 0.5f ? Rock[3] : Rock[0], 0.45f);
                if (R.Vein && Mathf.Abs(rx * 0.6f + ry * 0.8f - R.R * 0.1f) < 1.4f / G) col = Mix(col, C(228, 222, 196), 0.7f);
                return true;
            }
            if (c.atk > 0f)
            {
                // the rocks draw together and a wall of dressed stone closes across it, block by block
                float lx = x - c.ox, ly = y - c.oy, top = (0.68f + 0.05f * Mathf.Sin(lx * 4f)) * hR, wl = wR * Mathf.Sqrt(Mathf.Max(0f, 1f - (ly / hR) * (ly / hR))) * 0.95f;
                if (ly < top && Mathf.Abs(lx) < wl && ly >= 0f)
                {
                    const float ch = 0.27f; int row = Fl(ly / ch); float bw = 0.42f + 0.1f * Hash(row, 0, 55), off = Hash(row, 1, 55) * bw; int cl = Fl((lx + off + (Vn(row, ly * 3f, 56) - 0.5f) * 0.05f) / bw);
                    if (Hash(cl, row, 52) < c.atk * 1.2f - 0.2f * (ly / top))
                    {
                        float bx = lx + off - cl * bw, by = ly - row * ch, ed = Mathf.Min(Mathf.Min(bx, bw - bx), Mathf.Min(by, ch - by)); a = 1f;
                        if (ed * G < 1.6f) { col = C(28, 23, 17); return true; }
                        float bev = 6f / G; bool litE = by > ch - bev || bx < bev, dkE = by < bev || bx > bw - bev;
                        float lam = (litE && !dkE ? 0.85f : dkE && !litE ? 0.25f : 0.55f) + (Hash(cl, row, 54) - 0.5f) * 0.15f;
                        col = Ramp(Rock, lam * 0.85f - 0.05f + (Fbm(x * 40f, y * 40f, cl) - 0.5f) * 0.22f); return true;
                    }
                }
            }
            float heap = (float.IsNaN(c.heapK) ? 1f : c.heapK) * (0.13f * hR * (1f - u * u) + (Fbm(x * 5f, 0f, c.s) - 0.5f) * 0.12f);
            if (y - c.oy < heap) { float g = Fbm(x * 22f, y * 22f, 23), lit = Clamp(0.4f + (y - c.oy - heap + 0.1f) * 4f); col = Ramp(Rock, lit * 0.8f + (g - 0.5f) * 0.6f); a = 0.95f; return true; }
            if (Hash(Fl(x * G / 2f), Fl((y * G + t * 6f) / 2f), 29) < 0.012f) { col = C(164, 146, 108); a = 0.8f; return true; }
            float haze = Fbm(u * 2.5f + t * 0.1f, v * 3f, 17) * Clamp(1.1f - v);
            col = Mix(C(140, 120, 86), C(96, 84, 60), v); a = 0.1f + 0.3f * haze; return true;
        }

        static void LayRocks(Ctx c, float thin, int seed, List<Stone> into)
        {
            float a = c.atk, pull = a * a * (3f - 2f * a), t = c.t * (1f - a); int s = seed;
            for (int k = 0; k < 7; k++)
            {
                float rot = t * (Hash(k, 14, s) - 0.5f) * 1.2f + k; int lane = Lanes[k];
                var R = new Stone
                {
                    K = k, X = c.ox + ((lane + 0.5f) / 7f - 0.5f + (Hash(k, 11, s) - 0.5f) * 0.08f) * 1.35f * c.wR,
                    Y = c.oy + (0.24f + 0.52f * ((k * 0.618f) % 1f)) * c.hR + 0.05f * Mathf.Sin(t * 0.9f + k * 2f),
                    R = (0.1f + 0.08f * Hash(k, 13, s)) * Mathf.Min(c.wR * 2f, c.hR), C = Mathf.Cos(rot), S = Mathf.Sin(rot), Vein = k % 3 == 1,
                };
                if (pull > 0f)
                {
                    float tx = c.ox + ((lane + 0.5f) / 7f - 0.5f) * 1.05f * c.wR, ty = c.oy + (0.18f + 0.16f * (k % 3)) * c.hR;
                    R.X += (tx - R.X) * pull; R.Y += (ty - R.Y) * pull; R.R *= 1f + 0.35f * pull;
                    float rr = Mathf.Atan2(R.S, R.C) * (1f - pull); R.C = Mathf.Cos(rr); R.S = Mathf.Sin(rr);
                }
                int nv = 5 + k % 3; R.Vx = new Vector2[nv];
                for (int q = 0; q < nv; q++) { float an = (float)q / nv * 2f * Mathf.PI - Mathf.PI + 0.3f * (Hash(k, q, 31) - 0.5f), r2 = R.R * (0.78f + 0.3f * Hash(k, q, 32)); R.Vx[q] = new Vector2(Mathf.Cos(an) * r2, Mathf.Sin(an) * r2); }
                into.Add(R);
            }
        }
        static readonly int[] Lanes = { 3, 0, 5, 1, 6, 2, 4 };

        // ------------------------------------------------------------------ air

        static bool AirIn(Ctx c, out Vector3 col, out float a)
        {
            if (c.trans && !c.inT) return Trans(c, out col, out a);
            float th = c.ThinOf(ElementType.Air);
            c.gustK = th * (1f - c.open) + (c.feed > 0f ? 0.5f * c.feed : 0f);
            bool hit = AirBase(c, out col, out a);
            if (c.open > 0f)
            {
                if (hit && a >= 1f) return true;
                float q = Mathf.Sqrt(c.u * c.u + (c.v - 0.45f) * 1.4f * (c.v - 0.45f) * 1.4f);
                col = C(20, 26, 36); a = 0.28f * c.open * Clamp(1.1f - q); return true;
            }
            if (c.feed > 0f && hit && a < 1f)
            {
                float dv = Mathf.Abs(c.v - 0.5f - 0.08f * Mathf.Sin(c.u * 5f)), along = (c.u - c.hitX * 0.95f) * -c.hitX;
                if (dv < 0.025f && along > 0f && along < 1.2f) { col = White; a = 0.75f * (1f - along / 1.2f) * c.feed; return true; }
            }
            return hit;
        }

        static bool AirBase(Ctx c, out Vector3 col, out float a)
        {
            col = default; a = 0f;
            float x = c.x, y = c.y, t = c.t, atk = c.atk;
            for (int q = 0; q < c.leaves.Count; q++)
            {
                var L = c.leaves[q];
                float dx = x - L.X, dy = y - L.Y; if (dx * dx + dy * dy > L.R * L.R * 1.2f) continue;
                float rx = dx * L.C + dy * L.S, ry = -dx * L.S + dy * L.C, qq = rx * rx / (L.R * L.R) + ry * ry / (L.R * L.R * 0.16f);
                if (qq > 1f) continue;
                float curl = Mathf.Sin(rx / L.R * 2.4f + L.K) * 0.5f, lam = Clamp(0.55f + curl * 0.6f + (ry > 0f ? 0.15f : -0.1f));
                col = (L.K % 3 == 2 ? C(204, 156, 72) : C(118, 176, 78)) * (0.55f + 0.6f * lam);
                if (Mathf.Abs(ry) * G < 0.8f) col *= 0.62f;
                else if (Mathf.Abs(Mathf.Abs(ry) - Mathf.Abs(rx) * 0.4f - (rx % (L.R * 0.4f))) * G < 0.6f) col *= 0.82f;
                if (qq > 0.82f) col *= 0.55f;
                a = 1f; return true;
            }
            float cx = c.ox, cy = c.oy + 0.48f * c.hR, ddx = (x - cx) / c.wR, ddy = (y - cy) / (c.hR * 0.62f), r = Mathf.Sqrt(ddx * ddx + ddy * ddy), th = Mathf.Atan2(ddy, ddx);
            float sp = th + Mathf.Log(r + 0.08f) * 1.6f + t * 1.4f, band = Mathf.Sin(sp * 3f) * 0.5f + 0.5f, along = Mathf.Sin(th * 2f - t * 2f + r * 4f) * 0.5f + 0.5f;
            float gust = float.IsNaN(c.gustK) ? 1f : c.gustK;
            float streak = SStep(0.9f, 0.99f, band) * along * Clamp(1.1f - r) * Clamp(r * 4f) * (1f - atk) * gust;
            if (atk > 0f)
            {
                float ly = y - c.oy, bed = atk * atk * 0.07f + (Fbm(x * 6f, 0f, 9) - 0.5f) * 0.03f * atk;
                if (ly < bed) { col = Mix(C(150, 134, 104), C(196, 180, 146), Clamp(0.4f + (ly - bed) * 20f + Fbm(x * 30f, y * 30f, 4) * 0.4f)); a = 0.9f; return true; }
                if (atk < 1f && Hash(Fl(x * G / 2f), Fl((y + atk * 0.6f) * G / (2f + 8f * atk)), 78) < 0.01f) { col = C(214, 198, 166); a = 0.75f; return true; }
            }
            if (streak > 0.05f) { col = Mix(C(226, 240, 250), White, streak); a = 0.25f + 0.6f * streak; return true; }
            if (atk < 0.5f && gust > 0.5f && Hash(Fl((x * G - t * 50f) / 2f), Fl((y * G + Mathf.Sin(x * 4f + t) * 6f) / 2f), 77) < 0.01f * (1f - atk * 2f)) { col = C(210, 194, 160); a = 0.85f; return true; }
            col = C(226, 238, 246); a = (0.06f + 0.1f * Clamp(1f - r)) * (1f - 0.7f * atk); return true;
        }

        static void LayLeaves(Ctx c, List<Leaf> into)
        {
            float t = c.t, a = c.atk, fall = a * a * (3f - 2f * a); int s = c.s;
            for (int k = 0; k < 7; k++)
            {
                int lane = k % 4; float ph = Mathf.Repeat(t * 0.22f * (1f + 0.4f * Hash(k, 8, s)) + Hash(k, 9, s), 1f), lu = ph * 2f - 1f, ang = t * (2 + k) + k;
                float yy = (0.25f + lane * 0.16f + 0.06f * Mathf.Sin(lu * 3f + t * 1.5f + lane)) * c.hR, rest = (0.07f * a + 0.02f) * c.hR, ang2 = ang * (1f - fall) + (Hash(k, 15, s) - 0.5f) * 0.4f * fall;
                into.Add(new Leaf { K = k, X = c.ox + lu * c.wR * 0.8f * (1f - 0.15f * fall), Y = c.oy + yy + (rest - yy) * fall, R = (15f + 6f * Hash(k, 10, s)) / G, C = Mathf.Cos(ang2), S = Mathf.Sin(ang2) });
            }
        }

        static bool Inside(ElementType e, Ctx c, out Vector3 col, out float a) => e switch
        {
            ElementType.Water => Water(c, out col, out a),
            ElementType.Fire => FireIn(c, out col, out a),
            ElementType.Earth => EarthIn(c, out col, out a),
            _ => AirIn(c, out col, out a),
        };

        // ------------------------------------------------------------------ the flourish as a transmutation (designs3.js insideTrans)

        static bool Trans(Ctx c, out Vector3 col, out float a)
        {
            var from = c.from; var to = c.to; float k = c.k; c.inT = true;
            if (from == ElementType.Water || to == ElementType.Water) c.level = c.levelOf = Mathf.Clamp(0.5f * c.ThinOf(ElementType.Water), 0f, 0.5f);
            Vector3 Ac = default, Bc = default; float Aa = 0f, Ba = 0f;
            bool hA = c.ThinOf(from) > 0.02f && Inside(from, c, out Ac, out Aa);
            bool hB = c.ThinOf(to) > 0.02f && Inside(to, c, out Bc, out Ba);
            if (!hA) Aa = 0f; if (!hB) Ba = 0f;
            c.inT = false;
            col = hA ? Ac : default; a = hA ? Aa : 0f;
            float mid = Mathf.Sin(Mathf.PI * Clamp(k));
            if (from == ElementType.Fire && to == ElementType.Water)
            {
                float st = Fbm(c.u * 2f, c.v * 2.4f - c.t * 0.2f, 72), sk = Clamp((st - 0.35f) * 3f) * Clamp(1.6f * mid) * Clamp((c.v - 0.1f) * 3f) * Clamp(1.4f - k);
                Over(ref col, ref a, Mix(C(176, 184, 196), C(240, 244, 250), st), 0.6f * sk);
                Rain(c, k, 0.3f, 22f, 0.09f, 73, 400f, 0.15f, ref col, ref a);
            }
            else if (from == ElementType.Water && to == ElementType.Earth)
            { if (hA) { float m = Fbm(c.u * 3f, c.v * 3f + c.t * 0.1f, 74); Over(ref col, ref a, Mix(C(140, 110, 66), C(88, 68, 40), m), Clamp(k * 2f) * 0.92f); } }
            else if (from == ElementType.Earth && to == ElementType.Air)
            {
                Swirl(c, out float sw, 0f);
                if (sw > 0.8f && Hash(Fl(c.x * G / 2f), Fl(c.y * G / 2f), 75) < 0.25f * mid) Over(ref col, ref a, C(176, 156, 116), 0.8f);
            }
            else if (from == ElementType.Air && to == ElementType.Fire)
            {
                if (hA && Aa < 0.9f && Aa > 0.2f) Over(ref col, ref a, Mix(Ac, C(255, 170, 80), Clamp(k * 1.5f)), Aa);
                if (Hash(Fl(c.x * G / 2f), Fl(c.y * G / 2f), 76) < 0.012f * mid) Over(ref col, ref a, C(255, 220, 150), 1f);
            }
            else if (from == ElementType.Fire && to == ElementType.Earth)
            {
                int col0 = Fl(c.x * G / 2f); float yy = c.y * G + c.t * 120f + Hash(col0, 1, 93) * 30f;
                if (Hash(col0, Fl(yy / 9f), 93) < 0.05f * mid && Mathf.Repeat(yy, 9f) < 3f) Over(ref col, ref a, C(120, 116, 112), 0.9f);
                if (hA) Over(ref col, ref a, C(90, 86, 84), Clamp(k * 1.6f) * 0.7f * Aa);
            }
            else if (from == ElementType.Fire && to == ElementType.Air)
            {
                float cx = c.ox, cy = c.oy + 0.48f * c.hR, dx = (c.x - cx) / c.wR, dy = (c.y - cy) / (c.hR * 0.62f), r = Mathf.Sqrt(dx * dx + dy * dy), th = Mathf.Atan2(dy, dx);
                float sw = Fbm(Mathf.Cos(th + Mathf.Log(r + 0.1f) * 1.6f) * 2f + 5f, r * 3f + Mathf.Sin(th) * 2f, 94);
                if (r < 1.05f) Over(ref col, ref a, Mix(C(60, 56, 60), C(150, 150, 156), k), Clamp((sw - 0.45f) * 3f) * mid * 0.7f);
            }
            else if (from == ElementType.Water && to == ElementType.Fire)
            {
                float st = Fbm(c.u * 2f, c.v * 2.4f - c.t * 0.3f, 95), sk = Clamp((st - 0.38f) * 3f) * mid * Clamp((c.v - 0.15f) * 3f);
                Over(ref col, ref a, Mix(C(226, 230, 236), C(255, 150, 80), Clamp(k * 1.4f)), 0.6f * sk);
                if (hA && Mathf.Abs(c.y - c.oy - c.level * c.hR) < 0.06f && Hash(Fl(c.x * G / 3f), Fl(c.y * G / 3f), 96) < 0.3f * mid) Over(ref col, ref a, White, 0.8f);
            }
            else if (from == ElementType.Water && to == ElementType.Air)
            {
                float ms = Fbm(c.u * 3f, c.v * 2f - c.t * 0.5f, 97), rise = Clamp((c.v - c.level) * 3f);
                Over(ref col, ref a, C(226, 238, 248), Clamp((ms - 0.45f) * 3f) * mid * 0.55f * rise);
            }
            else if (from == ElementType.Earth && to == ElementType.Fire)
            { if (hA && Aa >= 0.9f) { float hot = Clamp(k * 1.8f); Over(ref col, ref a, Ramp(Fire, 0.3f + 0.5f * hot * (0.6f + 0.4f * Fbm(c.x * 20f, c.y * 20f, 98))), 0.9f * hot); } }
            else if (from == ElementType.Earth && to == ElementType.Water)
            {
                if (hA && Aa >= 0.9f) Over(ref col, ref a, C(110, 136, 150), Clamp(k * 1.5f) * 0.6f);
                if (hB) { float m = Fbm(c.u * 3f, c.v * 3f, 99); Over(ref col, ref a, Mix(C(140, 120, 84), C(90, 80, 60), m), (1f - k) * 0.6f * Ba); }
            }
            else if (from == ElementType.Air && to == ElementType.Water)
            {
                float ms = Fbm(c.u * 2.5f + c.t * 0.2f, c.v * 2.5f, 100); Over(ref col, ref a, C(214, 228, 240), Clamp((ms - 0.45f) * 3f) * mid * 0.5f);
                Rain(c, k, 0.35f, 20f, 0.07f, 101, 380f, 0.12f, ref col, ref a);
            }
            else if (from == ElementType.Air && to == ElementType.Earth)
            {
                Swirl(c, out float sw, 0f);
                if (sw > 0.7f * (1f + 0.3f * k) && Hash(Fl(c.x * G / 2f), Fl((c.y + k * 0.5f) * G / 2f), 102) < 0.35f * (1f - k)) Over(ref col, ref a, C(170, 150, 110), 0.85f);
            }
            if (hB) Over(ref col, ref a, Bc, Ba * Clamp((k - 0.3f) * 2f));
            return a > 0f;
        }

        static void Rain(Ctx c, float k, float from, float period, float p, int seed, float speed, float slant, ref Vector3 col, ref float a)
        {
            int cl = Fl(c.x * G + c.y * G * slant); float yy = c.y * G + c.t * speed + Hash(cl, 0, seed) * 40f;
            if (k > from && Hash(cl, Fl(yy / period), seed) < p * Clamp((k - from) * 4f) && Mathf.Repeat(yy, period) < period / 2f) Over(ref col, ref a, C(180, 220, 250), 0.8f);
        }
        static void Swirl(Ctx c, out float sw, float _)
        {
            float cx = c.ox, cy = c.oy + 0.48f * c.hR, dx = (c.x - cx) / c.wR, dy = (c.y - cy) / (c.hR * 0.62f), r = Mathf.Sqrt(dx * dx + dy * dy), th = Mathf.Atan2(dy, dx);
            sw = Mathf.Sin((th + Mathf.Log(r + 0.08f) * 1.6f + c.t) * 3f) * 0.5f + 0.5f;
        }

        // ------------------------------------------------------------------ the inside's job: a few rows a frame

        /// <summary>
        /// THE INSIDE, painted at <see cref="UInside"/> a few rows a frame within a budget so its element moves without
        /// a frame paying for the whole: what it is in the state the fight gives it - at rest, worked as it attacks,
        /// fallen into its weak state in the window, fed, thinned by wear, turning into the next element, dissolving as
        /// it dies - then its particles (bubbles, sparks, the splash, the boil), the bleed and the cracks. Each texel is
        /// softened toward the rim as the gel thickens there.
        /// </summary>
        public sealed class InsideJob
        {
            public readonly AlkahestCanvas Cv = new();
            readonly Ctx _c = new();
            AlkahestPose _p; Geo _g;
            byte[] _mask = System.Array.Empty<byte>();
            int _row, _stage;
            public bool Busy { get; private set; }
            float Ui => UInside;

            public void Begin(in AlkahestPose p, Geo g)
            {
                _p = p; _g = g;
                float k = Ui / G;
                int bx = Mathf.CeilToInt(g.BaseX * k) + 1, by = Mathf.CeilToInt(g.BaseY * k) + 1;
                int W = Round32(bx + Mathf.CeilToInt((g.W - g.BaseX) * k) + 2), H = Round32(by + Mathf.CeilToInt((g.H - g.BaseY) * k) + 2);
                Cv.Size(W, H, bx, by);
                if (_mask.Length < W * H) _mask = new byte[W * H]; else System.Array.Clear(_mask, 0, W * H);
                Prepare();
                _row = 0; _stage = 0; Busy = true;
            }

            void Prepare()
            {
                var c = _c; var f = _g.Form; var p = _p;
                c.ox = f.Ox; c.oy = f.Oy; c.wR = f.IwR; c.hR = f.IhR; c.sphere = f.Sphere;
                c.t = p.Time; c.s = p.Seed; c.atk = p.Atk; c.open = p.Open; c.feed = p.Feed; c.thin = p.Thin; c.hitX = p.HitX;
                c.trans = p.Trans && p.From != p.Show; c.from = p.From; c.to = p.Show; c.k = p.TransK; c.inT = false;
                c.level = 0.5f; c.levelOf = float.NaN; c.heapK = float.NaN; c.gustK = float.NaN;
                for (int i = 0; i < 4; i++) c.thinOf[i] = float.NaN;
                if (c.trans) { c.thinOf[(int)c.from] = Clamp(1f - c.k * 1.7f); c.thinOf[(int)c.to] = Clamp((c.k - 0.35f) / 0.65f); }
                bool has(ElementType e) => c.trans ? (e == c.from || e == c.to) : e == p.Show;
                c.rocks.Clear(); c.leaves.Clear();
                if (has(ElementType.Earth))
                {
                    float th = c.ThinOf(ElementType.Earth);
                    LayRocks(c, th, c.s, c.rocks);
                    int keep = Mathf.RoundToInt(7f * th); if (c.rocks.Count > keep) c.rocks.RemoveRange(keep, c.rocks.Count - keep);
                    if (c.trans && c.from == ElementType.Earth)
                        for (int i = 0; i < c.rocks.Count; i++) { var R = c.rocks[i]; float q = 0.4f + 0.6f * th; R.R *= q; for (int v = 0; v < R.Vx.Length; v++) R.Vx[v] *= q; c.rocks[i] = R; }
                    if (c.open > 0f) c.rocks.Clear();
                    if (c.feed > 0f)
                    {
                        var extra = new List<Stone>(); LayRocks(c, 1f, c.s + 77, extra); var R = extra[2];
                        float q = 1.2f; R.X = c.ox + c.hitX * c.wR * 0.62f; R.Y = c.oy + 0.55f * c.hR; R.R *= q; for (int v = 0; v < R.Vx.Length; v++) R.Vx[v] *= q;
                        c.rocks.Add(R);
                    }
                }
                if (has(ElementType.Air))
                {
                    float th = c.ThinOf(ElementType.Air);
                    LayLeaves(c, c.leaves);
                    int keep = Mathf.RoundToInt(7f * th); if (c.leaves.Count > keep) c.leaves.RemoveRange(keep, c.leaves.Count - keep);
                    if (c.open > 0f)
                        for (int i = 0; i < c.leaves.Count; i++)
                        {
                            // pressed flat to the gel, round its outline
                            var L = c.leaves[i]; float an = Mathf.PI * (0.1f + 0.8f * ((i * 0.618f + 0.1f) % 1f));
                            float px = Mathf.Cos(an) * c.wR * 0.93f, py = Mathf.Sin(an) * c.hR * 0.92f, tx = -Mathf.Sin(an) * c.wR, ty = Mathf.Cos(an) * c.hR, tl = Mathf.Sqrt(tx * tx + ty * ty);
                            float o = c.open; L.X += (c.ox + px - L.X) * o; L.Y += (c.oy + py - L.Y) * o; if (o > 0.5f) { L.C = tx / tl; L.S = ty / tl; }
                            c.leaves[i] = L;
                        }
                    if (c.feed > 0f)
                        for (int k = 0; k < 3; k++) c.leaves.Add(new Leaf { K = 20 + k, X = c.ox + c.hitX * c.wR * (0.75f - k * 0.18f), Y = c.oy + (0.45f + 0.1f * k) * c.hR, R = 16f / G, C = Mathf.Cos(k * 2f), S = Mathf.Sin(k * 2f) });
                }
                if (has(ElementType.Water)) c.level = c.levelOf = Mathf.Clamp(0.5f * c.ThinOf(ElementType.Water) + 0.12f * c.feed - 0.3f * c.open, 0.06f, 0.62f);
            }

            /// <summary>Paint until <paramref name="budgetMs"/> is spent; true once the picture is whole.</summary>
            public bool Step(float budgetMs)
            {
                if (!Busy) return true;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var cv = Cv; var c = _c; var p = _p; float ui = Ui;
                var E = El(p.Show); var bleedC = Mix(E, White, 0.15f);
                while (_stage == 0 && _row < cv.H)
                {
                    int jj = _row++;
                    float y = (jj - cv.BaseY + 0.5f) / ui;
                    for (int ii = 0; ii < cv.W; ii++)
                    {
                        float x = (ii - cv.BaseX) / ui;
                        float d = _g.DAt(x, y, out var n);
                        if (d < 0.075f) continue;
                        int k = jj * cv.W + ii; _mask[k] = 1;
                        c.x = x; c.y = y; c.u = (x - c.ox) / c.wR; c.v = (y - c.oy) / c.hR; c.d = d;
                        float fres = Mathf.Pow(1f - n.z, 2.2f), soft = Clamp(d / 0.18f + 0.3f) * (1f - 0.65f * fres);
                        Vector3 col = default; float a = 0f;
                        if (Inside(p.Show, c, out var ic, out float ia)) { col = ic; a = ia * soft * (1f - p.Dis); }
                        if (p.Feed > 0f)
                        {
                            // the gel's own ripple from the blow
                            float rx = x - (c.ox + c.hitX * c.wR * 0.9f), ry = y - (c.oy + 0.5f * c.hR), rd = Mathf.Sqrt(rx * rx + ry * ry);
                            foreach (float rr in RippleR) if (Mathf.Abs(rd - rr * (1.6f - 0.6f * p.Feed)) * G < 1.3f) Over(ref col, ref a, Mix(White, E, 0.35f), 0.65f * (1f - rr) * p.Feed);
                        }
                        if (p.Bleed > 0f) Over(ref col, ref a, bleedC, 0.3f * p.Bleed * (1f - fres));
                        if (p.Crack > 0f && d * G > 2f)
                        {
                            float nn = Mathf.Abs(Fbm(x * 0.9f + 11f, y * 0.9f, 87) - 0.5f), m2 = Mathf.Abs(Fbm(x * 2f + 4f, y * 2f, 88) - 0.5f);
                            if (nn < 0.009f * p.Crack || (m2 < 0.006f * p.Crack && nn < 0.12f)) Over(ref col, ref a, White, 1f);
                            else if (nn < 0.018f * p.Crack) Over(ref col, ref a, Mix(White, E, 0.3f), 0.45f);
                        }
                        if (a > 0f) Put(cv, ii, jj, col, a);
                    }
                    if (sw.Elapsed.TotalMilliseconds >= budgetMs) return false;
                }
                if (_stage == 0) { Particles(); _stage = 1; }
                Busy = false;
                return true;
            }
            static readonly float[] RippleR = { 0.35f, 0.62f };

            void Particles()
            {
                var c = _c; var p = _p; var cv = Cv; float ui = Ui, dk = 1f - p.Dis;
                if (dk <= 0.05f) return;
                var show = p.Show;
                if (c.trans) show = c.k < 0.5f ? c.from : c.to;
                if (show == ElementType.Water && !c.trans)
                {
                    float t = c.t * (1f - c.atk), lvl = c.level;
                    for (int k = 0; k < 9; k++)
                    {
                        float r = (2.5f + 5f * Hash(k, 4, c.s)) / G, ph = Mathf.Repeat(t * (0.12f + 0.08f * Hash(k, 2, c.s)) + Hash(k, 3, c.s), 1f);
                        float y = c.oy + ph * (lvl * c.hR - 0.25f) - 0.15f, x = c.ox + (Hash(k, 1, c.s) - 0.5f) * 1.3f * c.wR * Mathf.Sqrt(Mathf.Max(0f, 1f - (ph * lvl) * (ph * lvl))) + Mathf.Sin(t * 3f + k) * 0.04f;
                        if (c.atk > 0f && Mathf.Sqrt((x - c.ox) * (x - c.ox) + (y - c.oy) * (y - c.oy)) < 0.1f + c.atk * 9f) Dome(cv, x, y, r, C(236, 248, 255), 0.85f * dk, true, ui, _mask);
                        else Dome(cv, x, y, r, C(196, 232, 255), 0.75f * dk, true, ui, _mask);
                    }
                    if (c.open > 0f)
                        for (int k = 0; k < 26; k++)
                        {
                            float x = c.ox + (Hash(k, 81, c.s) - 0.5f) * 1.6f * c.wR * Mathf.Sqrt(Mathf.Max(0f, 1f - c.levelOf * c.levelOf)), h = Hash(k, 82, c.s), y = c.oy + c.levelOf * c.hR - 0.05f - 0.2f * h * h;
                            Dome(cv, x, y, (2f + 6f * Hash(k, 83, c.s)) / G, C(226, 244, 255), 0.8f * c.open * dk, true, ui, _mask);
                        }
                    if (c.feed > 0f)
                        for (int k = 0; k < 9; k++)
                        {
                            float an = Mathf.PI * (0.15f + 0.7f * k / 8f), x = c.ox + c.hitX * c.wR * 0.55f + Mathf.Cos(an) * 0.32f, y = c.oy + c.levelOf * c.hR + Mathf.Sin(an) * (0.22f + 0.12f * Hash(k, 84, 1)) * c.feed;
                            Dome(cv, x, y, (3f + 3f * Hash(k, 85, 1)) / G, C(214, 240, 255), 0.9f * c.feed * dk, false, ui, _mask);
                        }
                }
                bool sparks = show == ElementType.Fire && (!c.trans || c.from == ElementType.Air);
                if (sparks)
                {
                    int n = c.trans ? Mathf.RoundToInt(16f * c.k) : 12 + Mathf.RoundToInt(14f * c.atk);
                    float t = c.t;
                    for (int k = 0; k < n; k++)
                    {
                        float ph = Mathf.Repeat(t * (0.3f + 0.2f * Hash(k, 5, c.s)) + Hash(k, 6, c.s), 1f);
                        float x = c.ox + (Hash(k, 7, c.s) - 0.5f) * c.wR * 1.1f + Mathf.Sin(t * 4f + k) * 0.06f, y = c.oy + 0.2f + ph * c.hR * 0.85f;
                        float r = (1.4f + 1.6f * Hash(k, 8, c.s)) / G * (1f - ph * 0.5f) * (1f + 0.5f * c.atk);
                        Dome(cv, x, y, r * 2.4f, C(255, 150, 60), 0.18f * dk, false, ui, _mask);
                        Dome(cv, x, y, r, C(255, 232, 170), dk, false, ui, _mask);
                    }
                }
            }
        }
    }
}
