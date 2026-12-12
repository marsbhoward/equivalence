using System;
using System.Collections.Generic;
using static Convergence.Bosses.KN;

namespace Convergence.Bosses
{
    /// <summary>The Knight's pieces, as the round 5 and 6 mocks drew them (designs5.js, designs6.js).</summary>
    public sealed partial class KnightPainter
    {
        public const double FootX = 4.2;
        public static readonly double[] FistL = { -7.7, -0.4 }, FistR = { 7.1, -1.8 };
        public static double[] FistOf(int side) => side < 0 ? FistL : FistR;

        // the groups: which game sprite a texel goes to
        public const byte GLeg = 1, GDebris = 2, GToppled = 3, GLegL = 4, GLegR = 5, GRubbleL = 6, GRubbleR = 7;
        public const byte GKneeL = 10, GKneeR = 11, GTorso = 12, GArm = 13, GFist = 14, GVamb = 20, GHand = 21, GRuins = 30;
        /// <summary>The mark the closed fist's plate leaves (a struck fist's cracks go only there).</summary>
        public const byte TagPlate = 1;

        /// <summary>How far above the room the arms and the swat's vambrace reach (they come down from out of sight).</summary>
        public const double ArmTop = 8.6, VambLen = 12.5;

        static double PI => Math.PI;
        static double[][] Pts(params double[] xy) => Poly(xy);

        // ================================================================== cracks (round 6)

        /// <summary>Straight jagged fractures from impact points {x, s, rays, seed, len}.</summary>
        public static Func<double, double, double> Cracks6(IList<double[]> impacts)
        {
            var lines = new List<(double[][] pts, double x0, double x1, double s0, double s1)>();
            void Ray(double x, double s, double a, int n, double len, double seed, int depth)
            {
                var pts = new List<double[]> { new[] { x, s } };
                for (int i = 0; i < n; i++)
                {
                    a += (Hash(i, depth, seed) - 0.5) * 0.7;
                    double l = len * (0.6 + Hash(i, depth + 9, seed) * 0.7);
                    x += Math.Cos(a) * l; s += Math.Sin(a) * l * 0.85; pts.Add(new[] { x, s });
                    if (depth < 1 && Hash(i, 5, seed) > 0.55) Ray(x, s, a + (Hash(i, 6, seed) > 0.5 ? 0.9 : -0.9), 2, len * 0.6, seed + i * 13, depth + 1);
                }
                double bx0 = 1e9, bx1 = -1e9, bs0 = 1e9, bs1 = -1e9;
                foreach (var p in pts) { bx0 = Math.Min(bx0, p[0]); bx1 = Math.Max(bx1, p[0]); bs0 = Math.Min(bs0, p[1]); bs1 = Math.Max(bs1, p[1]); }
                lines.Add((pts.ToArray(), bx0, bx1, bs0, bs1));
            }
            foreach (var im in impacts)
            {
                int n = (int)im[2]; double sd = im[3], len = im.Length > 4 && im[4] != 0 ? im[4] : 0.3;
                for (int r = 0; r < n; r++) Ray(im[0], im[1], (double)r / n * PI * 2 + Hash(r, 0, sd) * 0.8, 4, len, sd + r * 31, 0);
            }
            return (x, s) =>
            {
                double d = 9;
                foreach (var L in lines)
                {
                    if (x < L.x0 - 0.05 || x > L.x1 + 0.05 || s < L.s0 - 0.05 || s > L.s1 + 0.05) continue;
                    d = Math.Min(d, LineD(x, s, L.pts));
                }
                return d;
            };
        }

        static double[][] WearB(int tier, double[][][] lists)
        {
            var o = new List<double[]>();
            for (int t = 0; t <= Math.Min(tier, lists.Length - 1); t++) o.AddRange(lists[t]);
            return o.ToArray();
        }

        static readonly int[] WearImpacts = { 0, 1, 3, 5 };

        /// <summary>The wear's cracks: impacts {x, s, seed}, more of them and longer each tier.</summary>
        static Func<double, double, double> WearCracks(int tier, double[][] impacts)
        {
            if (tier < 1) return null;
            var list = new List<double[]>();
            for (int i = 0; i < Math.Min(WearImpacts[tier], impacts.Length); i++) list.Add(new[] { impacts[i][0], impacts[i][1], 3 + (tier > 2 ? 1 : 0), impacts[i][2], 0.2 + tier * 0.04 });
            return Cracks6(list);
        }

        static double[] B(double x, double s, double rx, double rs) => new[] { x, s, rx, rs };
        static double[][] Bs(params double[][] b) => b;

        // ================================================================== the standing leg (round 5)

        const double GlyS = 3.4;

        static double GlyphD(double x, double s, double gx, double gs, double r)
        {
            double dx = x - gx, ds = s - gs, d = Math.Abs(Hypot(dx, ds) - r);
            for (int i = 0; i < 3; i++) { double a0 = PI / 2 + i * 2.094, a1 = a0 + 2.094; d = Math.Min(d, SegD(dx, ds, Math.Cos(a0) * r, Math.Sin(a0) * r, Math.Cos(a1) * r, Math.Sin(a1) * r)); }
            double q = r * 0.36; return Math.Min(d, Math.Abs(Math.Max(Math.Abs(dx), Math.Abs(ds + r * 0.1)) - q));
        }

        /// <summary>THE SEAM (vein A): one band of mineral down the foot, swelling into a boss with the glyph lit in it.
        /// 0 stone, 1 mineral, 2 its quartz rim, 3 the glyph.</summary>
        static int Seam(double cx, double x, double s)
        {
            double w = (Vn(x * 3, s * 3, 501) - 0.5) * 0.16, X = x + w;
            double band = LineD(X, s, Pts(cx - 0.8, 4.5, cx - 0.4, 3.95, cx, GlyS, cx + 0.35, 2.95, cx + 0.55, 2.55)), bw = 0.11 + Vn(s * 4, 0, 502) * 0.07;
            double twig = Math.Min(LineD(X, s, Pts(cx + 0.3, 3.55, cx + 0.85, 3.75, cx + 1.2, 3.65)), LineD(X, s, Pts(cx - 0.3, 3.2, cx - 0.8, 3.0, cx - 1.15, 3.05)));
            double med = Hypot(x - cx, s - GlyS) - 0.44 - (Vn(x * 6, s * 6, 503) - 0.5) * 0.06;
            if (med < 0) { if (GlyphD(x, s, cx, GlyS, 0.3) < 0.028) return 3; return med > -0.035 ? 2 : 1; }
            double e = Math.Min(band - bw, twig - 0.035); if (e < 0) return e > -0.025 ? 2 : 1;
            return 0;
        }

        /// <summary>The plate's cracks: straight jagged fractures from where the blows landed (one net across all the lames).</summary>
        static Func<double, double, double> CrackNet(double cx, int side)
        {
            var lines = new List<double[][]>();
            void Ray(double x, double s, double a, int n, double len, double seed, int depth)
            {
                var pts = new List<double[]> { new[] { x, s } };
                for (int i = 0; i < n; i++)
                {
                    a += (Hash(i, depth, seed) - 0.5) * 0.7;
                    double l = len * (0.6 + Hash(i, depth + 9, seed) * 0.7);
                    x += Math.Cos(a) * l; s += Math.Sin(a) * l * 0.85; pts.Add(new[] { x, s });
                    if (depth < 1 && Hash(i, 5, seed) > 0.55) Ray(x, s, a + (Hash(i, 6, seed) > 0.5 ? 0.9 : -0.9), 2, len * 0.6, seed + i * 13, depth + 1);
                }
                lines.Add(pts.ToArray());
            }
            foreach (var (ix, @is, n, sd) in new[] { (0.35, 3.3, 6, 601.0), (-0.75, 3.95, 4, 602.0) })
                for (int r = 0; r < n; r++) Ray(cx + ix * side, @is, (double)r / n * PI * 2 + Hash(r, 0, sd) * 0.8, 4, 0.28, sd + r * 31, 0);
            return (x, s) => { double d = 9; foreach (var L in lines) d = Math.Min(d, LineD(x, s, L)); return d; };
        }

        static (double top, double w, double bot) Sabaton(int k) { double top = 4.28 - k * 0.36, w = 1.55 - k * 0.1; return (top, w, top - 0.46); }

        static double[][] LamePoly(double cx, int k)
        {
            var (top, w, bot) = Sabaton(k);
            return k < 3 ? Pts(cx - w, top, cx + w, top, cx + w, bot + 0.06, cx, bot - 0.06, cx - w, bot + 0.06)
                         : Pts(cx - w, top, cx + w, top, cx + w * 0.75, 2.95, cx, 2.5, cx - w * 0.75, 2.95);
        }

        /// <summary>What each stage takes off a lame (positive = gone).</summary>
        static Func<double, double, double> LameCut(int stage, double cx, int k)
        {
            var (_, w, _) = Sabaton(k);
            double sg = Math.Sign(cx);
            if (stage == 2) return (x, s) => { double v = Fbm(x * 2.6, s * 2.6, 300 + k * 7) * 0.5 + Clamp((3.8 - s) / 0.9, 0, 1) * 0.45 + Clamp((x - cx) * sg / w, 0, 1) * 0.35; return (v - 0.6) * 0.8; };
            if (stage == 3) return k == 0 ? (x, s) => (4.0 + (Vn(x * 5, 0, 310) - 0.5) * 0.3 + Math.Abs(x - cx) * 0.06) - s : null;
            if (stage == 4) return k < 2 ? null : (x, s) => (k == 2 ? 0.55 : 1.0) + (Vn(x * 4, s * 4, 320 + k) - 0.5) * 0.25 + Clamp(s - 3.0, -1, 0) * 0.1 - Math.Abs(x - cx);
            return null;
        }

        static double[][] Greave(double cx) => Pts(cx - 1.45, 8.2, cx + 1.45, 8.2, cx + 1.06, 4.55, cx + 1.32, 4.12, cx - 1.32, 4.12, cx - 1.06, 4.55);
        static Func<double, double, double> GreaveCarve(double cx) => (x, s) => Ridge(Math.Abs(x - cx), 0.07, 0.06) + Ridge(Math.Abs(s - 4.6), 0.04, 0.035);

        /// <summary>The window a standing leg is painted in.</summary>
        public static KnightPic LegPic(int side) => new(side * FootX - 2.75, side * FootX + 2.75, 1.8, 8.0);

        /// <summary>One standing leg at a plate stage (0 closed, 1 cracked, 2 crumbling, 3 broken off, 4 plating over):
        /// the bare foot, the greave, the lames, the ankle's crystal (group LEG); the plate's fall on the floor (DEBRIS).</summary>
        public void Leg(int side, int stage, bool open, bool debris = true)
        {
            double cx = side * FootX, seed = side > 0 ? 3 : 2;
            Group = GLeg;
            if (stage >= 2)
            {
                var core = Pts(cx - 1.25, 4.35, cx + 1.25, 4.35, cx + 1.38, 3.45, cx + 1.15, 2.9, cx + 0.45, 2.55, cx - 0.45, 2.55, cx - 1.15, 2.9, cx - 1.38, 3.45);
                var cyl = Cyl(cx, 1.5, 0.4);
                Solid(new[] { cx - 1.5, cx + 1.5, 2.4, 4.45 }, (x, s) => SdPoly(x, s, core) + (Vn(x * 3.2, s * 3.2, 330 + side) - 0.5) * 0.12, CoreM,
                    new Part { UpMoss = true, Seed = seed + 60, Moss = 0, Lit = open, Vein = (x, s) => Seam(cx, x, s),
                        Carve = (x, s) => s < 2.95 ? Groove(Math.Abs(Math.Abs(x - cx) - 0.4), 0.035, 0.05) * Clamp((2.95 - s) / 0.15, 0, 1) : 0 },
                    0.4, (x, s) => cyl(x, s) + Clamp((s - 2.6) / 1.7, 0, 1) * 0.3);
            }
            var greave = Greave(cx);
            Solid(new[] { cx - 1.5, cx + 1.5, 4.0, P.S1 + 1 }, (x, s) => SdPoly(x, s, greave), ST5,
                new Part { UpMoss = true, Seed = seed + 10, Moss = 0.3, Lit = open, Breaks = Bs(B(cx - side * 0.5, 6.0, 0.48, 0.62), B(cx + side * 0.55, 7.05, 0.36, 0.32), B(cx + side * 0.2, 5.0, 0.28, 0.22)), Carve = GreaveCarve(cx) },
                0.15, Cyl(cx, 1.6));
            bool fresh = stage == 4;
            var net = stage == 1 || stage == 2 ? CrackNet(cx, side) : null;
            for (int k = 0; k < 4; k++)
            {
                var (top, w, _) = Sabaton(k);
                var cut = LameCut(stage, cx, k);
                if (stage == 3 && k > 0) continue;
                var poly = LamePoly(cx, k);
                Func<double, double, double> sd = cut != null ? (x, s) => Math.Max(SdPoly(x, s, poly), cut(x, s)) : (x, s) => SdPoly(x, s, poly);
                Solid(new[] { cx - w - 0.1, cx + w + 0.1, 2.4, top + 0.1 }, sd, fresh && k >= 1 ? Fresh : PlateM,
                    new Part { UpMoss = true, Seed = 20 + k, Moss = fresh && k >= 1 ? 0 : k == 0 ? 0.6 : 0.2, Cut = cut, LipLit = fresh, Lit = open, Cracks = net,
                        Breaks = k == 1 && !fresh ? Bs(B(cx + side * 0.95, 3.72, 0.32, 0.16)) : null },
                    0.14, Cyl(cx, w + 0.2, 0.3));
                if (!(stage == 2 && k >= 2) && stage != 3 && !(fresh && k >= 2))
                    foreach (int rx in new[] { -1, 1 }) Dome(cx + rx * (w - 0.18), top - 0.2, 0.07, 0.07, BronzeM, new Part { Seed = 40 + k });
            }
            foreach (int w in new[] { -1, 1 }) Cluster(cx + w * 1.25, 4.15, 5, 1.35, PI / 2 + w * 0.75, 0.8, seed + w, Crys, new Part { Lit = open });
            Cluster(cx - side * 0.5, 6.4, 4, 1.1, PI / 2 - side * 0.4, 0.7, seed + 7, Crys, new Part { Lit = open });
            if (stage >= 2 && debris) LegDebris(side, stage);
            if (open) Halo(cx, 3.5, 2.0, Teal, stage == 3 ? 0.2 : 0.14);
        }

        /// <summary>The plate's fall, in front of the foot: slabs of lame and grit (group DEBRIS). Painted on its own
        /// in the game, as it stays on the floor while the foot lifts.</summary>
        public void LegDebris(int side, int stage)
        {
            double cx = side * FootX;
            if (stage >= 2)
            {
                Group = GDebris;
                var slabs = stage == 2 ? new[] { (1.55, 2.3, 0.4, 0.2, 0.3) } : new[] { (1.7, 2.25, 0.6, 0.22, -0.25), (-1.6, 2.2, 0.48, 0.2, 0.4), (0.5, 2.05, 0.38, 0.16, 0.1) };
                foreach (var (dx, ds, hw, hh, tilt) in slabs)
                {
                    double x0 = cx + dx * side, c = Math.Cos(tilt), sn = Math.Sin(tilt);
                    var pts = new[] { new[] { -hw, -hh }, new[] { hw, -hh * 0.7 }, new[] { hw * 0.8, hh }, new[] { -hw * 0.9, hh * 0.8 } };
                    for (int q = 0; q < 4; q++) { double a = pts[q][0], b = pts[q][1]; pts[q] = new[] { x0 + a * c - b * sn, ds + a * sn + b * c }; }
                    Solid(new[] { x0 - hw - 0.2, x0 + hw + 0.2, ds - hw - 0.2, ds + hw + 0.2 }, (x, s) => SdPoly(x, s, pts), PlateM, new Part { UpMoss = true, Seed = 350 + dx * 10, Moss = 0.2 }, 0.08, null);
                }
                for (int i = 0; i < (stage == 2 ? 3 : 6); i++)
                {
                    double a = Hash(i, 1, 360) * 2 - 1, d = 1.0 + Hash(i, 2, 360) * 1.1;
                    double gx = cx + a * d * side, gs = 2.1 + Hash(i, 3, 360) * 0.4, r = 0.07 + Hash(i, 4, 360) * 0.08, t = Hash(i, 5, 360) * 3;
                    var pts = new double[5][];
                    for (int q = 0; q < 5; q++) pts[q] = new[] { gx + Math.Cos(t + q * 1.26) * r * (0.7 + Hash(q, i, 361) * 0.5), gs + Math.Sin(t + q * 1.26) * r * 0.7 };
                    Solid(new[] { gx - 0.2, gx + 0.2, gs - 0.2, gs + 0.2 }, (x, s) => SdPoly(x, s, pts), ST5, new Part { UpMoss = true, Moss = 0, Seed = 370 + i }, 0.05, null);
                }
            }
        }

        // ================================================================== asleep (round 6)

        public static KnightPic StandPic() => new(-6.8, 6.8, 1.6, 8.0);

        public int Boulder(double cx, double cs, double rx, double rs, Mat st, Part part, double seed)
        {
            double m = Math.Min(rx, rs);
            var p = part.Clone(); p.UpMoss = true; p.Seed = seed;
            return Solid(new[] { cx - rx * 1.2, cx + rx * 1.2, cs - rs * 1.2, cs + rs * 1.2 }, (x, s) => SdEll(x, s, cx, cs, rx, rs) + (Vn(x * 2.2 + seed, s * 2.2, 99) - 0.5) * 0.28 * m, st, p, m * 1.1, Lumpy());
        }

        /// <summary>Standing as ruins: both feet closed, the crystal dull, heavy moss, vines, ferns, mossy rubble, the
        /// toppled block. Groups: the block, each leg (vines with it), each side's rubble (ferns, boulders).</summary>
        public void Asleep()
        {
            Dull = 0.75; MossK = 1.0;
            var st = KG; var rough = KG.With(0.14);
            Group = GToppled;
            var blockPoly = Pts(-1.5, 3.45, 1.2, 3.5, 1.55, 3.1, 1.4, 2.45, -1.35, 2.4, -1.6, 2.9);
            Solid(new[] { -1.7, 1.7, 2.3, 3.6 }, (x, s) => SdPoly(x, s, blockPoly) + (Vn(x * 2.5, s * 2.5, 395) - 0.5) * 0.1, rough,
                new Part { UpMoss = true, Seed = 81, Moss = 1.0, Over = 1.2, Breaks = Bs(B(0.7, 2.9, 0.28, 0.2)), Carve = (x, s) => Groove(Math.Abs(s - 2.95), 0.03, 0.04) }, 0.2, Lumpy(0.1));
            foreach (int side in new[] { -1, 1 })
            {
                double cx = side * FootX, seed = side > 0 ? 3 : 2;
                Group = side < 0 ? GLegL : GLegR;
                var greave = Greave(cx);
                Solid(new[] { cx - 1.5, cx + 1.5, 4.0, P.S1 + 1 }, (x, s) => SdPoly(x, s, greave), st,
                    new Part { UpMoss = true, Seed = seed + 10, Moss = 2.6, Over = 1, Breaks = Bs(B(cx - side * 0.5, 6.0, 0.48, 0.62), B(cx + side * 0.55, 7.05, 0.36, 0.32), B(cx + side * 0.2, 5.0, 0.28, 0.22)), Carve = GreaveCarve(cx) },
                    0.15, Cyl(cx, 1.6));
                for (int k = 0; k < 4; k++)
                {
                    var (top, w, _) = Sabaton(k);
                    var poly = LamePoly(cx, k);
                    Solid(new[] { cx - w - 0.1, cx + w + 0.1, 2.4, top + 0.1 }, (x, s) => SdPoly(x, s, poly), st,
                        new Part { UpMoss = true, Seed = 20 + k, Moss = k == 0 ? 3 : 2.4, Over = 1.1, Breaks = k == 1 ? Bs(B(cx + side * 0.95, 3.72, 0.32, 0.16)) : null }, 0.14, Cyl(cx, w + 0.2, 0.3));
                    foreach (int rx in new[] { -1, 1 }) Dome(cx + rx * (w - 0.18), top - 0.2, 0.07, 0.07, BronzeM, new Part { Seed = 40 + k });
                }
                foreach (int w in new[] { -1, 1 }) Cluster(cx + w * 1.25, 4.15, 5, 1.35, PI / 2 + w * 0.75, 0.8, seed + w, Crys);
                Cluster(cx - side * 0.5, 6.4, 4, 1.1, PI / 2 - side * 0.4, 0.7, seed + 7, Crys);
                for (int k = 0; k < 2; k++)
                {   // vines hanging down the greave from out of sight, swaying, onto the sabaton
                    double x0 = cx + (k != 0 ? 0.7 : -0.55) * side, end = 3.3 + Hash(k, seed, 9) * 0.9, ph = Hash(k, seed, 5) * 6;
                    var T = new double[25][];
                    for (int i = 0; i <= 24; i++) { double t = i / 24.0, sv = P.S1 + 0.3 + (end - P.S1 - 0.3) * t; T[i] = new[] { x0 + Math.Sin(t * 2.4 + ph) * 0.3 + Math.Sin(t * 6.3 + ph * 2) * 0.07, sv, 0.045 - t * 0.015 }; }
                    Tube(T, VineM, new Part { Seed = 70 + k });
                    for (int j = 2; j < T.Length; j++)
                        if (Hash(j, k, seed + 77) > 0.45)
                        {   // leaves on short stalks, drooping
                            double sd2 = Hash(j, k, seed + 78) > 0.5 ? 1 : -1, a = -PI / 2 + sd2 * (0.7 + Hash(j, k, seed + 79) * 0.6), r = 0.12;
                            double lx = T[j][0] + Math.Cos(a) * r * 0.6, ls = T[j][1] + Math.Sin(a) * r * 0.6, c = Math.Cos(a), sn = Math.Sin(a);
                            Solid(new[] { lx - 0.2, lx + 0.2, ls - 0.2, ls + 0.2 }, (x, s) =>
                            {
                                double u = ((x - lx) * c + (s - ls) * sn) / 0.13, v = (-(x - lx) * sn + (s - ls) * c) / 0.065;
                                return (Math.Abs(v) - (1 - u * u)) * 0.06;
                            }, VineM, new Part { NoChip = true, Seed = 75 + j }, 0.03, null);
                        }
                }
                Group = side < 0 ? GRubbleL : GRubbleR;
                for (int k = 0; k < 4; k++) Fern(cx + side * (1.4 + k * 0.15) - side * (k % 2) * 2.9, 2.55, PI / 2 + (k % 2 != 0 ? -side : side) * (0.55 + k * 0.15), 0.8 + k * 0.12, k + seed);
                for (int i = 0; i < 4; i++)
                {
                    double a = Hash(i, 1, 380 + side) * 2 - 1;
                    Boulder(cx + a * 2.1, 2.15 + Hash(i, 3, 380 + side) * 0.35, 0.25 + Hash(i, 4, 380 + side) * 0.2, 0.2, rough, new Part { Moss = 1.6 }, 390 + i + side * 10);
                }
            }
        }

        // ================================================================== kneeling (round 6)

        public static KnightPic KneelPic() => new(-7.2, 7.2, 0.4, 8.0);

        /// <summary>The kneel's body at a wear tier: each knee (thigh, shin, wings, cop, tassets, its crystal), the torso
        /// (breastplate, fauld, shoulder and fauld crystal, the helm with its slit DARK - the eyes are an overlay).</summary>
        public void KneelBody(int W, bool kneesOnly = false)
        {
            var st = KG;
            foreach (int side in new[] { -1, 1 })
            {
                double cx = side * FootX;
                Group = side < 0 ? GKneeL : GKneeR;
                var thigh = Pts(cx - 1.5, 5.3, cx + 1.5, 5.3, cx + 1.25, 2.15, cx - 1.25, 2.15);
                Solid(new[] { cx - 1.6, cx + 1.6, 2.0, 5.4 }, (x, s) => SdPoly(x, s, thigh), st, new Part { UpMoss = true, Seed = 20 + side,
                    Breaks = WearB(W, new[] { Bs(B(cx - side * 0.4, 2.75, 0.42, 0.3)), Bs(B(cx + side * 0.5, 3.9, 0.3, 0.25)), Bs(B(cx - side * 0.2, 4.6, 0.4, 0.3)), Bs(B(cx + side * 0.7, 2.6, 0.35, 0.28)) }),
                    Cracks = WearCracks(W, new[] { new[] { cx, 3.4, 701.0 + side }, new[] { cx - 0.7, 4.4, 703.0 + side }, new[] { cx + 0.6, 2.8, 705.0 + side }, new[] { cx - 0.3, 2.5, 707.0 + side }, new[] { cx + 0.8, 4.8, 709.0 + side }, new[] { cx - 0.9, 3.0, 711.0 + side }, new[] { cx + 0.2, 4.1, 713.0 + side }, new[] { cx - 0.5, 5.0, 715.0 + side } }),
                    Leak = W >= 2 ? 0.5 : 0 }, 0.15, Cyl(cx, 1.5));
                BlockP(new Block { X0 = cx - 1.3, X1 = cx + 1.3, Sb = 0.8, St = 1.6, D = 0.6, R = 0.15 }, st, new Part { Seed = 23, Moss = 0.6 });
                foreach (int w in new[] { -1, 1 })
                {
                    var wing = Pts(cx + w * 0.75, 1.95, cx + w * 1.7, 1.55, cx + w * 0.8, 1.1);
                    Solid(new[] { cx - 1.8, cx + 1.8, 1.0, 2.1 }, (x, s) => SdPoly(x, s, wing), st, new Part { Seed = 25, Moss = 0.2 }, 0.1, Cyl(cx + w * 1.2, 0.6, 0.1));
                }
                var cop = Pts(cx, 2.6, cx + 1.0, 1.6, cx, 0.7, cx - 1.0, 1.6);
                Solid(new[] { cx - 1.1, cx + 1.1, 0.6, 2.7 }, (x, s) => SdPoly(x, s, cop), st, new Part { UpMoss = true, Seed = 26, Moss = 0.3, Breaks = W >= 3 ? Bs(B(cx + side * 0.3, 1.5, 0.3, 0.3)) : null, Carve = (x, s) => Ridge(Math.Abs(x - cx), 0.05, 0.05) }, 0.12, Cyl(cx, 1.0, 0.2));
                for (int k = 0; k < 3; k++)
                {
                    double top = 4.9 - k * 0.48, w = 1.65 - k * 0.06;
                    var tasset = Pts(cx - w, top, cx + w, top, cx + w * 0.95, top - 0.6, cx - w * 0.95, top - 0.6);
                    Solid(new[] { cx - w, cx + w, top - 0.62, top + 0.05 }, (x, s) => SdPoly(x, s, tasset), st, new Part { UpMoss = true, Seed = 30 + k, Moss = 0.25,
                        Breaks = W >= 2 && k == 1 ? Bs(B(cx - side * 0.8, top - 0.3, 0.35, 0.22)) : W >= 3 && k == 2 ? Bs(B(cx + side * 0.5, top - 0.3, 0.4, 0.22)) : null }, 0.1, Cyl(cx, w + 0.3, 0.16));
                }
            }
            if (kneesOnly)
            {   // the knees on their own (the torso moves over them: nothing of it may cut into them)
                double g0 = 1 + W * 0.12;
                foreach (int side in new[] { -1, 1 }) { Group = side < 0 ? GKneeL : GKneeR; Cluster(side * FootX + side * 0.15, 2.3, 6 + W, 1.7 * g0, PI / 2 + side * 0.3, 1.2, 30 + side, Crys); }
                return;
            }
            Group = GTorso;
            // the breastplate reaches past the room's top (the mock's stopped at 7.8, out of its view)
            var bp = Pts(-5.4, P.S1 + 0.6, 5.4, P.S1 + 0.6, 5.4, 7.8, 4.7, 5.95, 3.7, 5.3, -3.7, 5.3, -4.7, 5.95, -5.4, 7.8);
            Solid(new[] { -5.5, 5.5, 5.1, P.S1 + 1 }, (x, s) => SdPoly(x, s, bp), st, new Part { UpMoss = true, Seed = 41, Moss = 0.3,
                Breaks = WearB(W, new[] { Bs(B(-2.7, 6.6, 0.85, 0.55), B(3.0, 6.25, 0.6, 0.42), B(1.2, 7.4, 0.5, 0.3)), Bs(B(-0.5, 7.1, 0.4, 0.3)), Bs(B(4.0, 7.2, 0.5, 0.35), B(-4.3, 6.3, 0.4, 0.4)), Bs(B(0.9, 5.9, 0.6, 0.35), B(-1.6, 7.5, 0.5, 0.25), B(2.4, 7.3, 0.4, 0.3)) }),
                Cracks = WearCracks(W, new[] { new[] { -1.2, 6.9, 601.0 }, new[] { 2.0, 6.8, 602.0 }, new[] { -3.8, 6.9, 603.0 }, new[] { 0.4, 6.2, 604.0 }, new[] { 3.9, 6.3, 605.0 }, new[] { -2.2, 5.8, 606.0 }, new[] { 1.4, 5.7, 607.0 }, new[] { -0.6, 7.5, 608.0 } }),
                Leak = W >= 2 ? 0.5 : 0,
                Carve = (x, s) => Ridge(Math.Abs(x), 0.08, 0.07) + Ridge(Math.Abs(s - (5.5 + Math.Abs(x) * 0.12)), 0.04, 0.04) }, 0.2, (x, s) => 0.3 * (1 - (x / 5.4) * (x / 5.4)));
            for (int k = 0; k < 2; k++)
            {
                double top = 5.4 - k * 0.3;
                var fauld = Pts(-3.9 + k * 0.2, top, 3.9 - k * 0.2, top, 3.8 - k * 0.2, top - 0.34, 0, top - 0.42, -3.8 + k * 0.2, top - 0.34);
                Solid(new[] { -4.2, 4.2, top - 0.4, top + 0.05 }, (x, s) => SdPoly(x, s, fauld), st, new Part { UpMoss = true, Seed = 45 + k, Moss = 0.3 }, 0.1, (x, s) => 0.2 * (1 - (x / 4) * (x / 4)));
            }
            double gs = 1 + W * 0.12;
            foreach (int side in new[] { -1, 1 })
            {
                Group = side < 0 ? GKneeL : GKneeR;
                Cluster(side * FootX + side * 0.15, 2.3, 6 + W, 1.7 * gs, PI / 2 + side * 0.3, 1.2, 30 + side, Crys);
                Group = GTorso;
                Cluster(side * 4.7, 7.0, 4 + W, 1.5 * gs, PI / 2 + side * 0.5, 0.9, 44 + side, Crys);
                if (W >= 2) Cluster(side * 2.3, 5.25, 2 + W, 0.9 * gs, PI / 2 - side * 0.3, 0.8, 48 + side, Crys);   // out of the fauld's edge
            }
            Group = GTorso;
            Helm(0, 0, 0, W);
        }

        static readonly double[][] HelmPoly = Pts(-1.5, 5.0, 1.5, 5.0, 1.6, 3.45, 0.95, 2.8, -0.95, 2.8, -1.6, 3.45);

        /// <summary>The visor slit (0 none, 0.3 the slit, 1 where the eyes are).</summary>
        public static double Slit(double x, double s, double dx, double ds, bool eyes)
        {
            x -= dx; s -= ds;
            return Math.Abs(s - 3.95) < 0.07 && Math.Abs(x) < 1.15 && Math.Abs(x) > 0.08 ? (eyes && Math.Abs(Math.Abs(x) - 0.55) < 0.28 ? 1 : 0.3) : 0;
        }

        /// <summary>The great helm, bowed. The face never leaks or shows crystal (round 6's note): no breaks, dark
        /// cracks, two blows at most. The ruins' helm keeps the breaks its picture was approved with.</summary>
        public void Helm(double dx, double ds, int eyes, int wear, double moss = 0.25, double[][] breaks = null)
        {
            var poly = new double[HelmPoly.Length][];
            for (int i = 0; i < poly.Length; i++) poly[i] = new[] { HelmPoly[i][0] + dx, HelmPoly[i][1] + ds };
            bool lit = eyes > 0;
            Solid(new[] { dx - 1.7, dx + 1.7, ds + 2.7, ds + 5.1 }, (x, s) => SdPoly(x, s, poly), KG, new Part { UpMoss = true, Seed = 51, Calm = 0.4, Moss = moss, Breaks = breaks,
                Slit = (x, s) => Slit(x, s, dx, ds, lit), SlitLit = lit,
                Cracks = WearCracks(wear, new[] { new[] { dx + 0.9, ds + 4.6, 901.0 }, new[] { dx - 1.1, ds + 3.0, 904.0 } }), Leak = 0,
                Carve = (x, s) =>
                {
                    x -= dx; s -= ds;
                    return Ridge(Math.Abs(x), 0.06, 0.07) * (s > 4.05 ? 1 : 0.5) - (Math.Abs(s - 3.95) < 0.07 && Math.Abs(x) < 1.15 ? 0.06 : 0)
                        - ((s > 3.25 && s < 3.7 && Math.Abs(x) > 0.3 && Math.Abs(x) < 1.0 && Math.Abs(((Math.Abs(x) - 0.3) / 0.14) % 1 - 0.5) < 0.18 && Math.Abs((s - 3.47) / 0.18) < 1) ? 0.04 : 0);
                } },
                0.15, (x, s) => 0.32 * (1 - ((x - dx) / 1.6) * ((x - dx) / 1.6)));
        }

        public static double[][] HelmBreaks(double dx, double ds, int w)
            => WearB(w, new[] { Bs(B(dx + 1.0, ds + 3.3, 0.3, 0.26), B(dx - 0.85, ds + 4.5, 0.32, 0.22)), Bs(), Bs(B(dx + 0.4, ds + 4.6, 0.25, 0.2)), Bs(B(dx - 1.1, ds + 3.4, 0.28, 0.3)) });

        /// <summary>The eyes alone: the helm painted with the slit lit (an overlay, taken where the slit is).</summary>
        public static KnightPic EyesPic() => new(-1.8, 1.8, 2.6, 5.2);

        // ================================================================== the hands (round 6)

        public enum HandKind { Closed, Mended, Split, Lime, Red, Empty, None }
        /// <summary>Paint only the arm of a hand (its kind still shapes the arm: the clench's sealed or split vambrace).</summary>
        public bool ArmOnly;

        /// <summary>A window round one hand: <paramref name="full"/> takes the whole arm up out of sight, else only
        /// what the fist needs round it (the arm's foot, for the contact lines).</summary>
        public static KnightPic HandPic(int side, bool full)
        {
            var f = FistOf(side);
            return full ? new KnightPic(f[0] - 1.8, f[0] + 1.8, f[1] + 1.0, ArmTop + 0.2) : new KnightPic(f[0] - 2.7, f[0] + 2.7, f[1] - 1.9, f[1] + 6.4);
        }

        /// <summary>The vambrace from out of sight down to its flared cuff (group ARM), then the fist or the open palm
        /// (group FIST; the closed fist's plate tagged).</summary>
        public void Hand(int side, HandKind kind, int wear)
        {
            var f = FistOf(side); double fx = f[0], fy = f[1];
            bool split = kind == HandKind.Split, mended = kind == HandKind.Mended;
            Group = GArm;
            GauntletArm(fx, fy, wear, mended, split);
            if (kind == HandKind.None || ArmOnly) return;   // the arm alone (the fist moves with it but changes over it)
            Group = GFist;
            if (kind == HandKind.Lime || kind == HandKind.Red || kind == HandKind.Empty) { Palm(fx, fy, kind); return; }
            var st = KG;
            var fist = Pts(fx - 1.45, fy + 1.3, fx + 1.45, fy + 1.3, fx + 1.5, fy - 0.6, fx + 1.2, fy - 0.92, fx - 1.2, fy - 0.92, fx - 1.5, fy - 0.6);
            TagNext = TagPlate;
            Solid(new[] { fx - 1.55, fx + 1.55, fy - 0.95, fy + 1.4 }, (x, s) => SdPoly(x, s, fist), st, new Part { UpMoss = true, Seed = 81, Moss = 0.3, Lit = split,
                Breaks = split ? Bs(B(fx - 0.1, fy + 0.2, 0.3, 1.1), B(fx + 0.8, fy - 0.3, 0.35, 0.3)) : null, Scars = mended ? Cracks6(new[] { new[] { fx - 0.2, fy + 0.3, 6, 821, 0.32 } }) : null,
                Carve = (x, s) => Ridge(Math.Abs(s - (fy + 0.25)), 0.05, 0.06) + (s < fy + 0.2 ? Math.Abs(Math.Sin((s - fy) * PI / 0.36)) * 0.03 : 0) }, 0.14, Cyl(fx, 1.6, 0.25));
            TagNext = 0;
            if (mended)
            {   // new plate sealed over the knuckles: a heavy pale guard, riveted, no crystal showing
                var guard = Pts(fx - 1.5, fy + 0.1, fx + 1.5, fy + 0.1, fx + 1.55, fy - 0.45, fx + 1.25, fy - 0.8, fx - 1.25, fy - 0.8, fx - 1.55, fy - 0.45);
                Solid(new[] { fx - 1.6, fx + 1.6, fy - 0.85, fy + 0.15 }, (x, s) => SdPoly(x, s, guard), st, new Part { UpMoss = true, Seed = 83, Moss = 0, Fresh = true }, 0.12, Cyl(fx, 1.6, 0.3));
                for (int k = 0; k < 4; k++) Dome(fx - 1.1 + k * 0.73, fy - 0.3, 0.08, 0.08, BronzeM, new Part { Seed = 84 + k });
            }
            else Cluster(fx - 0.1, fy + 1.0, split ? 8 : 6, (split ? 2.3 : 1.6) * (1 + wear * 0.08), PI / 2, split ? 1.9 : 1.4, 21, Crys, new Part { Lit = split });   // out of the knuckles
            if (split)
            {
                Cluster(fx + 0.1, fy + 4.6, 4, 1.3, PI / 2 + 0.4, 1.0, 27, Crys, new Part { Lit = true });
                Cluster(fx + 0.9, fy + 1.6, 3, 0.9, 0.2, 0.7, 28, Crys, new Part { Lit = true });
                Halo(fx, fy + 1.0, 2.4, Teal, 0.22);
            }
        }

        void GauntletArm(double fx, double fy, int L, bool seal, bool split)
        {
            var st = KG;
            // the mock's taper from the cuff to 7.6, then straight on up out of sight
            var arm = Pts(fx - 1.15, ArmTop, fx + 1.15, ArmTop, fx + 1.15, 7.6, fx + 0.95, fy + 1.9, fx - 0.95, fy + 1.9, fx - 1.15, 7.6);
            var lists = new List<double[][]> { Bs(B(fx + 0.35, 6.0, 0.42, 0.6), B(fx - 0.4, fy + 3.0, 0.3, 0.35)), Bs(B(fx - 0.5, 6.8, 0.3, 0.25)), Bs(B(fx + 0.2, fy + 2.4, 0.35, 0.25)), Bs(B(fx - 0.3, 5.0, 0.4, 0.45)) };
            if (split) lists.Add(Bs(B(fx, 5.4, 0.25, 1.5)));
            Solid(new[] { fx - 1.3, fx + 1.3, fy + 1.8, ArmTop + 0.1 }, (x, s) => SdPoly(x, s, arm), st, new Part { UpMoss = true, Seed = 71, Moss = 0.25,
                Breaks = seal ? null : WearB(L, lists.ToArray()),   // (the mock's split list sits past tier 3: never drawn)
                Cracks = WearCracks(L, new[] { new[] { fx + 0.5, 6.6, 801.0 }, new[] { fx - 0.4, 5.6, 802.0 }, new[] { fx + 0.2, 4.6, 803.0 }, new[] { fx - 0.6, 7.2, 804.0 }, new[] { fx, 3.8, 805.0 }, new[] { fx + 0.6, 5.0, 806.0 }, new[] { fx - 0.2, 6.2, 807.0 }, new[] { fx + 0.4, 7.0, 808.0 } }),
                Leak = L >= 2 ? 0.5 : 0,
                Scars = seal ? Cracks6(new[] { new[] { fx + 0.35, 6.0, 5, 811, 0.3 }, new[] { fx - 0.4, fy + 3.0, 4, 812, 0.25 } }) : null,
                Carve = (x, s) => Ridge(Math.Abs(x - fx), 0.05, 0.05) }, 0.15, Cyl(fx, 1.2));
            var cuff = Pts(fx - 1.0, fy + 2.25, fx + 1.0, fy + 2.25, fx + 1.5, fy + 1.3, fx - 1.5, fy + 1.3);
            Solid(new[] { fx - 1.6, fx + 1.6, fy + 1.2, fy + 2.3 }, (x, s) => SdPoly(x, s, cuff), st, new Part { UpMoss = true, Seed = 72, Moss = 0.3, Breaks = split ? Bs(B(fx + 0.6, fy + 1.75, 0.45, 0.3)) : null }, 0.1, Cyl(fx, 1.6, 0.2));
        }

        void Palm(double fx, double fy, HandKind mark)
        {
            var st = KG;
            var palm = new Block { X0 = fx - 1.45, X1 = fx + 1.45, Sb = fy - 0.25, St = fy + 0.3, D = 1.5, R = 0.38, Barrel = 0.7 };
            bool ring = mark != HandKind.Empty;
            BlockP(palm, st, new Part { Seed = 91, Mark = ring ? new[] { fx, fy + 0.95 } : null, MarkRed = mark == HandKind.Red, Moss = 0.4, Breaks = Bs(B(fx, fy + 0.95, 0.36, 0.36)), Lit = mark == HandKind.Lime });
            double[] lens = { 1.2, 1.4, 1.35, 1.1 };
            for (int i = 0; i < 4; i++)
            {
                double cx = fx - 1.05 + i * 0.7, len = lens[fx > 0 ? i : 3 - i];
                BlockP(new Block { X0 = cx - 0.29, X1 = cx + 0.29, Sb = palm.Sb - len, St = palm.Sb - len + 0.36, D = len, R = 0.16 }, st, new Part { Seed = 92 + i, Moss = 0.25,
                    Carve = (x, s) => Groove(Math.Abs(s - (palm.Sb - len * 0.45)), 0.04, 0.05) + Groove(Math.Abs(s - (palm.Sb - len * 0.8)), 0.04, 0.05) });
            }
            BlockP(new Block { X0 = fx > 0 ? palm.X1 : palm.X0 - 0.64, X1 = fx > 0 ? palm.X1 + 0.64 : palm.X0, Sb = fy - 0.75, St = fy - 0.42, D = 0.9, R = 0.16 }, st, new Part { Seed = 97, Moss = 0.25 });
        }

        // ================================================================== the swat's arm (round 6)

        /// <summary>The swat's arm, swinging toward <paramref name="dir"/>: where its hand meets the floor (the fingertips)
        /// and where the vambrace turns (the wrist).</summary>
        public const double SwatGround = 0.24, SwatWrist = 3.4;

        /// <summary>The vambrace's window (narrow and tall) or the hand's (wide and short, the vambrace's foot in it for
        /// the contact lines).</summary>
        public static KnightPic SwatPic(int dir, bool vamb)
            => vamb ? new KnightPic(-1.5, 1.5, SwatWrist - 0.2, SwatWrist + VambLen + 0.2)
                    : dir > 0 ? new KnightPic(-2.4, 2.6, -0.1, 5.4) : new KnightPic(-2.6, 2.4, -0.1, 5.4);

        /// <summary>The vambrace (group VAMB, turned from the wrist toward the shoulder) and the open gauntlet below it
        /// (group HAND: the cuff, the back of the hand, the fingers out from the body, the thumb up on the leading side).</summary>
        public void Swat(int dir, bool vambOnly = false)
        {
            var st = KG;
            Group = GVamb;
            double top = SwatWrist + VambLen;
            var vamb = Pts(-1.15, top, 1.15, top, 1.15, 9.0, 0.95, 3.4, -0.95, 3.4, -1.15, 9.0);
            Solid(new[] { -1.3, 1.3, 3.3, top + 0.1 }, (x, s) => SdPoly(x, s, vamb), st, new Part { UpMoss = true, Seed = 71, Moss = 0.25, Breaks = Bs(B(0.35 * dir, 6.0, 0.42, 0.6), B(-0.4 * dir, 4.4, 0.3, 0.35)),
                Cracks = WearCracks(1, new[] { new[] { 0.5 * dir, 6.6, 801.0 }, new[] { -0.4 * dir, 5.6, 802.0 }, new[] { 0.2 * dir, 4.6, 803.0 }, new[] { -0.6 * dir, 7.2, 804.0 } }),
                Carve = (x, s) => Ridge(Math.Abs(x), 0.05, 0.05) }, 0.15, Cyl(0, 1.2));
            if (vambOnly) return;
            Group = GHand;
            var cuff = Pts(-1.0, 3.75, 1.0, 3.75, 1.5, 2.8, -1.5, 2.8);
            Solid(new[] { -1.6, 1.6, 2.7, 3.8 }, (x, s) => SdPoly(x, s, cuff), st, new Part { UpMoss = true, Seed = 72, Moss = 0.3 }, 0.1, Cyl(0, 1.6, 0.2));
            double pw = 1.0, ht = 2.85, hb = 1.45;
            var back = Pts(-pw * dir, ht, pw * dir, ht, pw * 1.05 * dir, hb + 0.2, pw * 0.8 * dir, hb, -pw * 0.8 * dir, hb, -pw * 1.02 * dir, hb + 0.2);
            Solid(new[] { -pw - 0.1, pw + 0.1, hb - 0.1, ht + 0.1 }, (x, s) => SdPoly(x, s, back), st, new Part { UpMoss = true, Seed = 98, Moss = 0.15, Breaks = Bs(B(0.1 * dir, 2.2, 0.3, 0.25)),
                Carve = (x, s) => Ridge(Math.Abs(s - (hb + 0.12)), 0.05, 0.05) }, 0.14, (x, s) => 0.3 * (1 - (x / pw) * (x / pw)) + (dir * x > 0 ? 0.08 * dir * x : 0));
            double[] lens = { 1.0, 1.25, 1.18, 0.88 };
            for (int k = 0; k < 4; k++)
            {   // four fingers reaching out from the body (south), side by side, two knuckles each
                double fx = -0.72 + k * 0.48, len = lens[dir > 0 ? 3 - k : k], f0 = hb + 0.05;
                for (int j = 0; j < 3; j++)
                {
                    double a = f0 - len * j / 3, b = f0 - len * (j + 1) / 3 + 0.03, w = 0.2 - j * 0.02;
                    var seg = j < 2 ? Pts(fx - w, a, fx + w, a, fx + w * 0.95, b, fx - w * 0.95, b) : Pts(fx - w, a, fx + w, a, fx + w * 0.7, b + 0.06, fx, b - 0.04, fx - w * 0.7, b + 0.06);
                    Solid(new[] { fx - w - 0.05, fx + w + 0.05, b - 0.05, a + 0.05 }, (x, s) => SdPoly(x, s, seg), st, new Part { UpMoss = true, Seed = 99 + k * 3 + j, Moss = 0.1 }, 0.07, Cyl(fx, w + 0.1, 0.15));
                }
            }
            var thumb = Pts((pw - 0.1) * dir, 2.6, (pw + 0.55) * dir, 2.45, (pw + 0.85) * dir, 2.15, (pw + 0.6) * dir, 1.9, (pw - 0.1) * dir, 2.0);
            double tx0 = dir > 0 ? pw - 0.2 : -(pw + 1.0), tx1 = dir > 0 ? pw + 1.0 : -(pw - 0.2);
            Solid(new[] { tx0, tx1, 1.8, 2.7 }, (x, s) => SdPoly(x, s, thumb), st, new Part { UpMoss = true, Seed = 110, Moss = 0.1 }, 0.12, null);   // the thumb, up on the leading side
            Cluster(-0.2 * dir, 2.9, 6, 1.5, PI / 2 + 0.2 * dir, 1.4, 22, Crys);    // out of the wrist's gap
            Cluster(0.1 * dir, 1.45, 4, 0.8, -PI / 2 - 0.3 * dir, 1.2, 23, Crys);   // between the knuckles
        }

        // ================================================================== the death's ruins (round 6)

        public static KnightPic RuinsPic() => new(-10.0, 9.6, -3.9, 5.6);

        void Heap(double cx, double cs, double wU, int n, double seed)
        {
            var st = KG;
            var items = new List<(double x, double s, double w, double up, int k)>();
            for (int k = 0; k < n; k++)
            {
                double r = Math.Sqrt(Hash(k, 1, seed)), a = Hash(k, 2, seed) * PI * 2;
                items.Add((cx + Math.Cos(a) * r * wU * 0.5, cs + Math.Sin(a) * r * wU * 0.2, 0.3 + Hash(k, 3, seed) * 0.5 * (1.2 - r), (1 - r) * 1.3, k));
            }
            items.Sort((p, q) => q.s.CompareTo(p.s));
            foreach (var (x, s, w, up, k) in items)
            {
                if (k % 3 == 0)
                {   // a slab of plate
                    double t = (Hash(k, 5, seed) - 0.5) * 1.2, c = Math.Cos(t), sn = Math.Sin(t), hw = w * 1.4, hh = w * 0.45, sc = s + up;
                    var pts = new[] { new[] { -hw, -hh }, new[] { hw, -hh * 0.8 }, new[] { hw * 0.85, hh }, new[] { -hw * 0.9, hh * 0.9 } };
                    for (int q = 0; q < 4; q++) { double a = pts[q][0], b = pts[q][1]; pts[q] = new[] { x + a * c - b * sn, sc + a * sn + b * c }; }
                    Solid(new[] { x - hw - 0.3, x + hw + 0.3, sc - hw - 0.3, sc + hw + 0.3 }, (px, ps) => SdPoly(px, ps, pts), st,
                        new Part { UpMoss = true, Seed = seed + k, Moss = 0.4, Breaks = Hash(k, 6, seed) > 0.5 ? Bs(B(x, sc, w * 0.5, hh * 0.8)) : null }, 0.08, null);
                }
                else Boulder(x, s + up, w, w * 0.55, KG.With(0.12), new Part { Moss = 0.3, Breaks = Hash(k, 6, seed) > 0.6 ? Bs(B(x, s + up, w * 0.5, w * 0.4)) : null }, seed + k);
                if (Hash(k, 7, seed) > 0.7) Cluster(x, s + up + w * 0.5, 3, 0.6, PI / 2 + (Hash(k, 8, seed) - 0.5) * 1.6, 0.9, seed + k, Crys);   // dead crystal standing out of the heap
            }
        }

        /// <summary>The ruins: heaps where the knees and fists were, the helm propped among them, all dark. One group.</summary>
        public void Ruins()
        {
            Dull = 1; MossK = 0.6;
            Group = GRuins;
            Heap(-4.2, 1.6, 4.4, 26, 610); Heap(4.2, 1.6, 4.4, 26, 611);
            Heap(FistL[0], FistL[1] + 0.1, 3.4, 18, 612); Heap(FistR[0], FistR[1] + 0.1, 3.4, 18, 613);
            Heap(-1.4, 0.9, 1.6, 6, 614); Heap(1.6, 0.8, 1.4, 5, 615);
            Helm(0.1, -2.0, 0, 2, 0.1, HelmBreaks(0.1, -2.0, 2));   // the helm, propped among them, its slit dark
            Heap(0.1, 0.55, 3.0, 12, 616);   // stones banked against it
            for (int i = 0; i < 8; i++)
            {
                double x = (Hash(i, 1, 620) - 0.5) * 16, s = -2.6 + Hash(i, 2, 620) * 2.2;
                Crystal(x, s, Hash(i, 3, 620) * PI, 0.3 + Hash(i, 4, 620) * 0.3, 0.07, Crys, new Part());   // shards across the floor
            }
        }
    }
}
