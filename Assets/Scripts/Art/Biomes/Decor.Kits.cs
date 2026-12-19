using System.Collections.Generic;
using UnityEngine;

namespace Convergence.Art.Biomes
{
    /// <summary>
    /// THE OTHER PLACES' KITS (the user's picks, round kits1, 2026-12-19: every piece taken): the forest's glowing
    /// caps, fallen log, standing stone, lantern post and antlered skull; the sky ruin's toppled head, fallen
    /// capital, pennant, nest and cold beacon; the salt's ribcage, cairn, crusted urn, prayer poles and crystal
    /// lamp. Ported from the mock's drawers (Tools/compare/mock3/harness/kits.py) on the same helper: cel tones
    /// lit from the upper left, a one-texel ink outline drawn on the edge, a soft contact pool under the foot,
    /// y UP from the foot. Each picture carries its own pivot - the foot - as the mock's did.
    /// </summary>
    public static partial class Decor
    {
        const float Sq = 0.5f;   // the ground squash, as the pillars' (ColumnArt.Squash)
        static readonly Color KitInk = C(18, 13, 22);

        static Color C(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);

        sealed class Ramp
        {
            public Color D, S, M, L, Rim, Top, TopL, TopR, Gold, GoldD;
            public Ramp(Color d, Color s, Color m, Color l) { D = d; S = s; M = m; L = l; Rim = C(150, 170, 210); Top = m; TopL = l; TopR = s; Gold = C(222, 176, 86); GoldD = C(146, 100, 42); }
            public Color Tone(int k) => k <= 0 ? D : k == 1 ? S : k == 2 ? M : L;
        }

        static readonly Ramp BarkR = new(C(34, 26, 20), C(62, 46, 32), C(96, 72, 48), C(138, 106, 70));
        static readonly Ramp MossR = new(C(30, 48, 26), C(52, 78, 38), C(86, 116, 52), C(132, 160, 74));
        static readonly Ramp FungusR = new(C(18, 58, 62), C(36, 118, 116), C(92, 204, 188), C(200, 255, 236));
        static readonly Ramp StemR = new(C(92, 96, 88), C(140, 146, 130), C(186, 192, 172), C(226, 230, 212));
        static readonly Ramp BoneR = new(C(110, 100, 86), C(164, 152, 130), C(210, 200, 178), C(240, 234, 216));
        static readonly Ramp SkyClothR = new(C(40, 56, 100), C(60, 90, 150), C(96, 136, 196), C(150, 186, 230));
        static readonly Ramp TwigR = new(C(46, 34, 24), C(84, 62, 40), C(128, 96, 62), C(170, 134, 90));
        static readonly Ramp SaltWR = new(C(96, 88, 104), C(150, 140, 152), C(200, 190, 196), C(240, 236, 236));
        static readonly Ramp SaltPR = new(C(100, 64, 84), C(160, 108, 128), C(206, 156, 170), C(240, 204, 212));
        static readonly Ramp ClayR = new(C(58, 30, 22), C(98, 52, 34), C(150, 84, 50), C(196, 120, 72));
        static readonly Ramp RagR = new(C(70, 24, 20), C(120, 40, 30), C(172, 70, 44), C(214, 120, 70));
        static readonly Ramp OchreR = new(C(84, 60, 20), C(140, 104, 38), C(196, 152, 62), C(232, 200, 110));
        static readonly Ramp WoodR = new(C(40, 28, 20), C(70, 50, 34), C(104, 76, 50), C(140, 106, 72));
        static readonly Ramp EggR = new(C(150, 150, 170), C(196, 196, 206), C(228, 226, 230), C(248, 246, 244));
        static readonly Ramp MarbleR = new(C(74, 70, 86), C(112, 108, 116), C(166, 160, 150), C(212, 204, 186))
        { Rim = C(156, 200, 240), Top = C(214, 208, 194), TopL = C(232, 226, 212), TopR = C(184, 178, 168), Gold = C(226, 180, 84), GoldD = C(150, 104, 44) };
        static readonly Ramp GreenStoneR = new(C(26, 36, 38), C(42, 56, 54), C(70, 88, 80), C(104, 124, 112))
        { Rim = C(150, 220, 190), Top = C(116, 136, 122), TopL = C(140, 160, 144), TopR = C(90, 108, 98) };

        static int K4(float l) => l > 0.6f ? 3 : l > 0.22f ? 2 : l > -0.18f ? 1 : 0;
        static int Tr(float v) => (int)v;   // Python's int(): toward zero

        /// <summary>The mock's sparse drawing board: texels keyed by (x, y) about the foot, a set kept
        /// clear of the outline (lit things), and the contact pool's alphas.</summary>
        sealed class Board
        {
            public readonly Dictionary<Vector2Int, Color> Px = new();
            public readonly HashSet<Vector2Int> NoOut = new();
            readonly Dictionary<Vector2Int, int> _ao = new();
            readonly Ramp _p;
            public Board(Ramp p) { _p = p; }

            public void Put(int x, int y, Color c) => Px[new Vector2Int(x, y)] = c;
            public bool Has(int x, int y) => Px.ContainsKey(new Vector2Int(x, y));
            public void Glow(int x, int y, Color c) { Put(x, y, c); NoOut.Add(new Vector2Int(x, y)); }

            public void Line(Color c, float x0, float y0, float x1, float y1, int w = 1, bool noOut = false)
            {
                int n = Tr(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)Mathf.Max(1, n);
                    int x = Mathf.RoundToInt(x0 + (x1 - x0) * t), y = Mathf.RoundToInt(y0 + (y1 - y0) * t);
                    for (int ox = 0; ox < w; ox++)
                    for (int oy = 0; oy < w; oy++) { Put(x + ox, y + oy, c); if (noOut) NoOut.Add(new Vector2Int(x + ox, y + oy)); }
                }
            }

            /// <summary>A rounded mass, an ellipsoid seen from the front, lit from the upper left and the front.</summary>
            public void Blob(Ramp p, float cx, float cy, float rx, float ry, int shift = 0)
            {
                for (int x = Tr(cx - rx) - 1; x < Tr(cx + rx) + 2; x++)
                for (int y = Tr(cy - ry) - 1; y < Tr(cy + ry) + 2; y++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry, d = nx * nx + ny * ny;
                    if (d >= 1f) continue;
                    float l = -0.55f * nx + 0.5f * ny + 0.5f * Mathf.Sqrt(1f - d) - 0.25f;
                    Put(x, y, p.Tone(K4(l) + shift));
                }
            }

            /// <summary>A block: its front face w x h from (x0, y0), its top d deep (drawn d * squash high), the right side in shadow.</summary>
            public void Box(Ramp p, int x0, int y0, int w, int h, float d)
            {
                int dd = Mathf.Max(1, Mathf.RoundToInt(d * Sq));
                for (int x = x0; x < x0 + w; x++)
                {
                    for (int y = y0; y < y0 + h; y++)
                    {
                        float u = (x - x0) / (float)Mathf.Max(1, w - 1);
                        Put(x, y, p.Tone(u < 0.7f ? 2 : 1));
                    }
                    for (int y = y0 + h; y < y0 + h + dd; y++) Put(x + (y - y0 - h), y, p.Tone(3));
                }
                for (int y = y0; y < y0 + h + dd; y++)
                for (int x = x0 + w; x < x0 + w + Mathf.Min(dd, y - y0 + 1); x++)
                    if (y - y0 < h + (x - x0 - w)) Put(x, y, p.Tone((y + x) % 5 != 0 ? 0 : 1));
            }

            /// <summary>An upright drum y0..y1 in the board's palette: cel bands across the face, a cool rim on the
            /// shadowed edge, its top ellipse.</summary>
            public void Drum(float r, float y0, float y1)
            {
                int n = Mathf.CeilToInt(r);
                for (int tx = -n; tx < n; tx++)
                {
                    float u = (tx + 0.5f) / r;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float dy = r * Sq * Mathf.Sqrt(1f - u * u);
                    for (int ty = Mathf.FloorToInt(y0 - dy); ty < Mathf.CeilToInt(y1 - dy); ty++)
                    {
                        int k = Tone4(u);
                        var c = _p.Tone(k);
                        if (k == 0 && u > 0.86f) c = _p.Rim;
                        Put(tx, ty, c);
                    }
                    for (int ty = Mathf.FloorToInt(y1 - dy); ty < Mathf.CeilToInt(y1 + dy); ty++)
                    {
                        float yy = ty + 0.5f - y1;
                        if (Mathf.Abs(yy) > dy) continue;
                        Put(tx, ty, yy < -dy + 2.2f ? _p.TopL : yy > dy - 2.2f ? _p.TopR : _p.Top);
                    }
                }
            }

            /// <summary>A soft dark pool on the ground round the foot, under everything.</summary>
            public void Pool(float r, float k, int a)
            {
                int n = Tr(r * k) + 2;
                for (int x = -n; x <= n; x++)
                for (int y = -Tr(n * Sq) - 1; y < Tr(n * Sq) + 2; y++)
                {
                    float d = Mathf.Sqrt(Sq2(x / (r * k)) + Sq2(y / (r * k * Sq)));
                    if (d >= 1f) continue;
                    _ao[new Vector2Int(x, y)] = Tr(a * Mathf.Pow(1f - d, 0.8f));
                }
            }
            static float Sq2(float v) => v * v;

            /// <summary>Ink on the edge texels (the silhouette keeps its size), lit ones spared.</summary>
            public void Outline()
            {
                var edge = new List<Vector2Int>();
                foreach (var k in Px.Keys)
                {
                    if (NoOut.Contains(k)) continue;
                    if (!Has(k.x + 1, k.y) || !Has(k.x - 1, k.y) || !Has(k.x, k.y + 1) || !Has(k.x, k.y - 1)) edge.Add(k);
                }
                foreach (var k in edge) Px[k] = KitInk;
            }

            /// <summary>Into a canvas, its width made even, the pivot on the foot.</summary>
            public Canvas ToCanvas()
            {
                int minx = int.MaxValue, maxx = int.MinValue, miny = int.MaxValue, maxy = int.MinValue;
                void Grow(Vector2Int k) { minx = Mathf.Min(minx, k.x); maxx = Mathf.Max(maxx, k.x); miny = Mathf.Min(miny, k.y); maxy = Mathf.Max(maxy, k.y); }
                foreach (var k in Px.Keys) Grow(k);
                foreach (var k in _ao.Keys) Grow(k);
                int w = maxx - minx + 1, h = maxy - miny + 1;
                if ((w & 1) != 0) w++;
                var c = new Canvas(w, h) { Pivot = new Vector2(-minx / (float)w, -miny / (float)h) };
                foreach (var kv in _ao)
                    if (!Px.ContainsKey(kv.Key)) c.Put(kv.Key.x - minx, kv.Key.y - miny, new Color(8 / 255f, 6 / 255f, 12 / 255f, kv.Value / 255f));
                foreach (var kv in Px) c.Put(kv.Key.x - minx, kv.Key.y - miny, kv.Value);
                return c;
            }
        }

        // ------------------------------------------------------------------ the forest

        static Canvas Glowcaps(System.Random r)
        {
            var g = new Board(MossR); g.Pool(9f, 1.3f, 110);
            foreach (var (cx, h, rad) in new[] { (-6f, 11, 6.5f), (4f, 7, 4.5f), (9f, 4, 3.2f), (-1f, 4, 3f) })
            {
                for (int y = 0; y < h; y++)
                for (int x = Tr(cx - rad * 0.28f); x < Tr(cx + rad * 0.28f) + 1; x++)
                {
                    float u = (x - cx) / Mathf.Max(1f, rad * 0.28f);
                    g.Put(x, y, StemR.Tone(u < -0.2f ? 3 : u < 0.5f ? 2 : 1));
                }
                g.Blob(FungusR, cx, h + rad * 0.35f, rad, rad * 0.62f);
                for (int y = Tr(h - 1); y < Tr(h + 1); y++)                       // the gills' dark under the cap
                for (int x = Tr(cx - rad * 0.8f); x < Tr(cx + rad * 0.8f); x++) g.Put(x, y, FungusR.D);
                for (int i = 0; i < Tr(rad); i++)                                // the bright spots
                {
                    int sx = Tr(cx + R(r, -rad * 0.6f, rad * 0.5f)), sy = Tr(h + rad * 0.35f + R(r, -0.1f, 0.5f) * rad * 0.62f);
                    g.Glow(sx, sy, C(236, 255, 246));
                }
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Log(System.Random r)
        {
            var g = new Board(BarkR); g.Pool(16f, 1.6f, 120);
            const int Rr = 7;
            for (int x = -24; x < 21; x++)
            {
                for (int y = 0; y < 2 * Rr; y++)
                {
                    float ny = (y + 0.5f - Rr) / Rr, nz = Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny));
                    int k = K4(0.55f * ny + 0.5f * nz - 0.25f);
                    var c = BarkR.Tone(k);
                    if ((x * 3 + y * 7) % 11 == 0 && k > 0) c = BarkR.S;           // the bark's grain
                    g.Put(x, y, c);
                }
                int top = 2 * Rr - 1;                                             // moss over the top, a ragged edge
                int depth = 2 + Tr(1.5f + 1.5f * Mathf.Sin(x * 0.7f) + (x % 3 == 0 ? 1 : 0));
                if (x > -20 && x < 16)
                    for (int y = top - depth; y < top + 1; y++) g.Put(x, y, MossR.Tone(y == top ? 3 : y > top - 2 ? 2 : 1));
            }
            for (int x = 20; x < 25; x++)                                         // the cut end, its rings
            for (int y = 0; y < 2 * Rr; y++)
            {
                float dx = (x - 20) / 4.5f, dy = (y + 0.5f - Rr) / Rr;
                if (dx * dx + dy * dy >= 1f) continue;
                float rr = Mathf.Sqrt(dx * dx * 0.3f + dy * dy);
                g.Put(x, y, Tr(rr * 4f) % 2 == 0 ? C(176, 140, 92) : C(132, 100, 64));
            }
            g.Line(BarkR.M, -10, 2 * Rr, -13, 2 * Rr + 6, 2);                     // a broken branch stub
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Menhir(System.Random r)
        {
            var p = GreenStoneR; var g = new Board(p); g.Pool(9f, 1.4f, 130);
            const int H = 34;
            for (int y = 0; y < H; y++)
            {
                float f = y / (float)H, half = 7.5f - 2.2f * f - (f > 0.85f ? 3f * (f - 0.85f) / 0.15f : 0f);
                for (int x = Tr(-half); x < Tr(half) + 1; x++)
                {
                    float u = x / Mathf.Max(1f, half);
                    g.Put(x, y, p.Tone(u < -0.45f ? 3 : u < 0.25f ? 2 : u < 0.8f ? 1 : 0));
                }
            }
            for (int t = 0; t < 70; t++)                                          // a carved spiral, faintly lit
            {
                float a = t * 0.3f, rad = 0.9f + t * 0.07f;
                g.Glow(Mathf.RoundToInt(-0.5f + Mathf.Cos(a) * rad), Mathf.RoundToInt(17f + Mathf.Sin(a) * rad), t % 3 != 0 ? C(110, 200, 170) : C(70, 140, 120));
            }
            for (int y = 18; y < H; y++)                                          // moss down the lit shoulder
            for (int x = -7; x < -1; x++)
                if ((x + y) % 4 != 0 && x < -6 + (H - y) * 0.25f + 2 && g.Has(x, y)) g.Put(x, y, MossR.Tone(y % 3 != 0 ? 2 : 3));
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Lantern(System.Random r)
        {
            var g = new Board(WoodR); g.Pool(6f, 1.5f, 110);
            var pts = new[] { (0, 0), (1, 12), (-1, 24), (0, 38) };
            for (int i = 0; i < pts.Length - 1; i++) g.Line(WoodR.M, pts[i].Item1, pts[i].Item2, pts[i + 1].Item1, pts[i + 1].Item2, 3);
            for (int y = 0; y < 38; y++) g.Put(2 + (y > 12 && y < 24 ? 1 : 0) - (y >= 24 ? 1 : 0), y, WoodR.S);
            g.Line(WoodR.M, 0, 37, 11, 35, 2);                                    // the arm
            var iron = C(60, 52, 46);
            g.Line(C(40, 34, 30), 10, 34, 10, 30);                                // the cord
            for (int x = 7; x < 14; x++)                                          // the lantern: a cap, a lit pane, a base
            {
                g.Put(x, 29, iron); g.Put(x, 21, iron);
                for (int y = 22; y < 29; y++)
                {
                    bool core = Mathf.Abs(x - 10) <= 1 && y >= 23 && y <= 27, pane = x >= 8 && x <= 12;
                    g.Put(x, y, core ? C(255, 236, 170) : pane ? C(255, 176, 80) : C(88, 70, 54));
                    if (core || pane) g.NoOut.Add(new Vector2Int(x, y));
                }
            }
            g.Put(10, 30, iron);
            g.Line(WoodR.S, -1, 0, -5, -1); g.Line(WoodR.S, 2, 0, 6, -1);          // roots at the foot
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas DeerSkull(System.Random r)
        {
            var g = new Board(BoneR); g.Pool(10f, 1.4f, 90);
            g.Blob(BoneR, 0, 3, 6, 4);                                            // the cranium, lying
            g.Blob(BoneR, 7, 2, 4.5f, 2.4f);                                      // the snout
            foreach (var (x, y) in new[] { (1, 3), (2, 3), (1, 4), (2, 4) }) g.Put(x, y, C(40, 32, 28));   // the eye socket
            g.Put(10, 2, C(60, 50, 44)); g.Put(10, 1, C(60, 50, 44));
            foreach (int s in new[] { -1, 1 })                                    // antlers, branching over the floor
            {
                g.Line(BoneR.M, -3, 5 + s, -14, 10 + s * 5, 2);
                g.Line(BoneR.L, -8, 7 + s * 2, -9, 13 + s * 3);
                g.Line(BoneR.L, -12, 9 + s * 4, -17, 9 + s * 5);
            }
            g.Outline();
            return g.ToCanvas();
        }

        // ------------------------------------------------------------------ the sky ruin

        static Canvas Bust(System.Random r)
        {
            var p = MarbleR; var g = new Board(p); g.Pool(11f, 1.4f, 120);
            g.Blob(p, 0, 4, 8, 4.5f, -1);                                         // the broken neck, sunk in the floor
            g.Blob(p, 0, 15, 9, 11);                                              // the head, upright
            for (int x = -9; x < 9; x++)                                          // hair: curls over the crown
            for (int y = 19; y < 27; y++)
                if (g.Has(x, y) && ((x + y) % 3 == 0 || y > 23)) g.Put(x, y, (x + 2 * y) % 4 != 0 ? p.S : p.M);
            for (int x = -2; x < 7; x++) g.Put(x, 17, p.D);                       // the brow
            foreach (var (x, y) in new[] { (0, 15), (1, 15), (5, 15), (6, 15) }) g.Put(x, y, p.S);   // closed eyes
            for (int y = 10; y < 17; y++) g.Put(3 + (y < 12 ? 1 : 0), y, p.L);    // the nose's ridge
            for (int y = 10; y < 12; y++) g.Put(5, y, p.S);
            for (int x = 1; x < 6; x++) g.Put(x, 8, p.S);                          // the lips
            for (int x = 2; x < 5; x++) g.Put(x, 7, p.M);
            for (int y = 9; y < 16; y++) g.Put(8, y, p.D);                         // the cheek's shadow edge
            foreach (var (x, y) in new[] { (-8, 12), (-7, 11), (-9, 13), (7, 22), (8, 21) }) g.Put(x, y, p.D);   // chips and a crack
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Capital(System.Random r)
        {
            var p = MarbleR; var g = new Board(p); g.Pool(13f, 1.3f, 120);
            g.Box(p, -12, 0, 24, 6, 8);                                           // the abacus slab
            foreach (int cx in new[] { -12, 12 })                                 // the volutes
            {
                for (int x = cx - 5; x < cx + 6; x++)
                for (int y = -1; y < 10; y++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - 4.5f;
                    if (dx * dx + dy * dy < 5.2f * 5.2f) g.Put(x, y, p.Tone(x < cx - 1 ? 3 : x < cx + 2 ? 2 : 1));
                }
                for (int t = 0; t < 40; t++)
                {
                    float a = t * 0.32f * (cx < 0 ? 1f : -1f), rad = 4.6f - t * 0.11f;
                    g.Put(Mathf.RoundToInt(cx + Mathf.Cos(a) * rad), Mathf.RoundToInt(4.5f + Mathf.Sin(a) * rad), p.D);
                }
            }
            for (int x = -8; x < 9; x += 3) g.Put(x, 7, p.GoldD);                 // the egg-and-dart, a gold line
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Pennant(System.Random r)
        {
            var g = new Board(SkyClothR); g.Pool(6f, 1.4f, 110);
            var gold = C(226, 180, 84);
            g.Box(MarbleR, -4, 0, 8, 4, 6);                                       // a stone foot
            g.Line(C(150, 120, 70), 0, 4, 0, 44, 2);                              // the pole
            g.Put(0, 45, gold); g.Put(1, 45, gold);
            for (int x = 2; x < 26; x++)                                          // the streaming pennant, waving
            {
                float f = (x - 2) / 24f, half = 5.5f * (1f - f) + 0.6f, mid = 40f + Mathf.Sin(f * 5.5f) * 2.2f;
                for (int y = Tr(mid - half); y < Tr(mid + half) + 1; y++)
                {
                    float v = (y - mid) / Mathf.Max(1f, half);
                    int k = v > 0.3f ? 3 : v > -0.3f ? 2 : 1;
                    if (Mathf.Cos(f * 5.5f) < -0.3f) k--;
                    var c = SkyClothR.Tone(k);
                    if (Mathf.Abs(Mathf.Abs(v) - 0.85f) < 0.2f && f < 0.8f) c = gold;
                    g.Put(x, y, c);
                }
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Nest(System.Random r)
        {
            var g = new Board(TwigR); g.Pool(13f, 1.3f, 120);
            for (int x = -13; x < 14; x++)                                        // a ring of twigs seen from above and in front
            for (int y = 0; y < 12; y++)
            {
                float nx = x / 13.5f, ny = (y - 5) / 6.5f;
                if (nx * nx + ny * ny >= 1f) continue;
                float ix = x / 8.5f, iy = (y - 6.5f) / 3.6f;
                if (ix * ix + iy * iy < 1f) { g.Put(x, y, C(40, 30, 22)); continue; }
                int k = ny > 0.35f ? 3 : ny > -0.1f ? 2 : ny > -0.6f ? 1 : 0;
                if (r.NextDouble() < 0.3) k = Mathf.Max(0, k - 1);
                g.Put(x, y, TwigR.Tone(k));
            }
            for (int i = 0; i < 10; i++)                                          // twigs sticking out
            {
                float a = R(r, 0f, Mathf.PI * 2f);
                int x0 = Tr(Mathf.Cos(a) * 12f), y0 = Tr(5f + Mathf.Sin(a) * 5.5f);
                g.Line(TwigR.M, x0, y0, x0 + Tr(Mathf.Cos(a) * 4f), y0 + Tr(Mathf.Sin(a) * 2f));
            }
            g.Blob(EggR, 1, 8, 3.2f, 3.8f);                                       // an egg
            foreach (var (x, y) in new[] { (-6, 9), (6, 10), (-2, 11) })          // feathers
            {
                g.Line(C(220, 216, 226), x, y, x + 3, y + 3);
                g.Line(C(160, 160, 184), x + 1, y, x + 4, y + 3);
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Beacon(System.Random r)
        {
            var g = new Board(MarbleR); g.Pool(9f, 1.4f, 120);
            g.Drum(6.5f, 0, 3); g.Drum(3.2f, 3, 13); g.Drum(8.5f, 13, 17);       // foot, stem, bowl
            for (int x = -8; x < 9; x++)                                          // the bowl's mouth, the cold fire in it
            {
                float u = (x + 0.5f) / 8.5f, dy = 8.5f * Sq * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) - 1f;
                for (int y = Tr(17 - dy); y < Tr(17 + dy) + 1; y++) g.Put(x, y, C(40, 60, 90));
            }
            foreach (var (ox, hk, wk) in new[] { (-3f, 9, 2.6f), (1f, 14, 3.4f), (4f, 8, 2.2f) })
                for (int y = 15; y < 15 + hk; y++)
                {
                    float f = (y - 15) / (float)hk;
                    float half = wk * Mathf.Sin(Mathf.PI * Mathf.Min(1f, (f + 0.1f) / 1.1f)) * Mathf.Pow(1f - f, 0.4f);
                    float lean = Mathf.Sin(f * 2.4f) * wk * 0.4f;
                    for (int x = Tr(ox + lean - half); x < Tr(ox + lean + half) + 1; x++)
                    {
                        float d = Mathf.Abs(x + 0.5f - ox - lean) / Mathf.Max(0.5f, half);
                        g.Glow(x, y, d < 0.35f && f < 0.5f ? C(248, 252, 255) : d < 0.7f && f < 0.75f ? C(170, 220, 255) : C(90, 150, 230));
                    }
                }
            g.Outline();
            return g.ToCanvas();
        }

        // ------------------------------------------------------------------ the salt flats

        static Canvas Ribcage(System.Random r)
        {
            var g = new Board(BoneR); g.Pool(16f, 1.3f, 110);
            for (int x = -18; x < 19; x++)                                        // the spine along the floor
            {
                g.Put(x, 1, BoneR.M); g.Put(x, 2, x % 3 != 0 ? BoneR.L : BoneR.S); g.Put(x, 0, BoneR.S);
            }
            int[] starts = { -15, -7, 1, 9 };
            for (int i = 0; i < starts.Length; i++)                               // ribs arching up and over, the far side darker
            {
                float h = 17f - Mathf.Abs(i - 1.5f) * 2.5f;
                for (int t = 0; t < 34; t++)
                {
                    float a = Mathf.PI * t / 33f, x = starts[i] + 3 + Mathf.Cos(a) * 5f, y = 2f + Mathf.Sin(a) * h;
                    for (int o = 0; o < 3; o++)
                        g.Put(Mathf.RoundToInt(x) + o, Mathf.RoundToInt(y), t < 14 ? (o == 0 ? BoneR.L : BoneR.M) : (o == 0 ? BoneR.M : BoneR.S));
                }
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Cairn(System.Random r)
        {
            var g = new Board(SaltWR); g.Pool(11f, 1.3f, 120);
            g.Box(SaltPR, -10, 0, 12, 8, 8); g.Box(SaltWR, 2, 0, 9, 7, 7);
            g.Box(SaltWR, -7, 8, 10, 7, 7); g.Box(SaltPR, 0, 7, 7, 6, 6);
            g.Box(SaltWR, -4, 15, 7, 6, 6);
            foreach (var (x, y) in new[] { (-2, 22), (0, 23), (1, 22) }) g.Put(x, y, SaltWR.L);   // a crystal on the top
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas CrustedUrn(System.Random r)
        {
            var g = new Board(ClayR); g.Pool(9f, 1.4f, 120);
            static float Prof(float f) => f < 0.1f ? 5f : f < 0.75f ? 4.5f + 5.5f * Mathf.Sin(Mathf.PI * (f - 0.1f) / 0.65f * 0.95f) : f < 0.9f ? 4.2f : 5.2f;
            const int H = 28;
            for (int y = 0; y < H; y++) g.Drum(Prof(y / (float)H), y, y + 1);
            // The salt crust over the shoulders and in drips, its tone taken from the clay's.
            var clay = new[] { ClayR.D, ClayR.S, ClayR.M, ClayR.L };
            foreach (var kv in new List<KeyValuePair<Vector2Int, Color>>(g.Px))
            {
                int idx = System.Array.IndexOf(clay, kv.Value);
                if (idx < 0) continue;
                int x = kv.Key.x, y = kv.Key.y;
                if (y > 13 + 3f * Mathf.Sin(x * 0.9f) || (y > 5 && (x * 5 + y * 3) % 11 == 0)) g.Put(x, y, SaltWR.Tone(idx));
            }
            float rad = Prof(0.99f);
            for (int x = -Tr(rad) + 1; x < Tr(rad) - 1; x++)
            {
                float u = (x + 0.5f) / rad, dy = rad * Sq * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) - 1.2f;
                for (int y = Tr(H - dy); y < Tr(H + dy) + 1; y++) g.Put(x, y, C(52, 36, 36));
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas PrayerPoles(System.Random r)
        {
            var g = new Board(WoodR); g.Pool(14f, 1.2f, 100);
            foreach (int px in new[] { -14, 14 })
            {
                g.Line(WoodR.M, px, 0, px + (px < 0 ? 1 : -1), 36, 2);
                g.Box(SaltWR, px - 3, 0, 6, 3, 5);
            }
            for (int t = 0; t < 29; t++)                                          // the sagging cord
                g.Put(-13 + t, Mathf.RoundToInt(34f - 6f * Mathf.Sin(Mathf.PI * t / 28f)), C(60, 46, 36));
            int i = 0;
            for (int x = -10; x < 12; x += 4, i++)                                // tattered flags, rag and ochre by turns
            {
                int y = Mathf.RoundToInt(34f - 6f * Mathf.Sin(Mathf.PI * (x + 13) / 28f));
                var pal = i % 2 == 0 ? RagR : OchreR;
                for (int yy = y - 8; yy < y; yy++)
                for (int xx = x; xx < x + 3; xx++)
                {
                    if (yy < y - 6 && r.NextDouble() < 0.4) continue;            // the frayed hem
                    g.Put(xx, yy, pal.Tone(xx == x ? 3 : xx == x + 1 ? 2 : 1));
                }
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas CrystalLamp(System.Random r)
        {
            var g = new Board(SaltPR); g.Pool(10f, 1.4f, 120);
            foreach (var (bx, h, w, lean) in new[] { (-5f, 18, 3.2f, -0.25f), (0f, 28, 4.2f, 0f), (5f, 20, 3.4f, 0.22f), (-8f, 10, 2.4f, -0.4f), (8f, 11, 2.4f, 0.4f) })
                for (int y = 0; y < h; y++)
                {
                    float f = y / (float)h, half = w * (1f - Mathf.Pow(f, 2.2f)), cx = bx + lean * y;
                    for (int x = Tr(cx - half); x < Tr(cx + half) + 1; x++)
                    {
                        float u = (x + 0.5f - cx) / Mathf.Max(0.5f, half);
                        if (Mathf.Abs(u) > 1f) continue;
                        bool core = Mathf.Abs(u) < 0.3f && f > 0.15f && f < 0.8f;
                        g.Put(x, y, core ? C(255, 244, 248) : u < -0.2f ? C(246, 190, 206) : u < 0.45f ? C(214, 130, 162) : C(150, 80, 116));
                        if (core) g.NoOut.Add(new Vector2Int(x, y));
                    }
                }
            g.Outline();
            return g.ToCanvas();
        }
    }
}
