using UnityEngine;

namespace Convergence.Art.Biomes
{
    /// <summary>
    /// THE CAVES' AND THE PEAKS' KITS (the user's picks, round places1, 2026-12-19: every piece taken): the caves'
    /// split geode (lit), stalagmites, ore cart, ore heap with a pick and rimstone pool; the peaks' campfire (lit),
    /// boulder under snow, laden fir, ice axe with rope and ice shards. Ported from the mock's drawers
    /// (Tools/compare/mock4/harness/kits2.py) on the kits1 Board (Decor.Kits.cs). Tool hafts are <see cref="Pole"/>s:
    /// an exact pixel-art slope, never a free-angle line (the user's note: an uneven haft looks unpolished).
    /// </summary>
    public static partial class Decor
    {
        static readonly Ramp CaveRockR = new(C(22, 20, 28), C(40, 37, 48), C(66, 62, 76), C(98, 94, 108));
        static readonly Ramp LimeR = new(C(68, 64, 70), C(106, 102, 104), C(148, 144, 138), C(188, 182, 170));
        static readonly Ramp IronR = new(C(26, 24, 28), C(48, 46, 52), C(78, 76, 84), C(120, 118, 126));
        static readonly Ramp GraniteR = new(C(30, 32, 42), C(50, 54, 68), C(82, 88, 106), C(122, 128, 146));
        static readonly Ramp SnowR = new(C(126, 142, 176), C(170, 186, 214), C(214, 224, 240), C(244, 248, 255));
        static readonly Ramp FirR = new(C(14, 34, 30), C(24, 56, 46), C(40, 84, 64), C(66, 116, 86));
        static readonly Ramp IceR = new(C(70, 110, 160), C(120, 170, 214), C(176, 216, 244), C(232, 248, 255));
        static readonly Ramp RopeR = new(C(70, 52, 30), C(118, 90, 52), C(160, 126, 76), C(196, 164, 110));
        static readonly Color[] TealK = { C(18, 58, 62), C(42, 138, 132), C(98, 228, 212), C(210, 255, 246) };
        static readonly Color[] Metals = { C(222, 176, 86), C(200, 120, 70), C(200, 204, 214) };   // gold, copper, silver

        static int RandInt(System.Random r, int a, int b) => a + r.Next(b - a + 1);   // Python's randint: inclusive

        /// <summary>A straight pole: one step up (sy 1) or down (sy -1) every <paramref name="run"/> across. Four texels
        /// drawn so the outline leaves a clean core two thick, lit over shaded.</summary>
        static void Pole(Board g, Ramp p, int x0, int y0, int n, int run, int sy = 1)
        {
            for (int i = 0; i < n; i++)
            {
                int x = x0 + i, y = y0 + sy * (i / run);
                g.Put(x, y, p.D); g.Put(x, y + 1, p.S); g.Put(x, y + 2, p.L); g.Put(x, y + 3, p.M);
            }
        }

        /// <summary>A tongue-of-fire cluster rising from y0: the campfire's (warm) and the like.</summary>
        static void Flames(Board g, int y0, (float ox, int hk, float wk)[] tongues)
        {
            foreach (var (ox, hk, wk) in tongues)
                for (int y = y0; y < y0 + hk; y++)
                {
                    float f = (y - y0) / (float)hk;
                    float half = wk * Mathf.Sin(Mathf.PI * Mathf.Min(1f, (f + 0.1f) / 1.1f)) * Mathf.Pow(1f - f, 0.4f);
                    float lean = Mathf.Sin(f * 2.4f) * wk * 0.4f;
                    for (int x = Tr(ox + lean - half); x < Tr(ox + lean + half) + 1; x++)
                    {
                        float d = Mathf.Abs(x + 0.5f - ox - lean) / Mathf.Max(0.5f, half);
                        g.Glow(x, y, d < 0.35f && f < 0.5f ? C(255, 248, 214) : d < 0.7f && f < 0.75f ? C(255, 204, 80) : C(244, 118, 34));
                    }
                }
        }

        // ------------------------------------------------------------------ the caves

        static Canvas Geode(System.Random r)
        {
            var g = new Board(CaveRockR); g.Pool(12f, 1.4f, 130);
            int[] jag = { 0, 0, 1, -1 };
            for (int x = -13; x < 14; x++)                         // the lower shell: a lumpy bowl of rock, its rim broken
            {
                float f = x / 13.5f, s = Mathf.Sqrt(Mathf.Max(0f, 1f - f * f));
                int top = Tr(9f + 3f * s + jag[r.Next(4)]), bot = Tr(2f - 2f * s);
                for (int y = bot; y < top; y++)
                {
                    float ny = (y - 5) / 8f;
                    g.Put(x, y, CaveRockR.Tone(K4(-0.55f * f + 0.35f * ny + 0.2f)));
                }
            }
            for (int x = -11; x < 12; x++)                         // the hollow: crystal faces in bands, the heart brightest
            {
                float f = x / 11.5f;
                int depth = Tr(6f * Mathf.Sqrt(Mathf.Max(0f, 1f - f * f)));
                int rim = Tr(9f + 3f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / 13.5f) * (x / 13.5f))));
                for (int y = rim - depth; y < rim + 3; y++)
                {
                    float d = Mathf.Abs(f) * 0.7f + (rim + 2 - y) / 14f;
                    g.Glow(x, y, TealK[d < 0.3f ? 3 : ((x + 40) / 3) % 2 == 0 ? 2 : 1]);
                }
                if (x % 3 == 0 && Mathf.Abs(x) < 10)               // points standing up out of it
                {
                    int h = 3 + (Mathf.Abs(x) < 5 ? 2 : 0);
                    for (int y = rim + 3; y < rim + 3 + h; y++) g.Glow(x, y, y < rim + 3 + h - 1 ? TealK[3] : TealK[2]);
                }
            }
            for (int x = -13; x < 14; x++)                         // the rind, cut pale at the rim's ends
            {
                int rim = Tr(9f + 3f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / 13.5f) * (x / 13.5f))));
                if (g.Has(x, rim - 1) && Mathf.Abs(x) > 10) g.Put(x, rim - 1, LimeR.L);
            }
            foreach (var (x, y) in new[] { (-2, 13), (3, 12), (0, 14) }) g.Glow(x, y, C(236, 255, 250));
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Stalagmites(System.Random r)
        {
            var g = new Board(LimeR); g.Pool(10f, 1.4f, 130);
            foreach (var (bx, h, w) in new[] { (-6f, 22, 5.5f), (2f, 34, 6.5f), (8f, 15, 4.2f), (-11f, 10, 3.4f) })
            {
                for (int y = 0; y < h; y++)
                {
                    float f = y / (float)h, half = w * Mathf.Pow(1f - f, 0.9f) + 0.4f;
                    for (int x = Tr(bx - half); x < Tr(bx + half) + 1; x++)
                    {
                        float u = (x + 0.5f - bx) / Mathf.Max(0.5f, half);
                        if (Mathf.Abs(u) > 1f) continue;
                        int k = u < -0.45f ? 3 : u < 0.3f ? 2 : u < 0.8f ? 1 : 0;
                        if ((y + Tr(bx)) % 7 == 0 && k > 0) k--;          // the drip rings
                        g.Put(x, y, LimeR.Tone(k));
                    }
                }
                g.Put(Tr(bx), h, LimeR.L);
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Minecart(System.Random r)
        {
            var g = new Board(IronR); g.Pool(15f, 1.3f, 130);
            for (int x = -20; x < 21; x++) { g.Put(x, 0, IronR.S); g.Put(x, 3, IronR.M); }     // two rails
            for (int x = -18; x < 19; x += 6)                                                    // and the sleepers
                for (int y = -1; y < 5; y++) { g.Put(x, y, WoodR.S); g.Put(x + 1, y, WoodR.M); }
            g.Box(WoodR, -12, 4, 22, 12, 7);                                                     // the cart's box
            for (int x = -12; x < 10; x += 7)                                                    // iron straps
                for (int y = 4; y < 16; y++) g.Put(x, y, x < 0 ? IronR.M : IronR.S);
            for (int x = -12; x < 10; x++) { g.Put(x, 15, IronR.L); g.Put(x, 4, IronR.S); }
            foreach (int wx in new[] { -8, 6 })                                                  // wheels
                for (int x = wx - 3; x < wx + 4; x++)
                for (int y = 1; y < 8; y++)
                {
                    float dx = x + 0.5f - wx, dy = y + 0.5f - 4.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 3.6f) g.Put(x, y, d > 2.4f ? IronR.D : IronR.M);
                }
            for (int i = 0; i < 14; i++)                                                         // ore heaped over the rim
            {
                int x = RandInt(r, -11, 11), y = 17 + RandInt(r, 0, 4) - Mathf.Abs(x) / 5;
                float rad = R(r, 1.6f, 2.8f);
                g.Blob(CaveRockR, x, y, rad, rad * 0.8f);
                if (r.NextDouble() < 0.6) g.Glow(x, y + 1, Metals[RandInt(r, 0, 2)]);
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas OreHeap(System.Random r)
        {
            var g = new Board(CaveRockR); g.Pool(13f, 1.2f, 100);
            for (int i = 0; i < 16; i++)
            {
                float x = R(r, -12f, 12f), y = R(r, 1f, 9f - Mathf.Abs(x) * 0.4f), rad = R(r, 1.6f, 3.2f);
                g.Blob(CaveRockR, x, y, rad, rad * 0.75f);
                if (r.NextDouble() < 0.55) g.Glow(Tr(x), Tr(y), Metals[RandInt(r, 0, 2)]);
            }
            Pole(g, WoodR, -13, 3, 18, 2);                                                       // a pick lying over it: a straight haft
            Pole(g, IronR, 1, 16, 8, 1, -1);                                                     // its head, square across the haft's end
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas RimPool(System.Random r)
        {
            var g = new Board(LimeR); g.Pool(12f, 1.2f, 90);
            foreach (var (rx, ry, c) in new[] { (12f, 6f, LimeR.M), (10f, 4.8f, LimeR.L), (8.4f, 3.8f, C(14, 70, 74)) })
                for (int x = -13; x < 14; x++)
                for (int y = -1; y < 14; y++)
                {
                    float nx = x / rx, ny = (y - 5) / ry;
                    if (nx * nx + ny * ny < 1f) g.Put(x, y, c);
                }
            for (int x = -12; x < 13; x++)                                                       // the terraced rims, lit
            {
                int y = Mathf.RoundToInt(5f + 6f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / 12f) * (x / 12f))));
                if (g.Has(x, y)) g.Put(x, y, LimeR.L);
            }
            foreach (var (x, y) in new[] { (-3, 5), (1, 4), (3, 6) }) g.Glow(x, y, C(226, 244, 240));   // cave pearls
            foreach (var (x, y) in new[] { (-5, 7), (5, 4) }) g.Glow(x, y, TealK[2]);
            g.Outline();
            return g.ToCanvas();
        }

        // ------------------------------------------------------------------ the peaks

        static Canvas Campfire(System.Random r)
        {
            var g = new Board(GraniteR); g.Pool(10f, 1.4f, 110);
            for (int x = -11; x < 12; x++)                                                       // trodden snow round it
            for (int y = -2; y < 8; y++)
            {
                float nx = x / 11f, ny = (y - 3) / 5f;
                if (nx * nx + ny * ny < 1f) g.Put(x, y, y > 2 ? SnowR.M : SnowR.S);
            }
            foreach (var (x, y) in new[] { (-8, 3), (-5, 6), (0, 7), (5, 6), (8, 3), (5, 0), (0, -1), (-5, 0) })
                g.Blob(GraniteR, x, y, 2.2f, 1.7f);                                              // the ring of stones
            g.Line(WoodR.S, -5, 2, 5, 5, 2); g.Line(WoodR.M, -5, 5, 5, 2, 2);                   // crossed logs
            Flames(g, 4, new[] { (-2f, 9, 2.4f), (1f, 13, 3.0f), (3f, 8, 2.0f) });
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas Boulder(System.Random r)
        {
            var g = new Board(GraniteR); g.Pool(12f, 1.4f, 130);
            g.Blob(GraniteR, 0, 9, 12, 9);
            g.Blob(GraniteR, 8, 6, 6, 5.5f);
            for (int x = -12; x < 13; x++)                                                       // snow lying on the top
            {
                int top = int.MinValue;
                foreach (var k in g.Px.Keys) if (k.x == x && k.y > top) top = k.y;
                if (top == int.MinValue) continue;
                int depth = 2 + Tr(1.5f + 1.2f * Mathf.Sin(x * 0.6f));
                for (int y = top - depth; y < top + 1; y++)
                    if (g.Has(x, y)) g.Put(x, y, y >= top - 1 ? SnowR.L : SnowR.M);
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas FirSapling(System.Random r)
        {
            var g = new Board(FirR); g.Pool(8f, 1.4f, 120);
            for (int y = 0; y < 6; y++) { g.Put(0, y, WoodR.S); g.Put(-1, y, WoodR.M); }
            foreach (var (y0, w) in new[] { (5, 11), (13, 9), (20, 7), (26, 5), (31, 3) })
            {
                for (int y = y0; y < y0 + 9; y++)
                {
                    float f = (y - y0) / 9f, half = w * (1f - f) + 0.5f;
                    for (int x = Tr(-half); x < Tr(half) + 1; x++)
                    {
                        float u = x / Mathf.Max(1f, half);
                        g.Put(x, y, FirR.Tone(u < -0.4f ? 3 : u < 0.3f ? 2 : 1));
                    }
                }
                for (int x = -w; x < w + 1; x++)                                                 // snow laden on each tier
                {
                    int y = y0 + 1 + Tr(Mathf.Abs(x) * 0.25f);
                    if (!g.Has(x, y)) continue;
                    g.Put(x, y, SnowR.L);
                    if (g.Has(x, y + 1)) g.Put(x, y + 1, SnowR.M);
                }
            }
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas IceAxe(System.Random r)
        {
            var g = new Board(SnowR); g.Pool(11f, 1.2f, 80);
            for (int t = 0; t < 60; t++)                                                         // a coil of rope: three loops
            {
                float a = t * 0.32f, rad = 4.2f + (t / 20) * 1.6f, sn = Mathf.Sin(a);
                int x = Mathf.RoundToInt(-5f + Mathf.Cos(a) * rad), y = Mathf.RoundToInt(6f + sn * rad * 0.55f);
                var c = sn > 0.3f ? RopeR.L : sn > -0.4f ? RopeR.M : RopeR.S;
                g.Put(x, y, c); g.Put(x + 1, y, c);
            }
            g.Line(RopeR.M, 2, 5, 9, 1, 2);                                                       // its loose end
            Pole(g, WoodR, 3, 3, 12, 2);                                                          // the axe's shaft, straight
            Pole(g, IronR, 11, 12, 7, 1, -1);                                                     // its head
            g.Outline();
            return g.ToCanvas();
        }

        static Canvas IceShards(System.Random r)
        {
            var g = new Board(IceR); g.Pool(10f, 1.4f, 120);
            foreach (var (bx, h, w, lean) in new[] { (-5f, 16, 3.0f, -0.3f), (0f, 26, 4.0f, 0.05f), (5f, 18, 3.2f, 0.28f), (-9f, 8, 2.2f, -0.5f), (9f, 9, 2.2f, 0.5f) })
                for (int y = 0; y < h; y++)
                {
                    float f = y / (float)h, half = w * (1f - Mathf.Pow(f, 1.6f)), cx = bx + lean * y;
                    for (int x = Tr(cx - half); x < Tr(cx + half) + 1; x++)
                    {
                        float u = (x + 0.5f - cx) / Mathf.Max(0.5f, half);
                        if (Mathf.Abs(u) > 1f) continue;
                        var c = u < -0.35f ? IceR.L : u < 0.4f ? IceR.M : IceR.S;
                        if (Mathf.Abs(u) < 0.15f && f > 0.2f && f < 0.7f) c = C(250, 254, 255);
                        g.Put(x, y, c);
                    }
                }
            g.Outline();
            return g.ToCanvas();
        }
    }
}
