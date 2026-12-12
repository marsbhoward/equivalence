using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Convergence.Bosses
{
    // =====================================================================================================================
    // THE KNIGHT (the Colossus redrawn at the player's density, settled 2026-12-12): a port of the look mock's painter
    // (Tools/boss-art/colossus: colossus.js, styles.js, shapes2/3.js, designs3-6.js; artifact YQ8vRdTkPjXixNPj1fVzpy).
    // Screen units as the mock: x across the room (0 its middle), s up the screen (s = y + z). 112.5 texels a unit.
    // Every piece is a lit solid painted back to front; contact lines where one lies over another; the outline last.
    // Pictures are built as a list of jobs, then run a few rows at a time (ColossusStudio), so nothing paints in one go.
    // =====================================================================================================================

    /// <summary>A colour in 0-255 floats, as the mock's arrays.</summary>
    public struct C3
    {
        public double r, g, b;
        public C3(double r, double g, double b) { this.r = r; this.g = g; this.b = b; }
        public static C3 Hex(string h) => new(Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16), Convert.ToInt32(h.Substring(4, 2), 16));
        public static C3 Mix(C3 a, C3 b, double k) => new(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k);
    }

    /// <summary>Light to dark; At(v) in 16 steps (a little banding, as pixel art keeps).</summary>
    public sealed class Ramp
    {
        readonly C3[] _r;
        public Ramp(params string[] hs) { _r = new C3[hs.Length]; for (int i = 0; i < hs.Length; i++) _r[i] = C3.Hex(hs[i]); }
        public int Length => _r.Length;
        public C3 this[int i] => _r[i];
        public C3 At(double v)
        {
            v = Math.Round(KN.Clamp(v, 0, 0.999) * 16) / 16 * (_r.Length - 1);
            int i = Math.Min(_r.Length - 2, (int)Math.Floor(v));
            return C3.Mix(_r[i], _r[i + 1], v - i);
        }
    }

    /// <summary>The mock's noise, to the bit where it can be: the permutation lattice, value noise, fbm, a jittered grid.</summary>
    public static class KN
    {
        public const double G = 112.5;
        static readonly byte[] Perm = new byte[512];
        static readonly float[] Rnd = new float[256];

        static KN()
        {
            uint h = 2463534242u;
            double Nx() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return h / 4294967296.0; }
            var p = new int[256];
            for (int i = 0; i < 256; i++) p[i] = i;
            for (int i = 255; i > 0; i--) { int j = (int)Math.Floor(Nx() * (i + 1)); (p[i], p[j]) = (p[j], p[i]); }
            for (int i = 0; i < 512; i++) Perm[i] = (byte)p[i & 255];
            for (int i = 0; i < 256; i++) Rnd[i] = (float)Nx();
        }

        /// <summary>As the mock's <c>(v | 0)</c>: toward zero, then wrapped to 32 bits.</summary>
        static int I(double v) => (int)(long)v;
        public static double Hash(double x, double y, double s = 0) => Rnd[Perm[Perm[Perm[I(x) & 255] + (I(y) & 255)] + (I(s) & 255)]];

        public static double Vn(double x, double y, double s = 0)
        {
            double xi = Math.Floor(x), yi = Math.Floor(y), xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            double a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v;
        }

        public static double Fbm(double x, double y, double s = 0) => Vn(x, y, s) * 0.55 + Vn(x * 2.1, y * 2.1, s + 7) * 0.28 + Vn(x * 4.3, y * 4.3, s + 13) * 0.17;

        /// <summary>Value noise and its slope (the finite differences the mock takes over 0.6 of a texel, exactly).</summary>
        public static double VnG(double x, double y, double s, out double gx, out double gy)
        {
            double xi = Math.Floor(x), yi = Math.Floor(y), xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            double a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s), k = a - b - c + d;
            gx = ((b - a) + k * v) * 6 * xf * (1 - xf);
            gy = ((c - a) + k * u) * 6 * yf * (1 - yf);
            return a + (b - a) * u + (c - a) * v + k * u * v;
        }

        public static double FbmG(double x, double y, double s, out double gx, out double gy)
        {
            double v = VnG(x, y, s, out double ax, out double ay) * 0.55 + VnG(x * 2.1, y * 2.1, s + 7, out double bx, out double by) * 0.28 + VnG(x * 4.3, y * 4.3, s + 13, out double cx, out double cy) * 0.17;
            gx = ax * 0.55 + bx * 0.28 * 2.1 + cx * 0.17 * 4.3;
            gy = ay * 0.55 + by * 0.28 * 2.1 + cy * 0.17 * 4.3;
            return v;
        }
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        public static double Sm(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

        public struct Cell { public double i, j, cx, cy; }
        public static Cell CellAt(double x, double y, double seed)
        {
            double xi = Math.Floor(x), yi = Math.Floor(y), best = 9;
            var c = new Cell();
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    double cx = xi + i + Hash(xi + i, yi + j, seed) * 0.9, cy = yi + j + Hash(xi + i, yi + j, seed + 1) * 0.9, d = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d < best) { best = d; c.i = xi + i; c.j = yi + j; c.cx = cx; c.cy = cy; }
                }
            return c;
        }

        // the light: from the upper left, toward us
        static readonly double[] LN = Norm(-0.5, 0.62, 0.62);
        public static double Lam(double nx, double ny, double nz) => nx * LN[0] + ny * LN[1] + nz * LN[2];
        public static double[] Norm(double x, double y, double z) { double m = Math.Sqrt(x * x + y * y + z * z); if (m == 0) m = 1; return new[] { x / m, y / m, z / m }; }

        public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
        public static double Groove(double d, double w, double depth) => d < w ? -depth * (1 - (d / w) * (d / w)) : 0;
        public static double Ridge(double d, double w, double hgt) => d < w ? hgt * (1 - (d / w) * (d / w)) : 0;
        public static Func<double, double, double> Cyl(double cx, double hw, double k = 0.45) => (x, s) => k * (1 - ((x - cx) / hw) * ((x - cx) / hw));
        public static Func<double, double, double> Lumpy(double k = 0.14) => (x, s) => (Fbm(x * 1.6, s * 1.6, 5) - 0.5) * k;

        public static double SegD(double x, double s, double ax, double @as, double bx, double bs)
        {
            double dx = bx - ax, ds = bs - @as, l2 = dx * dx + ds * ds; if (l2 == 0) l2 = 1e-6;
            double t = Clamp(((x - ax) * dx + (s - @as) * ds) / l2, 0, 1);
            return Hypot(x - ax - dx * t, s - @as - ds * t);
        }

        public static double LineD(double x, double s, double[][] pts)
        {
            double d = 9;
            for (int i = 1; i < pts.Length; i++) d = Math.Min(d, SegD(x, s, pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1]));
            return d;
        }

        public static double SdPoly(double x, double s, double[][] p)
        {
            double d2 = 1e18; bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                double[] pa = p[j], pb = p[i];
                double ax = pa[0], ay = pa[1], bx = pb[0], by = pb[1], ex = bx - ax, ey = by - ay, l2 = ex * ex + ey * ey; if (l2 == 0) l2 = 1e-6;
                double t = ((x - ax) * ex + (s - ay) * ey) / l2; if (t < 0) t = 0; else if (t > 1) t = 1;
                double qx = x - ax - ex * t, qy = s - ay - ey * t, q = qx * qx + qy * qy;
                if (q < d2) d2 = q;
                if ((ay > s) != (by > s) && x < ax + (s - ay) * ex / (ey == 0 ? 1e-6 : ey)) inside = !inside;
            }
            double d = Math.Sqrt(d2);
            return inside ? -d : d;
        }

        public static double SdEll(double x, double s, double cx, double cs, double rx, double rs) => (Hypot((x - cx) / rx, (s - cs) / rs) - 1) * Math.Min(rx, rs);
        public static double[][] Poly(params double[] xy) { var r = new double[xy.Length / 2][]; for (int i = 0; i < r.Length; i++) r[i] = new[] { xy[i * 2], xy[i * 2 + 1] }; return r; }
    }

    // =================================================================================================== a hit and a part

    /// <summary>What a shape says about a texel: which face, its normal, how far to its edges, and its own extras.</summary>
    public struct Hit
    {
        public int Face;
        public double N0, N1, N2, Dl, Dr, Dt, Db, De;
        public double Along, Across, U, V, A, B, H;
        public int Side;
        public bool Tip, HasA;

        public static Hit Make(int face, double n0, double n1, double n2, double de)
            => new() { Face = face, N0 = n0, N1 = n1, N2 = n2, De = de, Dl = 9, Dr = 9, Dt = 9, Db = 9 };
    }

    public delegate bool Shape(double x, double s, out Hit h);

    /// <summary>A block: front face [x0,x1] x [sb,st], a top face d deep above it; edges rounded by r.</summary>
    public sealed class Block
    {
        public double X0, X1, Sb, St, D, R, EdgeK = 1.1;
        public double? Barrel;
        public bool Open;
    }

    /// <summary>What a piece is: the mock's <c>part</c> object. Defaults as the mock's <c>??</c> and <c>||</c> read them.</summary>
    public sealed class Part
    {
        public double Seed, Moss = 1, Calm = 1, Over, Leak, LitTop = double.NaN;
        public bool NoChip, UpMoss, Lit, SlitLit, Fresh, LipLit, MarkRed;
        public double[] Mark;   // {x, s}: the open palm's ring (or the red square)
        public Block B;
        public double[][] Breaks;
        public Func<double, double, double> Carve, Slit, Cracks, Scars, Cut;
        public Func<double, double, int> Vein;
        public double DomeK = 0.85;

        public Part Clone() => (Part)MemberwiseClone();
        public static Part Up => new() { UpMoss = true };
    }

    /// <summary>The per-texel state a style shades from (the mock's <c>info</c>).</summary>
    public sealed class Info
    {
        public double X, S, Lam, H, CarveH, Val, Groove, GlowK;
        public double N0, N1, N2;
        public int Face, Id;
        public Hit Hit;
        public Part Part;
        public bool HasGlow;
        public C3 Glow;

        public void SetGlow(C3 c, double k) { HasGlow = true; Glow = c; GlowK = k; }
    }

    // ===================================================================================================== a picture

    /// <summary>
    /// A window of the room being painted (the mock's Pic): colour, cover, the piece id and its GROUP (which game piece
    /// the texel goes to), and the light added on top. Taken apart into <see cref="ColossusCanvas"/>es when done.
    /// </summary>
    public sealed class KnightPic
    {
        public readonly double X0, X1, S0, S1;
        public readonly int W, H;
        /// <summary>Colour (3 a texel), cover (0 or 1), the light added on top (3 a texel, saturating): bytes, as the
        /// pictures are big (the kneel's window is 1.4 M texels).</summary>
        public readonly byte[] C, A, Gl;
        public readonly ushort[] Id;
        public readonly byte[] Grp, Tag;

        public KnightPic(double x0, double x1, double s0, double s1)
        {
            X0 = x0; X1 = x1; S0 = s0; S1 = s1;
            W = (int)Math.Ceiling((x1 - x0) * KN.G); H = (int)Math.Ceiling((s1 - s0) * KN.G);
            int n = W * H;
            C = new byte[n * 3]; A = new byte[n]; Gl = new byte[n * 3]; Id = new ushort[n]; Grp = new byte[n]; Tag = new byte[n];
        }

        public double Px(double x) => (x - X0) * KN.G;
        public double Py(double s) => (S1 - s) * KN.G;
        public double Wx(int i) => X0 + (i + 0.5) / KN.G;
        public double Ws(int j) => S1 - (j + 0.5) / KN.G;

        public static byte B8(double v) => (byte)(v <= 0 ? 0 : v >= 255 ? 255 : v + 0.5);

        /// <summary>An opaque texel (every piece paints whole texels).</summary>
        public void Put(int i, int j, C3 c, int id, byte grp, byte tag = 0)
        {
            if (i < 0 || j < 0 || i >= W || j >= H) return;
            int k = j * W + i;
            C[k * 3] = B8(c.r); C[k * 3 + 1] = B8(c.g); C[k * 3 + 2] = B8(c.b); A[k] = 1;
            if (id != 0) Id[k] = (ushort)id;
            Grp[k] = grp; Tag[k] = tag;
        }

        public void AddGlow(int i, int j, C3 c, double k)
        {
            if (i < 0 || j < 0 || i >= W || j >= H) return;
            int q = (j * W + i) * 3;
            Gl[q] = B8(Gl[q] + c.r * k); Gl[q + 1] = B8(Gl[q + 1] + c.g * k); Gl[q + 2] = B8(Gl[q + 2] + c.b * k);
        }

        /// <summary>Everything in one group (255: all), cropped to what it covers, as a sprite's canvas (glow added on top).</summary>
        /// <summary>Each group's texel bounds (x0, x1, y0, y1), recorded as the picture is finished.</summary>
        public int[] Bounds;

        public ColossusCanvas Take(byte grp, Func<double, double, bool> keep = null)
        {
            int i0 = W, i1 = -1, j0 = H, j1 = -1;
            int si0 = 0, si1 = W - 1, sj0 = 0, sj1 = H - 1;
            if (Bounds != null && grp != 255) { si0 = Bounds[grp * 4]; si1 = Bounds[grp * 4 + 1]; sj0 = Bounds[grp * 4 + 2]; sj1 = Bounds[grp * 4 + 3]; if (si1 < 0) return null; }
            for (int j = sj0; j <= sj1; j++)
                for (int i = si0; i <= si1; i++)
                {
                    int k = j * W + i;
                    if (A[k] == 0 || (grp != 255 && Grp[k] != grp)) continue;
                    if (keep != null && !keep(Wx(i), Ws(j))) continue;
                    if (i < i0) i0 = i; if (i > i1) i1 = i; if (j < j0) j0 = j; if (j > j1) j1 = j;
                }
            if (i1 < 0) return null;
            int w = i1 - i0 + 1, h = j1 - j0 + 1;
            var cv = new ColossusCanvas(new Vector2((float)(X0 + i0 / KN.G), (float)(S1 - (j1 + 1) / KN.G)), w, h, (float)KN.G);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int k = j * W + i;
                    if (A[k] == 0 || (grp != 255 && Grp[k] != grp)) continue;
                    if (keep != null && !keep(Wx(i), Ws(j))) continue;
                    int o = (h - 1 - (j - j0)) * w + (i - i0);
                    cv.Px[o] = new Color32(Sat(C[k * 3] + Gl[k * 3]), Sat(C[k * 3 + 1] + Gl[k * 3 + 1]), Sat(C[k * 3 + 2] + Gl[k * 3 + 2]), 255);
                    cv.Own[o] = Tag[k];
                }
            return cv;
        }

        static byte Sat(int v) => (byte)(v > 255 ? 255 : v);
    }

    // =================================================================================================== the painter

    /// <summary>
    /// Paints the Knight. Each picture is a list of jobs (pieces, ferns, halos, the finishing passes) built at once by
    /// the design code, then run a band of rows at a time by <see cref="Run"/>. One painter per picture: its state (the
    /// dullness, the moss, the group being painted, the next piece id) belongs to that picture alone.
    /// </summary>
    public sealed partial class KnightPainter
    {
        const double G = KN.G;
        public static readonly C3 Out = C3.Hex("0e0f0d"), Teal = C3.Hex("4fd9c8"), TealHi = C3.Hex("d4fff8"), Lime = C3.Hex("c4e04a"), LimeD = C3.Hex("36400c");

        public readonly KnightPic P;
        /// <summary>The group the next pieces go to (which game sprite they end up in).</summary>
        public byte Group;
        /// <summary>A mark the next pieces leave in each texel (read back as a canvas's Own: the fist's plate).</summary>
        public byte TagNext;
        int _next = 10;
        readonly List<Func<IEnumerable>> _jobs = new();

        public KnightPainter(KnightPic p) { P = p; MakeMats(); }

        /// <summary>Run every job; yields between bands of rows (a few milliseconds each).</summary>
        public IEnumerable Run()
        {
            foreach (var job in _jobs) foreach (var _ in job()) yield return null;
            _jobs.Clear();
        }

        void Job(Func<IEnumerable> j) => _jobs.Add(j);
        void Act(Action a) => _jobs.Add(() => Once(a));
        static IEnumerable Once(Action a) { a(); yield break; }

        // ------------------------------------------------------------------ a piece: shape(x, s) -> hit or none; the style shades it

        /// <summary>Texels of work between yields (a step must stay well inside a frame's paint budget).</summary>
        const int Work = 5000;

        /// <summary>The one group this picture is for (0: all). Pieces of other groups are painted as SILHOUETTES only -
        /// their outline and place in the order, for the contact lines and shade they leave on it - not shaded.</summary>
        public byte Only;

        public int Piece(double[] box, Shape shape, Mat st, Part part)
        {
            int id = _next++;
            byte grp = Group, tag = TagNext;
            bool ghost = Only != 0 && grp != Only;
            Job(() => PieceRun(id, box, shape, st, part, grp, tag, ghost));
            return id;
        }

        /// <summary>DEV: what the paint costs, by stage (ticks), when <see cref="Prof"/> is on.</summary>
        public static bool Prof;
        public static long TShape, TSurf, TShade, TTexels;

        IEnumerable PieceRun(int id, double[] box, Shape shape, Mat st, Part part, byte grp, byte tag, bool ghost)
        {
            var sw = Prof ? System.Diagnostics.Stopwatch.StartNew() : null;
            var P = this.P;
            int i0 = (int)KN.Clamp(Math.Floor(P.Px(box[0])) - 2, 0, P.W - 1), i1 = (int)KN.Clamp(Math.Ceiling(P.Px(box[1])) + 2, 0, P.W - 1);
            int j0 = (int)KN.Clamp(Math.Floor(P.Py(box[3])) - 2, 0, P.H - 1), j1 = (int)KN.Clamp(Math.Ceiling(P.Py(box[2])) + 2, 0, P.H - 1);
            double e = 0.6 / G;
            var painted = new List<int>();
            var info = new Info();
            int work = 0;
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    double x = P.Wx(i), s = P.Ws(j);
                    long t0 = sw != null ? sw.ElapsedTicks : 0;
                    bool inside = shape(x, s, out var hit);
                    if (sw != null) TShape += sw.ElapsedTicks - t0;
                    if (!inside) continue;
                    if (st.Chip != 0 && hit.De < st.Chip * 1.6 && !part.NoChip)
                    {
                        double c0 = st.Chip * (0.35 + KN.Fbm(x * 2.6 + id, s * 2.6, 91));
                        if (hit.De < c0 * (0.5 + 0.5 * KN.Vn(x * 9, s * 9, 92)) && hit.De < st.Chip) continue;
                    }
                    if (ghost) { int g = (j * P.W + i) * 3; P.Gl[g] = P.Gl[g + 1] = P.Gl[g + 2] = 0; P.Put(i, j, Out, id, grp); continue; }
                    info.X = x; info.S = s; info.Face = hit.Face; info.Hit = hit; info.Part = part; info.Id = id;
                    info.Lam = 0; info.H = 0; info.CarveH = 0; info.Val = 0; info.Groove = 0; info.HasGlow = false; info.GlowK = 0;
                    long t1 = sw != null ? sw.ElapsedTicks : 0;
                    double calm = part.Calm, h0 = st.SurfG(x, s, e, info, out double hx, out double hs) * calm; hx *= calm; hs *= calm;
                    if (sw != null) { TSurf += sw.ElapsedTicks - t1; TTexels++; }
                    double ch = 0, cx = 0, cs = 0;
                    if (part.Carve != null) { ch = part.Carve(x, s); cx = part.Carve(x + e, s) - ch; cs = part.Carve(x, s + e) - ch; }
                    double K = 1 / e * (st.Relief != 0 ? st.Relief : 1);
                    var n = KN.Norm(hit.N0 - (hx + cx) * K, hit.N1 - (hs + cs) * K, hit.N2);
                    double lam = KN.Lam(n[0], n[1], n[2]);
                    info.N0 = n[0]; info.N1 = n[1]; info.N2 = n[2]; info.Lam = lam; info.H = h0; info.CarveH = ch;
                    info.Val = 0.92 - lam * 0.95 + (hit.Face == 0 && part.B != null ? KN.Clamp(0.5 - hit.Db, 0, 0.5) * 0.22 : 0);
                    long t2 = sw != null ? sw.ElapsedTicks : 0;
                    var c = st.Shade(info);
                    if (sw != null) TShade += sw.ElapsedTicks - t2;
                    int q = (j * P.W + i) * 3; P.Gl[q] = P.Gl[q + 1] = P.Gl[q + 2] = 0;   // a piece laid over another hides its light
                    P.Put(i, j, c, id, grp, tag);
                    painted.Add(j * P.W + i);
                    if (info.HasGlow) P.AddGlow(i, j, info.Glow, info.GlowK != 0 ? info.GlowK : 1);
                }
                work += ghost ? (i1 - i0) / 4 : i1 - i0;
                if (work >= Work) { work = 0; yield return null; }
            }
            if (ghost) yield break;
            // a contact line where this piece lies over one painted before it
            int W = P.W, N = P.A.Length;
            bool Under(int q) => q >= 0 && q < N && P.A[q] != 0 && P.Id[q] != 0 && P.Id[q] < id;
            int done = 0;
            foreach (int k in painted)
            {
                if (++done % (Work * 8) == 0) yield return null;
                if (P.Id[k] != id) continue;
                if (!(Under(k - 1) || Under(k + 1) || Under(k - W) || Under(k + W))) continue;
                P.C[k * 3] = KnightPic.B8(P.C[k * 3] + (Out.r - P.C[k * 3]) * 0.6); P.C[k * 3 + 1] = KnightPic.B8(P.C[k * 3 + 1] + (Out.g - P.C[k * 3 + 1]) * 0.6); P.C[k * 3 + 2] = KnightPic.B8(P.C[k * 3 + 2] + (Out.b - P.C[k * 3 + 2]) * 0.6);
            }
        }

        // ------------------------------------------------------------------ shapes

        public static Shape BlockShape(Block b) => (double x, double s, out Hit h) =>
        {
            h = default;
            if (x < b.X0 || x > b.X1) return false;
            double dl = x - b.X0, dr = b.X1 - x, r = b.R, k = b.EdgeK;
            if (s >= b.Sb && s <= b.St)
            {
                double dt = b.St - s, db = s - b.Sb, de = Math.Min(Math.Min(dl, dr), Math.Min(db, b.D > 0 ? 9 : dt));
                double n0 = ((x - (b.X0 + b.X1) / 2) / ((b.X1 - b.X0) / 2)) * (b.Barrel ?? 0.55), n1 = -0.16, n2 = 1;
                if (dl < r) n0 -= (1 - dl / r) * k; if (dr < r) n0 += (1 - dr / r) * k;
                if (b.D > 0 && dt < r) { double q = 1 - dt / r; n1 += q * 1.5; n2 -= q * 0.3; }
                if (db < r * 0.5) n1 -= (1 - db / (r * 0.5)) * 0.7;
                double cr = r * 0.8;
                if (db < cr && (dl < cr || dr < cr) && KN.Hypot(cr - Math.Min(dl, dr), cr - db) > cr) return false;
                if (!(b.D > 0) && !b.Open && dt < cr && (dl < cr || dr < cr) && KN.Hypot(cr - Math.Min(dl, dr), cr - dt) > cr) return false;
                h = new Hit { Face = 0, N0 = n0, N1 = n1, N2 = n2, Dl = dl, Dr = dr, Dt = dt, Db = db, De = de };
                return true;
            }
            if (b.D > 0 && s > b.St && s <= b.St + b.D)
            {
                double df = s - b.St, dk = b.St + b.D - s, de = Math.Min(Math.Min(dl, dr), dk);
                double n0 = ((x - (b.X0 + b.X1) / 2) / ((b.X1 - b.X0) / 2)) * (b.Barrel ?? 0.32) * 0.6, n1 = 1, n2 = 0.5;
                if (df < r) { double q = 1 - df / r; n1 -= q * 0.55; n2 += q * 0.55; }
                if (dl < r) n0 -= (1 - dl / r) * k; if (dr < r) n0 += (1 - dr / r) * k;
                if (dk < r) n1 += (1 - dk / r) * 0.8;
                double cr = r;
                if (dk < cr && (dl < cr || dr < cr) && KN.Hypot(cr - Math.Min(dl, dr), cr - dk) > cr) return false;
                h = new Hit { Face = 1, N0 = n0, N1 = n1, N2 = n2, Dl = dl, Dr = dr, Dt = df, Db = dk, De = de };
                return true;
            }
            return false;
        };

        public int BlockP(Block b, Mat st, Part part)
        {
            var p = part.Clone(); p.B = b;
            return Piece(new[] { b.X0, b.X1, b.Sb, b.St + b.D }, BlockShape(b), st, p);
        }

        /// <summary>A solid: its outline from sd, raised round its edge (R units), with an optional swell.</summary>
        public static Shape SolidShape(Func<double, double, double> sd, double R, Func<double, double, double> swell)
        {
            double HAt(double x, double s) { double d = sd(x, s); if (d >= 0) return -1; double hh = R * Math.Sqrt(KN.Clamp(-d / R, 0, 1)); if (swell != null) hh += swell(x, s); return hh; }
            double e = 0.9 / G;
            // deep inside (the outline's samples a step away all still past R), the edge's roll is flat: the slope is
            // the swell's alone - the same numbers as sampling the outline, without it
            double deep = R + 0.06;
            return (double x, double s, out Hit h) =>
            {
                h = default;
                double d = sd(x, s); if (d >= 0) return false;
                double hh, hx, hs;
                if (-d > deep)
                {
                    double sw0 = swell != null ? swell(x, s) : 0;
                    hh = R + sw0;
                    hx = swell != null ? swell(x + e, s) - swell(x - e, s) : 0;
                    hs = swell != null ? swell(x, s + e) - swell(x, s - e) : 0;
                }
                else { hh = HAt(x, s); hx = Math.Max(0, HAt(x + e, s)) - Math.Max(0, HAt(x - e, s)); hs = Math.Max(0, HAt(x, s + e)) - Math.Max(0, HAt(x, s - e)); }
                h = Hit.Make(0, -hx / (2 * e) * 0.9, -hs / (2 * e) * 0.9 - 0.12, 1, -d); h.H = hh;
                return true;
            };
        }

        public int Solid(double[] box, Func<double, double, double> sd, Mat st, Part part, double R = 0.4, Func<double, double, double> swell = null)
            => Piece(box, SolidShape(sd, R, swell), st, part);

        public static Shape TubeShape(double[][] T) => (double x, double s, out Hit h) =>
        {
            h = default;
            double best = -1e9, qx = 0, qs = 0, qr = 1, along = 0, vx = 0, vy = 1, acc = 0;
            for (int i = 0; i < T.Length - 1; i++)
            {
                double ax = T[i][0], ay = T[i][1], ar = T[i][2], bx = T[i + 1][0], by = T[i + 1][1], br = T[i + 1][2], dx = bx - ax, dy = by - ay, L2 = dx * dx + dy * dy, m = Math.Max(ar, br) + 0.05;
                if (L2 == 0) L2 = 1e-6;
                if (x < Math.Min(ax, bx) - m || x > Math.Max(ax, bx) + m || s < Math.Min(ay, by) - m || s > Math.Max(ay, by) + m) { acc += Math.Sqrt(L2); continue; }
                double t = KN.Clamp(((x - ax) * dx + (s - ay) * dy) / L2, 0, 1), px = ax + dx * t, py = ay + dy * t, r = ar + (br - ar) * t, sc = r * r - ((x - px) * (x - px) + (s - py) * (s - py));
                if (sc > best) { best = sc; qx = px; qs = py; qr = r; along = acc + t * Math.Sqrt(L2); vx = dx; vy = dy; }
                acc += Math.Sqrt(L2);
            }
            if (best <= 0) return false;
            double u = (x - qx) / qr, v = (s - qs) / qr, nz = Math.Sqrt(Math.Max(0.03, 1 - u * u - v * v)), l = KN.Hypot(vx, vy); if (l == 0) l = 1;
            h = Hit.Make(0, u * 0.9, v * 0.9, nz, qr - KN.Hypot(x - qx, s - qs));
            h.Along = along; h.Across = (u * -vy + v * vx) / l;
            return true;
        };

        public int Tube(double[][] T, Mat st, Part part)
        {
            double a = 1e9, b = -1e9, c = 1e9, d = -1e9;
            foreach (var t in T) { a = Math.Min(a, t[0] - t[2]); b = Math.Max(b, t[0] + t[2]); c = Math.Min(c, t[1] - t[2]); d = Math.Max(d, t[1] + t[2]); }
            var p = part.Clone(); p.NoChip = true;
            return Piece(new[] { a, b, c, d }, TubeShape(T), st, p);
        }

        public int Dome(double cx, double cs, double rx, double rs, Mat st, Part part)
        {
            double k = part.DomeK;
            Shape sh = (double x, double s, out Hit h) =>
            {
                h = default;
                double u = (x - cx) / rx, v = (s - cs) / rs, r2 = u * u + v * v; if (r2 > 1) return false;
                h = Hit.Make(0, u * k, v * k, Math.Sqrt(1 - r2), (1 - Math.Sqrt(r2)) * Math.Min(rx, rs)); h.U = u; h.V = v;
                return true;
            };
            var p = part.Clone(); p.NoChip = true;
            return Piece(new[] { cx - rx, cx + rx, cs - rs, cs + rs }, sh, st, p);
        }

        /// <summary>A crystal: a long six-sided prism with a pointed end, seen as four flat faces.</summary>
        public int Crystal(double cx, double cs, double ang, double len, double w, Mat st, Part part)
        {
            double dx = Math.Cos(ang), dy = Math.Sin(ang), px = -dy, py = dx;
            Shape sh = (double x, double s, out Hit h) =>
            {
                h = default;
                double a = (x - cx) * dx + (s - cs) * dy, b = (x - cx) * px + (s - cs) * py; if (a < 0 || a > len) return false;
                double body = len * 0.68, half = a < body ? w * (0.7 + 0.3 * a / body) : w * (len - a) / (len - body); if (Math.Abs(b) > half) return false;
                int side = b < 0 ? -1 : 1; bool tip = a > body;
                double n0 = px * side * 0.62, n1 = py * side * 0.62, n2 = 0.78; if (tip) { n0 += dx * 0.55; n1 += dy * 0.55; }
                h = Hit.Make(0, n0, n1, n2, Math.Min(Math.Min(half - Math.Abs(b), a), len - a)); h.Side = side; h.Tip = tip; h.A = a / len; h.B = b / w; h.HasA = true;
                return true;
            };
            var p = part.Clone(); p.NoChip = true;
            double ex = cx + dx * len, es = cs + dy * len;   // its own box: base to tip, w either side
            return Piece(new[] { Math.Min(cx, ex) - w, Math.Max(cx, ex) + w, Math.Min(cs, es) - w, Math.Max(cs, es) + w }, sh, st, p);
        }

        /// <summary>A cluster: n crystals fanned about a direction.</summary>
        public void Cluster(double cx, double cs, int n, double size, double ang, double spread, double seed, Mat st, Part part = null)
        {
            part ??= new Part();
            for (int i = 0; i < n; i++)
            {
                double t = n > 1 ? (double)i / (n - 1) - 0.5 : 0, a = ang + t * spread + (KN.Hash(i, 1, seed) - 0.5) * 0.25, l = size * (0.55 + KN.Hash(i, 2, seed) * 0.6) * (1 - Math.Abs(t) * 0.5);
                Crystal(cx + t * size * 0.5, cs, a, l, l * 0.2, st, part);
            }
        }

        // ------------------------------------------------------------------ other marks: halos, ferns

        /// <summary>A soft spot of light, radius r units.</summary>
        public void Halo(double x, double s, double r, C3 c, double k)
        {
            Act(() =>
            {
                double R = r * G, cx = P.Px(x), cy = P.Py(s);
                for (int j = (int)Math.Floor(cy - R); j <= cy + R; j++)
                    for (int i = (int)Math.Floor(cx - R); i <= cx + R; i++)
                    {
                        double d = KN.Hypot(i + 0.5 - cx, j + 0.5 - cy) / R;
                        if (d < 1) P.AddGlow(i, j, c, k * (1 - d) * (1 - d));
                    }
            });
        }

        static readonly C3 Fern1 = C3.Hex("6f9a3a"), Fern2 = C3.Hex("4a7028"), Fern3 = C3.Hex("2c4818");

        /// <summary>A fern frond, drawn flat: a curved stem, leaflets along it.</summary>
        public void Fern(double x0, double s0, double ang, double len, double seed)
        {
            byte grp = Group;
            Act(() =>
            {
                double flip = KN.Hash(1, 2, seed) > 0.5 ? 1 : -1;
                for (double t = 0; t <= 1; t += 0.5 / (len * G))
                {
                    double a = ang + t * 0.9 * flip, x = x0 + Math.Cos(ang) * len * t + Math.Cos(a) * 0.1 * t, s = s0 + Math.Sin(ang) * len * t + Math.Sin(a) * 0.25 * t * t;
                    P.Put((int)Math.Floor(P.Px(x)), (int)Math.Floor(P.Py(s)), Fern3, 2, grp);
                    if ((long)Math.Floor(t * len * G) % 7 == 0)
                        foreach (int side in new[] { -1, 1 })
                        {
                            double la = a + side * 1.25, ll = (1 - t) * 0.28 + 0.05;
                            for (double u = 0; u < ll; u += 0.5 / G)
                            {
                                double lx = x + Math.Cos(la) * u, ls = s + Math.Sin(la) * u - u * u * 0.4;
                                for (int w = -1; w <= 1; w++) P.Put((int)Math.Floor(P.Px(lx)), (int)Math.Floor(P.Py(ls)) + w, w < 0 ? Fern1 : w > 0 ? Fern3 : Fern2, 2, grp);
                            }
                        }
                }
            });
        }

        // ------------------------------------------------------------------ the finishing passes

        /// <summary>Shade under what hangs over: a texel below a piece that lies in front of it darkens, more the closer.</summary>
        public void Occlude(double reach = 0.32, double k = 0.42)
        {
            Job(() => OccludeRun(reach, k));
        }

        IEnumerable OccludeRun(double reach, double k)
        {
            int W = P.W, H = P.H, N = (int)Math.Round(reach * G);
            for (int i = 0; i < W; i++)
            {
                int ov = 0, ovJ = 0, prev = 0;
                for (int j = 0; j < H; j++)
                {
                    int q = j * W + i; if (P.A[q] == 0) { prev = 0; ov = 0; continue; }
                    int id = P.Id[q];
                    if (prev > id) { ov = prev; ovJ = j; }
                    if (ov != 0 && id < ov && j - ovJ < N) { double f = (1 - (double)(j - ovJ) / N) * k; for (int t = 0; t < 3; t++) P.C[q * 3 + t] = KnightPic.B8(P.C[q * 3 + t] * (1 - f)); }
                    else if (id >= ov) ov = 0;
                    prev = id;
                }
                if (i % Math.Max(1, Work * 8 / Math.Max(1, H)) == 0) yield return null;
            }
        }

        /// <summary>The room's cool light behind it, along the right and lower edges.</summary>
        public void Rim() => Job(RimRun);

        IEnumerable RimRun()
        {
            int W = P.W, H = P.H, rows = Math.Max(1, Work * 6 / Math.Max(1, W));
            for (int j = 1; j < H - 1; j++)
            {
                for (int i = 1; i < W - 1; i++)
                {
                    int k = j * W + i; if (P.A[k] == 0) continue;
                    if (P.A[k + 1] == 0 || P.A[k + W] == 0) { P.C[k * 3] = KnightPic.B8(P.C[k * 3] + (168 - P.C[k * 3]) * 0.28); P.C[k * 3 + 1] = KnightPic.B8(P.C[k * 3 + 1] + (196 - P.C[k * 3 + 1]) * 0.28); P.C[k * 3 + 2] = KnightPic.B8(P.C[k * 3 + 2] + (214 - P.C[k * 3 + 2]) * 0.28); }
                }
                if (j % rows == 0) yield return null;
            }
        }

        /// <summary>The outline round everything; each outline texel goes to the group of the piece it rings. Then
        /// each group's bounds, for taking it apart.</summary>
        public void Finish(int outline = 2) => Job(() => FinishRun(outline));

        IEnumerable FinishRun(int outline)
        {
            int W = P.W, H = P.H, rows = Math.Max(1, Work * 4 / Math.Max(1, W));
            var add = new List<(int k, byte g)>();
            for (int pass = 0; pass < outline; pass++)
            {
                add.Clear();
                for (int j = 1; j < H - 1; j++)
                {
                    for (int i = 1; i < W - 1; i++)
                    {
                        int k = j * W + i; if (P.A[k] != 0) continue;
                        int best = -1, bestId = -1;
                        if (P.A[k - 1] != 0 && P.Id[k - 1] > bestId) { bestId = P.Id[k - 1]; best = k - 1; }
                        if (P.A[k + 1] != 0 && P.Id[k + 1] > bestId) { bestId = P.Id[k + 1]; best = k + 1; }
                        if (P.A[k - W] != 0 && P.Id[k - W] > bestId) { bestId = P.Id[k - W]; best = k - W; }
                        if (P.A[k + W] != 0 && P.Id[k + W] > bestId) { bestId = P.Id[k + W]; best = k + W; }
                        if (best >= 0) add.Add((k, P.Grp[best]));
                    }
                    if (j % rows == 0) yield return null;
                }
                foreach (var (k, g) in add) { P.C[k * 3] = KnightPic.B8(Out.r); P.C[k * 3 + 1] = KnightPic.B8(Out.g); P.C[k * 3 + 2] = KnightPic.B8(Out.b); P.A[k] = 1; P.Grp[k] = g; }
                yield return null;
            }
            // the bounds of every group
            var b = P.Bounds = new int[256 * 4];
            for (int g = 0; g < 256; g++) { b[g * 4] = W; b[g * 4 + 1] = -1; b[g * 4 + 2] = H; b[g * 4 + 3] = -1; }
            for (int j = 0; j < H; j++)
            {
                for (int i = 0; i < W; i++)
                {
                    int k = j * W + i; if (P.A[k] == 0) continue;
                    int g = P.Grp[k] * 4;
                    if (i < b[g]) b[g] = i; if (i > b[g + 1]) b[g + 1] = i; if (j < b[g + 2]) b[g + 2] = j; if (j > b[g + 3]) b[g + 3] = j;
                }
                if (j % (rows * 2) == 0) yield return null;
            }
        }

        /// <summary>The usual close: shade under overhangs, the rim of the room's light, the two-texel outline.</summary>
        public void Close() { Occlude(); Rim(); Finish(2); }
    }
}

namespace Convergence.Bosses
{
    public sealed partial class KnightPainter
    {
        /// <summary>Paint a picture start to end now (tests, and a piece needed this frame).</summary>
        public static KnightPainter Now(KnightPic pic, Action<KnightPainter> design, bool close = true)
        {
            var p = new KnightPainter(pic);
            design(p);
            if (close) p.Close();
            foreach (var _ in p.Run()) { }
            return p;
        }

        /// <summary>DEV: the whole picture over the mock page's background, as a PNG (to hold against the mock's).</summary>
        public static void DevPng(KnightPic P, string path)
        {
            var tex = new Texture2D(P.W, P.H, TextureFormat.RGBA32, false);
            var px = new Color32[P.W * P.H];
            for (int j = 0; j < P.H; j++)
                for (int i = 0; i < P.W; i++)
                {
                    int k = j * P.W + i;
                    int r = 17, g = 19, b = 24;   // the mock's dark background
                    if (P.A[k] != 0) { r = P.C[k * 3]; g = P.C[k * 3 + 1]; b = P.C[k * 3 + 2]; }
                    r += P.Gl[k * 3]; g += P.Gl[k * 3 + 1]; b += P.Gl[k * 3 + 2];
                    px[(P.H - 1 - j) * P.W + i] = new Color32((byte)Math.Min(255, r), (byte)Math.Min(255, g), (byte)Math.Min(255, b), 255);
                }
            tex.SetPixels32(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
