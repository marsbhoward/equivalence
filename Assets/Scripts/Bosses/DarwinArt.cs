using System;
using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.Darwin;

namespace Convergence.Bosses
{
    /// <summary>One of Darwin's moments: the rig's joints in the look page's units (y up, feet at 0, facing right).</summary>
    public struct DarwinPose
    {
        public Vector2 Hip, Chest, Head, FootF, FootB, KneeF, KneeB, ShF, ElbowF, HandF, ShB, ElbowB, HandB;
        public float SpearA, SpearAt, Cape;
        public Vector2 ShieldC;
        public float ShieldTilt, ShieldS;
        public bool HasShield, FistF;
    }

    /// <summary>
    /// Darwin drawn - LOOK 4 as signed off (2026-12-05): blackened plate, battered, the trim lit in the blade's magenta;
    /// a crown of spikes and a red plume in one flowing mass; an oxblood cape with fur on the back shoulder; a sword on a
    /// long handle, its blade lit magenta; a kite shield with a relief and arrows stuck straight out of it; under the
    /// helmet a bare skull in the collar's front lip with a flame rising. A port of the look page's painter
    /// (BOSSES-PLANNED.md, the look URL) at THE PLAYER'S DENSITY (<see cref="Tuning.Darwin.Ppu"/>), with volume: smooth
    /// light across each ramp, glints on the plate, a cool rim on the far edges. Each pose is painted ONCE into a cropped
    /// sprite (<see cref="DarwinLook"/> caches them): a whole repaint at this density is tens of milliseconds.
    /// </summary>
    public static class DarwinPainter
    {
        public const int FW = 640, FH = 500, Foot = 22;
        const float U = T.RigTexels, SpearL = 3.5f, Guard = 0.5f;
        static readonly float OX = FW * 0.42f, OY = FH - Foot;

        // ---- the palettes (look 4's picks), light to dark ----
        static Color32 Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16), 255);
        static Color32[] Ramp(params string[] hs) { var r = new Color32[hs.Length]; for (int i = 0; i < hs.Length; i++) r[i] = Hex(hs[i]); return r; }
        static readonly Color32[] Arm = Ramp("6a6e84", "44475c", "2a2c3b", "15161f");
        static readonly Color32[] Trim = Ramp("cdb9ee", "9c88c4", "6c5c90", "3c3254");
        static readonly Color32[] Glow = Ramp("ffd6f4", "ff5ad0", "e0209a", "8a0e5a");
        static readonly Color32[] Cape = Ramp("a83a34", "7e2422", "561616", "300c0c");
        static readonly Color32[] Plume = Ramp("ffb4a4", "e85a48", "a8302a", "5e1414");
        static readonly Color32[] Fur = Ramp("8a6a4c", "644a32", "443020", "261a10");
        static readonly Color32[] Wood = Ramp("5e4c44", "40342e", "2a211e", "161110");
        static readonly Color32[] Bone = Ramp("f2ecdc", "d4cab2", "a89e84", "6a624e");
        static readonly Color32[] Flame = Ramp("fff2b0", "ffb040", "ff6a1a", "b8300c");
        static readonly Color32[] Cloth = Ramp("56627a", "3c465a", "283040", "161b24");
        static readonly Color32[] Dark = Ramp("2e2e36", "1e1e24", "131318", "0a0a0d");
        static readonly Color32 Out = new(22, 14, 12, 255), RimC = new(150, 150, 205, 255);

        static Color32[] _px;
        static byte[] _filled, _glow, _haloF;
        static float[] _halo;

        // ------------------------------------------------------------------ noise (the page's, so the shapes match)

        static float Hash(int x, int y, int s)
        {
            int h = unchecked(x * 374761393 + y * 668265263 + s * 1442695041);
            h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
            h ^= (int)((uint)h >> 16);
            return (uint)h / 4294967296f;
        }

        static float Vn(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            float top = a + (b - a) * u, bot = c + (d - c) * u;
            return top + (bot - top) * v;
        }

        // ------------------------------------------------------------------ tones: smooth ramps, glints on metal

        /// <summary>A smooth tone between a ramp's four keys (v 0 light .. 1 dark), in twelve steps.</summary>
        static Color32 Fine(Color32[] r, float v)
        {
            v = Mathf.Clamp(Mathf.Round(Mathf.Clamp(v, 0f, 0.999f) * 12f) / 12f, 0f, 0.999f) * (r.Length - 1);
            int i = Mathf.FloorToInt(v); float f = v - i;
            return Color32.Lerp(r[i], r[Mathf.Min(r.Length - 1, i + 1)], f);
        }

        static Color32 Tone(Color32[] r, float val)
        {
            var c = Fine(r, val);
            if (r == Arm && val < 0.1f) { float k = (0.1f - val) * 5f; return Color32.Lerp(c, new Color32(255, 255, 255, 255), k); }   // a glint
            return c;
        }

        static float ShadeVal(float nx, float ny, float bias) => 0.5f + nx * 0.32f - ny * 0.5f + bias * 0.25f;

        // ------------------------------------------------------------------ primitives (the page's)

        static int _glowOn;

        static void Set(float fx, float fy, Color32 c, float a = 1f)
        {
            int x = Mathf.RoundToInt(fx), y = Mathf.RoundToInt(fy);
            if (x < 0 || y < 0 || x >= FW || y >= FH) return;
            int i = y * FW + x;
            if (_glowOn > 0) _glow[i] = (byte)_glowOn;
            if (a >= 1f) { _px[i] = c; _filled[i] = 1; return; }
            if (_filled[i] == 0) { _px[i] = new Color32(c.r, c.g, c.b, (byte)(255 * a)); _filled[i] = 2; return; }
            var o = _px[i];
            _px[i] = new Color32((byte)(o.r + (c.r - o.r) * a), (byte)(o.g + (c.g - o.g) * a), (byte)(o.b + (c.b - o.b) * a), o.a);
        }

        static Vector2 P(float x, float y) => new(OX + x * U, OY - y * U);
        static Vector2 P(Vector2 v) => P(v.x, v.y);

        static void Ellipse(float cx, float cy, float rx, float ry, float rot, Color32[] R, float bias = 0f, float noise = 0f, int seed = 1, float fur = 0f)
        {
            var p = P(cx, cy);
            float RX = rx * U, RY = ry * U, c = Mathf.Cos(rot), s = Mathf.Sin(rot), m = Mathf.Max(RX, RY) + 2;
            for (int y = Mathf.FloorToInt(p.y - m); y <= p.y + m; y++)
                for (int x = Mathf.FloorToInt(p.x - m); x <= p.x + m; x++)
                {
                    float dx = x - p.x, dy = p.y - y, u = (dx * c + dy * s) / RX, v = (-dx * s + dy * c) / RY;
                    float d = u * u + v * v;
                    if (noise > 0f) d += (Vn(x * 0.12f, y * 0.12f, seed) - 0.5f) * noise;
                    if (d > 1f) continue;
                    float val = ShadeVal(u, v, bias) - (1f - Mathf.Min(1f, d)) * 0.08f;
                    if (fur > 0f && Hash(x >> 2, y >> 1, seed == 1 ? 3 : seed) < fur * 0.6f) val += 0.25f;
                    Set(x, y, Tone(R, val));
                }
        }
        static void Ellipse(Vector2 c, float rx, float ry, float rot, Color32[] R, float bias = 0f) => Ellipse(c.x, c.y, rx, ry, rot, R, bias);

        static void Capsule(Vector2 a0, Vector2 b0, float r0, float r1, Color32[] R, float bias = 0f)
        {
            var a = P(a0); var b = P(b0);
            float A = r0 * U, Bb = r1 * U, mr = Mathf.Max(A, Bb) + 1;
            float minx = Mathf.Min(a.x, b.x) - mr, maxx = Mathf.Max(a.x, b.x) + mr, miny = Mathf.Min(a.y, b.y) - mr, maxy = Mathf.Max(a.y, b.y) + mr;
            float vx = b.x - a.x, vy = b.y - a.y, L2 = vx * vx + vy * vy; if (L2 < 1e-6f) L2 = 1f;
            for (int y = Mathf.FloorToInt(miny); y <= maxy; y++)
                for (int x = Mathf.FloorToInt(minx); x <= maxx; x++)
                {
                    float t = Mathf.Clamp01(((x - a.x) * vx + (y - a.y) * vy) / L2), qx = a.x + vx * t, qy = a.y + vy * t, r = A + (Bb - A) * t;
                    float dx = x - qx, dy = y - qy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    float val = ShadeVal(dx / r, -dy / r, bias) - (1f - d / r) * 0.06f;
                    Set(x, y, Tone(R, val));
                }
        }

        static readonly List<Vector2> _pp = new();
        static void Poly(IList<Vector2> pts, Color32[] R, float bias = 0f, int k = -1, float holes = 0f)
        {
            _pp.Clear();
            float minx = 1e9f, maxx = -1e9f, miny = 1e9f, maxy = -1e9f;
            foreach (var q in pts) { var p = P(q); _pp.Add(p); minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); miny = Mathf.Min(miny, p.y); maxy = Mathf.Max(maxy, p.y); }
            for (int y = Mathf.FloorToInt(miny); y <= maxy; y++)
                for (int x = Mathf.FloorToInt(minx); x <= maxx; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = _pp.Count - 1; i < _pp.Count; j = i++)
                    {
                        var pi = _pp[i]; var pj = _pp[j];
                        if ((pi.y > y) != (pj.y > y) && x < (pj.x - pi.x) * (y - pi.y) / (pj.y - pi.y) + pi.x) inside = !inside;
                    }
                    if (!inside) continue;
                    if (holes > 0f && Vn(x * 0.09f, y * 0.09f, 17) > holes) continue;
                    if (k >= 0) { Set(x, y, R[k]); continue; }
                    Set(x, y, Tone(R, (y - miny) / (maxy - miny + 1f) * 0.6f + bias * 0.25f + 0.15f + (x - minx) / (maxx - minx + 1f) * 0.15f));
                }
        }
        static readonly Vector2[] _tmp3 = new Vector2[3], _tmp4 = new Vector2[4], _tmp5 = new Vector2[5];
        static void Tri(Vector2 a, Vector2 b, Vector2 c, Color32[] R, float bias = 0f, int k = -1) { _tmp3[0] = a; _tmp3[1] = b; _tmp3[2] = c; Poly(_tmp3, R, bias, k); }
        static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32[] R, float bias = 0f, int k = -1) { _tmp4[0] = a; _tmp4[1] = b; _tmp4[2] = c; _tmp4[3] = d; Poly(_tmp4, R, bias, k); }

        /// <summary>A one-texel line, only over what is already drawn (a detail on a surface, never a new edge).</summary>
        static void Seg(Vector2 a0, Vector2 b0, Color32 c)
        {
            var a = P(a0); var b = P(b0);
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))));
            for (int i = 0; i <= n; i++)
            {
                int x = Mathf.RoundToInt(a.x + (b.x - a.x) * i / n), y = Mathf.RoundToInt(a.y + (b.y - a.y) * i / n);
                if (x < 0 || y < 0 || x >= FW || y >= FH) continue;
                if (_filled[y * FW + x] == 1) Set(x, y, c);
            }
        }

        static void Dot(Vector2 p0, Color32 c)
        {
            var p = P(p0); int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            if (x < 0 || y < 0 || x >= FW || y >= FH) return;
            if (_filled[y * FW + x] == 1) Set(x, y, c);
        }

        /// <summary>Trim, lit in the blade's magenta (look 3's pick).</summary>
        static void TrimLine(Vector2 a, Vector2 b) { _glowOn = 1; Seg(a, b, Glow[1]); _glowOn = 0; }

        static void Hole(float x, float y, float r)
        {
            var p = P(x, y); float R2 = r * U;
            for (int yy = Mathf.FloorToInt(p.y - R2); yy <= p.y + R2; yy++)
                for (int xx = Mathf.FloorToInt(p.x - R2); xx <= p.x + R2; xx++)
                {
                    if (xx < 0 || yy < 0 || xx >= FW || yy >= FH || Vector2.Distance(new Vector2(xx, yy), p) > R2) continue;
                    int i = yy * FW + xx; _filled[i] = 0; _px[i] = default;
                }
        }

        static Vector2 N(Vector2 v) => v.sqrMagnitude > 1e-9f ? v.normalized : Vector2.right;
        static Vector2 V(float x, float y) => new(x, y);
        static Vector2 Rot(Vector2 p, Vector2 c, float a) { float s = Mathf.Sin(a), k = Mathf.Cos(a), x = p.x - c.x, y = p.y - c.y; return new Vector2(c.x + x * k - y * s, c.y + x * s + y * k); }

        // ------------------------------------------------------------------ plate detail

        /// <summary>The battered finish: a dent with its lit lip, a scratch.</summary>
        static void Scuffs(Vector2 a, Vector2 b, float r, int seed)
        {
            var d = N(b - a); var n = V(-d.y, d.x);
            for (int i = 0; i < 2; i++)
            {
                float t = 0.25f + Hash(seed, i, 11) * 0.5f, o = (Hash(seed, i, 12) - 0.5f) * r;
                var m = a + (b - a) * t + n * o;
                if (i == 0) { Dot(m, Arm[3]); Dot(m + V(1f / U, -1f / U), Arm[0]); }
                else Seg(m, m + (d + n) * (3f / U), Arm[0]);
            }
        }

        /// <summary>A plated limb: the fill, a ridge toward the light, seams across (lames) with a lit edge.</summary>
        static void Limb(Vector2 a, Vector2 b, float r0, float r1, float from = 0.18f, float to = 0.85f, float[] lames = null, float trimAt = -1f, float bias = 0f)
        {
            Capsule(a, b, r0, r1, Arm, bias);
            var d = N(b - a); var n = V(-d.y, d.x); if (n.y - n.x < 0f) n = -n;
            Vector2 At(float t, float k) { float r = r0 + (r1 - r0) * t; return a + (b - a) * t + n * r * k; }
            Seg(At(from, 0.45f), At(to, 0.45f), Arm[0]);
            if (lames != null)
                foreach (float t in lames)
                {
                    Seg(At(t, 0.95f), At(t, -0.95f), Arm[3]);
                    float t2 = t + 1.4f / (U * Mathf.Max(0.01f, (b - a).magnitude));
                    Seg(At(t2, 0.9f), At(t2, -0.9f), Arm[1]);
                }
            if (trimAt >= 0f) TrimLine(At(trimAt, 0.95f), At(trimAt, -0.95f));
            Scuffs(a, b, r0, Mathf.RoundToInt((a.x + a.y) * 97f));
        }

        static readonly float[] Thigh = { 0.22f }, Upper = { 0.3f, 0.55f };

        static void Leg(Vector2 hip, Vector2 knee, Vector2 foot)
        {
            Limb(hip, knee, 0.12f, 0.095f, lames: Thigh, trimAt: 0.08f);   // the cuisse
            var ank = foot + V(0.02f, 0.12f);
            Limb(knee, ank, 0.09f, 0.07f, 0.15f, 0.92f);                   // the greave
            Ellipse(knee.x + 0.03f, knee.y + 0.02f, 0.075f, 0.07f, 0f, Arm, -0.4f);   // the poleyn, a wing behind
            Tri(knee + V(-0.01f, 0.06f), knee + V(-0.1f, 0f), knee + V(-0.01f, -0.05f), Arm, 0.3f);
            Dot(knee + V(0.04f, 0.03f), Trim[0]);
            // the sabaton, in lames to the toe
            Quad(V(foot.x - 0.1f, 0f), V(foot.x + 0.23f, 0f), V(foot.x + 0.17f, 0.07f), V(foot.x - 0.06f, 0.16f), Arm, 0.6f);
            foreach (float t in new[] { 0.35f, 0.6f }) Seg(V(foot.x - 0.06f + t * 0.26f, 0.02f), V(foot.x - 0.08f + t * 0.26f, 0.12f - t * 0.06f), Arm[3]);
            Seg(V(foot.x - 0.05f, 0.13f), V(foot.x + 0.16f, 0.065f), Arm[0]);
        }

        static void ArmOf(Vector2 sh, Vector2 el, Vector2 hand, bool fist)
        {
            Limb(sh, el, 0.105f, 0.092f, lames: Upper);                       // the rerebrace, in lames
            var d = N(hand - el);
            var wrist = hand - d * 0.07f;
            Limb(el, wrist, 0.092f, 0.075f, 0.25f, 0.85f);                    // the vambrace
            // the couter: an elbow cop with a fan wing away from the bend
            var u = N(sh - el); var sum = d + u;
            var o = sum.magnitude < 0.2f ? V(-d.y, d.x) : N(-sum);
            Ellipse(el, 0.08f, 0.075f, 0f, Arm, -0.3f);
            Tri(el + o * 0.04f + V(-o.y, o.x) * 0.07f, el + o * 0.15f, el + o * 0.04f - V(-o.y, o.x) * 0.07f, Arm, 0.2f);
            Dot(el, Trim[0]);
            // the gauntlet: a flared cuff, then the hand
            var c0 = wrist - d * 0.02f; var c1 = wrist + d * 0.05f;
            Capsule(c0, c1, 0.075f, 0.1f, Arm, -0.2f);
            TrimLine(c1 + V(-d.y, d.x) * 0.09f, c1 - V(-d.y, d.x) * 0.09f);
            if (fist) { Ellipse(hand, 0.085f, 0.08f, 0f, Arm, -0.2f); Seg(hand + V(0.02f, 0.06f), hand + V(0.07f, -0.03f), Arm[0]); Dot(hand + V(0.05f, 0.03f), Trim[0]); }
        }

        static void Spear(in DarwinPose p, Vector2 hand)
        {
            var d = V(Mathf.Cos(p.SpearA), Mathf.Sin(p.SpearA)); var n = V(-d.y, d.x);
            var butt = hand - d * SpearL * p.SpearAt;
            Vector2 At(float t) => butt + d * SpearL * t;
            var g0 = At(Guard); var tip = At(1f); var collar = At(Guard - 0.11f);
            Capsule(butt, collar, 0.03f, 0.03f, Wood);
            // the sword's grip at the top of the haft: wrapped, a collar under it
            Capsule(collar, g0, 0.036f, 0.036f, Cape);
            for (float t = Guard - 0.1f; t < Guard - 0.01f; t += 0.025f) { var m = At(t); Seg(m + n * 0.035f, m - n * 0.035f + d * 0.03f, Cape[3]); }
            Ellipse(collar, 0.05f, 0.05f, 0f, Trim, -0.2f);
            // the flanged butt
            Ellipse(butt, 0.055f, 0.055f, 0f, Trim);
            foreach (int s in new[] { -1, 1 }) Capsule(butt, butt + n * 0.08f * s - d * 0.04f, 0.02f, 0.012f, Trim);
            // the blade: straight edges like a sword's, narrowing only at the point, a fuller, lit
            float w = 0.08f; var b0 = g0 + d * 0.04f; var shoulder = At(0.9f);
            _glowOn = 1;
            _tmp5[0] = b0 + n * w; _tmp5[1] = shoulder + n * w * 0.85f; _tmp5[2] = tip; _tmp5[3] = shoulder - n * w * 0.85f; _tmp5[4] = b0 - n * w;
            Poly(_tmp5, Glow, k: 2);
            Capsule(b0, At(0.93f), 0.022f, 0.012f, Glow, -1f);
            _glowOn = 0;
            // the crossguard, its ends hooked toward the point
            Capsule(g0 + n * 0.19f, g0 - n * 0.19f, 0.03f, 0.03f, Trim);
            foreach (int s in new[] { -1, 1 }) { var e = g0 + n * 0.19f * s; Capsule(e, e + d * 0.11f + n * 0.03f * s, 0.026f, 0.012f, Trim); }
            Ellipse(g0, 0.045f, 0.045f, 0f, Trim, -0.4f);
        }

        static readonly Vector2[] ShieldShape = { V(-0.31f, 0.44f), V(-0.18f, 0.37f), V(0f, 0.42f), V(0.18f, 0.37f), V(0.31f, 0.44f), V(0.3f, 0.02f), V(0.19f, -0.3f), V(0f, -0.52f), V(-0.19f, -0.3f), V(-0.3f, 0.02f) };
        static readonly Vector2[] _shape = new Vector2[10];

        static void Shield(in DarwinPose p)
        {
            var c = p.ShieldC; float s = p.ShieldS, tilt = p.ShieldTilt;
            Vector2 Pt(Vector2 q) => Rot(V(c.x + q.x * s * 0.82f, c.y + q.y * s), c, tilt);
            for (int i = 0; i < 10; i++) _shape[i] = Pt(ShieldShape[i]);
            Poly(_shape, Trim, k: 2);
            for (int i = 0; i < 10; i++) _shape[i] = Pt(V(ShieldShape[i].x * 0.86f, ShieldShape[i].y * 0.88f - 0.01f));
            Poly(_shape, Arm, 0.3f);
            // the relief: ribs fanning from a boss, like the third picture's claws
            var boss = Pt(V(0f, 0.08f));
            for (int i = 0; i < 7; i++) { float a = -Mathf.PI / 2f + (i - 3) * 0.36f; Capsule(boss, Pt(V(Mathf.Cos(a) * 0.24f, 0.08f + Mathf.Sin(a) * 0.5f)), 0.035f, 0.016f, Trim, 0.2f); }
            for (int i = 0; i < 5; i++) { float a = Mathf.PI / 2f + (i - 2) * 0.42f; Capsule(boss, Pt(V(Mathf.Cos(a) * 0.2f, 0.1f + Mathf.Sin(a) * 0.22f)), 0.03f, 0.015f, Trim, 0.4f); }
            Ellipse(boss, 0.07f, 0.065f, 0f, Trim, -0.3f);
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; Ellipse(Pt(V(Mathf.Cos(a) * 0.26f, Mathf.Sin(a) * 0.4f)), 0.014f, 0.014f, 0f, Trim); }
            // arrows stuck straight out of the face, toward what it faces
            foreach (var (ox, oy, da) in new[] { (-0.12f, 0.2f, 0.12f), (0.1f, -0.08f, -0.1f), (0f, 0.3f, 0.3f) })
            {
                var b = Pt(V(ox, oy)); float ang = tilt + da;
                var dir = V(Mathf.Cos(ang), Mathf.Sin(ang)); var e = b + dir * 0.42f;
                Capsule(b, e, 0.016f, 0.016f, Wood);
                var f0 = b + dir * 0.3f; var nn = V(-dir.y, dir.x) * 0.06f;
                Quad(f0 + nn, e + nn * 0.7f, e - nn * 0.7f, f0 - nn, Cape, k: 1);
            }
        }

        static void Helm(Vector2 H)
        {
            Ellipse(H.x - 0.01f, H.y - 0.2f, 0.15f, 0.08f, 0f, Arm, 0.4f);   // the gorget
            // a crown of spikes
            foreach (var (dx, h, lean) in new[] { (-0.1f, 0.24f, -0.08f), (0f, 0.34f, 0f), (0.09f, 0.24f, 0.06f) })
                Tri(V(H.x + dx - 0.04f, H.y + 0.13f), V(H.x + dx + 0.04f, H.y + 0.13f), V(H.x + dx + lean, H.y + 0.13f + h), Arm, -0.3f);
            Ellipse(H, 0.17f, 0.2f, 0f, Arm, -0.1f);
            Quad(V(H.x + 0.02f, H.y + 0.12f), V(H.x + 0.23f, H.y - 0.02f), V(H.x + 0.12f, H.y - 0.2f), V(H.x, H.y - 0.16f), Arm, 0.5f);   // the visor, a beak
            Capsule(V(H.x - 0.02f, H.y + 0.13f), V(H.x + 0.14f, H.y + 0.05f), 0.018f, 0.012f, Trim);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Dot(V(H.x + 0.1f + i * 0.03f - j * 0.02f, H.y - 0.08f - j * 0.04f - i * 0.015f), Dark[1]);   // breaths in the visor
            Seg(V(H.x - 0.14f, H.y - 0.06f), V(H.x - 0.02f, H.y - 0.14f), Arm[0]);
            // the lit slit
            _glowOn = 1;
            for (float x = 0.03f; x <= 0.19f; x += 0.01f) { var q = P(H.x + x, H.y + 0.02f - x * 0.2f); Set(q.x, q.y, x > 0.12f ? Glow[0] : Glow[1]); }
            for (float x = 0.03f; x <= 0.17f; x += 0.01f) { var q = P(H.x + x, H.y + 0.01f - x * 0.2f); Set(q.x, q.y, Glow[2]); }
            _glowOn = 0;
        }

        // the skull: placed texel by texel (facing right) at twice its map's density, lit by its roundness
        static readonly string[] SkullMap =
        {
            "....cbbbbbb.....",
            "..cbaaaaaaabb...",
            ".cbaaaaaaaaaab..",
            ".baaaaaaaaaaaab.",
            "cbaaaaaaaaaaaab.",
            "cbaaaaaaaaaaaaab",
            "cbaaaaaaaaaaaaab",
            "cbbdddbaaddddbab",
            "cbdddddbdddddda.",
            "cbddeddbddedddb.",
            "cbbdddbbbdddbab.",
            ".cbbbbbaddabbb..",
            "..cbaaabddbaab..",
            "..cbbababababb..",
            "..cbdadadadad...",
            "...cbababababb..",
            "....cbbbbbbbb...",
            ".....cccccc.....",
        };
        const int SK = 2;

        static void Skull(Vector2 H)
        {
            var hp = P(H); int hx = Mathf.RoundToInt(hp.x), hy = Mathf.RoundToInt(hp.y);
            Vector2 Q(float dx, float dy) => V(H.x + dx * SK / U, H.y - dy * SK / U);
            for (int r = 0; r < SkullMap.Length; r++)
                for (int c = 0; c < 16; c++)
                {
                    char ch = SkullMap[r][c];
                    if (ch == '.') continue;
                    for (int yy = 0; yy < SK; yy++)
                        for (int xx = 0; xx < SK; xx++)
                        {
                            int x = hx + (c - 8) * SK + xx, y = hy + (r - 9) * SK + yy;
                            if (ch == 'e') { _glowOn = 2; Set(x, y, Flame[1]); _glowOn = 0; continue; }
                            if (ch == 'd') { Set(x, y, Dark[2]); continue; }
                            float u = (x - (hx + SK)) / (8f * SK), v = -(y - (hy - 2 * SK)) / (9f * SK);
                            float val = ShadeVal(u, v, 0f) * 0.8f + (ch == 'c' ? 0.35f : ch == 'b' ? 0.15f : 0f);
                            Set(x, y, Fine(Bone, val));
                        }
                }
            // nothing behind the skull (the user's call); the collar's lip in front, over the jaw's hinge
            Quad(Q(-13, 8), Q(6, 8), Q(10, 14), Q(-13, 17), Arm, 0.4f);
            Capsule(Q(-13, 8), Q(6, 8), 0.012f, 0.012f, Trim);
            FlameOf(hx, hy - 9 * SK);
        }

        /// <summary>A pixel flame off the crown: three tongues leaning back, pale at the root, no outline.</summary>
        static void FlameOf(int cx, int baseY)
        {
            float HAt(float x)
            {
                float h = 0f;
                foreach (var (px, th, w) in new[] { (-4f, 11f, 3.2f), (1f, 17f, 3.6f), (5f, 9f, 2.8f) })
                { float u = (x - px) / w; if (Mathf.Abs(u) < 1f) h = Mathf.Max(h, th * (1f - u * u)); }
                return h;
            }
            bool Inside(float x, float y) => y >= 0f && y < HAt(x + y * 0.28f);
            _glowOn = 2;
            for (int Y = 0; Y < 20 * SK; Y++)
                for (int X = -10 * SK; X <= 10 * SK; X++)
                {
                    float x = X / (float)SK, y = Y / (float)SK;
                    if (!Inside(x, y)) continue;
                    float k = y / Mathf.Max(1f, HAt(x + y * 0.28f)), e = 1f / SK;
                    bool edge = !Inside(x - e, y) || !Inside(x + e, y) || !Inside(x, y + e);
                    Set(cx + X, baseY + 2 * SK - Y, edge ? Flame[3] : Fine(Flame, Mathf.Clamp(k * 0.95f + Mathf.Abs(x - 1f) * 0.02f, 0f, 0.9f)), 0.99f);
                }
            foreach (var (x, y) in new[] { (-6, 16), (3, 21), (7, 13) }) for (int q = 0; q < SK; q++) Set(cx + x * SK + q, baseY - y * SK, Flame[1], 0.99f);
            _glowOn = 0;
        }

        static void CapeOf(in DarwinPose p)
        {
            float c = p.Cape; var h = p.Hip;
            var pts = new List<Vector2> { p.ShB + V(-0.02f, 0.04f), p.ShF + V(-0.1f, 0.06f), V(p.Chest.x - 0.02f, p.Chest.y - 0.4f) };
            const int n = 10;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                pts.Add(V(h.x - 0.02f - t * (0.38f + c * 0.6f), 0.28f + t * (0.1f + c * 0.45f) + (Hash(i, 3, 7) - 0.5f) * 0.12f + (i % 2 == 1 ? 0.1f : 0f)));
            }
            pts.Add(V(h.x - 0.3f - c * 0.48f, 0.95f + c * 0.2f));
            pts.Add(V(p.ShB.x - 0.14f - c * 0.12f, p.ShB.y - 0.22f));
            Poly(pts, Cape, 0.4f, holes: 0.84f);
        }

        /// <summary>The plume: one flowing mass off the crown, rippling back, a tail hooking down; a lit upper edge,
        /// streaks of flow, gaps torn toward the tail, a ragged under edge.</summary>
        static void PlumeOf(Vector2 H, float flow)
        {
            const int Nn = 40;
            float len = 1.45f + flow * 0.35f;
            var xs = new float[Nn + 1]; var ys = new float[Nn + 1]; var ts = new float[Nn + 1]; var aa = new float[Nn + 1];
            float x = H.x - 0.05f, y = H.y + 0.17f, a = Mathf.PI - 0.42f;
            for (int i = 0; i <= Nn; i++)
            {
                float t = i / (float)Nn;
                xs[i] = x; ys[i] = y; ts[i] = t; aa[i] = a;
                a += Mathf.Sin(t * 7.5f + 0.4f) * 0.085f - (t < 0.3f ? 0.012f : 0f) + (t > 0.66f ? (t - 0.66f) * 1.2f * (0.8f + flow) : 0f);
                x += Mathf.Cos(a) * len / Nn; y += Mathf.Sin(a) * len / Nn - 0.004f;
            }
            float WAt(float t) => (t < 0.35f ? 0.06f + t / 0.35f * 0.16f : 0.22f * Mathf.Pow(1f - (t - 0.35f) / 0.65f, 1.3f) + 0.012f) * (1f + Mathf.Sin(t * 13f + 1f) * 0.12f + (Vn(t * 9f, 3f, 41) - 0.5f) * 0.3f);
            for (int i = 0; i <= Nn; i++) Ellipse(xs[i], ys[i], WAt(ts[i]), WAt(ts[i]) * 0.8f, 0f, Plume, -0.1f + ts[i] * 0.5f);
            foreach (var (k, c, from, to) in new[] { (0.75f, Plume[0], 0.05f, 0.7f), (0.25f, Plume[1], 0.15f, 0.85f), (-0.3f, Plume[2], 0.1f, 0.8f) })
                for (int i = 0; i < Nn; i++)
                {
                    if (ts[i] < from || ts[i] > to) continue;
                    var n0 = V(-Mathf.Sin(aa[i]), Mathf.Cos(aa[i])); var n1 = V(-Mathf.Sin(aa[i + 1]), Mathf.Cos(aa[i + 1]));
                    float s0 = n0.y > 0f ? 1f : -1f;
                    Seg(V(xs[i], ys[i]) + n0 * WAt(ts[i]) * k * s0, V(xs[i + 1], ys[i + 1]) + n1 * WAt(ts[i + 1]) * k * s0, c);
                }
            foreach (var (tt, k, r) in new[] { (0.62f, -0.25f, 0.035f), (0.74f, 0.2f, 0.028f), (0.82f, -0.1f, 0.02f) })
            {
                int i = Mathf.RoundToInt(tt * Nn); var n0 = V(-Mathf.Sin(aa[i]), Mathf.Cos(aa[i]));
                Hole(xs[i] + n0.x * WAt(ts[i]) * k, ys[i] + n0.y * WAt(ts[i]) * k, r);
            }
            for (int i = 4; i < Nn - 2; i += 3)
            {
                var n0 = V(-Mathf.Sin(aa[i]), Mathf.Cos(aa[i])); float s0 = n0.y > 0f ? -1f : 1f, w = WAt(ts[i]);
                var pt = V(xs[i], ys[i]);
                Seg(pt + n0 * w * 0.95f * s0, pt + n0 * w * 0.55f * s0 + V(Mathf.Cos(aa[i]), Mathf.Sin(aa[i])) * 0.03f, Plume[3]);
            }
        }

        static void Torso(in DarwinPose p, bool ribs)
        {
            var h = p.Hip; var c = p.Chest;
            // the tabard between the legs, its sign
            float lean = (c.x - h.x) * 0.3f;
            var tab = new List<Vector2> { V(h.x - 0.14f, h.y + 0.05f), V(h.x + 0.17f, h.y + 0.05f) };
            for (int i = 0; i <= 5; i++) tab.Add(V(h.x + 0.2f - i / 5f * 0.36f + lean, 0.44f + (i % 2 == 1 ? 0.07f : 0f)));
            Poly(tab, Cloth, 0.3f);
            float sx0 = h.x + 0.03f + lean * 0.5f, sy0 = 0.72f;
            Capsule(V(sx0, sy0 - 0.14f), V(sx0, sy0 + 0.08f), 0.012f, 0.012f, Trim);
            for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.PI * 2f; Ellipse(sx0 + Mathf.Cos(a) * 0.05f, sy0 + Mathf.Sin(a) * 0.05f, 0.012f, 0.012f, 0f, Trim); }
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * (0.1f + 0.8f * i / 8f); Ellipse(sx0 + Mathf.Cos(a) * 0.07f, sy0 + 0.16f - Mathf.Sin(a) * 0.05f, 0.012f, 0.012f, 0f, Trim); }
            // the frame of the spine: s along it from the hip (1 = the chest point), f forward
            var sp = c - h; float L = sp.magnitude; var u = sp / Mathf.Max(1e-4f, L); var f = V(u.y, -u.x);
            Vector2 At(float s, float fw) => h + u * s * L + f * fw;
            // the faulds: three lames below the waist, the lowest trimmed
            for (int i = 2; i >= 0; i--)
            {
                float s0 = 0.36f - i * 0.2f, s1 = s0 - 0.24f, w0 = 0.16f + i * 0.015f, w1 = w0 + 0.03f;
                Quad(At(s0, -w0), At(s0, w0 + 0.01f), At(s1, w1 + 0.02f), At(s1, -w1), Arm, 0.1f + i * 0.25f);
                Seg(At(s0 - 0.03f, -w0 + 0.02f), At(s0 - 0.03f, w0 - 0.01f), Arm[0]);
                if (i == 2) TrimLine(At(s1 + 0.03f, -w1 + 0.02f), At(s1 + 0.03f, w1));
            }
            // the cuirass: athletic - deep at the chest, narrow at the waist
            var body = new[] { At(0.34f, -0.12f), At(0.75f, -0.15f), At(1.05f, -0.22f), At(1.28f, -0.19f), At(1.38f, -0.05f), At(1.36f, 0.09f), At(1.2f, 0.24f), At(0.98f, 0.27f), At(0.74f, 0.2f), At(0.52f, 0.12f), At(0.36f, 0.12f) };
            Poly(body, Arm, -0.1f);
            Seg(At(1.17f, 0.16f), At(0.98f, 0.21f), Arm[0]); Seg(At(0.98f, 0.21f), At(0.76f, 0.17f), Arm[0]);   // the keel, lit
            Seg(At(1.2f, 0f), At(0.9f, -0.02f), Arm[1]);
            // the plackart: a lower plate over the belly, riveted
            Seg(At(0.66f, -0.15f), At(0.64f, 0.17f), Arm[3]); Seg(At(0.62f, -0.15f), At(0.6f, 0.15f), Arm[1]);
            foreach (float fw in new[] { -0.09f, 0f, 0.09f }) Dot(At(0.57f, fw), Trim[0]);
            TrimLine(At(1.36f, -0.03f), At(1.33f, 0.07f)); TrimLine(At(1.33f, 0.07f), At(1.18f, 0.17f));   // the neck's edge
            Capsule(At(0.36f, -0.15f), At(0.36f, 0.15f), 0.03f, 0.03f, Trim, 0.3f);   // the belt
            Dot(At(0.36f, 0.05f), Trim[0]);
            Scuffs(At(0.5f, 0f), At(1.2f, 0f), 0.15f, 31);
            { var m = At(0.85f, 0.08f); Dot(m, Arm[3]); Dot(m + V(1f / U, 0f), Arm[3]); Dot(m + V(1f / U, 1f / U), Arm[0]); }   // battered
            if (ribs)
            {
                // the last stand: the plate split, bone beneath
                Quad(At(1.15f, 0.12f), At(1.12f, -0.06f), At(0.72f, -0.08f), At(0.7f, 0.16f), Dark, k: 2);
                for (int i = 0; i < 4; i++) Capsule(At(1.08f - i * 0.12f, -0.05f), At(1.04f - i * 0.12f, 0.13f), 0.016f, 0.013f, Bone, -0.3f);
            }
            // the gorget, in two lames
            for (int i = 1; i >= 0; i--) { var g0 = At(1.42f + i * 0.1f, 0f); Ellipse(g0.x, g0.y, 0.13f - i * 0.02f, 0.05f, Mathf.Atan2(f.y, f.x), Arm, 0.3f - i * 0.3f); }
            // the fur on the back shoulder
            var mm = p.ShB + V(0.02f, 0.06f);
            for (int i = 0; i < 9; i++)
            {
                float a = 0.7f + i * 0.32f, l = 0.17f + Hash(i, 5, 2) * 0.08f;
                var b0 = V(mm.x + Mathf.Cos(a) * 0.1f, mm.y + Mathf.Sin(a) * 0.07f);
                Tri(V(b0.x - Mathf.Sin(a) * 0.05f, b0.y + Mathf.Cos(a) * 0.05f), V(b0.x + Mathf.Sin(a) * 0.05f, b0.y - Mathf.Cos(a) * 0.05f), V(mm.x + Mathf.Cos(a) * l * 1.4f, mm.y + Mathf.Sin(a) * l), Fur, k: i % 2 == 1 ? 2 : 1);
            }
            Ellipse(mm.x, mm.y, 0.17f, 0.11f, -0.15f, Fur, 0.3f, fur: 1.4f);
        }

        static void Pauldron(Vector2 sh)
        {
            foreach (var (dx, dy, l, a) in new[] { (-0.06f, 0.08f, 0.2f, 2f), (0.04f, 0.1f, 0.16f, 1.6f) })
            { var b = sh + V(dx, dy); Tri(b + V(-0.03f, 0f), b + V(0.03f, 0f), b + V(Mathf.Cos(a), Mathf.Sin(a)) * l, Arm, -0.4f); }
            // three lames down the shoulder, the top one largest and over the rest
            for (int i = 2; i >= 0; i--)
            {
                float cy = sh.y - i * 0.065f, rx = 0.19f - i * 0.024f, ry = 0.125f - i * 0.013f;
                Ellipse(sh.x + 0.01f * i, cy, rx, ry, 0.2f, Arm, -0.25f + i * 0.2f);
                var a0 = V(sh.x - rx * 0.8f + 0.01f * i, cy - ry * 0.55f); var a1 = V(sh.x + rx * 0.85f + 0.01f * i, cy - ry * 0.25f);
                if (i == 2) TrimLine(a0, a1); else Seg(a0, a1, Arm[3]);
            }
            Seg(sh + V(-0.09f, 0.06f), sh + V(0.08f, 0.09f), Arm[0]);
            Dot(sh + V(0.02f, 0.01f), Trim[0]);
            Scuffs(sh + V(-0.1f, 0f), sh + V(0.1f, 0f), 0.06f, 77);
        }

        // ------------------------------------------------------------------ finishing: the rim, the outline, the light

        static void Rim()
        {
            for (int y = 1; y < FH - 1; y++)
                for (int x = 1; x < FW - 1; x++)
                {
                    int i = y * FW + x; if (_filled[i] != 1) continue;
                    if (_filled[i + 1] == 0 || _filled[i + FW] == 0) _px[i] = Color32.Lerp(_px[i], RimC, 0.28f);
                }
        }

        static void Outline()
        {
            for (int y = 1; y < FH - 1; y++)
                for (int x = 1; x < FW - 1; x++)
                {
                    int i = y * FW + x; if (_filled[i] != 0) continue;
                    if (_filled[i - 1] == 1 || _filled[i + 1] == 1 || _filled[i - FW] == 1 || _filled[i + FW] == 1) { _px[i] = Out; _filled[i] = 3; }
                }
        }

        /// <summary>A soft light round the blade, the slit, the trim and the flame, laid into the empty texels.</summary>
        static void Halo()
        {
            Array.Clear(_halo, 0, _halo.Length);
            Array.Clear(_haloF, 0, _haloF.Length);
            for (int y = 13; y < FH - 13; y += 2)
                for (int x = 13; x < FW - 13; x += 2)
                {
                    byte g = _glow[y * FW + x];
                    if (g == 0) continue;
                    for (int dy = -12; dy <= 12; dy++)
                        for (int dx = -12; dx <= 12; dx++)
                        {
                            float d = Mathf.Sqrt(dx * dx + dy * dy); if (d > 12f || d < 1f) continue;
                            int j = (y + dy) * FW + x + dx;
                            if (_filled[j] != 0) continue;
                            float a = 0.35f * (1f - d / 12f);
                            if (a > _halo[j]) { _halo[j] = a; _haloF[j] = g; }
                        }
                }
            for (int i = 0; i < _halo.Length; i++)
            {
                float a = _halo[i]; if (a <= 0f || _filled[i] != 0) continue;
                var c = _haloF[i] == 2 ? Flame[1] : Glow[1];
                _px[i] = new Color32(c.r, c.g, c.b, (byte)(255 * a));
            }
        }

        // ------------------------------------------------------------------ paint

        /// <summary>
        /// Paint one moment. <paramref name="mask"/> the broken parts (1 spear, 2 shield, 4 helmet); <paramref name="held"/>
        /// the shield in hand (false while it flies); <paramref name="spearIn"/> the spear in hand (false while the javelin
        /// is out). The sprite is cropped to what was drawn, its pivot at the feet.
        /// </summary>
        public static Sprite Paint(DarwinPose pose, int mask, bool held, bool spearIn)
        {
            _px ??= new Color32[FW * FH];
            _filled ??= new byte[FW * FH];
            _glow ??= new byte[FW * FH];
            _halo ??= new float[FW * FH];
            _haloF ??= new byte[FW * FH];
            Array.Clear(_px, 0, _px.Length); Array.Clear(_filled, 0, _filled.Length); Array.Clear(_glow, 0, _glow.Length);

            bool spear = (mask & 1) == 0, shield = (mask & 2) == 0 && held && pose.HasShield, helm = (mask & 4) == 0;
            var p = pose;
            p.ShF += V(0.05f, 0.01f); p.ShB += V(-0.05f, 0.01f);   // broad shoulders (look 4)

            CapeOf(p);
            if (helm) PlumeOf(p.Head, p.Cape);
            Leg(p.Hip + V(-0.08f, 0f), p.KneeB, p.FootB);
            ArmOf(p.ShB, p.ElbowB, p.HandB, true);
            Leg(p.Hip + V(0.08f, 0f), p.KneeF, p.FootF);
            Torso(p, mask == 7);
            if (helm) Helm(p.Head); else Skull(p.Head);
            if (spear && spearIn) { Spear(p, p.HandB); Ellipse(p.HandB, 0.075f, 0.07f, 0f, Arm, -0.2f); }
            ArmOf(p.ShF, p.ElbowF, p.HandF, !shield || p.FistF);
            if (shield) Shield(p);
            Pauldron(p.ShF);
            Rim();
            Outline();
            Halo();

            return Crop(V(0f, 0f), true);
        }

        /// <summary>A piece on its own (the flying shield, the javelin, the broken bits): centred, no outline rim.</summary>
        public static Sprite PaintPiece(bool spear)
        {
            _px ??= new Color32[FW * FH]; _filled ??= new byte[FW * FH]; _glow ??= new byte[FW * FH]; _halo ??= new float[FW * FH]; _haloF ??= new byte[FW * FH];
            Array.Clear(_px, 0, _px.Length); Array.Clear(_filled, 0, _filled.Length); Array.Clear(_glow, 0, _glow.Length);
            var c = V(0f, 2f);
            var pose = new DarwinPose { SpearA = 0f, SpearAt = 0.5f, ShieldC = c, ShieldTilt = 0f, ShieldS = 1f, HasShield = true, HandB = c };
            if (spear) Spear(pose, c); else Shield(pose);
            Rim(); Outline(); Halo();
            return Crop(c, false);
        }

        /// <summary>Crop the buffer to what was drawn; the pivot at <paramref name="pivotUnits"/> (the feet for a pose).</summary>
        static Sprite Crop(Vector2 pivotUnits, bool keepFeet)
        {
            int minx = FW, maxx = -1, miny = FH, maxy = -1;
            for (int y = 0; y < FH; y++)
                for (int x = 0; x < FW; x++)
                    if (_px[y * FW + x].a > 0) { if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y; }
            if (maxx < 0) { minx = 0; maxx = 1; miny = 0; maxy = 1; }
            var pv = P(pivotUnits);
            if (keepFeet) maxy = Mathf.Max(maxy, Mathf.RoundToInt(pv.y) + 1);
            int w = maxx - minx + 1, h = maxy - miny + 1;
            var outPx = new Color32[w * h];
            for (int y = miny; y <= maxy; y++)
                for (int x = minx; x <= maxx; x++)
                    outPx[(maxy - y) * w + (x - minx)] = _px[y * FW + x];   // turned over: the buffer is y down
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(outPx); tex.Apply();
            var pivot = new Vector2((pv.x - minx) / w, (maxy - pv.y) / h);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, T.Ppu, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
