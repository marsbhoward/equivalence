using System;
using System.Collections.Generic;
using UnityEngine;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Fortuna painted at the player's density (the user's redesign, signed off 2026-12-11 over 41 rounds; BOSSES.md
    /// "The redraw at the player's density"). The mock's painter (Tools/boss-art/fortuna/: engine.inc, fortuna.js,
    /// mail.js, drape.js, views.js, side.js, mailviews.js, drapeviews.js, bust.js) ported line for line, only the
    /// settled paths: the three outfits (the Court, the Mail, the Drape), their four views, the one bust (size B), the
    /// head P2, the tail from the tailbone (the Court's from her cat hip).
    ///
    /// Local coordinates are the mock's body texels: lx right of her centre line (the viewer's right, HER LEFT, the cat
    /// half, face on), ly DOWN, the feet at 0, the crown at -58. Four frame pixels to a texel. <see cref="MirX"/> turns
    /// her to face left on screen (the profile's cat half, the back), the light staying at the screen's upper left; a
    /// vertical warp below the chest (<see cref="WarpOn"/>) shortens the torso and lengthens the legs, switched off for
    /// the painters that keep their own lengths (the arms, the tail).
    ///
    /// This file: the frame, the mapping, the light, the planes, the lit mass and the tube, strokes, the shape helpers
    /// and <see cref="Finish"/>. The drawing lives in the FortunaPaint.*.cs partials.
    /// </summary>
    public static partial class FortunaPainter
    {
        public const int S = 4, W = 320, H = 350, CX = 150, TOP = 308, NPX = W * H;

        // ------------------------------------------------------------------ the mapping (the mock's PX/PY/LX/LY)

        /// <summary>1 face on; -1 mirrored on screen; the profile draws its body at +-1.25 (<see cref="SideW"/>).</summary>
        static float MirX = 1f;
        /// <summary>The warp below the chest (round 5): on, and where the crotch is pulled up to (round 5's pick, -26.4).</summary>
        static bool WarpOn = true;
        const float WK = -41f, WC0 = -22.4f, WarpC = -26.4f;

        static float Wy(float ly)
        {
            if (!WarpOn || ly <= WK) return ly;
            return ly <= WC0 ? WK + (ly - WK) * (WarpC - WK) / (WC0 - WK) : WarpC + (ly - WC0) * WarpC / WC0;
        }
        static float Uy(float y)
        {
            if (!WarpOn || y <= WK) return y;
            return y <= WarpC ? WK + (y - WK) * (WC0 - WK) / (WarpC - WK) : WC0 + (y - WarpC) * WC0 / WarpC;
        }
        static float PX(float lx) => CX + MirX * lx * S;
        static float PY(float ly) => TOP + Wy(ly) * S;
        static float LX(int x) => (x + 0.5f - CX) / (MirX * S);
        static float LY(int y) => Uy((y + 0.5f - TOP) / S);
        static int Round(float v) => Mathf.FloorToInt(v + 0.5f);   // JS Math.round
        static int PXi(float lx) => Round(PX(lx) - 0.5f);
        static int PYi(float ly) => Round(PY(ly) - 0.5f);

        // ------------------------------------------------------------------ maths

        static float Cl(float v, float a, float b) => v < a ? a : v > b ? b : v;
        static float Cl01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float Sm(float t) => WP.Sm(t);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static Vector2 Lerp2(Vector2 a, Vector2 b, float t) => new(Lerp(a.x, b.x, t), Lerp(a.y, b.y, t));
        static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        static float Sq(float v) => v * v;
        static float Exp(float v) => Mathf.Exp(v);
        static float G(float d, float w) => Mathf.Exp(-Sq(d / w));
        static float Hash(int x, int y, int s = 0) => WP.Hash(x, y, s);
        static float Vn(float x, float y, int s = 0) => WP.Vn(x, y, s);
        static float Fbm(float x, float y, int s = 0) => Vn(x, y, s) * 0.6f + Vn(x * 2.1f, y * 2.1f, s + 7) * 0.28f + Vn(x * 4.3f, y * 4.3f, s + 13) * 0.12f;
        static int Fl(float v) => Mathf.FloorToInt(v);
        /// <summary>JS's % (the sign of the dividend).</summary>
        static float Mod(float a, float b) => a % b;

        // ------------------------------------------------------------------ colour

        static Color Hex(string h) => new(Convert.ToByte(h.Substring(0, 2), 16) / 255f, Convert.ToByte(h.Substring(2, 2), 16) / 255f, Convert.ToByte(h.Substring(4, 2), 16) / 255f, 1f);
        static Color Rgb(float r, float g, float b) => new(r / 255f, g / 255f, b / 255f, 1f);
        static Color Mix(Color a, Color b, float k) => new(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, 1f);
        /// <summary>The mock's "no colour here" (a shade that returns nothing paints nothing).</summary>
        static readonly Color Skip = new(0f, 0f, 0f, -1f);
        static bool Skipped(Color c) => c.a < 0f;

        static readonly Color White = Color.white, Out = Hex("0d0b0e");
        static readonly Vector3 L = new Vector3(-0.55f, 0.65f, 0.55f).normalized;
        static readonly Vector3 HV = new Vector3(L.x, L.y, L.z + 1f).normalized;
        static float Spec(Vector3 n, float p) => Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, HV)), p);

        // ------------------------------------------------------------------ the planes

        /// <summary>WreathePainter's plane, plus the layer that wrote each texel last (<see cref="Owner"/>), so one layer can
        /// be painted over the layers beneath it - their contact lines and outlines as the whole figure has them - and lifted
        /// out on its own.</summary>
        public sealed class Plane
        {
            public readonly int Wd, Ht;
            public readonly Color[] C; public readonly float[] A; public readonly byte[] L, O;
            public Plane(int w, int h) { Wd = w; Ht = h; C = new Color[w * h]; A = new float[w * h]; L = new byte[w * h]; O = new byte[w * h]; }
            public void Clear() { Array.Clear(A, 0, A.Length); Array.Clear(L, 0, L.Length); Array.Clear(O, 0, O.Length); }
            public void Put(float fx, float fy, Color c, float a = 1f, byte l = 0)
            {
                int x = Round(fx), y = Round(fy);
                if (x < 0 || y < 0 || x >= Wd || y >= Ht || a <= 0.004f) return;
                int i = y * Wd + x; float o = A[i];
                if (a >= 1f || o <= 0f) { C[i] = c; A[i] = a >= 1f ? 1f : a; }
                else { float na = o + a * (1f - o), k = a / na; C[i] = Color.LerpUnclamped(C[i], c, k); A[i] = na; }
                if (l != 0) L[i] = l;
                O[i] = Owner;
            }
        }
        /// <summary>The layer painting now (its index + 1; 0 none).</summary>
        static byte Owner;

        static Plane _back, _body, _front, _comp, _lift;
        static bool[] _hole;
        static Plane Back => _back ??= new Plane(W, H);
        static Plane Body => _body ??= new Plane(W, H);
        static Plane Front => _front ??= new Plane(W, H);
        static Plane Comp => _comp ??= new Plane(W, H);
        static Plane Lift => _lift ??= new Plane(W, H);
        /// <summary>See-through gaps in the mail: no outline, no rim round them.</summary>
        static bool[] Hole => _hole ??= new bool[NPX];
        static int _next = 10;
        /// <summary>A fresh id. The mock keeps ids in bytes but compares the full number, so past 255 a mass never gets a
        /// contact line; ints here do the same.</summary>
        static int NextId() => _next++;

        static void Put(Plane B, int x, int y, Color c, float a = 1f) => B.Put(x, y, c, a);
        /// <summary>A texel in body units, its centre.</summary>
        static void At(Plane B, float lx, float ly, Color c, float a = 1f) => B.Put(PX(lx) - 0.5f, PY(ly) - 0.5f, c, a);
        static void Over(Plane to, Plane src)
        {
            for (int i = 0; i < NPX; i++) { float a = src.A[i]; if (a <= 0f) continue; to.Put(i % W, i / W, src.C[i], a); }
        }

        // ------------------------------------------------------------------ a lit mass

        /// <summary>What a shade reads at one pixel: its body point, the height, the normal, the light's value (0 lit .. 1
        /// dark-ish); a shade may set <see cref="Alpha"/>. One instance, reused.</summary>
        sealed class Info { public float Lx, Ly, H, Lam, Val, Alpha; public Vector3 N; public int X, Y; }
        static readonly Info _info = new();
        static float[] _f = new float[0];
        static readonly List<int> _painted = new();

        sealed class MassOpt { public float K = 1f, Base = 1.12f, Contact = 0.55f; public bool NoContact; public byte Id; }
        static readonly MassOpt _opt0 = new();

        /// <summary>The pixels a mass over this box reads: its field is asked from (x0 - 2, y0 - 2), w by hh.</summary>
        static void MassBox(float b0, float b1, float b2, float b3, out int x0, out int y0, out int w, out int hh)
        {
            x0 = (int)Cl(Fl(Mathf.Min(PX(b0), PX(b2))) - 3, 2, W - 3); int x1 = (int)Cl(Mathf.CeilToInt(Mathf.Max(PX(b0), PX(b2))) + 3, 2, W - 3);
            y0 = (int)Cl(Fl(PY(b1)) - 3, 2, H - 3); int y1 = (int)Cl(Mathf.CeilToInt(PY(b3)) + 3, 2, H - 3);
            w = x1 - x0 + 5; hh = y1 - y0 + 5;
        }
        /// <summary>The pixel a mass's field is being asked for (a tube reads its rasterised nearest point there).</summary>
        static int _mx, _my;

        /// <summary>A part: the field's height h (body texels, &gt; 0 inside) over a box; the shade gives its colour. A
        /// contact line where it lies over a part painted before it (a lower id).</summary>
        static void Mass(Plane B, int id, float b0, float b1, float b2, float b3, Func<float, float, float> field, Func<Info, Color> shade, float k = 1f, float contact = 0.55f, bool noContact = false, float bas = 1.12f)
        {
            MassBox(b0, b1, b2, b3, out int x0, out int y0, out int w, out int hh);
            if (w <= 4 || hh <= 4) return;
            if (_f.Length < w * hh) _f = new float[w * hh];
            var F = _f;
            for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) { _mx = x0 - 2 + x; _my = y0 - 2 + y; F[y * w + x] = field(LX(_mx), LY(_my)); }
            float Hc(int i) => F[i] > 0f ? F[i] : 0f;
            _painted.Clear();
            var info = _info;
            for (int y = 2; y < hh - 2; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    int i = y * w + x; float h = F[i]; if (h <= 0f) continue;
                    float gx = (Hc(i + 2) + Hc(i + 1) - Hc(i - 1) - Hc(i - 2)) / 1.5f, gy = (Hc(i + 2 * w) + Hc(i + w) - Hc(i - w) - Hc(i - 2 * w)) / 1.5f;
                    var n = new Vector3(-gx * k, gy * k, 1f).normalized;
                    float lam = Vector3.Dot(n, L);
                    int X = x0 - 2 + x, Y = y0 - 2 + y;
                    info.Lx = LX(X); info.Ly = LY(Y); info.H = h; info.N = n; info.Lam = lam; info.Val = bas - lam * 1.1f; info.X = X; info.Y = Y; info.Alpha = 1f;
                    var c = shade(info); if (Skipped(c)) continue;
                    B.Put(X, Y, c, info.Alpha, (byte)id); _painted.Add(Y * W + X);
                }
            if (noContact) return;
            foreach (int i in _painted)
            {
                if (B.L[i] != id) continue;   // an id past 255 is never its own stored byte
                if (Under(B, i - 1, id) || Under(B, i + 1, id) || Under(B, i - W, id) || Under(B, i + W, id)) B.C[i] = Mix(B.C[i], Out, contact);
            }
        }
        static bool Under(Plane B, int j, int id) => j >= 0 && j < NPX && B.A[j] > 0.5f && B.L[j] != 0 && B.L[j] != id && B.L[j] < id;

        /// <summary>The mock's part(): a mass on the body plane with a fresh id.</summary>
        static void Part(float b0, float b1, float b2, float b3, Func<float, float, float> field, Func<Info, Color> shade, float k = 1f, int id = 0, float contact = 0.55f, bool noContact = false, float bas = 1.12f)
            => Mass(Body, id != 0 ? id : NextId(), b0, b1, b2, b3, field, shade, k, contact, noContact, bas);
        static void Part(float[] box, Func<float, float, float> field, Func<Info, Color> shade, float k = 1f, int id = 0, float contact = 0.55f, bool noContact = false)
            => Part(box[0], box[1], box[2], box[3], field, shade, k, id, contact, noContact);

        static float Pillow(float sd, float r, float top = 3f) => sd >= 0f ? -sd : top * Mathf.Sqrt(Cl01(-sd / r));
        static float Up(float h, float add) => h > 0f ? h + add : h;

        // ------------------------------------------------------------------ tubes

        /// <summary>The nearest point on a tube through (x, y, r): the height (-1 outside), its length along, its side across
        /// (-1..1), its radius there. The mock's tubeNear, every segment asked.</summary>
        struct Q { public float H, S, V, R; }
        static Q TubeNear(IList<Vector3> T, float lx, float ly)
        {
            float best = -1e9f, bs = 0f, bv = 0f, br = 1f, acc = 0f;
            for (int i = 0; i < T.Count - 1; i++)
            {
                float ax = T[i].x, ay = T[i].y, ar = T[i].z, bx = T[i + 1].x, by = T[i + 1].y, rb = T[i + 1].z;
                float vx = bx - ax, vy = by - ay, L2 = vx * vx + vy * vy; if (L2 == 0f) L2 = 1e-6f;
                float Ln = Mathf.Sqrt(L2), m = Mathf.Max(ar, rb) + 1f;
                if (lx < Mathf.Min(ax, bx) - m || lx > Mathf.Max(ax, bx) + m || ly < Mathf.Min(ay, by) - m || ly > Mathf.Max(ay, by) + m) { acc += Ln; continue; }
                float t = Cl01(((lx - ax) * vx + (ly - ay) * vy) / L2), qx = ax + vx * t, qy = ay + vy * t, r = ar + (rb - ar) * t, d2 = Sq(lx - qx) + Sq(ly - qy), sc = r * r - d2;
                if (sc > best) { best = sc; bs = acc + t * Ln; bv = ((lx - qx) * (-vy) + (ly - qy) * vx) / Ln / r; br = r; }
                acc += Ln;
            }
            return new Q { H = best > 0f ? Mathf.Sqrt(best) : -1f, S = bs, V = bv, R = br };
        }
        static void Tube(Plane B, IList<Vector3> T, Func<Info, Q, Color> shade, float k = 1f, int id = 0, float contact = 0.55f)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var p in T) { x0 = Mathf.Min(x0, p.x - p.z); x1 = Mathf.Max(x1, p.x + p.z); y0 = Mathf.Min(y0, p.y - p.z); y1 = Mathf.Max(y1, p.y + p.z); }
            MassBox(x0 - 1f, y0 - 1f, x1 + 1f, y1 + 1f, out int X0, out int Y0, out int w, out int hh);
            if (w <= 4 || hh <= 4) return;
            TubeRaster(T, X0 - 2, Y0 - 2, w, hh);
            Mass(B, id != 0 ? id : NextId(), x0 - 1f, y0 - 1f, x1 + 1f, y1 + 1f, (lx, ly) => _tq[(_my - _tY) * _tW + _mx - _tX].H, info => shade(info, _tq[(info.Y - _tY) * _tW + info.X - _tX]), k, contact);
        }
        static Q[] _tq = new Q[0];
        static int _tX, _tY, _tW;
        /// <summary><see cref="TubeNear"/> for every pixel of a mass's box at once: each segment visits only the pixels
        /// its own cull box covers (the same test, the same order, the same strict "better"), so the answer is identical.</summary>
        static void TubeRaster(IList<Vector3> T, int X0, int Y0, int w, int hh)
        {
            if (_tq.Length < w * hh) _tq = new Q[w * hh];
            _tX = X0; _tY = Y0; _tW = w;
            for (int i = 0; i < w * hh; i++) _tq[i] = new Q { H = -1e9f, S = 0f, V = 0f, R = 1f };
            float acc = 0f;
            for (int i = 0; i < T.Count - 1; i++)
            {
                float ax = T[i].x, ay = T[i].y, ar = T[i].z, bx = T[i + 1].x, by = T[i + 1].y, rb = T[i + 1].z;
                float vx = bx - ax, vy = by - ay, L2 = vx * vx + vy * vy; if (L2 == 0f) L2 = 1e-6f;
                float Ln = Mathf.Sqrt(L2), m = Mathf.Max(ar, rb) + 1f;
                float lx0 = Mathf.Min(ax, bx) - m, lx1 = Mathf.Max(ax, bx) + m, ly0 = Mathf.Min(ay, by) - m, ly1 = Mathf.Max(ay, by) + m;
                float pa = PX(lx0) - 0.5f, pb = PX(lx1) - 0.5f;
                int xa = Mathf.Max(X0, Fl(Mathf.Min(pa, pb)) - 1), xb = Mathf.Min(X0 + w - 1, Mathf.CeilToInt(Mathf.Max(pa, pb)) + 1);
                int ya = Mathf.Max(Y0, Fl(PY(ly0) - 0.5f) - 1), yb = Mathf.Min(Y0 + hh - 1, Mathf.CeilToInt(PY(ly1) - 0.5f) + 1);
                for (int Y = ya; Y <= yb; Y++)
                {
                    float ly = LY(Y); if (ly < ly0 || ly > ly1) continue;
                    for (int X = xa; X <= xb; X++)
                    {
                        float lx = LX(X); if (lx < lx0 || lx > lx1) continue;
                        float t = Cl01(((lx - ax) * vx + (ly - ay) * vy) / L2), qx = ax + vx * t, qy = ay + vy * t, r = ar + (rb - ar) * t, d2 = Sq(lx - qx) + Sq(ly - qy), sc = r * r - d2;
                        int p = (Y - Y0) * w + X - X0;
                        if (sc > _tq[p].H) _tq[p] = new Q { H = sc, S = acc + t * Ln, V = ((lx - qx) * (-vy) + (ly - qy) * vx) / Ln / r, R = r };
                    }
                }
                acc += Ln;
            }
            for (int i = 0; i < w * hh; i++) { float b = _tq[i].H; _tq[i].H = b > 0f ? Mathf.Sqrt(b) : -1f; }
        }
        static Vector3 V3(float x, float y, float r) => new(x, y, r);

        // ------------------------------------------------------------------ strokes, lines, dots, fills

        /// <summary>A stroke in body units, w texels wide (the mock's stroke); colour by (u along, sx, sy across).</summary>
        static void Stroke(Plane B, IList<Vector2> pts, Func<float, float> w, Func<float, float, float, Color> colAt, Func<float, float> aAt = null)
        {
            for (int k = 0; k < pts.Count - 1; k++)
            {
                float ax = pts[k].x, ay = pts[k].y, bx = pts[k + 1].x, by = pts[k + 1].y;
                int n = Mathf.Max(1, Mathf.CeilToInt(Hyp(bx - ax, by - ay) * S * 1.5f));
                for (int j = 0; j < n; j++)
                {
                    float u = (k + j / (float)n) / (pts.Count - 1), x = ax + (bx - ax) * j / n, y = ay + (by - ay) * j / n, ww = w(u), R = Mathf.Max(0.5f, ww * S / 2f);
                    float a = aAt != null ? aAt(u) : 1f;
                    for (float dy = -R; dy <= R; dy += 1f) for (float dx = -R; dx <= R; dx += 1f)
                            if (dx * dx + dy * dy <= R * R + 0.3f) { var c = colAt(u, dx / R, dy / R); B.Put(PX(x) + dx - 0.5f, PY(y) + dy - 0.5f, c, a); }
                }
            }
        }
        static void Stroke(Plane B, IList<Vector2> pts, float w, Func<float, float, float, Color> colAt, Func<float, float> aAt = null) => Stroke(B, pts, _ => w, colAt, aAt);
        /// <summary>The mock's line(): w pixels wide.</summary>
        static void Line(Plane B, IList<Vector2> pts, float w, Func<float, float, float, Color> col, float a = 1f) => Stroke(B, pts, w / S, col, _ => a);
        static void Line(Plane B, IList<Vector2> pts, float w, Func<Color> col, float a = 1f) => Stroke(B, pts, w / S, (u, sx, sy) => col(), _ => a);

        /// <summary>A one-texel line (the engine's stroke is two at its thinnest).</summary>
        static void Pl(Plane B, IList<Vector2> pts, Func<float, Color> col, Func<float, float> a = null)
        {
            for (int k = 0; k < pts.Count - 1; k++)
            {
                float ax = pts[k].x, ay = pts[k].y, bx = pts[k + 1].x, by = pts[k + 1].y;
                int n = Mathf.Max(1, Mathf.CeilToInt(Hyp(bx - ax, by - ay) * S * 1.4f));
                for (int j = 0; j <= n; j++)
                {
                    float u = (k + j / (float)n) / (pts.Count - 1);
                    B.Put(PXi(ax + (bx - ax) * j / n), PYi(ay + (by - ay) * j / n), col(u), a != null ? a(u) : 1f);
                }
            }
        }
        static void Pl(Plane B, IList<Vector2> pts, Color col, float a = 1f) => Pl(B, pts, _ => col, _ => a);

        /// <summary>Fill between two curves over x (top(x) above bottom(x)), for lids and lips; t 0 at the top .. 1 at the bottom.</summary>
        static void Between(Plane B, float x0, float x1, Func<float, float> topF, Func<float, float> botF, Func<float, float, float, Color> col)
        {
            int a = Mathf.Min(PXi(x0), PXi(x1)), b = Mathf.Max(PXi(x0), PXi(x1));
            for (int X = a; X <= b; X++)
            {
                float lx = LX(X), t = topF(lx), bo = botF(lx); if (bo <= t) continue;
                for (int Y = PYi(t); Y <= PYi(bo); Y++) { float ly = LY(Y); var c = col(lx, ly, (ly - t) / (bo - t)); if (!Skipped(c)) B.Put(X, Y, c); }
            }
        }
        static void Dot(Plane B, float lx, float ly, Color c, float a = 1f) => B.Put(PXi(lx), PYi(ly), c, a);
        static void FillEll(Plane B, float cx, float cy, float rx, float ry, Func<float, float, Color> col, float a = 1f)
        {
            float xa = Mathf.Min(PX(cx - rx), PX(cx + rx)), xb = Mathf.Max(PX(cx - rx), PX(cx + rx));
            for (int y = Fl(PY(cy - ry)); y <= PY(cy + ry); y++)
                for (int x = Fl(xa); x <= xb; x++)
                {
                    float u = (LX(x) - cx) / rx, v = (LY(y) - cy) / ry;
                    if (u * u + v * v <= 1f) { var c = col(u, v); if (!Skipped(c)) B.Put(x, y, c, a); }
                }
        }
        /// <summary>A soft spot of light (alpha falls off), for glows.</summary>
        static void Glow(Plane B, float lx, float ly, float r, Color c, float a)
        {
            float R = r * S, px = PX(lx), py = PY(ly);
            for (int y = Fl(py - R); y <= py + R; y++)
                for (int x = Fl(px - R); x <= px + R; x++)
                {
                    float d = Hyp(x + 0.5f - px, y + 0.5f - py) / R;
                    if (d < 1f) B.Put(x, y, c, a * (1f - d) * (1f - d));
                }
        }

        // ------------------------------------------------------------------ shapes

        /// <summary>A polygon's signed distance (negative inside).</summary>
        static float PolySd(IList<Vector2> P, float x, float y)
        {
            float d = 1e9f; bool ins = false;
            for (int i = 0, j = P.Count - 1; i < P.Count; j = i++)
            {
                float xi = P[i].x, yi = P[i].y, xj = P[j].x, yj = P[j].y;
                if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) ins = !ins;
                float vx = xj - xi, vy = yj - yi, l2 = vx * vx + vy * vy; if (l2 == 0f) l2 = 1e-6f;
                float t = Cl01(((x - xi) * vx + (y - yi) * vy) / l2);
                d = Mathf.Min(d, Hyp(x - xi - vx * t, y - yi - vy * t));
            }
            return ins ? -d : d;
        }
        static float[] PolyBox(IList<Vector2> P, float m = 1f)
        {
            float a = 1e9f, b = 1e9f, c = -1e9f, d = -1e9f;
            foreach (var p in P) { a = Mathf.Min(a, p.x); b = Mathf.Min(b, p.y); c = Mathf.Max(c, p.x); d = Mathf.Max(d, p.y); }
            return new[] { a - m, b - m, c + m, d + m };
        }
        static float SegD(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, t = Cl01(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy));
            return Hyp(px - ax - vx * t, py - ay - vy * t);
        }
        /// <summary>A two-bone limb: the elbow or knee out, away from the body.</summary>
        static Vector2 Ik(Vector2 a, Vector2 b, float l1, float l2)
        {
            float dx = b.x - a.x, dy = b.y - a.y, m = Hyp(dx, dy), reach = l1 + l2 - 0.01f;
            if (m > reach) { b = new Vector2(a.x + dx / m * reach, a.y + dy / m * reach); dx = b.x - a.x; dy = b.y - a.y; m = reach; }
            m = Mathf.Max(m, Mathf.Abs(l1 - l2) + 0.01f);
            float ca = (l1 * l1 + m * m - l2 * l2) / (2f * l1 * m), bs = Mathf.Atan2(dy, dx), off = Mathf.Acos(Cl(ca, -1f, 1f));
            var e1 = new Vector2(a.x + Mathf.Cos(bs + off) * l1, a.y + Mathf.Sin(bs + off) * l1);
            var e2 = new Vector2(a.x + Mathf.Cos(bs - off) * l1, a.y + Mathf.Sin(bs - off) * l1);
            return Mathf.Abs(e1.x) > Mathf.Abs(e2.x) ? e1 : e2;
        }
        static Vector2 V(float x, float y) => new(x, y);
        static Vector2[] Pts(params float[] xy) { var r = new Vector2[xy.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(xy[2 * i], xy[2 * i + 1]); return r; }

        // ------------------------------------------------------------------ the finish

        static readonly Color RimCool = Rgb(150, 160, 210);
        /// <summary>A cool rim on the far edges (right and below), the room's light behind her; the outline round every solid
        /// texel; back, body and front laid in order (the mock's finish()).</summary>
        static Plane Finish()
        {
            var body = Body; var hole = Hole;
            for (int i = W; i < NPX - W; i++)
            {
                if (body.A[i] < 0.5f) continue;
                if ((body.A[i + 1] < 0.5f && !hole[i + 1]) || (body.A[i + W] < 0.5f && !hole[i + W])) body.C[i] = Mix(body.C[i], RimCool, 0.22f);
            }
            var comp = Comp;
            Over(comp, Back);
            bool Solid(int i) => body.A[i] >= 0.5f || Front.A[i] >= 0.5f;
            for (int i = W; i < NPX - W; i++)
            {
                if (Solid(i) || hole[i]) continue;
                if (Solid(i - 1) || Solid(i + 1) || Solid(i - W) || Solid(i + W)) comp.Put(i % W, i / W, Out, 0.95f);
            }
            Over(comp, body); Over(comp, Front);
            return comp;
        }

        static void ClearAll()
        {
            Back.Clear(); Body.Clear(); Front.Clear(); Comp.Clear(); Array.Clear(Hole, 0, NPX); _next = 10;
            MirX = 1f; WarpOn = true;
        }
    }
}
