using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Colossus;

namespace Convergence.Bosses
{
    /// <summary>
    /// One picture of the Colossus being painted: a rectangle of the ROOM's texels at boss density (75 a unit),
    /// x from the west wall, y DOWN from the north wall (the look page's coordinates, so its drawing ports as it
    /// was). Rows are stored bottom-up, as a texture wants them.
    /// </summary>
    public sealed class ColossusCanvas
    {
        public readonly int X0, Y0, W, H;
        public readonly Color32[] Px;
        public readonly byte[] Own;

        /// <summary>Texels a unit: the old look's 75, or the Knight's 112.5.</summary>
        public readonly float Ppu = ColossusPainter.U;
        readonly Vector2? _corner;

        public ColossusCanvas(int x0, int y0, int x1, int y1)
        {
            X0 = x0; Y0 = y0; W = Mathf.Max(1, x1 - x0); H = Mathf.Max(1, y1 - y0);
            Px = new Color32[W * H];
            Own = new byte[W * H];
        }

        /// <summary>A canvas placed by its world corner (the Knight's pieces): rows bottom-up, W x H at <paramref name="ppu"/>.</summary>
        public ColossusCanvas(Vector2 corner, int w, int h, float ppu)
        {
            X0 = 0; Y0 = 0; W = Mathf.Max(1, w); H = Mathf.Max(1, h); Ppu = ppu; _corner = corner;
            Px = new Color32[W * H];
            Own = new byte[W * H];
        }

        /// <summary>A blank canvas the same size and place as another.</summary>
        public ColossusCanvas Like() => _corner.HasValue ? new ColossusCanvas(_corner.Value, W, H, Ppu) : new ColossusCanvas(X0, Y0, X0 + W, Y0 + H);

        public bool In(int x, int y) => x >= X0 && y >= Y0 && x < X0 + W && y < Y0 + H;
        public int Index(int x, int y) => (H - 1 - (y - Y0)) * W + (x - X0);

        /// <summary>Where the canvas's bottom-left corner stands in the world.</summary>
        public Vector2 Corner => _corner ?? new(X0 / ColossusPainter.U - Arena.HalfExtents.x, Arena.HalfExtents.y - (Y0 + H) / ColossusPainter.U);
    }

    /// <summary>
    /// THE LOOK (look 4, signed off 2026-12-02): the Monolith - rough-hewn megaliths, chipped edges, deep joints,
    /// heavy moss, teal light, a carved face on the front plate. Ported from the look page's drawing code
    /// (Tools: the look artifact H2KaPV6ny1EbA36JKs1j3s), style C only. Every texel is seeded - no Random.
    ///
    /// Painting is slow (the stone's noise, ~90 ms for the torso in the Editor), so every picture is an
    /// ITERATOR that yields a row at a time and <see cref="ColossusStudio"/> runs them a few milliseconds a
    /// frame. What changes often - lit cracks, the eyes, the marks - is its own small overlay, painted once.
    /// </summary>
    public sealed class ColossusPainter
    {
        public const float U = 75f;
        static readonly int Seed = 37;

        public static readonly Color32[] Tc = Hex(T.Stone);
        public static readonly Color32 VeinC = Hex(T.Vein), JointC = Hex(T.Joint), Out = Hex(T.Outline);
        public static readonly Color32[] Moss = Hex(T.Moss);
        public static readonly Color32 Glow0 = Hex(T.Glow), Glow1 = Hex(T.GlowHi);
        public static readonly Color32 RedC = Hex(T.Red), RedD = Hex(T.RedDark), LimeC = Hex(T.Lime), LimeD = Hex(T.LimeDark);
        const float MossAmount = 1.9f;   // the user's pick: heavy

        // what the picture shows
        public float Dmg;
        public bool Dormant, Waking, Dead;
        readonly ColossusCanvas _cv;
        /// <summary>An overlay paints onto its own canvas but asks the BASE which texels are the body.</summary>
        readonly ColossusCanvas _mask;

        public ColossusPainter(ColossusCanvas cv, ColossusCanvas mask = null) { _cv = cv; _mask = mask; }

        // ------------------------------------------------------------------ coordinates

        public static int R(float v) => (int)Math.Floor(v + 0.5f);
        public static int X(float x) => R((x + Arena.HalfExtents.x) * U);
        public static int Y(float y, float z = 0f) => R((Arena.HalfExtents.y - y) * U - z * U);

        // ------------------------------------------------------------------ hash + noise

        public static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 2147483647;
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                h ^= (int)((uint)h >> 16);
                return (uint)h / 4294967296f;
            }
        }

        public static float Vn(float x, float y, int s)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        public static float Fbm(float x, float y, int s) => 0.6f * Vn(x, y, s) + 0.3f * Vn(x * 2.1f, y * 2.1f, s + 1) + 0.1f * Vn(x * 4.3f, y * 4.3f, s + 2);

        static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        public static Color32 Mix(Color32 a, Color32 b, float t)
            => new((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);

        public static Color32 Hex(string h)
            => new(Convert.ToByte(h.Substring(1, 2), 16), Convert.ToByte(h.Substring(3, 2), 16), Convert.ToByte(h.Substring(5, 2), 16), 255);

        static Color32[] Hex(string[] hs) { var a = new Color32[hs.Length]; for (int i = 0; i < hs.Length; i++) a[i] = Hex(hs[i]); return a; }

        // ------------------------------------------------------------------ the framebuffer

        public void Put(int x, int y, Color32 c, byte id = 1)
        {
            if (!_cv.In(x, y)) return;
            int i = _cv.Index(x, y);
            c.a = 255;
            _cv.Px[i] = c;
            _cv.Own[i] = id;
        }

        public void Put(float x, float y, Color32 c, byte id = 1) => Put(R(x), R(y), c, id);

        /// <summary><paramref name="c"/> over what is there at <paramref name="a"/> - onto nothing, a texel that
        /// is <paramref name="a"/> opaque (an overlay's glow).</summary>
        public void Blend(int x, int y, Color32 c, float a)
        {
            if (!_cv.In(x, y) || a <= 0f) return;
            int i = _cv.Index(x, y);
            var o = _cv.Px[i];
            if (o.a == 0) { c.a = (byte)(Clamp(a, 0f, 1f) * 255f); _cv.Px[i] = c; return; }
            float oa = o.a / 255f, na = a + oa * (1f - a), k = a / na;
            _cv.Px[i] = new Color32((byte)(c.r * k + o.r * (1f - k)), (byte)(c.g * k + o.g * (1f - k)), (byte)(c.b * k + o.b * (1f - k)), (byte)(na * 255f));
        }

        public byte OwnAt(int x, int y)
        {
            var m = _mask ?? _cv;
            return m.In(x, y) ? m.Own[m.Index(x, y)] : (byte)0;
        }

        // ------------------------------------------------------------------ a shape with its own outline

        bool[] _in = new bool[1 << 16];   // per painter: two jobs may be part-way at once

        /// <summary>A shape with its own two-texel outline, whatever lies behind it. Its inside is asked once a
        /// texel (into a mask), then the outline read off the mask. Yields a row at a time.</summary>
        public IEnumerable Shape(float fx0, float fy0, float fx1, float fy1, Func<int, int, bool> inside,
                                 Func<int, int, Color32?> paint, byte id = 1)
        {
            int x0 = (int)Math.Floor(fx0), y0 = (int)Math.Floor(fy0), x1 = (int)Math.Ceiling(fx1), y1 = (int)Math.Ceiling(fy1);
            // only what the canvas holds, plus the outline's reach
            x0 = Math.Max(x0, _cv.X0 - 2); y0 = Math.Max(y0, _cv.Y0 - 2);
            x1 = Math.Min(x1, _cv.X0 + _cv.W + 2); y1 = Math.Min(y1, _cv.Y0 + _cv.H + 2);
            if (x1 <= x0 || y1 <= y0) yield break;
            int mx0 = x0 - 2, my0 = y0 - 2, mw = x1 - x0 + 4, mh = y1 - y0 + 4;
            if (_in.Length < mw * mh) _in = new bool[mw * mh];
            var m = _in;
            for (int y = 0; y < mh; y++)
            {
                int row = y * mw, wy = my0 + y;
                for (int x = 0; x < mw; x++) m[row + x] = inside(mx0 + x, wy);
                if ((y & 7) == 7) yield return null;
            }
            for (int y = y0; y < y1; y++)
            {
                int r = (y - my0) * mw;
                for (int x = x0; x < x1; x++)
                {
                    int i = r + (x - mx0);
                    if (!m[i]) continue;
                    bool e = !m[i - 2] || !m[i + 2] || !m[i - 2 * mw] || !m[i + 2 * mw]
                             || !m[i - mw - 1] || !m[i + mw + 1] || !m[i - mw + 1] || !m[i + mw - 1];
                    if (e) { Put(x, y, Out, id); continue; }
                    var c = paint(x, y);
                    if (c.HasValue) Put(x, y, c.Value, id);
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------ stone, moss

        /// <summary>face: 2 top, 1 front, 0 side (shadow).</summary>
        public Color32 Stone(int x, int y, int face)
        {
            float n = Fbm(x * 0.022f, y * 0.022f, Seed);
            float b = face == 2 ? 3.15f : face == 1 ? 2.1f : 0.95f;
            float t = Clamp(b + (n - 0.5f) * 1.5f, 0f, 4f);
            int fl = (int)Math.Floor(t);
            int i = (int)Clamp(fl + (Hash(x, y, Seed + 5) < t - fl ? 1 : 0), 0, 4);
            float w = Fbm(x * 0.006f, y * 0.01f, Seed + 9) * 8f + x * 0.004f + y * 0.007f;
            float v = Math.Abs(w - (float)Math.Floor(w + 0.5f));
            if (v < 0.022f || (v < 0.04f && Hash(x, y, Seed + 3) < 0.45f)) return face == 0 ? Tc[0] : VeinC;
            return Tc[i];
        }

        /// <summary>Moss climbing from a base line (screen y), up to <paramref name="reach"/> texels.</summary>
        public Color32? MossAt(int x, int y, int baseY, float reach)
        {
            float h = baseY - y;
            reach *= MossAmount * (Dormant ? 1.7f : 1f) * (1f - 0.7f * Dmg);
            if (h < -4 || h > reach * 1.5f) return null;
            float m = Fbm(x * 0.045f, y * 0.045f, 77) + (1f - h / reach) * 0.55f;
            if (m < 1.0f) return null;
            if (m < 1.04f) return Hash(x, y, 79) < 0.5f ? Moss[0] : null;
            float k = Fbm(x * 0.12f, y * 0.12f, 78);
            return Moss[k < 0.35f ? 1 : k < 0.7f ? 2 : 3];
        }

        public Color32? MossTop(int x, int y)
        {
            float m = Fbm(x * 0.03f, y * 0.05f, 91) + (MossAmount - 1f) * 0.12f + (Dormant ? 0.09f : 0f) - Dmg * 0.14f;
            if (m < 0.74f) return null;
            if (m < 0.77f) return Hash(x, y, 92) < 0.5f ? Moss[0] : null;
            return Moss[Fbm(x * 0.14f, y * 0.14f, 93) < 0.5f ? 2 : 3];
        }

        // ------------------------------------------------------------------ the pillars (legs, thighs, forearms)

        static int[] _course;   // where each rough block's course starts, counted up from a pillar's base

        static int CourseOf(int h, out int acc)
        {
            if (_course == null)
            {
                _course = new int[62];
                int a = 0;
                for (int c = 0; c < 61; c++) { _course[c] = a; a += 46 + (int)Math.Floor(Hash(c, 3, Seed) * 40f); }
                _course[61] = int.MaxValue;
            }
            int course = 0;
            while (course < 60 && _course[course + 1] <= h) course++;
            acc = _course[course];
            return course;
        }

        /// <summary>Rough blocks of uneven height (u across the face 0..1, h texels above the base).</summary>
        Color32? PillarDecor(int x, float u, int h, float wPx)
        {
            int course = CourseOf(Math.Max(0, h), out int acc);
            int hm = h - acc;
            if (hm < 3 + (Hash(x, course, 9) < 0.3f ? 1 : 0)) return JointC;
            int j = (int)Math.Floor(Hash(course, 7, Seed) * wPx * 0.6f + wPx * 0.2f);
            if (Math.Abs(R(u * wPx) - j) < 2) return JointC;
            if (hm < 6) return Tc[3];
            return null;
        }

        /// <summary>The chipped silhouette - deeper with wear.</summary>
        int PillarEdge(int y, int side)
        {
            float wear = Math.Max(0f, Vn(y * 0.025f, side * 7, Seed + 12) - 0.35f);
            return (int)Math.Floor(Vn(y * 0.08f, side * 13, Seed + 4) * 9f + Dmg * wear * wear * 100f);
        }

        /// <summary>A pillar from <paramref name="baseY"/> up to <paramref name="topY"/>, centred on cx, half width hw.</summary>
        public IEnumerable Pillar(int cx, int baseY, int topY, int hw, float mossReach) => Pillar(cx, baseY, topY, _ => hw, hw, mossReach);

        /// <summary>A pillar whose half width changes with height (a thigh widening to the hips).</summary>
        public IEnumerable Pillar(int cx, int baseY, int topY, Func<int, int> hwOf, int maxHw, float mossReach)
        {
            int rows = baseY - topY + 8, off = topY - 6;
            var eL = new int[rows]; var eR = new int[rows];
            for (int i = 0; i < rows; i++) { eL[i] = PillarEdge(off + i, 1); eR[i] = PillarEdge(off + i, 2); }
            int EL(int y) => y - off >= 0 && y - off < rows ? eL[y - off] : 0;
            int ER(int y) => y - off >= 0 && y - off < rows ? eR[y - off] : 0;
            bool Inside(int x, int y) { if (y < topY - 4 || y > baseY) return false; int hw = hwOf(baseY - y); return x >= cx - hw + EL(y) && x <= cx + hw - ER(y); }
            foreach (var _ in Shape(cx - maxHw - 6, topY - 4, cx + maxHw + 6, baseY + 1, Inside, (x, y) =>
            {
                int h = baseY - y, hw = hwOf(h);
                float u = (x - (cx - hw)) / (2f * hw);
                bool side = u > 0.84f;
                var m = mossReach > 0 ? MossAt(x, y, baseY, mossReach) : null;
                if (m.HasValue) return m;
                if (u < 0.03f) return Tc[4];
                var d = PillarDecor(x, u, h, 2 * hw);
                if (d.HasValue) return side ? Mix(d.Value, new Color32(0, 0, 0, 255), 0.35f) : d;
                return Stone(x, y, side ? 0 : 1);
            })) yield return null;
        }

        // ------------------------------------------------------------------ a 3/4 box: top face then front face

        public struct BoxR { public int x0, x1, yt0, yt1, yf1; }

        public sealed class BoxOpt
        {
            public Func<float, float> Front;                            // recess of the front's bottom, by u
            public Func<int, int, int, int, int, int, int, bool> Cut;   // (x, y, x0, x1, yt0, yt1, yf1)
            public Func<int, int, bool, float, float, Color32?> Paint;  // (x, y, top, u, v)
            public bool NoMoss;
            public float MossReach = 40f;
            public byte Id = 1;
        }

        public static BoxR BoxRect(float cx, float yc, float w, float d, float h)
            => new() { x0 = X(cx - w / 2f), x1 = X(cx + w / 2f), yt0 = Y(yc + d / 2f, h), yt1 = Y(yc - d / 2f, h), yf1 = Y(yc - d / 2f, 0f) };

        public IEnumerable Box(float cx, float yc, float w, float d, float h, BoxOpt opt = null)
        {
            opt ??= new BoxOpt();
            var r = BoxRect(cx, yc, w, d, h);
            int x0 = r.x0, x1 = r.x1, yt0 = r.yt0, yt1 = r.yt1, yf1 = r.yf1;
            var rec = new int[x1 - x0 + 1];
            if (opt.Front != null) for (int x = x0; x <= x1; x++) rec[x - x0] = R(opt.Front((x - x0) / (float)(x1 - x0)));
            int Rec(int x) => x >= x0 && x <= x1 ? rec[x - x0] : 0;
            bool Inside(int x, int y) => x >= x0 && x < x1 && y >= yt0 && y < yf1 - Rec(x) && (opt.Cut == null || !opt.Cut(x, y, x0, x1, yt0, yt1, yf1));
            foreach (var _ in Shape(x0 - 2, yt0 - 2, x1 + 2, yf1 + 2, Inside, (x, y) =>
            {
                int rr = Rec(x);
                bool top = y < yt1 - rr;
                if (opt.Paint != null)
                {
                    float u = (x - x0) / (float)(x1 - x0);
                    float v = top ? (y - yt0) / (float)Math.Max(1, yt1 - rr - yt0) : (y - yt1 + rr) / (float)Math.Max(1, yf1 - yt1);
                    var c = opt.Paint(x, y, top, u, v);
                    if (c.HasValue) return c;
                }
                if (top)
                {
                    var mt = opt.NoMoss ? null : MossTop(x, y);
                    if (mt.HasValue) return mt;
                    if (y > yt1 - rr - 3) return Tc[4];
                    return Stone(x, y, 2);
                }
                var m = opt.NoMoss ? null : MossAt(x, y, yf1 - rr, opt.MossReach);
                if (m.HasValue) return m;
                return Stone(x, y, 1);
            }, opt.Id)) yield return null;
        }

        // ------------------------------------------------------------------ cracks

        public enum Crack { Dark, Lit, Scar, Split, Dead }

        /// <summary>Hairlines climbing from the bottom of a face: dark, lit while open, raised pale seams (mended),
        /// lit and deep (split), or dead. Wear adds runs and length; past half wear the dark ones leak a little light.</summary>
        public void Cracks(int x0, int x1, int y0, int y1, int seed, Crack mode, int extra = 0)
        {
            float dmg = mode == Crack.Scar ? 0f : Dmg;
            int nRuns = 4 + R(dmg * 5f) + (mode == Crack.Split ? 3 : 0) + extra;
            var runs = new List<(float x, float y, float a, int n, int k)>();
            for (int k = 0; k < nRuns; k++)
                runs.Add((x0 + (x1 - x0) * (0.12f + 0.76f * Hash(k, 1, seed)), y1 - 4, -Mathf.PI / 2f + (Hash(k, 2, seed) - 0.5f) * 0.9f,
                          R((7 + (int)Math.Floor(Hash(k, 3, seed) * 5f)) * (1f + dmg * 0.9f)), k));
            float leak = mode == Crack.Dark ? Clamp((dmg - 0.5f) * 1.4f, 0f, 0.7f) : 0f;
            for (int ri = 0; ri < runs.Count; ri++)
            {
                var (x, y, a0, n, k) = runs[ri];
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + (Hash(k, i + 10, seed) - 0.5f) * 1.3f;
                    float len = 7f + Hash(k, i + 40, seed) * 9f;
                    if (ri < nRuns && i == 3 && runs.Count < nRuns * 2)
                        runs.Add((x, y, a0 + (Hash(k, 77, seed) < 0.5f ? -0.9f : 0.9f), 4, k + 20));
                    for (int s = 0; s < len; s++)
                    {
                        x += Mathf.Cos(a); y += Mathf.Sin(a);
                        int xi = R(x), yi = R(y);
                        if (xi < x0 + 4 || xi > x1 - 4 || yi < y0 + 2 || yi > y1 - 2 || OwnAt(xi, yi) != 1) continue;
                        if (mode == Crack.Lit || mode == Crack.Split)
                        {
                            float rad = mode == Crack.Split ? 4f : 2.5f;
                            for (int dy = -4; dy <= 4; dy++)
                                for (int dx = -4; dx <= 4; dx++)
                                {
                                    float rr = Mathf.Sqrt(dx * dx + dy * dy);
                                    if (rr > 0f && rr <= rad && OwnAt(xi + dx, yi + dy) == 1)
                                        Blend(xi + dx, yi + dy, Glow0, (mode == Crack.Split ? 0.3f : 0.22f) * (1f - rr / (rad + 0.5f)));
                                }
                            Put(xi, yi, Glow1);
                            if (i < 3 || mode == Crack.Split)
                            {
                                Put(xi + 1, yi, Glow0);
                                if (mode == Crack.Split) { Put(xi - 1, yi, JointC); Put(xi + 2, yi, JointC); }
                            }
                        }
                        else if (mode == Crack.Scar)
                        {
                            Put(xi, yi - 1, Tc[4]); Put(xi + 1, yi - 1, Tc[4]); Put(xi, yi, Tc[4]); Put(xi + 1, yi, Tc[3]);
                            Put(xi, yi + 1, Tc[1]); Put(xi + 1, yi + 1, Tc[1]);
                        }
                        else
                        {
                            var c = leak > 0f && Hash(k, i, seed + 5) < 0.6f ? Mix(JointC, Glow0, leak) : JointC;
                            Put(xi, yi, c);
                            if (Hash(xi, yi, 3) < 0.4f + dmg * 0.4f) Put(xi + 1, yi, JointC);
                        }
                    }
                }
                runs[ri] = (x, y, a0, n, k);
            }
        }

        // ------------------------------------------------------------------ the sigil on a foot

        public void Sigil(int cx, int cy, float r, bool lit)
        {
            void Plot(float fx, float fy)
            {
                int x = R(fx), y = R(fy);
                if (lit) { Put(x, y, Glow1); Put(x + 1, y, Glow0); Put(x, y + 1, Glow0); }
                else { Put(x, y, JointC); Put(x + 1, y, JointC); Put(x, y + 1, Tc[3]); }
            }
            void Line(float px, float py, float qx, float qy)
            {
                int n = (int)Math.Ceiling(Math.Sqrt((qx - px) * (qx - px) + (qy - py) * (qy - py)));
                for (int i = 0; i <= n; i++) Plot(px + (qx - px) * i / n, py + (qy - py) * i / n);
            }
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.6f / r) Plot(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            var tri = new Vector2[3];
            for (int i = 0; i < 3; i++) tri[i] = new Vector2(cx + Mathf.Cos(-Mathf.PI / 2f + i * 2.094f) * r, cy + Mathf.Sin(-Mathf.PI / 2f + i * 2.094f) * r);
            for (int i = 0; i < 3; i++) Line(tri[i].x, tri[i].y, tri[(i + 1) % 3].x, tri[(i + 1) % 3].y);
            float s = r * 0.36f, o = r * 0.12f;
            Line(cx - s, cy - s + o, cx + s, cy - s + o); Line(cx + s, cy - s + o, cx + s, cy + s + o);
            Line(cx + s, cy + s + o, cx - s, cy + s + o); Line(cx - s, cy + s + o, cx - s, cy - s + o);
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.6f / (r * 0.16f)) Plot(cx + Mathf.Cos(a) * r * 0.16f, cy + o + Mathf.Sin(a) * r * 0.16f);
        }

        // ------------------------------------------------------------------ the standing foot and leg

        public static BoxR FootRect(int side) => BoxRect(side * Foot.x, Foot.y, 3.5f, 1.65f, T.FootH);
        static Vector2 Foot => T.FootR;
        public static int LegTop => -60;   // above the room: the legs come down from out of sight

        public IEnumerable FootStanding(int side)
        {
            float cx = side * Foot.x, yc = Foot.y;
            var opt = new BoxOpt
            {
                Cut = (x, y, x0, x1, yt0, yt1, yf1) =>
                {
                    int cx0 = Math.Min(x - x0, x1 - x), cy0 = y - yt0;
                    if (cx0 + cy0 < 40 && cx0 + cy0 < 26 + Vn(x * 0.2f, y * 0.2f, 5) * 14f) return true;
                    return cx0 < 20 && cx0 < 10 + Vn(y * 0.15f, x0, 6) * 10f;
                },
                MossReach = 55f,
            };
            foreach (var _ in Box(cx, yc, 3.5f, 1.65f, T.FootH, opt)) yield return null;
            var r = BoxRect(cx, yc, 3.5f, 1.65f, T.FootH);
            if (!Dormant) Sigil(X(cx), (r.yt1 + r.yf1) / 2 + 2, 26f, false);
        }

        public IEnumerable LegStanding(int side)
        {
            var r = FootRect(side);
            int cx = X(side * Foot.x), baseY = (r.yt0 + r.yt1) / 2 + 6;
            foreach (var _ in Pillar(cx, baseY, LegTop, 104, 90f)) yield return null;
            if (Dormant) { Vines(cx, 100, r.yt1, 80 + side); yield break; }
            if (Dmg > 0.15f) Cracks(cx - 104, cx + 104, LegTop, baseY - 20, side > 0 ? 141 : 117, Dead ? Crack.Dead : Crack.Dark);
            Cracks(r.x0, r.x1, LegTop, r.yf1, side > 0 ? 41 : 17, Dead ? Crack.Dead : Crack.Dark);
        }

        /// <summary>The leg's lit overlay: the same cracks lit, and the sigil.</summary>
        public void LegLit(int side)
        {
            var r = FootRect(side);
            Cracks(r.x0, r.x1, LegTop, r.yf1, side > 0 ? 41 : 17, Crack.Lit);
            Sigil(X(side * Foot.x), (r.yt1 + r.yf1) / 2 + 2, 26f, true);
        }

        /// <summary>Vines hanging down a sleeping leg from out of view, leaves along them.</summary>
        void Vines(int cx, int half, int bottom, int seed)
        {
            for (int k = 0; k < 7; k++)
            {
                float x = cx - half + 10 + (2 * half - 20) * Hash(k, 1, seed);
                float len = (bottom - LegTop) * (0.45f + 0.55f * Hash(k, 2, seed));
                for (int i = 0; i < len; i++)
                {
                    int y = LegTop + i;
                    x += Mathf.Sin(i * 0.05f + k) * 0.5f;
                    for (int j = -1; j <= 1; j++) Put(x + j, y, j == -1 ? Moss[1] : Moss[0]);
                    if (i % 14 == (int)Math.Floor(Hash(k, 3, seed) * 14f))
                    {
                        int sd = ((i >> 3) % 2) != 0 ? 1 : -1, lx = R(x) + sd * 4, ly = y;
                        for (int dy = -4; dy <= 4; dy++)
                            for (int dx = -6; dx <= 6; dx++)
                            {
                                float e = (dx / 5f) * (dx / 5f) + (dy / 3f) * (dy / 3f);
                                if (e > 1f) continue;
                                Put(lx + dx, ly + dy, e > 0.7f ? Out : dy < 0 ? Moss[3] : Moss[2]);
                            }
                    }
                }
            }
        }

        // ------------------------------------------------------------------ the kneel

        public IEnumerable Kneeling(int side)
        {
            float cx = side * Foot.x;
            foreach (var _ in Box(cx, 2.2f, 2.5f, 2.8f, 0.95f, new BoxOpt { MossReach = 34f })) yield return null;
            int baseY = Y(1.45f, 0.95f);
            int Thigh(int h) => 100 + R(26f * Mathf.Pow(Clamp((h - 40) / 160f, 0f, 1f), 1.5f));
            foreach (var _ in Pillar(X(cx), baseY, 150, Thigh, 126, 0f)) yield return null;
            if (Dmg > 0.15f) Cracks(X(cx) - 120, X(cx) + 120, 150, baseY, side > 0 ? 211 : 233, Dead ? Crack.Dead : Crack.Dark);
            int kx = X(cx), ky = Y(0.95f, 0.98f), rx = 70, ry = 50;
            bool Cap(int x, int y)
            {
                float e = ((x - kx) / (float)rx) * ((x - kx) / (float)rx) + ((y - ky) / (float)ry) * ((y - ky) / (float)ry);
                return e <= 1f - (e > 0.7f ? Vn(x * 0.09f, y * 0.09f, 8) * 0.25f : 0f);
            }
            foreach (var _ in Shape(kx - rx - 2, ky - ry - 2, kx + rx + 2, ky + ry + 2, Cap, (x, y) =>
            {
                float t = (y - ky) / (float)ry, l = (x - kx) / (float)rx;
                var m = MossTop(x, y);
                if (m.HasValue && t < 0f) return m;
                return Stone(x, y, t + l * 0.4f < -0.2f ? 2 : t > 0.45f ? 0 : 1);
            })) yield return null;
        }

        // ------------------------------------------------------------------ the hips, the plate, the face

        public const int TorsoTop = -300;   // drawn far above the room: the torso drops in from there, and leans
        public const int PlateTop = 162, PlateBot = 330;

        public IEnumerable Hips()
        {
            int xl = X(-6.3f), xr = X(6.3f), beltT = 96, beltB = 168;
            int ax0 = X(-5.3f), ax1 = X(5.3f);
            var edge = new Dictionary<int, int>();
            int EdgeAt(int y) { if (!edge.TryGetValue(y, out int e)) edge[y] = e = (int)Math.Floor(Vn(y * 0.08f, 1, 3) * 9f); return e; }
            foreach (var _ in Shape(ax0, TorsoTop, ax1, beltT + 4, (x, y) => x >= ax0 + EdgeAt(y) && x < ax1 && y >= TorsoTop && y < beltT + 4, (x, y) =>
            {
                float u = (x - ax0) / (float)(ax1 - ax0);
                var d = PillarDecor(x, u, beltT + 300 - y, ax1 - ax0);
                if (d.HasValue) return d;
                return Stone(x, y, u > 0.9f ? 0 : 1);
            })) yield return null;

            // the front plate hanging between the thighs
            int px0 = X(-1.35f), px1 = X(1.35f), pTop = PlateTop, pBot = PlateBot;
            foreach (var _ in Shape(px0 - 2, pTop, px1 + 2, pBot + 2,
                (x, y) => x >= px0 && x < px1 && y >= pTop && y < pBot - (int)Math.Floor(Vn(x * 0.06f, 2, 4) * 16f),
                (x, y) =>
                {
                    float u = (x - px0) / (float)(px1 - px0), v = (y - pTop) / (float)(pBot - pTop);
                    if (u < 0.06f || u > 0.94f || v < 0.05f) return null;
                    return Stone(x, y, 1);
                })) yield return null;
            PlateFace(X(0f), pTop, pBot, 0f);
            if (Dmg > 0.3f) Cracks(px0, px1, pTop, pBot - 10, 303, Dead ? Crack.Dead : Crack.Dark, -2);

            // the belt over both
            foreach (var _ in Shape(xl - 2, beltT - 2, xr + 2, beltB + 2, (x, y) =>
            {
                if (y < beltT || y >= beltB) return false;
                int endR = 36, dx = x < xl + endR ? xl + endR - x : x > xr - endR ? x - (xr - endR) : 0;
                float dy = y - (beltT + beltB) / 2f;
                return dx * dx + dy * dy < endR * endR || (dx == 0 && x >= xl && x <= xr);
            }, (x, y) =>
            {
                float v = (y - beltT) / (float)(beltB - beltT);
                if (v < 0.1f) return Tc[4];
                int sh = (int)Math.Floor(Hash((int)Math.Floor(y / 36f), 1, 3) * 40f);
                int blk = (int)Math.Floor((x + sh) / 82f);
                if ((x + sh) % 82 < 3) return JointC;
                return Stone(x + blk * 31, y, 1);
            })) yield return null;
        }

        /// <summary>The carved face on the front plate: a heavy brow, deep sockets, a long wedge nose, a slot
        /// mouth. <paramref name="lit"/>: 0 dark, 0.45 dim (from the first kneel), 1 bright (a palm open).</summary>
        public void PlateFace(int cx, int top, int bot, float lit)
        {
            void P(int x, int y, Color32 c) { if (OwnAt(x, y) == 1) Put(x, y, c); }
            float Rough(int x, int y) => Vn(x * 0.2f, y * 0.2f, 31) * 3f;
            for (int y = top + 26; y < top + 44; y++)
                for (int x = cx - 78; x <= cx + 78; x++)
                {
                    int arch = R(Math.Abs(x - cx) * 0.12f);
                    if (y < top + 26 + arch - 6 + Rough(x, y)) continue;
                    P(x, y, y < top + 30 + arch - 6 ? Tc[4] : y > top + 39 ? Tc[1] : Stone(x, y, 2));
                }
            foreach (int sd in new[] { -1, 1 })
            {
                int ex = cx + sd * 40;
                for (int y = top + 44; y < top + 70; y++)
                    for (int x = ex - 20; x <= ex + 20; x++)
                    {
                        float el = ((x - ex) / 20f) * ((x - ex) / 20f) + ((y - (top + 55)) / 14f) * ((y - (top + 55)) / 14f);
                        if (el > 1f + Rough(x, y) * 0.05f) continue;
                        P(x, y, el > 0.75f ? Tc[1] : JointC);
                        float ee = ((x - ex) / 9f) * ((x - ex) / 9f) + ((y - (top + 56)) / 4f) * ((y - (top + 56)) / 4f);
                        if (ee <= 1f) P(x, y, lit >= 1f ? (ee < 0.4f ? Glow1 : Glow0) : lit > 0f ? Mix(Tc[0], Glow0, lit) : Tc[0]);
                    }
            }
            for (int y = top + 40; y < top + 104; y++)
            {
                float t = (y - (top + 40)) / 64f;
                int hw = R(8 + 10 * t);
                for (int x = cx - hw; x <= cx + hw; x++) P(x, y, x < cx - 2 ? Tc[4] : x > cx + hw - 4 ? Tc[0] : Tc[2]);
                if (y > top + 98) for (int x = cx - hw - 4; x <= cx + hw + 4; x++) P(x, y, Tc[0]);
            }
            foreach (int sd in new[] { -1, 1 })
                for (int i = 0; i < 34; i++)
                {
                    int x = R(cx + sd * (30 + i * 0.35f)), y = top + 76 + i;
                    P(x, y, JointC); P(x + sd, y, Tc[3]);
                }
            for (int y = top + 118; y < top + 126; y++)
                for (int x = cx - 34; x <= cx + 34; x++) P(x, y, y < top + 120 ? Tc[4] : y > top + 123 ? Tc[3] : JointC);
            for (int x = cx - 22; x <= cx + 22; x++) P(x, top + 134, Tc[1]);
        }

        /// <summary>The eyes alone, for an overlay over the plate: <paramref name="lit"/> 0.45 dim, 1 bright.</summary>
        public void Eyes(int cx, int top, float lit)
        {
            foreach (int sd in new[] { -1, 1 })
            {
                int ex = cx + sd * 40;
                for (int y = top + 44; y < top + 70; y++)
                    for (int x = ex - 20; x <= ex + 20; x++)
                    {
                        float el = ((x - ex) / 20f) * ((x - ex) / 20f) + ((y - (top + 55)) / 14f) * ((y - (top + 55)) / 14f);
                        if (el > 0.75f || OwnAt(x, y) != 1) continue;
                        float ee = ((x - ex) / 9f) * ((x - ex) / 9f) + ((y - (top + 56)) / 4f) * ((y - (top + 56)) / 4f);
                        if (ee <= 1f) Put(x, y, lit >= 1f ? (ee < 0.4f ? Glow1 : Glow0) : Mix(Tc[0], Glow0, lit));
                        else Blend(x, y, Glow0, 0.18f * lit);
                    }
            }
        }

        // ------------------------------------------------------------------ fists and palms

        public const int ForearmHw = 82;

        public static Vector2 FistAt(int side) => side < 0 ? T.FistL : T.FistR;

        /// <summary>The forearm: a pillar from (cx, baseY) up off the room - shared by the fist (straight down)
        /// and the swat (turned to the shoulder). Painted once at the room's centre.</summary>
        public IEnumerable Forearm(int cx, int baseY, int topY)
        {
            foreach (var _ in Pillar(cx, baseY, topY, ForearmHw, 0f)) yield return null;
            if (Dmg > 0.15f) Cracks(cx - ForearmHw, cx + ForearmHw, topY, baseY, 911, Dead ? Crack.Dead : Crack.Dark, -1);
        }

        public enum Clench { Plain, Mended, Split }

        public IEnumerable FistClosed(int side, Clench kind)
        {
            var at = FistAt(side);
            float fx = at.x, fy = at.y;
            int inner = fx < 0 ? 1 : -1;
            bool mended = kind == Clench.Mended, split = kind == Clench.Split;
            var opt = new BoxOpt
            {
                NoMoss = mended,
                Cut = split ? (x, y, x0, x1, yt0, yt1, yf1) =>
                {
                    float u = (x - x0) / (float)(x1 - x0), v = (y - yt0) / (float)(yf1 - yt0);
                    float w = 0.07f - Math.Abs(u - 0.56f);
                    return (w > 0f && v < 0.06f + w * 2.4f + Vn(x * 0.3f, y * 0.3f, 4) * 0.03f) || (u > 0.86f && v < 0.08f - (u - 0.86f) * 0.8f);
                } : null,
                Front = u => { float k = (u * 4f) % 1f, c = Math.Abs(k * 2f - 1f); return 12f * (1f - Mathf.Sqrt(Math.Max(0f, 1f - c * c))) + Vn(u * 30f, 3, 9) * 6f; },
                Paint = (x, y, top, u, v) =>
                {
                    float k = (u * 4f) % 1f;
                    if (top)
                    {
                        if (v > 0.78f) return k < 0.04f || k > 0.96f ? JointC : (v > 0.9f ? Tc[4] : (Color32?)null);
                        return null;
                    }
                    if (k < 0.03f || k > 0.97f) return JointC;
                    if (Math.Abs(v - 0.48f) < 0.04f) return JointC;
                    if (v < 0.1f) return Tc[3];
                    return mended ? Mix(Stone(x, y, 1), Tc[4], 0.3f) : (Color32?)null;
                },
            };
            foreach (var _ in Box(fx, fy, T.FistW, T.FistD, T.FistH, opt)) yield return null;
            var r = BoxRect(fx, fy, T.FistW, T.FistD, T.FistH);
            // the thumb across the front, on the inner side
            int rad = 17, tyc = r.yt1 + R((r.yf1 - r.yt1) * 0.5f);
            int tip = inner > 0 ? r.x0 + R((r.x1 - r.x0) * 0.36f) : r.x1 - R((r.x1 - r.x0) * 0.36f);
            int root = inner > 0 ? r.x1 + 6 : r.x0 - 6;
            int xa = Math.Min(tip, root), xb = Math.Max(tip, root);
            bool Cap(int x, int y) { int px = Math.Max(xa + rad, Math.Min(xb - rad, x)); float dy = (y - tyc) * 1.15f; return (x - px) * (x - px) + dy * dy <= rad * rad; }
            foreach (var _ in Shape(xa - 2, tyc - rad - 2, xb + 2, tyc + rad + 2, Cap, (x, y) =>
            {
                float t = (y - tyc) / (float)rad;
                if (Math.Abs(x - tip) < 22 && t < 0.1f && t > -0.75f) return Math.Abs(x - tip) < 18 ? Tc[4] : Tc[2];
                var c = t < -0.55f ? Tc[4] : t > 0.55f ? Tc[1] : Stone(x, y, 2);
                return mended ? Mix(c, Tc[4], 0.3f) : c;
            })) yield return null;
            Cracks(r.x0, r.x1, r.yt0, r.yf1, R(fx * 10f) + 7, mended ? Crack.Scar : split ? Crack.Split : Crack.Dark);
        }

        /// <summary>A closed fist struck: one more run of cracks for each blow that has landed on it.</summary>
        public void FistStruck(int side, int hits)
        {
            var at = FistAt(side);
            var r = BoxRect(at.x, at.y, T.FistW, T.FistD, T.FistH);
            if (hits > 0) Cracks(r.x0, r.x1, r.yt0, r.yf1, R(at.x * 10f) + 113, Crack.Dark, hits * 3 - 4);
        }

        public enum Mark { None, Red, Lime }

        public IEnumerable PalmOpen(int side, Mark mark)
        {
            var at = FistAt(side);
            float fx = at.x, fy = at.y;
            int inner = fx < 0 ? 1 : -1;
            foreach (var _ in Box(fx, fy + 0.35f, 2.7f, 1.4f, 0.5f, new BoxOpt { Paint = (x, y, top, u, v) => top && v < 0.12f ? Tc[2] : (Color32?)null })) yield return null;
            foreach (var _ in Box(fx, fy + 0.35f, 2.7f, 1.25f, 0.5f, new BoxOpt { NoMoss = true, Paint = (x, y, top, u, v) => top && v > 0.75f ? Tc[4] : (Color32?)null })) yield return null;
            float[] lens = { 0.95f, 1.15f, 1.1f, 0.85f };
            for (int k = 0; k < 4; k++)
            {
                float fxk = fx - 1.0f + k * 0.67f + inner * 0.05f, len = lens[inner > 0 ? k : 3 - k];
                foreach (var _ in Box(fxk, fy - 0.35f - len / 2f, 0.56f, len, 0.42f, new BoxOpt
                {
                    NoMoss = true,
                    Paint = (x, y, top, u, v) => top && Math.Abs(v - 0.45f) < 0.035f ? Tc[1] : (top && v > 0.85f ? Tc[4] : (Color32?)null),
                })) yield return null;
            }
            foreach (var _ in Box(fx + inner * 1.6f, fy + 0.05f, 0.75f, 0.62f, 0.42f, new BoxOpt { NoMoss = true })) yield return null;

            int mx = X(fx), my = (Y(fy + 1.0f, 0.5f) + Y(fy - 0.3f, 0.5f)) / 2 - 4;
            if (mark == Mark.None)
            {
                // death: the last of the light in an empty palm
                for (int y = -40; y <= 40; y++)
                    for (int x = -40; x <= 40; x++)
                    {
                        float rr = Mathf.Sqrt(x * x + (y * 1.4f) * (y * 1.4f));
                        if (rr < 40f && OwnAt(mx + x, my + y) == 1) Blend(mx + x, my + y, Glow0, 0.6f * Mathf.Pow(1f - rr / 40f, 1.2f));
                    }
                Put(mx, my, Glow1); Put(mx + 1, my, Glow1); Put(mx, my + 1, Glow0); Put(mx + 1, my + 1, Glow0);
                Cracks(X(fx - 1.3f), X(fx + 1.3f), Y(fy + 1.0f, 0.5f), Y(fy - 0.3f, 0.5f), R(fx * 10f) + 31, Crack.Dead, -1);
                yield break;
            }
            bool red = mark == Mark.Red;
            Color32 mc = red ? RedC : LimeC, md = red ? RedD : LimeD;
            for (int y = -34; y <= 34; y++)
                for (int x = -34; x <= 34; x++)
                {
                    float e = red ? Math.Max(Math.Abs(x), Math.Abs(y)) : Mathf.Sqrt(x * x + y * y);
                    if (e <= 30f) Put(mx + x, my + y, e > 22f ? mc : e > 18f ? md : Mix(md, mc, 0.15f));
                    else if (e <= 34f) Blend(mx + x, my + y, mc, 0.35f);
                }
        }

        /// <summary>Where a palm's mark sits (room texels), for the overlays that pulse over it.</summary>
        public static Vector2Int MarkAt(int side)
        {
            var at = FistAt(side);
            return new Vector2Int(X(at.x), (Y(at.y + 1.0f, 0.5f) + Y(at.y - 0.3f, 0.5f)) / 2 - 4);
        }

        // ------------------------------------------------------------------ the swat hand

        /// <summary>The swat's hand, from the mock (5g): it hangs from the wrist with the fingers pointing out
        /// from the body (south), the palm turned to face the swing, the thumb up on the leading side. Sized from
        /// the fist - FistW across when open, seen turned so 0.7 of it shows - so a fist opening into it never
        /// changes size. Drawn with its fingertips' foot at room (cx, by); <paramref name="dir"/> the way it swats.</summary>
        public IEnumerable SwatHand(int cx, int by, int dir)
        {
            int pw = R(T.FistW * U * 0.7f), ph = R(T.FistW * U * 0.8f), gap = 5, fw = (pw - 3 * gap) / 4;
            int[] fl = { 112, 141, 131, 98 };
            int maxF = 141, wy = by - ph - maxF, px0 = cx - pw / 2;
            // the palm: its face lit on the leading side, the back of the hand trailing
            foreach (var _ in Shape(px0, wy, px0 + pw, wy + ph, (x, y) => x >= px0 && x < px0 + pw && y >= wy && y < wy + ph, (x, y) =>
            {
                float u = (x - px0) / (float)pw;
                if (y - wy < 6 || y > wy + ph - 6) return JointC;            // wrist crease, knuckle line
                float lead = dir > 0 ? u : 1f - u;
                if (lead > 0.8f) return Stone(x, y, 2);                     // the palm face, catching the light
                if (lead < 0.12f) return Stone(x, y, 0);                    // the back of the hand
                return Stone(x, y, 1);
            })) yield return null;
            // four fingers reaching south, side by side
            for (int k = 0; k < 4; k++)
            {
                int len = fl[dir > 0 ? 3 - k : k], fx = px0 + k * (fw + gap), fy = wy + ph - 4;
                bool outer = k == (dir > 0 ? 3 : 0);
                foreach (var _ in Shape(fx, fy, fx + fw, fy + len, (x, y) =>
                {
                    if (x < fx || x >= fx + fw || y < fy || y >= fy + len) return false;
                    float tipU = (y - (fy + len - 12)) / 12f;   // round the tip
                    if (tipU > 0f) { float c = Math.Abs((x - fx) / (float)fw * 2f - 1f); return c * c + tipU * tipU <= 1.05f; }
                    return true;
                }, (x, y) =>
                {
                    float u = (x - fx) / (float)fw;
                    float lead = dir > 0 ? u : 1f - u;
                    if (Math.Abs(y - (fy + len / 2)) < 3) return JointC;           // the middle knuckle
                    if (y > fy + len - 14) return Tc[3];                            // the fingertips
                    if (lead > 0.75f) return Tc[3];
                    return outer ? Stone(x, y, 0) : Stone(x, y, 1);
                })) yield return null;
            }
            // the thumb, up and out on the leading side
            int tw = 84, th = 52, tx = dir > 0 ? px0 + pw - 10 : px0 - tw + 10, ty = wy + 28;
            foreach (var _ in Shape(tx, ty, tx + tw, ty + th, (x, y) =>
            {
                if (x < tx || x >= tx + tw || y < ty || y >= ty + th) return false;
                float ex = (dir > 0 ? x - tx : tx + tw - x) / (float)tw;
                if (ex > 0.75f) { float c = (y - ty) / (float)th * 2f - 1f, e = (ex - 0.75f) / 0.25f; return c * c + e * e <= 1f; }
                return true;
            }, (x, y) => y - ty < 10 ? Tc[4] : y - ty > th - 10 ? Tc[1] : Stone(x, y, 2))) yield return null;
        }

        public static int SwatHandReach => R(T.FistW * U * 0.8f) + 141;

        // ------------------------------------------------------------------ the ruin it sleeps in

        /// <summary>A block fallen from somewhere above long ago, lying between the feet.</summary>
        public IEnumerable Toppled()
        {
            foreach (var _ in Box(0.05f, 4.2f, 2.7f, 1.1f, 0.95f, new BoxOpt
            {
                MossReach = 60f,
                Front = u => Vn(u * 9f, 2, 71) * 12f,
                Cut = (x, y, x0, x1, yt0, yt1, yf1) => (x - x0) + (y - yt0) < 42 && (x - x0) + (y - yt0) < 30 + Vn(y * 0.2f, 1, 3) * 12f,
            })) yield return null;
            foreach (var _ in Box(1.75f, 3.6f, 0.7f, 0.5f, 0.45f, new BoxOpt { MossReach = 20f })) yield return null;
        }

        /// <summary>Fallen stones in front of a foot: rubble that tells of a long sleep.</summary>
        public IEnumerable Rubble(float cx, float cy, int seed, int n)
        {
            for (int k = 0; k < n; k++)
            {
                float x = cx + (Hash(k, 1, seed) - 0.5f) * 4.2f, y = cy + (Hash(k, 2, seed) - 0.5f) * 1.2f - 0.7f, w = 0.6f + Hash(k, 3, seed) * 0.6f;
                int kk = k;
                foreach (var _ in Box(x, y, w, w * 0.65f, w * 0.5f, new BoxOpt
                {
                    MossReach = 26f,
                    Front = u => Vn(u * 6f, kk, seed) * 10f,
                    Cut = (px, py, x0, x1, yt0, yt1, yf1) => { int e = Math.Min(px - x0, x1 - px) + (py - yt0); return e < 20 && e < 10 + Vn(px * 0.2f, py * 0.2f, kk) * 10f; },
                    Paint = (px, py, top, u, v) => top ? Mix(Stone(px, py, 1), Tc[0], 0.15f) : (Color32?)null,
                })) yield return null;
            }
        }

        // ------------------------------------------------------------------ the ruins it leaves

        IEnumerable Heap(float cx, float cy, float wU, int n, int seed)
        {
            var blocks = new List<(float x, float y, float w, float h, int k)>();
            for (int k = 0; k < n; k++)
            {
                float r = Hash(k, 1, seed), a = Hash(k, 2, seed) * Mathf.PI * 2f;
                float x = cx + Mathf.Cos(a) * r * wU * 0.5f, y = cy + Mathf.Sin(a) * r * wU * 0.22f, w = 0.45f + Hash(k, 3, seed) * 0.8f;
                blocks.Add((x, y, w, 0.25f + Hash(k, 4, seed) * 0.3f + (1f - r) * 0.6f, k));
            }
            blocks.Sort((p, q) => q.y.CompareTo(p.y));
            foreach (var b in blocks)
                foreach (var _ in Box(b.x, b.y, b.w, b.w * 0.7f, b.h, new BoxOpt
                {
                    MossReach = 14f,
                    Front = u => Vn(u * 7f, b.k, seed) * 8f,
                    Cut = (x, y, x0, x1, yt0, yt1, yf1) => { int e = Math.Min(x - x0, x1 - x) + (y - yt0); return e < 18 && e < 8 + Vn(x * 0.3f, y * 0.3f, b.k) * 10f; },
                })) yield return null;
            Cracks(X(cx - wU / 2f), X(cx + wU / 2f), Y(cy + 0.6f, 1.4f), Y(cy - 0.4f), seed, Crack.Dead, -7);
        }

        /// <summary>THE CRUMBLE (the user's death pick): heaps of blocks where the knees and fists were, the face
        /// plate propped among them looking out, eyes dark. They stay.</summary>
        public IEnumerable Ruins()
        {
            var r = BoxRect(0f, 2.5f, 2.7f, 0.35f, 2.15f);
            foreach (var _ in Box(0f, 2.5f, 2.7f, 0.35f, 2.15f, new BoxOpt { NoMoss = true, Paint = (x, y, top, u, v) => top ? Tc[3] : (Color32?)null })) yield return null;
            PlateFace(X(0f), r.yt1 - 2, r.yf1, 0f);
            Cracks(r.x0, r.x1, r.yt1, r.yf1, 501, Crack.Dead, -6);
            foreach (var _ in Heap(-4.2f, 2.3f, 3.6f, 14, 610)) yield return null;
            foreach (var _ in Heap(4.2f, 2.3f, 3.6f, 14, 611)) yield return null;
            foreach (var _ in Heap(T.FistL.x, T.FistL.y + 0.1f, 3.0f, 10, 612)) yield return null;
            foreach (var _ in Heap(T.FistR.x, T.FistR.y + 0.1f, 3.0f, 10, 613)) yield return null;
            foreach (var _ in Heap(-1.1f, 1.7f, 1.4f, 5, 614)) yield return null;
            foreach (var _ in Heap(1.3f, 1.6f, 1.2f, 4, 615)) yield return null;
        }
    }

    // ====================================================================== the studio: painting in the background

    /// <summary>
    /// Runs the Colossus's paint jobs a few milliseconds a frame (<see cref="Tuning.Colossus.PaintBudgetMs"/>) -
    /// the pieces are large and the stone's noise is dear, so nothing is painted in one frame unless asked.
    /// A job is an iterator over a painter; when it ends its canvas is handed to <c>done</c> on the main thread.
    /// </summary>
    public sealed class ColossusStudio
    {
        sealed class Job { public string Key; public IEnumerator Steps; public ColossusCanvas Cv; public Action<ColossusCanvas> Done; }
        readonly List<Job> _jobs = new();
        readonly System.Diagnostics.Stopwatch _sw = new();

        public bool Busy => _jobs.Count > 0;
        /// <summary>DEV (tests): a bigger budget a frame, so a stepped fight paints ahead quickly. 0 = Tuning's.</summary>
        public static float DevBudgetMs;
        public int Pending => _jobs.Count;
        public bool Has(string key) { foreach (var j in _jobs) if (j.Key == key) return true; return false; }

        /// <summary>Queue a job (or replace the queued one with the same key). <paramref name="first"/> puts it at the front.</summary>
        public void Queue(string key, ColossusCanvas cv, IEnumerable steps, Action<ColossusCanvas> done, bool first = false)
        {
            _jobs.RemoveAll(j => j.Key == key);
            var job = new Job { Key = key, Steps = steps.GetEnumerator(), Cv = cv, Done = done };
            if (first) _jobs.Insert(0, job); else _jobs.Add(job);
        }

        /// <summary>Run a job to the end now (spawn: the first look must be there on the first frame).</summary>
        public static ColossusCanvas Now(ColossusCanvas cv, IEnumerable steps)
        {
            var e = steps.GetEnumerator();
            while (e.MoveNext()) { }
            return cv;
        }

        public void Tick()
        {
            if (_jobs.Count == 0) return;
            _sw.Restart();
            while (_jobs.Count > 0 && _sw.Elapsed.TotalMilliseconds < (DevBudgetMs > 0f ? DevBudgetMs : T.PaintBudgetMs))
            {
                var j = _jobs[0];
                bool more;
                try { more = j.Steps.MoveNext(); }
                catch (Exception e) { Debug.LogException(e); more = false; }
                if (more) continue;
                _jobs.RemoveAt(0);
                j.Done?.Invoke(j.Cv);
            }
        }

        public void Clear() => _jobs.Clear();

        /// <summary>Move a queued job to the front without starting it again.</summary>
        public void Promote(string key)
        {
            int i = _jobs.FindIndex(j => j.Key == key);
            if (i <= 0) return;
            var j = _jobs[i]; _jobs.RemoveAt(i); _jobs.Insert(0, j);
        }
    }

    // ====================================================================== a piece on screen

    /// <summary>
    /// One picture of the Colossus on screen: a sprite of a painted canvas, its corner where the canvas says,
    /// moved by <see cref="Offset"/> (a lift, a slide, a lean) and snapped to the texel grid. Its texture is
    /// kept and refilled when a new canvas of the same size arrives.
    /// </summary>
    public sealed class ColossusPiece : MonoBehaviour
    {
        public SpriteRenderer Sr;
        public Vector2 Offset;
        public float Alpha = 1f;
        [NonSerialized] public ColossusCanvas Shown;
        // kept through a domain reload (the canvas is not): the piece goes on being placed where it was shown
        [SerializeField] Texture2D _tex;
        [SerializeField] Vector2 _corner;
        [SerializeField] float _ppu;
        [SerializeField] bool _pivoted;

        public static ColossusPiece Make(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<ColossusPiece>();
            p.Sr = go.AddComponent<SpriteRenderer>();
            p.Sr.sortingOrder = order;
            p.Sr.enabled = false;
            return p;
        }

        public bool Ready => Sr != null && Sr.sprite != null;

        public void Show(ColossusCanvas cv)
        {
            if (cv == null || Sr == null) return;
            if (_tex == null || _tex.width != cv.W || _tex.height != cv.H || _ppu != cv.Ppu || _pivoted)
            {
                _ppu = cv.Ppu; _pivoted = false;
                if (Sr.sprite != null) Destroy(Sr.sprite);
                if (_tex != null) Destroy(_tex);
                _tex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                Sr.sprite = Sprite.Create(_tex, new Rect(0, 0, cv.W, cv.H), Vector2.zero, cv.Ppu, 0, SpriteMeshType.FullRect);
            }
            _tex.SetPixels32(cv.Px);
            _tex.Apply();
            Shown = cv;
            _corner = cv.Corner; _ppu = cv.Ppu;
            Place();
        }

        /// <summary>A sprite turned about a pivot (the swat's arm): the canvas's own pivot, in texels from its bottom-left.</summary>
        public void ShowPivoted(ColossusCanvas cv, Vector2 pivotTexels)
        {
            if (cv == null || Sr == null) return;
            if (Sr.sprite != null) Destroy(Sr.sprite);
            if (_tex != null) Destroy(_tex);
            _tex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            _tex.SetPixels32(cv.Px);
            _tex.Apply();
            Sr.sprite = Sprite.Create(_tex, new Rect(0, 0, cv.W, cv.H), new Vector2(pivotTexels.x / cv.W, pivotTexels.y / cv.H), cv.Ppu, 0, SpriteMeshType.FullRect);
            _pivoted = true; _ppu = cv.Ppu;
            Shown = cv;
            _corner = Vector2.zero;
        }

        void LateUpdate() => Place();

        void Place()
        {
            if (Sr == null || _ppu <= 0f) return;
            var at = _corner + Offset;
            float u = _ppu;
            transform.position = new Vector3(Mathf.Round(at.x * u) / u, Mathf.Round(at.y * u) / u, 0f);
            var c = Sr.color;
            if (!Mathf.Approximately(c.a, Alpha)) Sr.color = new Color(1f, 1f, 1f, Alpha);
            Sr.enabled = Alpha > 0.002f;
        }

        void OnDestroy()
        {
            if (Sr != null && Sr.sprite != null) Destroy(Sr.sprite);
            if (_tex != null) Destroy(_tex);
        }
    }
}
