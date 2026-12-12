using System;
using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.Icarus;

namespace Convergence.Bosses
{
    /// <summary>
    /// Icarus's joints at one moment, in the redesign page's rig units (y up, the feet at 0, facing right), worked out
    /// from his <see cref="IcarusLook"/> the way the old figure did (the same grip pivot and reach, so the fight's arcs
    /// and the star's place are unchanged).
    /// </summary>
    public struct IcarusJoints
    {
        public Vector2 Pelvis, S, Head, HipL, HipR, KneeL, KneeR, FootL, FootR, ShL, ShR, ElL, ElR, HandL, HandR, Grip, D;
        public float WingLift;
        /// <summary>The wing swept across his front (the fan parry): it draws over the body.</summary>
        public bool WingFront;

        /// <summary>The old rig's units to these (its shoulder line at 36.5, here 1.74).</summary>
        public const float K = 0.0477f;
        public const float Upper = 0.315f, Fore = 0.315f, Thigh = 0.53f, Shin = 0.47f;
        public static readonly Vector2 S0 = new(0f, 1.74f);

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public static IcarusJoints From(IcarusLook o)
        {
            float fan = o.Fan;
            float fanW = fan > 0f ? Mathf.Clamp01(fan * 4f) * Mathf.Clamp01((1f - fan) * 4f + 0.001f) : 0f;
            float aim = fan > 0f ? Mathf.Lerp(o.Aim, Mathf.Lerp(1.1f, -2.3f, Smooth(fan)), fanW) : o.Aim;
            float upS = Mathf.Max(Mathf.Clamp01(o.Raise), fanW * Mathf.Clamp01(fan * 1.6f));
            var j = new IcarusJoints();
            float lean = o.Lean * K, cr = o.Crouch * K;
            j.Pelvis = new Vector2(lean * 0.35f, 1.05f - cr);
            j.S = new Vector2(lean, 1.74f - cr * 1.1f);
            j.Head = j.S + new Vector2(0.3f * K, 0.3f);
            j.HipL = j.Pelvis + new Vector2(-0.096f, 0f); j.HipR = j.Pelvis + new Vector2(0.096f, 0f);
            j.FootL = new Vector2(-0.27f, 0f); j.FootR = new Vector2(0.27f + o.Stride * 2.5f * K, 0f);
            var ankL = j.FootL + Vector2.up * 0.1f; var ankR = j.FootR + Vector2.up * 0.1f;
            j.KneeL = Ik(j.HipL, ref ankL, Thigh, Shin, (a, b) => a.x < b.x);
            j.KneeR = Ik(j.HipR, ref ankR, Thigh, Shin, (a, b) => a.x > b.x);
            j.FootL = ankL - Vector2.up * 0.1f; j.FootR = ankR - Vector2.up * 0.1f;
            j.ShL = j.S + new Vector2(-0.35f, 0f); j.ShR = j.S + new Vector2(0.35f, 0f);
            j.D = new Vector2(Mathf.Cos(aim), -Mathf.Sin(aim));
            var piv = j.S + new Vector2(Mathf.Lerp(1.5f, 0.5f, upS) * K, -Mathf.Lerp(3.5f, -6.5f, upS) * K);
            j.Grip = piv + j.D * Mathf.Lerp(7.8f, 3.5f, upS) * K;
            j.HandR = j.Grip; j.HandL = j.Grip - j.D * 2.8f * K;
            bool up = upS > 0.4f;
            j.ElR = Ik(j.ShR, ref j.HandR, Upper, Fore, up ? (a, b) => a.y + 0.6f * a.x > b.y + 0.6f * b.x : (a, b) => a.y < b.y);
            j.ElL = Ik(j.ShL, ref j.HandL, Upper, Fore, up ? (a, b) => a.y - 0.6f * a.x > b.y - 0.6f * b.x : (a, b) => a.y < b.y);
            j.WingLift = 0.55f * Mathf.Max(upS, fan > 0f ? Mathf.Clamp01(fan * 3f) : 0f);
            j.WingFront = fan > 0.05f;
            return j;
        }

        /// <summary>Two-bone IK: the joint for a limb from a toward b (pulled in to its reach); <paramref name="pick"/> chooses the side.</summary>
        public static Vector2 Ik(Vector2 a, ref Vector2 b, float l1, float l2, Func<Vector2, Vector2, bool> pick)
        {
            var d = b - a; float len = d.magnitude, reach = l1 + l2 - 0.002f;
            if (len > reach) { b = a + d / len * reach; d = b - a; len = reach; }
            len = Mathf.Max(len, Mathf.Abs(l1 - l2) + 0.002f);
            float ca = (l1 * l1 + len * len - l2 * l2) / (2f * l1 * len), bas = Mathf.Atan2(d.y, d.x), off = Mathf.Acos(Mathf.Clamp(ca, -1f, 1f));
            var e1 = a + new Vector2(Mathf.Cos(bas + off), Mathf.Sin(bas + off)) * l1;
            var e2 = a + new Vector2(Mathf.Cos(bas - off), Mathf.Sin(bas - off)) * l1;
            return pick(e1, e2) ? e1 : e2;
        }
    }

    /// <summary>
    /// Icarus drawn - THE REDESIGN as signed off (2026-12-06, BOSSES.md "Icarus"): the Fallen Sun's scorched plate (a warm
    /// sheen, ember-lit cracks), singed and holed navy cloth; the Duellist's tall helm with its high sweeping plume, the scar a
    /// clean gouge (no burn, no crown); the Bastion's pauldron, four plates and twin spikes; the EAGLE wing - broad steel
    /// feathers in clear tiers, the long ones fanning from behind his back and splitting into dark fingers, the rest curling
    /// over the shoulder to cover the left arm - and the dying-star blade. A port of the redesign page's painter at THE
    /// PLAYER'S DENSITY, with volume.
    ///
    /// Painted in PIECES, each once into a cached sprite whose pivot is its joint (<see cref="IcarusRig"/> places and turns
    /// them each frame): a whole repaint at this density is tens of milliseconds. <see cref="Whole"/> paints the full figure
    /// in one picture, in steps, for the melt.
    /// </summary>
    public static class IcarusPainter
    {
        public const int FW = 720, FH = 640;
        const float U = T.RigTexels;
        static float OX = FW * 0.5f, OY = FH * 0.5f;

        // ---- the palettes (the redesign's), light to dark ----
        static Color32 Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16), 255);
        static Color32[] Ramp(params string[] hs) { var r = new Color32[hs.Length]; for (int i = 0; i < hs.Length; i++) r[i] = Hex(hs[i]); return r; }
        static readonly Color32[] Plate = Ramp("9a8ea0", "564a5e", "2a2230", "100a10");
        static readonly Color32[] Navy = Ramp("5672a0", "34507c", "1e3052", "0c1830");
        static readonly Color32[] Feath = Ramp("ffffff", "c9d1dd", "7c8694", "3a4250");
        static readonly Color32[] FeathDk = Ramp("9aa2ae", "5e6674", "343a46", "181c24");
        static readonly Color32[] Steel = Ramp("ffffff", "cdd5e0", "8a94a4", "48505c");
        static readonly Color32[] StarR = Ramp("fff2d4", "ffb466", "f08a30", "a8400c");
        static readonly Color32[] BladeK = Ramp("3a3036", "1c161a", "0e0b0d", "050307");
        static readonly Color32[] Leather = Ramp("b8723e", "8a4e2a", "5e3218", "34190a");
        static readonly Color32[] EmberR = Ramp("fff2b0", "ffb040", "ff6020", "a02810");
        static readonly Color32[] Scale = Ramp("aab4c2", "6e7888", "40485a", "1e2230");
        static readonly Color32[] Gloss = Ramp("fff2d4", "ffd8a0", "c08060", "604040");
        static readonly Color32[] Slit = Ramp("100c10", "0a080a", "060406", "030203");
        static readonly Color32 Out = new(22, 14, 12, 255), RimC = new(150, 150, 205, 255), Black = new(5, 3, 7, 255);
        static bool Metal(Color32[] r) => r == Plate || r == Feath || r == FeathDk || r == Steel;

        // the signed-off build (the redesign's "mix" + the eagle)
        const float Waist = 0.17f, Chest = 0.29f, HipW = 0.16f, LegR = 0.092f, BladeL = 2.6f, BladeW = 0.062f, PlumeL = 1.45f, PlumeH = 0.42f, PlumeW = 0.08f;

        static Color32[] _px;
        static byte[] _filled, _glow;
        static float[] _halo;
        static byte[] _haloF;
        static int _glowOn, _x0, _x1, _y0, _y1;

        /// <summary>A buffer and where its drawing stands. The pieces share one; the whole figure (painted a step a frame,
        /// while the wing may be painted between its steps) has its own.</summary>
        sealed class Buf { public Color32[] Px; public byte[] Filled, Glow, HaloF; public float[] Halo; public int X0, X1, Y0, Y1; public float Ox, Oy; }
        static Buf _main, _whole, _cur;

        static void Use(bool whole)
        {
            _main ??= new Buf(); _whole ??= new Buf();
            var b = whole ? _whole : _main;
            if (_cur == b && _px != null) return;
            if (_cur != null) { _cur.Px = _px; _cur.Filled = _filled; _cur.Glow = _glow; _cur.Halo = _halo; _cur.HaloF = _haloF; _cur.X0 = _x0; _cur.X1 = _x1; _cur.Y0 = _y0; _cur.Y1 = _y1; _cur.Ox = OX; _cur.Oy = OY; }
            b.Px ??= new Color32[FW * FH]; b.Filled ??= new byte[FW * FH]; b.Glow ??= new byte[FW * FH]; b.Halo ??= new float[FW * FH]; b.HaloF ??= new byte[FW * FH];
            _px = b.Px; _filled = b.Filled; _glow = b.Glow; _halo = b.Halo; _haloF = b.HaloF; _x0 = b.X0; _x1 = b.X1; _y0 = b.Y0; _y1 = b.Y1; OX = b.Ox; OY = b.Oy;
            _cur = b;
        }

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

        // ------------------------------------------------------------------ tones

        static Color32 Fine(Color32[] r, float v)
        {
            v = Mathf.Clamp(Mathf.Round(Mathf.Clamp(v, 0f, 0.999f) * 12f) / 12f, 0f, 0.999f) * (r.Length - 1);
            int i = Mathf.FloorToInt(v); float f = v - i;
            return Color32.Lerp(r[i], r[Mathf.Min(r.Length - 1, i + 1)], f);
        }

        static Color32 Tone(Color32[] r, float val)
        {
            var c = Fine(r, val);
            if (Metal(r) && val < 0.1f) { float k = (0.1f - val) * 5f; return Color32.Lerp(c, new Color32(255, 255, 255, 255), k); }   // a glint
            return c;
        }

        static float ShadeVal(float nx, float ny, float bias) => 0.5f + nx * 0.32f - ny * 0.5f + bias * 0.25f;

        // ------------------------------------------------------------------ primitives (the page's)

        static void Set(int x, int y, Color32 c)
        {
            if (x < 1 || y < 1 || x >= FW - 1 || y >= FH - 1) return;
            int i = y * FW + x;
            if (_glowOn > 0) _glow[i] = (byte)_glowOn;
            _px[i] = c; _filled[i] = 1;
            if (x < _x0) _x0 = x; if (x > _x1) _x1 = x; if (y < _y0) _y0 = y; if (y > _y1) _y1 = y;
        }

        static Vector2 P(Vector2 v) => new(OX + v.x * U, OY - v.y * U);
        static Vector2 V(float x, float y) => new(x, y);
        static Vector2 Perp(Vector2 v) => new(-v.y, v.x);

        static void Ellipse(Vector2 c0, float rx, float ry, float rot, Color32[] R, float bias = 0f)
        {
            var p = P(c0);
            float RX = rx * U, RY = ry * U, c = Mathf.Cos(rot), s = Mathf.Sin(rot), m = Mathf.Max(RX, RY) + 2;
            for (int y = Mathf.FloorToInt(p.y - m); y <= p.y + m; y++)
                for (int x = Mathf.FloorToInt(p.x - m); x <= p.x + m; x++)
                {
                    float dx = x - p.x, dy = p.y - y, u = (dx * c + dy * s) / RX, v = (-dx * s + dy * c) / RY;
                    float d = u * u + v * v;
                    if (d > 1f) continue;
                    Set(x, y, Tone(R, ShadeVal(u, v, bias) - (1f - Mathf.Min(1f, d)) * 0.08f));
                }
        }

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
                    Set(x, y, Tone(R, ShadeVal(dx / r, -dy / r, bias) - (1f - d / r) * 0.06f));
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
        static readonly Vector2[] _t3 = new Vector2[3], _t4 = new Vector2[4], _t5 = new Vector2[5];
        static void Tri(Vector2 a, Vector2 b, Vector2 c, Color32[] R, float bias = 0f, int k = -1) { _t3[0] = a; _t3[1] = b; _t3[2] = c; Poly(_t3, R, bias, k); }
        static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32[] R, float bias = 0f) { _t4[0] = a; _t4[1] = b; _t4[2] = c; _t4[3] = d; Poly(_t4, R, bias); }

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

        // ------------------------------------------------------------------ the parts (the redesign's figure())

        /// <summary>A limb in plate: a capsule lit down its middle, with lames, chevrons and ember-lit scorch as asked.</summary>
        static void LimbFace(Vector2 a, Vector2 b, float r0, float r1, Color32[] R, float[] lames = null, int chevrons = 0, bool scorch = false)
        {
            Capsule(a, b, r0, r1, R);
            var d = (b - a).normalized; var n = Perp(d); if (n.y - n.x < 0f) n = -n;
            Vector2 At(float t, float k) => Vector2.Lerp(a, b, t) + n * ((r0 + (r1 - r0) * t) * k);
            Seg(At(0.15f, 0.5f), At(0.85f, 0.5f), R[0]);
            if (lames != null) foreach (float t in lames) { Seg(At(t, 0.95f), At(t, -0.95f), R[3]); Seg(At(t + 0.04f, 0.9f), At(t + 0.04f, -0.9f), R[1]); }
            for (int i = 0; i < chevrons; i++)
            {
                float t = 0.25f + i * 0.22f; var m = Vector2.Lerp(a, b, t); float w = (r0 + (r1 - r0) * t) * 0.8f;
                Seg(m + V(-w, 0.04f), m + V(0f, -0.03f), R[3]); Seg(m + V(0f, -0.03f), m + V(w, 0.04f), R[3]);
                Seg(m + V(-w, 0.015f), m + V(0f, -0.055f), R[0]); Seg(m + V(0f, -0.055f), m + V(w, 0.015f), R[0]);
            }
            if (scorch)
                for (int i = 0; i < 3; i++)
                {
                    float t = 0.2f + Hash(i, Mathf.RoundToInt(a.x * 50f), 3) * 0.6f; var m = Vector2.Lerp(a, b, t);
                    _glowOn = 2; Dot(m, EmberR[2]); Dot(m + V(1f / U, 0f), EmberR[1]); _glowOn = 0;
                }
        }

        static void Cape(Vector2 shR)
        {
            var pts = new List<Vector2> { shR + V(-0.1f, 0.06f), shR + V(0.12f, 0.02f), V(shR.x + 0.38f, 1.2f) };
            for (int i = 0; i <= 10; i++) { float u = i / 10f; pts.Add(V(shR.x + 0.48f - u * 0.62f, 0.02f + ((i & 1) == 1 ? 0.12f + Hash(i, 2, 41) * 0.12f : 0f))); }
            pts.Add(V(shR.x - 0.18f, 1f));
            Poly(pts, Navy, 0.5f, -1, 0.74f);
            for (int i = 0; i < 9; i++) { _glowOn = 2; Dot(V(shR.x + 0.45f - i * 0.07f, 0.05f + Hash(i, 9, 4) * 0.12f), EmberR[i % 2 == 1 ? 1 : 2]); _glowOn = 0; }
        }

        static void Thigh(Vector2 hip, Vector2 knee) => LimbFace(hip, knee, LegR * 1.25f, LegR, Plate, null, 0, true);

        static void Shin(Vector2 knee, Vector2 ankle)
        {
            LimbFace(knee, ankle, LegR, LegR * 0.75f, Plate, null, 3, true);
            Ellipse(knee + V(0f, 0.02f), LegR * 1.05f, LegR * 0.95f, 0f, Plate, -0.4f);
            Quad(knee + V(-LegR * 1.2f, 0.02f), knee + V(0f, 0.1f), knee + V(LegR * 1.2f, 0.02f), knee + V(0f, -0.05f), Plate, 0.2f);   // the cop's fan
        }

        static void Sabaton(Vector2 foot)
        {
            Quad(V(foot.x - 0.09f, foot.y), V(foot.x + 0.09f, foot.y), V(foot.x + 0.06f, foot.y + 0.12f), V(foot.x - 0.06f, foot.y + 0.12f), Plate, 0.6f);
            Seg(V(foot.x - 0.07f, foot.y + 0.05f), V(foot.x + 0.07f, foot.y + 0.05f), Plate[3]);
        }

        /// <summary>Faulds, the long front plate, the chevron breastplate (nothing at the heart), the wing's strap, the gorget.</summary>
        static void Torso(Vector2 S, Vector2 shL)
        {
            float hipY = S.y - 0.69f, ox = S.x;
            for (int r = 2; r >= 0; r--)
            {
                float y = hipY + 0.08f - r * 0.1f, w = HipW + 0.07f + r * 0.02f;
                var p = new[] { V(ox - w, y + 0.05f), V(ox, y - 0.02f), V(ox + w, y + 0.05f), V(ox + w, y - 0.07f), V(ox, y - 0.14f), V(ox - w, y - 0.07f) };
                Poly(p, Plate, 0.1f + r * 0.25f);
                Seg(V(ox - w + 0.02f, y + 0.03f), V(ox, y - 0.035f), Plate[0]); Seg(V(ox, y - 0.035f), V(ox + w - 0.02f, y + 0.03f), Plate[1]);
            }
            _t5[0] = V(ox - 0.09f, hipY); _t5[1] = V(ox + 0.09f, hipY); _t5[2] = V(ox + 0.075f, hipY - 0.43f); _t5[3] = V(ox, hipY - 0.5f); _t5[4] = V(ox - 0.075f, hipY - 0.43f);
            Poly(_t5, Plate, 0.35f);
            Seg(V(ox, hipY - 0.02f), V(ox, hipY - 0.47f), Plate[0]);
            {
                float w = Chest, wa = Waist, top = S.y;
                _t5[0] = V(ox - w, top); _t5[1] = V(ox + w, top); _t5[2] = V(ox + wa + 0.03f, top - 0.54f); _t5[3] = V(ox, top - 0.62f); _t5[4] = V(ox - wa - 0.03f, top - 0.54f);
                Poly(_t5, Plate, -0.2f);
                foreach (float k in new[] { 0.62f, 0.86f })
                {
                    float y = top - k * 0.5f, xa = w * 0.85f - k * 0.08f;
                    Seg(V(ox - xa, y + 0.08f), V(ox, y - 0.02f), Plate[3]); Seg(V(ox, y - 0.02f), V(ox + xa, y + 0.08f), Plate[3]);
                    Seg(V(ox - xa, y + 0.06f), V(ox, y - 0.04f), Plate[0]); Seg(V(ox, y - 0.04f), V(ox + xa, y + 0.06f), Plate[1]);
                }
                _glowOn = 2; Seg(V(ox - 0.18f, top - 0.24f), V(ox - 0.1f, top - 0.36f), EmberR[2]); Seg(V(ox + 0.2f, top - 0.12f), V(ox + 0.14f, top - 0.22f), EmberR[3]); _glowOn = 0;
            }
            // the strap that holds the wing on: from behind the left shoulder across the chest to the right hip
            {
                var a = shL + V(0.02f, 0.02f); var b = V(ox + Waist + 0.05f, S.y - 0.52f);
                Capsule(a, b, 0.03f, 0.03f, Leather, -0.2f);
                Ellipse(Vector2.Lerp(a, b, 0.5f), 0.035f, 0.03f, 0f, Steel, -0.3f);
            }
            var g = new[] { V(-0.17f, 0f), V(-0.13f, 0.12f), V(-0.08f, 0.06f), V(-0.03f, 0.14f), V(0.03f, 0.14f), V(0.08f, 0.06f), V(0.13f, 0.12f), V(0.17f, 0f) };
            for (int i = 0; i < g.Length; i++) g[i] += S;
            Poly(g, Plate, -0.1f);
        }

        static void UpperL(Vector2 sh, Vector2 el) => LimbFace(sh, el, 0.085f, 0.075f, Plate, new[] { 0.35f, 0.6f }, 0, true);
        static void UpperR(Vector2 sh, Vector2 el) => LimbFace(sh, el, 0.085f, 0.075f, Plate, new[] { 0.4f }, 0, true);
        static void ForeR(Vector2 el, Vector2 hand) => LimbFace(el, hand, 0.075f, 0.062f, Plate);
        static void Elbow(Vector2 el) => Ellipse(el, 0.07f, 0.065f, 0f, Plate, -0.3f);

        /// <summary>The left forearm: overlapping steel scales to the hand.</summary>
        static void ForeL(Vector2 el, Vector2 hand)
        {
            Capsule(el, hand, 0.072f, 0.06f, Scale, 0.2f);
            var d = (hand - el).normalized; var n = Perp(d); float L = (hand - el).magnitude; int k = Mathf.Max(6, Mathf.RoundToInt(L / 0.035f));
            float rot = Mathf.Atan2(d.y, d.x);
            for (int i = 0; i < k; i++)
                for (int s = -1; s <= 1; s++)
                {
                    float t = (i + 0.5f) / k; var m = Vector2.Lerp(el, hand, t) + n * (s * 0.035f + ((i & 1) == 1 ? 0.017f : 0f));
                    Ellipse(m, 0.024f, 0.02f, rot, Scale, -0.1f + s * 0.2f);
                    Seg(m + d * 0.018f, m + d * 0.018f + n * 0.016f, Scale[3]);
                }
        }

        /// <summary>The shawl: a tall cowl round the neck to the chin; over the right shoulder in swags to a torn hem at the elbow.</summary>
        static void Shawl(Vector2 S, Vector2 shR, float hem)
        {
            float ox = S.x, top = S.y;
            Quad(V(ox - 0.15f, top + 0.04f), V(ox - 0.14f, top + 0.24f), V(ox + 0.14f, top + 0.24f), V(ox + 0.17f, top + 0.04f), Navy, -0.1f);
            foreach (float y in new[] { 0.1f, 0.16f }) Seg(V(ox - 0.13f, top + y), V(ox + 0.15f, top + y + 0.01f), Navy[3]);
            var pts = new List<Vector2> { V(ox + 0.02f, top + 0.12f), V(shR.x - 0.08f, top + 0.12f), V(shR.x + 0.1f, top - 0.02f), V(shR.x + 0.2f, top - 0.24f) };
            for (int i = 0; i <= 8; i++) { float u = i / 8f; pts.Add(V(shR.x + 0.22f - u * 0.4f, hem + ((i & 1) == 1 ? -0.06f - Hash(i, 4, 9) * 0.05f : 0.02f))); }
            pts.Add(V(ox + 0.05f, top - 0.14f));
            Poly(pts, Navy, 0.1f, -1, 0.8f);
            for (int k = 0; k < 4; k++)
            {
                float y = top + 0.04f - k * ((top + 0.04f - hem) / 4.2f);
                Seg(V(shR.x - 0.18f, y + 0.03f), V(shR.x + 0.2f, y - 0.02f), Navy[3]); Seg(V(shR.x - 0.18f, y + 0.015f), V(shR.x + 0.2f, y - 0.035f), Navy[0]);
            }
        }

        /// <summary>The Bastion's pauldron: four layered plates and twin spikes, high beside the helm.</summary>
        static void Pauldron(Vector2 shR)
        {
            for (int r = 3; r >= 0; r--)
            {
                var c = shR + V(0.05f + r * 0.025f, 0.08f - r * 0.07f); float rx = 0.17f - r * 0.012f, ry = 0.11f - r * 0.008f;
                Ellipse(c, rx, ry, -0.25f, Plate, -0.2f + r * 0.18f);
                Seg(V(c.x - rx * 0.8f, c.y - ry * 0.35f), V(c.x + rx * 0.85f, c.y - ry * 0.55f), r == 0 ? Plate[0] : Plate[3]);
                Dot(V(c.x + rx * 0.55f, c.y + ry * 0.2f), Steel[0]);
            }
            for (int s = 0; s < 2; s++) Tri(shR + V(0.04f + s * 0.09f, 0.14f), shR + V(0.12f + s * 0.09f, 0.12f), shR + V(0.2f + s * 0.1f, 0.42f - s * 0.08f), Plate, -0.4f);
        }

        /// <summary>The dying-star blade, from the grip along <paramref name="d"/>: a mechanical hilt, the black blade edged in
        /// the star's light, two steel rings. The star itself is <see cref="StarOf"/>.</summary>
        static void BladeOf(Vector2 hilt, Vector2 d)
        {
            var n = Perp(d);
            Vector2 A(float u) => hilt + d * u;
            Capsule(A(-0.42f), A(0.02f), 0.03f, 0.03f, Leather);
            for (int k = 0; k < 6; k++) { var m = A(-0.38f + k * 0.07f); Seg(m + n * 0.03f, m - n * 0.03f, Steel[2]); }
            Ellipse(A(-0.46f), 0.045f, 0.045f, 0f, Steel, -0.3f);
            Ellipse(A(0.08f), 0.06f, 0.06f, 0f, Steel, -0.2f);
            float L = BladeL, w = BladeW; var b0 = A(0.3f);
            _glowOn = 1;
            _t5[0] = b0 + n * (w + 0.02f); _t5[1] = A(L * 0.85f) + n * (w * 0.8f + 0.02f); _t5[2] = A(L + 0.02f); _t5[3] = A(L * 0.85f) - n * (w * 0.8f + 0.02f); _t5[4] = b0 - n * (w + 0.02f);
            Poly(_t5, StarR, 0f, 1);
            _glowOn = 0;
            _t5[0] = b0 + n * w; _t5[1] = A(L * 0.85f) + n * (w * 0.8f); _t5[2] = A(L - 0.04f); _t5[3] = A(L * 0.85f) - n * (w * 0.8f); _t5[4] = b0 - n * w;
            Poly(_t5, BladeK, -0.4f);
            Seg(A(0.34f), A(L * 0.9f), BladeK[0]);
            foreach (float u in new[] { 0.48f, 0.6f }) { var m = A(u); Capsule(m + n * 0.1f, m - n * 0.1f, 0.025f, 0.025f, Steel, -0.2f); }
        }

        /// <summary>The star at the guard: two flares, a burning rim, the black sphere with a crescent of its own light;
        /// or, while the star is up (the well), the empty socket, still warm.</summary>
        static void StarOf(Vector2 hilt, Vector2 d, bool gone)
        {
            var n = Perp(d); var s0 = hilt + d * 0.2f; const float sr = 0.11f;
            if (gone) { Ellipse(s0, sr * 0.55f, sr * 0.55f, 0f, StarR, 0.9f); return; }
            _glowOn = 1;
            for (int s = -1; s <= 1; s += 2) Tri(s0 + n * (s * 0.06f), s0 + n * (s * 0.34f) + d * 0.04f, s0 + d * 0.05f, StarR, 0f, 2);
            Ellipse(s0, sr + 0.03f, sr + 0.03f, 0f, StarR, -0.6f);
            _glowOn = 0;
            Ellipse(s0, sr, sr, 0f, BladeK, 0.6f);
            Ellipse(s0 + V(-sr * 0.35f, sr * 0.35f), sr * 0.22f, sr * 0.14f, -0.7f, Gloss, -1f);
        }

        static void Gauntlet(Vector2 at, bool left) { if (left) Ellipse(at, 0.066f, 0.06f, 0f, Scale, 0f); else Ellipse(at, 0.07f, 0.065f, 0f, Plate, -0.3f); }

        /// <summary>The Duellist's tall helm: a T visor, breathing holes, the scar a clean gouge over his left eye; the plume
        /// one navy mass rising off the crown and sweeping far back.</summary>
        static void Helm(Vector2 H)
        {
            const float tall = 1.12f;
            Ellipse(H + V(0f, 0.02f), 0.17f, 0.21f * tall, 0f, Plate, -0.3f);
            Tri(H + V(-0.16f, -0.05f), H + V(0f, -0.25f * tall), H + V(0.16f, -0.05f), Plate, 0.2f);
            Capsule(H + V(-0.15f, 0.07f), H + V(0.15f, 0.07f), 0.02f, 0.02f, Plate, -0.8f);
            Capsule(H + V(-0.15f, 0.03f), H + V(0.15f, 0.03f), 0.022f, 0.022f, Slit);
            Capsule(H + V(0f, 0.02f), H + V(0f, -0.18f), 0.018f, 0.014f, Slit);
            Seg(H + V(-0.15f, 0.003f), H + V(-0.03f, 0.003f), Plate[0]); Seg(H + V(0.03f, 0.003f), H + V(0.15f, 0.003f), Plate[1]);
            for (int k = 0; k < 3; k++) for (int s = -1; s <= 1; s += 2) Dot(H + V(s * 0.07f, -0.06f - k * 0.04f), Black);
            Seg(H + V(0.06f, 0.17f), H + V(0.13f, -0.06f), Plate[3]); Seg(H + V(0.07f, 0.17f), H + V(0.14f, -0.06f), Steel[1]);
            // the plume
            const int N = 30;
            var c = new Vector4[N + 1];
            float x = H.x + 0.02f, y = H.y + 0.19f, a = Mathf.PI / 2f + 0.1f;
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N; c[i] = new Vector4(x, y, t, a);
                a += (t < 0.35f ? 0.05f : 0.11f) * (PlumeH / 0.36f); x += Mathf.Cos(a) * PlumeL / N; y += Mathf.Sin(a) * PlumeL / N;
            }
            float WAt(float t) => (PlumeW * 0.55f + Mathf.Sin(Mathf.Min(1f, t * 1.6f) * Mathf.PI / 2f) * PlumeW * 0.6f) * Mathf.Pow(1f - t, 0.8f) + 0.008f;
            Vector2 Edge(int i, float k) { var q = c[i]; var nn = new Vector2(-Mathf.Sin(q.w), Mathf.Cos(q.w)); return new Vector2(q.x, q.y) + nn * (WAt(q.z) * k); }
            var outl = new List<Vector2>(2 * N + 2);
            for (int i = 0; i <= N; i++) outl.Add(Edge(i, 1f));
            for (int i = N; i >= 0; i--) outl.Add(Edge(i, -1f));
            Poly(outl, Navy, 0.1f);
            var streaks = new[] { (0.62f, Navy[0], 0.05f, 0.75f), (0.15f, Navy[1], 0.1f, 0.85f), (-0.45f, Navy[3], 0.1f, 0.9f) };
            foreach (var (k, col, from, to) in streaks)
                for (int i = 0; i < N; i++) { float t = c[i].z; if (t < from || t > to) continue; Seg(Edge(i, k), Edge(i + 1, k), col); }
        }

        // ---- the eagle wing: broad feathers in clear tiers; the long flight feathers behind his back, fingered, dark at the
        // ends; rounded coverts over the arm, small scales at the frame ----
        struct Tier { public bool Back; public int N; public float L, Taper, W, Spread; public int Shape; public bool Dark; }
        static readonly Tier[] Eagle =
        {
            new() { Back = true, N = 9, L = 1.34f, Taper = 0.28f, W = 0.1f, Shape = 1, Spread = 1.12f, Dark = true },
            new() { Back = false, N = 7, L = 0.6f, Taper = 0.3f, W = 0.125f, Shape = 0, Spread = 1.05f },
            new() { Back = false, N = 8, L = 0.32f, Taper = 0.25f, W = 0.1f, Shape = 0, Spread = 0.95f },
            new() { Back = false, N = 9, L = 0.15f, Taper = 0.2f, W = 0.068f, Shape = 0, Spread = 0.85f },
        };
        static readonly float[][] Round = { new[] { 0f, 0.4f }, new[] { 0.22f, 1f }, new[] { 0.7f, 1f }, new[] { 0.88f, 0.78f }, new[] { 0.97f, 0.42f }, new[] { 1f, 0f }, new[] { 0.97f, -0.42f }, new[] { 0.88f, -0.78f }, new[] { 0.7f, -1f }, new[] { 0.22f, -1f }, new[] { 0f, -0.4f } };
        static readonly float[][] Finger = { new[] { 0f, 0.4f }, new[] { 0.28f, 1f }, new[] { 0.55f, 0.95f }, new[] { 0.66f, 0.55f }, new[] { 0.93f, 0.42f }, new[] { 1f, 0f }, new[] { 0.93f, -0.42f }, new[] { 0.66f, -0.55f }, new[] { 0.55f, -0.95f }, new[] { 0.28f, -1f }, new[] { 0f, -0.4f } };
        static readonly float[][] DarkTip = { new[] { 0.68f, 0.53f }, new[] { 0.93f, 0.42f }, new[] { 1f, 0f }, new[] { 0.93f, -0.42f }, new[] { 0.68f, -0.53f } };
        static readonly List<Vector2> _fp = new();

        static void Feather(Vector2 b, Vector2 dir, float L, float w, int shape, float bias, bool dark)
        {
            var n = Perp(dir);
            Vector2 Pt(float t, float k) => b + dir * (L * t) + n * (w * k);
            _fp.Clear(); foreach (var q in shape == 1 ? Finger : Round) _fp.Add(Pt(q[0], q[1]));
            Poly(_fp, Feath, bias);
            if (dark) { _fp.Clear(); foreach (var q in DarkTip) _fp.Add(Pt(q[0], q[1])); Poly(_fp, FeathDk, bias + 0.1f); }
            Seg(Pt(0.06f, 0f), Pt(shape == 0 ? 0.85f : 0.92f, 0f), Feath[2]);                // the shaft
            if (L > 0.2f) { Seg(Pt(0.25f, 0.8f), Pt(0.7f, 0.8f), L > 0.5f ? Feath[0] : Feath[1]); Seg(Pt(0.3f, -0.78f), Pt(0.85f, -0.7f), Feath[2]); }   // one lit edge, one shaded
        }

        /// <summary>One layer of the wing on the left arm from <paramref name="sh"/> to <paramref name="el"/>: the long feathers
        /// behind his back (<paramref name="back"/>), or the coverts over the arm on their frame.</summary>
        static void Wing(Vector2 sh, Vector2 el, float lift, bool back)
        {
            var ud = (el - sh).normalized;
            Vector2[] spine = back
                ? new[] { sh + V(0.14f, 0.18f + lift * 0.25f), sh, el, el + ud * 0.08f }
                : new[] { sh + V(0.05f, 0.1f + lift * 0.08f), sh + V(-0.08f, 0.03f), el, el + ud * 0.14f };
            var segs = new float[3]; var tot = new float[4];
            for (int i = 0; i < 3; i++) { segs[i] = (spine[i + 1] - spine[i]).magnitude; tot[i + 1] = tot[i] + segs[i]; }
            Vector2 Along(float u)
            {
                float d = u * tot[3];
                for (int i = 0; i < 3; i++) if (d <= tot[i + 1] || i == 2) return Vector2.Lerp(spine[i], spine[i + 1], segs[i] > 0f ? Mathf.Clamp01((d - tot[i]) / segs[i]) : 0f);
                return spine[3];
            }
            for (int ti = 0; ti < Eagle.Length; ti++)
            {
                var tr = Eagle[ti]; if (tr.Back != back) continue;
                for (int i = tr.N - 1; i >= 0; i--)
                {
                    float u = tr.N > 1 ? i / (float)(tr.N - 1) : 0f; var b = Along(u);
                    float ang = -Mathf.PI / 2f - u * (tr.Spread + lift * 0.4f) - (back ? 0.12f + u * 0.12f : 0f);
                    var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    float L = tr.L * (1f - tr.Taper * u) * (1f + lift * 0.12f);
                    bool broken = back && Hash(i, ti, 77) < 0.2f;
                    if (broken) L *= 0.62f + Hash(i, 3, 1) * 0.15f;
                    Feather(b, dir, L, tr.W, tr.Shape, -0.25f + ti * 0.28f + (i & 1) * 0.12f, tr.Dark && !broken);
                    if (broken) { _glowOn = 2; var tip = b + dir * L; for (int k = 0; k < 3; k++) Dot(tip - dir * (k * 0.012f), EmberR[k]); _glowOn = 0; }
                }
            }
            if (!back) for (int i = 0; i < 3; i++) Capsule(spine[i], spine[i + 1], 0.028f, 0.025f, Scale, 0.1f);
        }

        // ------------------------------------------------------------------ finishing: the rim, the outline, the light

        static void Rim()
        {
            for (int y = _y0; y <= _y1; y++)
                for (int x = _x0; x <= _x1; x++)
                {
                    int i = y * FW + x; if (_filled[i] != 1) continue;
                    if (_filled[i + 1] == 0 || _filled[i + FW] == 0) _px[i] = Color32.Lerp(_px[i], RimC, 0.28f);
                }
        }

        static void Outline()
        {
            int x0 = Mathf.Max(1, _x0 - 1), x1 = Mathf.Min(FW - 2, _x1 + 1), y0 = Mathf.Max(1, _y0 - 1), y1 = Mathf.Min(FH - 2, _y1 + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * FW + x; if (_filled[i] != 0) continue;
                    if (_filled[i - 1] == 1 || _filled[i + 1] == 1 || _filled[i - FW] == 1 || _filled[i + FW] == 1) { _px[i] = Out; _filled[i] = 3; }
                }
            _x0 = x0; _x1 = x1; _y0 = y0; _y1 = y1;
        }

        /// <summary>A soft light round the blade's edge, the star and the embers, laid into the empty texels.</summary>
        static void Halo()
        {
            const int R = 12;
            int x0 = Mathf.Max(R + 1, _x0), x1 = Mathf.Min(FW - R - 2, _x1), y0 = Mathf.Max(R + 1, _y0), y1 = Mathf.Min(FH - R - 2, _y1);
            bool any = false;
            for (int y = y0 - (y0 & 1); y <= y1; y += 2)
                for (int x = x0 - (x0 & 1); x <= x1; x += 2)
                {
                    byte g = _glow[y * FW + x]; if (g == 0) continue;
                    if (!any) { Array.Clear(_halo, 0, _halo.Length); any = true; }
                    for (int dy = -R; dy <= R; dy++)
                        for (int dx = -R; dx <= R; dx++)
                        {
                            float d = Mathf.Sqrt(dx * dx + dy * dy); if (d > R || d < 1f) continue;
                            int j = (y + dy) * FW + x + dx; if (_filled[j] != 0) continue;
                            float a = 0.3f * (1f - d / R); if (a > _halo[j]) { _halo[j] = a; _haloF[j] = g; }
                        }
                }
            if (!any) return;
            int hx0 = Mathf.Max(0, _x0 - R), hx1 = Mathf.Min(FW - 1, _x1 + R), hy0 = Mathf.Max(0, _y0 - R), hy1 = Mathf.Min(FH - 1, _y1 + R);
            for (int y = hy0; y <= hy1; y++)
                for (int x = hx0; x <= hx1; x++)
                {
                    int i = y * FW + x; float a = _halo[i]; if (a <= 0f || _filled[i] != 0) continue;
                    var c = _haloF[i] == 2 ? EmberR[1] : StarR[1];
                    _px[i] = new Color32(c.r, c.g, c.b, (byte)(255 * a)); _filled[i] = 4;
                }
            _x0 = hx0; _x1 = hx1; _y0 = hy0; _y1 = hy1;
        }

        // ------------------------------------------------------------------ the buffer

        static void Begin(Vector2 originUnits)
        {
            if (_cur == null || _px == null) Use(false);
            Array.Clear(_px, 0, _px.Length); Array.Clear(_filled, 0, _filled.Length); Array.Clear(_glow, 0, _glow.Length);
            OX = FW * 0.5f - originUnits.x * U; OY = FH * 0.5f + originUnits.y * U;
            _x0 = FW; _x1 = -1; _y0 = FH; _y1 = -1; _glowOn = 0;
        }

        static void Finish() { if (_x1 < 0) return; Rim(); Outline(); Halo(); }

        /// <summary>Crop the buffer to what was drawn, the pivot at <paramref name="pivotUnits"/>; <paramref name="mask"/> gives
        /// its solid texels in plain white instead (the wing's glint and heat, tinted by the renderer).</summary>
        static Sprite Crop(Vector2 pivotUnits, bool mask = false)
        {
            int minx = Mathf.Max(0, _x0), maxx = Mathf.Min(FW - 1, _x1), miny = Mathf.Max(0, _y0), maxy = Mathf.Min(FH - 1, _y1);
            if (maxx < minx) { minx = FW / 2; maxx = minx + 1; miny = FH / 2; maxy = miny + 1; }
            var pv = P(pivotUnits);
            int w = maxx - minx + 1, h = maxy - miny + 1;
            var outPx = new Color32[w * h];
            for (int y = miny; y <= maxy; y++)
                for (int x = minx; x <= maxx; x++)
                {
                    int i = y * FW + x;
                    outPx[(maxy - y) * w + (x - minx)] = mask ? (_filled[i] == 1 ? new Color32(255, 255, 255, 255) : default) : _px[i];   // turned over: the buffer is y down
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(outPx); tex.Apply(false, true);
            var pivot = new Vector2((pv.x - minx) / w, (maxy - pv.y) / h);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, U, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // ------------------------------------------------------------------ the pieces

        /// <summary>His pieces. A limb is painted pointing straight down from its joint (the pivot) and turned into place.</summary>
        public enum Piece { Cape, ThighL, ShinL, FootL, ThighR, ShinR, FootR, Torso, UpperL, ForeL, ElbowL, UpperR, ForeR, ElbowR, Shawl, Pauldron, Blade, Star, Socket, HandR, HandL, Helm, Count }

        /// <summary>Where each piece's pivot sits in the guard (rig units), for the pieces placed by the body rather than a joint.</summary>
        public static readonly Vector2 ShR0 = IcarusJoints.S0 + V(0.35f, 0f), ShL0 = IcarusJoints.S0 + V(-0.35f, 0f), Head0 = IcarusJoints.S0 + V(0.3f * IcarusJoints.K, 0.3f);

        public static Sprite PaintPiece(Piece p)
        {
            Use(false);
            var down = V(0f, -1f); var o = Vector2.zero;
            switch (p)
            {
                case Piece.Cape: Begin(V(0.35f, 1f)); Cape(ShR0); Finish(); return Crop(ShR0);
                case Piece.ThighL: case Piece.ThighR: Begin(V(0f, -0.25f)); Thigh(o, down * IcarusJoints.Thigh); break;
                case Piece.ShinL: case Piece.ShinR: Begin(V(0f, -0.22f)); Shin(o, down * IcarusJoints.Shin); break;
                case Piece.FootL: case Piece.FootR: Begin(o); Sabaton(o); break;
                case Piece.Torso: Begin(V(0f, 1.3f)); Torso(IcarusJoints.S0, ShL0); Finish(); return Crop(IcarusJoints.S0);
                case Piece.UpperL: Begin(V(0f, -0.15f)); UpperL(o, down * IcarusJoints.Upper); break;
                case Piece.UpperR: Begin(V(0f, -0.15f)); UpperR(o, down * IcarusJoints.Upper); break;
                case Piece.ForeL: Begin(V(0f, -0.15f)); ForeL(o, down * IcarusJoints.Fore); break;
                case Piece.ForeR: Begin(V(0f, -0.15f)); ForeR(o, down * IcarusJoints.Fore); break;
                case Piece.ElbowL: case Piece.ElbowR: Begin(o); Elbow(o); break;
                case Piece.Shawl:
                {
                    var g = IcarusJoints.From(new IcarusLook { Dir = 1, Aim = 0.75f });
                    Begin(V(0.2f, 1.6f)); Shawl(IcarusJoints.S0, ShR0, g.ElR.y - 0.02f); Finish(); return Crop(IcarusJoints.S0);
                }
                case Piece.Pauldron: Begin(ShR0); Pauldron(ShR0); Finish(); return Crop(ShR0);
                case Piece.Blade: Begin(V(1.1f, 0f)); BladeOf(o, V(1f, 0f)); break;
                case Piece.Star: Begin(V(0.2f, 0f)); StarOf(o, V(1f, 0f), false); break;
                case Piece.Socket: Begin(V(0.2f, 0f)); StarOf(o, V(1f, 0f), true); break;
                case Piece.HandR: Begin(o); Gauntlet(o, false); break;
                case Piece.HandL: Begin(o); Gauntlet(o, true); break;
                case Piece.Helm: Begin(Head0 + V(-0.6f, 0.4f)); Helm(Head0); Finish(); return Crop(Head0);
            }
            Finish();
            return Crop(o);
        }

        /// <summary>A layer of the wing for an upper arm along <paramref name="angle"/> (radians) at <paramref name="lift"/>, its
        /// pivot the shoulder; <paramref name="mask"/> its solid texels in white (the glint and the heat).</summary>
        public static void PaintWing(bool back, float angle, float lift, out Sprite sprite, out Sprite mask)
        {
            Use(false);
            var el = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * IcarusJoints.Upper;
            Begin(V(-0.4f, -0.4f));
            Wing(Vector2.zero, el, lift, back);
            Finish();
            sprite = Crop(Vector2.zero);
            mask = Crop(Vector2.zero, true);
        }

        // ------------------------------------------------------------------ the whole figure (the melt)

        /// <summary>
        /// The whole figure at <paramref name="j"/> in one picture, as steps (one a frame, so the melt's picture costs no
        /// hitch): run them in order, then read it with <see cref="Read"/>. The pivot is his feet.
        /// </summary>
        public static List<Action> Whole(IcarusJoints j, bool starGone)
        {
            var hem = j.ElR.y - 0.02f;
            var steps = new List<Action>
            {
                () => { Begin(V(0.4f, 0.9f)); Cape(j.ShR); },
                () => { if (!j.WingFront) Wing(j.ShL, j.ElL, j.WingLift, true); },
                () => { Thigh(j.HipL, j.KneeL); Shin(j.KneeL, j.FootL + V(0f, 0.1f)); Sabaton(j.FootL); },
                () => { Thigh(j.HipR, j.KneeR); Shin(j.KneeR, j.FootR + V(0f, 0.1f)); Sabaton(j.FootR); },
                () => Torso(j.S, j.ShL),
                () => { UpperL(j.ShL, j.ElL); ForeL(j.ElL, j.HandL); Elbow(j.ElL); },
                () => Wing(j.ShL, j.ElL, j.WingLift, false),
                () => { UpperR(j.ShR, j.ElR); ForeR(j.ElR, j.HandR); Elbow(j.ElR); Shawl(j.S, j.ShR, hem); Pauldron(j.ShR); },
                () => { if (j.WingFront) Wing(j.ShL, j.ElL, j.WingLift, true); },
                () => { BladeOf(j.Grip, j.D); StarOf(j.Grip, j.D, starGone); Gauntlet(j.HandR, false); Gauntlet(j.HandL, true); },
                () => Helm(j.Head),
                () => { Rim(); Outline(); },
                Halo,
            };
            // every step draws into the whole figure's own buffer, whatever was painted between them
            for (int i = 0; i < steps.Count; i++) { var a = steps[i]; steps[i] = () => { Use(true); a(); }; }
            return steps;
        }

        /// <summary>The picture <see cref="Whole"/> painted: its texels (y up, row by row), size, and the feet's place in it.
        /// Below the floor is cut off <paramref name="belowUnits"/> under the feet (the planted blade sinks in).</summary>
        public static Color32[] Read(float belowUnits, out int w, out int h, out Vector2Int feet)
        {
            Use(true);
            var f = P(Vector2.zero);
            int minx = Mathf.Max(0, _x0), maxx = Mathf.Min(FW - 1, _x1), miny = Mathf.Max(0, _y0), maxy = Mathf.Min(FH - 1, Mathf.RoundToInt(f.y + belowUnits * U));
            if (maxx < minx || maxy < miny) { w = h = 1; feet = Vector2Int.zero; return new Color32[1]; }
            w = maxx - minx + 1; h = maxy - miny + 1;
            var outPx = new Color32[w * h];
            for (int y = miny; y <= maxy; y++)
                for (int x = minx; x <= maxx; x++) outPx[(maxy - y) * w + (x - minx)] = _px[y * FW + x];
            feet = new Vector2Int(Mathf.RoundToInt(f.x) - minx, maxy - Mathf.RoundToInt(f.y));
            return outPx;
        }
    }
}
