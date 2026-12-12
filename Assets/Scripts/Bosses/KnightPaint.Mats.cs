using System;

namespace Convergence.Bosses
{
    /// <summary>A material: its relief (Surf) and its colour (Shade). The mock's style objects.</summary>
    public abstract class Mat
    {
        public double Chip, Relief = 1, Moss;
        public virtual double Surf(double x, double s, Info c) => 0;

        /// <summary>The relief and its rise over <paramref name="e"/> across and up (the mock's three samples).
        /// Stones answer the smooth part from the noise's own slope and step the breaks' lips as the mock does.</summary>
        public virtual double SurfG(double x, double s, double e, Info c, out double hx, out double hs)
        {
            double h0 = Surf(x, s, c);
            hx = Surf(x + e, s, c) - h0; hs = Surf(x, s + e, c) - h0;
            return h0;
        }
        public abstract C3 Shade(Info info);
    }

    public sealed partial class KnightPainter
    {
        // ------------------------------------------------------------------ the painting state (round 6's S6)

        /// <summary>How dull the crystal is: 0 alive, 0.75 asleep, 1 dead.</summary>
        public double Dull;

        static C3 Grey(C3 c, double k) { double l = (c.r + c.g + c.b) / 3; return C3.Mix(c, new C3(l * 0.52, l * 0.6, l * 0.62), k); }
        void Dim(Info info) { info.GlowK *= 1 - Dull; if (info.GlowK < 0.01) info.HasGlow = false; }

        // ------------------------------------------------------------------ the shared shading pieces

        /// <summary>A crack: the distance (texels) to a wandering isoline of noise.</summary>
        static double CrackD(double x, double s, double seed, double f = 1.6)
        {
            // the mock's central differences over 0.02 units, taken from the noise's own slope
            double v = KN.FbmG(x * f, s * f * 0.8, seed, out double fx, out double fy) - 0.5;
            double gx = fx * f, gy = fy * f * 0.8;
            return Math.Abs(v) / (KN.Hypot(gx, gy) + 1e-4) * G;
        }

        static readonly Ramp CrystalRamp = new("f2fffd", "c4fff6", "86f2e4", "45d0c2", "23a29a", "136e70", "0a4048", "06242c");

        /// <summary>A bed of crystal seen through a break in a shell: small facets each turned its own way, lit from within.</summary>
        static C3 CrystalBed(Info info, bool lit)
        {
            double x = info.X, s = info.S;
            var f = KN.CellAt(x * 3.5, s * 3.5, 77);
            double tx = (KN.Hash(f.i, f.j, 78) - 0.5) * 1.6, ty = (KN.Hash(f.i, f.j, 79) - 0.5) * 1.6;
            var n = KN.Norm(tx, ty, 1);
            double lam = KN.Lam(n[0], n[1], n[2]), edge = KN.Hypot(x * 3.5 - f.cx, s * 3.5 - f.cy);
            info.SetGlow(Teal, 0.18 + (lit ? 0.35 : 0));
            var c = CrystalRamp.At(0.98 - lam * 0.85 - (lit ? 0.15 : 0));
            if (edge > 0.5) c = C3.Mix(c, CrystalRamp[7], 0.6);
            return c;
        }

        C3 Bed6(Info info, bool lit)
        {
            var c = CrystalBed(info, lit && Dull < 0.5);
            if (Dull == 0) return c;
            Dim(info); return Grey(c, Dull);
        }

        static double InBreak(Part p, double x, double s)
        {
            if (p.Breaks == null) return 9;
            double best = 9, wob = (KN.Vn(x * 6, s * 6, 88) - 0.5) * 0.45;
            foreach (var b in p.Breaks)
            {
                double d = KN.Hypot((x - b[0]) / b[2], (s - b[1]) / (b[3] != 0 ? b[3] : b[2])) + wob;
                best = Math.Min(best, d);
            }
            return best;
        }

        // ------------------------------------------------------------------ the stone (HEWN's carving, the Geode's dark stone)

        public class Stone : Mat
        {
            public Ramp StoneR, MossR;
            public C3 Tint;
            public bool HasTint;
            public double Gloss;
            protected readonly KnightPainter K;
            public Stone(KnightPainter k) { K = k; }

            /// <summary>HEWN's split face: broad swells, chisel strokes across.</summary>
            public override double Surf(double x, double s, Info c)
            {
                var p = c.Part; double seed = (p.Seed != 0 ? p.Seed : 1) * 7;
                double h = (KN.Fbm(x * 0.7, s * 0.7, seed) - 0.5) * 0.22;
                double st = KN.Fbm(x * 0.9, s * 0.9, seed + 4);
                if (st > 0.5) h += Math.Sin((x * 0.8 + s) * 48 + KN.Vn(x * 3, s * 3, seed) * 5) * 0.0035 * (st - 0.5) * 4;
                return h + (KN.Vn(x * 30, s * 30, 9) - 0.5) * 0.004;
            }

            /// <summary>HEWN.shade.</summary>
            public override C3 Shade(Info info) => K.ShadeStone(this, info, -info.H * 3.5);

            /// <summary>HEWN's relief with its slope from the noise itself (one pass, not three).</summary>
            protected double SmoothG(double x, double s, Info c, out double gx, out double gs)
            {
                var p = c.Part; double seed = (p.Seed != 0 ? p.Seed : 1) * 7;
                double h = (KN.FbmG(x * 0.7, s * 0.7, seed, out double ax, out double ay) - 0.5) * 0.22;
                gx = ax * 0.7 * 0.22; gs = ay * 0.7 * 0.22;
                double st = KN.FbmG(x * 0.9, s * 0.9, seed + 4, out double sx, out double sy);
                if (st > 0.5)
                {
                    double w = KN.VnG(x * 3, s * 3, seed, out double wx, out double wy);
                    double A = (x * 0.8 + s) * 48 + w * 5, k = 0.0035 * (st - 0.5) * 4, sn = Math.Sin(A), cs = Math.Cos(A);
                    h += sn * k;
                    gx += cs * (38.4 + 15 * wx) * k + sn * 0.014 * 0.9 * sx;
                    gs += cs * (48 + 15 * wy) * k + sn * 0.014 * 0.9 * sy;
                }
                h += (KN.VnG(x * 30, s * 30, 9, out double fx, out double fy) - 0.5) * 0.004;
                gx += fx * 30 * 0.004; gs += fy * 30 * 0.004;
                return h;
            }

            public override double SurfG(double x, double s, double e, Info c, out double hx, out double hs)
            {
                double h = SmoothG(x, s, c, out double gx, out double gs);
                hx = gx * e; hs = gs * e;
                if (c.Part.Breaks != null && HasLip)
                {   // the breaks' step, sampled as the mock samples it
                    double b0 = Lip(InBreak(c.Part, x, s)), b1 = Lip(InBreak(c.Part, x + e, s)), b2 = Lip(InBreak(c.Part, x, s + e));
                    h += b0; hx += b1 - b0; hs += b2 - b0;
                }
                return h;
            }

            /// <summary>Does this stone sink its breaks and raise a lip round them (round 4 on)?</summary>
            protected virtual bool HasLip => false;
            protected static double Lip(double b) => b < 1 ? -0.1 : b < 1.2 ? 0.035 : 0;
        }

        /// <summary>The stone's light, colour mottling, grooves darkening.</summary>
        static C3 StoneTone(Stone st, Info info, double k = 0)
        {
            double x = info.X, s = info.S, lam = info.Lam, v = info.Val + k + (KN.Fbm(x * 0.9, s * 0.9, 5) - 0.5) * 0.18;
            if (info.Groove != 0) v += info.Groove;
            var c = st.StoneR.At(v);
            double tint = KN.Fbm(x * 0.35 + 3, s * 0.35, 8);
            if (st.HasTint) c = C3.Mix(c, st.Tint, KN.Clamp((tint - 0.55) * 1.6, 0, 0.35));
            if (lam > 0.86 && st.Gloss != 0) c = C3.Mix(c, new C3(255, 255, 245), (lam - 0.86) * st.Gloss);
            return c;
        }

        /// <summary>The moss mask and its rise over e across and up (the mock samples it three times; the noise's
        /// slope gives the same, the texel's own hit read for all three as the mock reads it).</summary>
        static double MossMaskG(Stone st, Info info, double x, double s, double e, out double mx, out double ms)
        {
            var hit = info.Hit; var part = info.Part;
            double amt = st.Moss * part.Moss, clump = KN.FbmG(x * 1.5, s * 1.5, 21, out double cx, out double cy); cx *= 1.5; cy *= 1.5;
            double m = -1, gx = 0, gy = 0;
            if (info.Face == 1) { m = clump * 1.25 - 0.78 + amt * 0.26 + KN.Clamp(0.35 - hit.Db, 0, 0.35) * 0.7; gx = cx * 1.25; gy = cy * 1.25; }
            else
            {
                double fromTop = part.B != null && part.B.D > 0 ? hit.Dt : 9, drip = KN.VnG(x * 5, 0, 23, out double dx, out _); dx *= 5;
                if (fromTop < 0.3 + drip * 0.5 * amt) { m = clump * 1.1 - fromTop * (2.2 - drip) + amt * 0.2 - 0.36; gx = cx * 1.1 + fromTop * dx; gy = cy * 1.1; }
                if (part.UpMoss && info.N1 > 0.35)
                {
                    double u = clump * 1.25 - 1.0 + amt * 0.3 + (info.N1 - 0.35) * 1.4;
                    if (u > m) { m = u; gx = cx * 1.25; gy = cy * 1.25; }
                }
            }
            double fine = KN.VnG(x * 9, s * 9, 22, out double nx, out double ny);
            mx = (gx + nx * 9 * 0.12) * e; ms = (gy + ny * 9 * 0.12) * e;
            return m + (fine - 0.5) * 0.12;
        }

        static double MossMask(Stone st, Info info, double x, double s)
        {
            var hit = info.Hit; var part = info.Part;
            double amt = st.Moss * part.Moss, clump = KN.Fbm(x * 1.5, s * 1.5, 21), m = -1;
            if (info.Face == 1) m = clump * 1.25 - 0.78 + amt * 0.26 + KN.Clamp(0.35 - hit.Db, 0, 0.35) * 0.7;
            else
            {
                double fromTop = part.B != null && part.B.D > 0 ? hit.Dt : 9, drip = KN.Vn(x * 5, 0, 23);
                if (fromTop < 0.3 + drip * 0.5 * amt) m = clump * 1.1 - fromTop * (2.2 - drip) + amt * 0.2 - 0.36;
                if (part.UpMoss && info.N1 > 0.35) m = Math.Max(m, clump * 1.25 - 1.0 + amt * 0.3 + (info.N1 - 0.35) * 1.4);
            }
            return m + (KN.Vn(x * 9, s * 9, 22) - 0.5) * 0.12;
        }

        static C3 MossOn(Stone st, Info info, C3 c)
        {
            double amt = st.Moss * info.Part.Moss; if (amt <= 0) return c;
            double e = 1.2 / G, x = info.X, s = info.S, m = MossMaskG(st, info, x, s, e, out double mx, out double ms); if (m <= 0.08) return c;
            double k = 5.5;
            var n = KN.Norm(info.N0 - mx / e / G * k * G * 0.02, info.N1 - ms / e / G * k * G * 0.02, info.N2);
            double lam = KN.Lam(n[0], n[1], n[2]), fine = KN.Vn(x * 24, s * 24, 24);
            double v = 0.95 - lam * 0.85 + (fine - 0.5) * 0.22 + (m < 0.16 ? 0.2 : 0);
            return st.MossR.At(v);
        }

        static readonly C3 Red = C3.Hex("d8453a"), RedD = C3.Hex("4a1410"), RedHi = new(255, 214, 200), LimeHi = new(244, 255, 200);

        /// <summary>The shading every stone shares: stone, grooves, a few dark cracks, the palm's mark, the moss.</summary>
        C3 ShadeStone(Stone st, Info info, double grooveK)
        {
            var p = info.Part; double x = info.X, s = info.S;
            info.Groove = KN.Clamp(grooveK, 0, 0.55) + KN.Clamp(-info.CarveH * 1.6, 0, 0.25);
            var c = StoneTone(st, info);
            double mask = KN.Fbm(x * 0.45 + 7, s * 0.45, 61);
            bool litBelow = p.Lit && s < p.LitTop;
            if (mask > 0.64 || litBelow)
            {
                double d = CrackD(x, s * 0.3, 62 + p.Seed, 1.3);
                if (litBelow && mask > 0.5) { var l = LitLine(info, d, 1.3); if (l.HasValue) return l.Value; }
                else if (d < 1.0 && mask > 0.64) c = C3.Mix(c, st.StoneR[st.StoneR.Length - 1], 0.85);
            }
            if (p.Mark != null && info.Face == 1)
            {
                double dx = x - p.Mark[0], ds = s - p.Mark[1];
                double d = p.MarkRed ? Math.Abs(Math.Max(Math.Abs(dx), Math.Abs(ds)) - 0.36) : Math.Abs(KN.Hypot(dx, ds) - 0.42);
                if (d < 0.07) { info.SetGlow(p.MarkRed ? Red : Lime, 0.45); return d < 0.03 ? (p.MarkRed ? RedHi : LimeHi) : (p.MarkRed ? Red : Lime); }
                if (d < 0.11) return p.MarkRed ? RedD : LimeD;
            }
            return MossOn(st, info, c);
        }

        static C3? LitLine(Info info, double d, double w = 1.4)
        {
            if (d < w) { info.SetGlow(Teal, 0.55); return d < w * 0.45 ? TealHi : Teal; }
            if (d < w * 4) info.SetGlow(Teal, 0.32 * (1 - d / (w * 4)));
            return null;
        }

        /// <summary>KG_DARK (round 4's crystalStone over the Geode's stone): breaks open onto crystal, a lip round each, the visor slit.</summary>
        public class CrystalStone : Stone
        {
            public CrystalStone(KnightPainter k) : base(k) { }
            protected override bool HasLip => true;
            public override double Surf(double x, double s, Info c)
            {
                double h = base.Surf(x, s, c), b = InBreak(c.Part, x, s);
                if (b < 1) h -= 0.1; else if (b < 1.2) h += 0.035;
                return h;
            }
            public override C3 Shade(Info info)
            {
                var p = info.Part; double b = InBreak(p, info.X, info.S);
                if (b < 1) return CrystalBed(info, p.Lit);
                if (b < 1.2) { info.Val -= 0.14; if (p.Lit) info.SetGlow(Teal, 0.2); }
                if (p.Slit != null) { double e = p.Slit(info.X, info.S); if (e != 0) { if (p.SlitLit) { info.SetGlow(Teal, 0.6); return e > 0.6 ? TealHi : Teal; } info.Val += 0.4; } }
                return K.ShadeStone(this, info, -info.H * 3.5);
            }
        }

        /// <summary>KG6 (round 6): KG_DARK with the dulling, the wear's cracks (dark, or leaking teal), the mend's seams,
        /// fresh plate, and the sleeper's moss over the fronts.</summary>
        public sealed class Kg6 : Stone
        {
            public Kg6(KnightPainter k) : base(k) { }
            public Kg6 With(double chip) { var o = (Kg6)MemberwiseClone(); o.Chip = chip; return o; }
            protected override bool HasLip => true;
            public override double Surf(double x, double s, Info c)
            {
                double h = base.Surf(x, s, c), b = InBreak(c.Part, x, s);
                if (b < 1) h -= 0.1; else if (b < 1.2) h += 0.035;
                return h;
            }
            public override C3 Shade(Info info)
            {
                var p = info.Part; double b = InBreak(p, info.X, info.S);
                if (b < 1) return K.Bed6(info, p.Lit);
                if (b < 1.2) { info.Val -= 0.14; if (p.Lit && K.Dull == 0) info.SetGlow(Teal, 0.2); }
                if (p.Slit != null) { double e = p.Slit(info.X, info.S); if (e != 0) { if (p.SlitLit) { info.SetGlow(Teal, 0.6); return e > 0.6 ? TealHi : Teal; } info.Val += 0.4; } }
                if (p.Cracks != null && info.Face == 0)
                {
                    double d = p.Cracks(info.X, info.S) * G;
                    if (d < 1.7)
                    {
                        if (p.Leak != 0 && K.Dull == 0 && d < 0.8) { info.SetGlow(Teal, 0.3 * p.Leak); return C3.Mix(ShellStone[7], Teal, p.Leak); }
                        return ShellStone[7];
                    }
                    if (d < 3) info.Val += 0.07;
                }
                if (p.Scars != null && info.Face == 0)
                {
                    double d = p.Scars(info.X, info.S) * G;
                    if (d < 1.6) return d < 0.7 ? ShellStone[1] : ShellStone[3];
                    if (d < 2.6) info.Val += 0.12;
                }
                if (p.Fresh) info.Val -= 0.28;
                if (p.Over != 0 && info.Face == 0)
                {
                    double m = KN.Fbm(info.X * 1.4, info.S * 1.4, 27) * 1.25 - 1.0 + p.Over * 0.3 + (KN.Vn(info.X * 9, info.S * 9, 22) - 0.5) * 0.14;
                    if (m > 0.08)
                    {
                        double fine = KN.Vn(info.X * 24, info.S * 24, 24);
                        return MossR.At(0.98 - info.Lam * 0.8 + (fine - 0.5) * 0.25 + (m < 0.15 ? 0.22 : 0) - KN.Clamp(m - 0.15, 0, 0.3) * 0.5);
                    }
                }
                return K.ShadeStone(this, info, -info.H * 3.5);
            }
        }

        /// <summary>The bare foot under the plate: darker, rougher, no moss, the vein in it.</summary>
        public sealed class Core : CrystalStone
        {
            public Core(KnightPainter k) : base(k) { }
            public override double SurfG(double x, double s, double e, Info c, out double hx, out double hs)
            {
                double h0 = Surf(x, s, c);
                hx = Surf(x + e, s, c) - h0; hs = Surf(x, s + e, c) - h0;
                return h0;
            }
            public override double Surf(double x, double s, Info c)
            {
                int v = c.Part.Vein != null ? c.Part.Vein(x, s) : 0;
                var f = KN.CellAt(x * 2.4, s * 2.4, 551);
                double tx = (KN.Hash(f.i, f.j, 552) - 0.5) * 0.16, ts = (KN.Hash(f.i, f.j, 553) - 0.5) * 0.16;
                return (x * 2.4 - f.cx) * tx + (s * 2.4 - f.cy) * ts + (KN.Fbm(x * 1.5, s * 1.5, 554) - 0.5) * 0.1 + (KN.Vn(x * 20, s * 20, 555) - 0.5) * 0.01 + (v == 1 || v == 3 ? 0.025 : v == 2 ? 0.012 : 0);
            }
            public override C3 Shade(Info info)
            {
                var p = info.Part; int v = p.Vein != null ? p.Vein(info.X, info.S) : 0;
                if (v == 3) { info.SetGlow(Teal, p.Lit ? 0.4 : 0.2); return p.Lit ? TealHi : C3.Mix(TealHi, Teal, 0.5); }
                if (v == 2) { info.SetGlow(Teal, 0.2); return C3.Mix(new C3(236, 248, 244), CrystalRamp[3], 0.3 - info.Lam * 0.2); }
                if (v == 1) { var c = CrystalBed(info, p.Lit); info.GlowK *= 0.45; return c; }
                if (v == 4) info.Val += 0.22;
                info.Val += 0.04;
                return base.Shade(info);
            }
        }

        /// <summary>A plate that has lost some of itself (cut > 0 removes), or is growing back (lit lip); cracks across it.</summary>
        public class Plate : CrystalStone
        {
            public Plate(KnightPainter k) : base(k) { }
            public override C3 Shade(Info info)
            {
                var p = info.Part;
                if (p.Cut != null)
                {
                    double e = -p.Cut(info.X, info.S);
                    if (e < 0.05) { if (p.LipLit) { info.SetGlow(Teal, 0.5); return e < 0.022 ? TealHi : Teal; } info.Val += 0.3 * (1 - e / 0.05); }
                }
                if (p.Cracks != null && info.Face == 0)
                {
                    double d = p.Cracks(info.X, info.S) * G;
                    if (d < 1.3) { if (p.Lit && d < 0.6) { info.SetGlow(Teal, 0.35); return Teal; } return ShellStone[7]; }
                    if (d < 3) info.Val += 0.08;
                }
                return base.Shade(info);
            }
        }

        /// <summary>New plate: paler and clean, no moss, no chips.</summary>
        public sealed class FreshPlate : Plate
        {
            public FreshPlate(KnightPainter k) : base(k) { }
            public override C3 Shade(Info info) { info.Val -= 0.1; return base.Shade(info); }
        }

        /// <summary>CRYSTAL, greyed and dimmed as the painter's dullness says (CRYS6).</summary>
        public sealed class CrystalMat : Mat
        {
            readonly KnightPainter K;
            public CrystalMat(KnightPainter k) { K = k; Chip = 0; Relief = 0; Moss = 0; }
            public override C3 Shade(Info info)
            {
                var h = info.Hit; double lit = info.Part.Lit ? 1 : 0;
                double v = 0.78 - info.Lam * 0.9 - lit * 0.18 + (h.Tip ? -0.06 : 0) + (h.Side > 0 ? 0.12 : 0);
                var c = CrystalRamp.At(v);
                if (h.De < 0.025) c = C3.Mix(c, new C3(240, 255, 252), 0.6);
                if (h.HasA && Math.Abs(h.B) < 0.08 && !h.Tip) c = C3.Mix(c, CrystalRamp[1], 0.5);
                info.SetGlow(Teal, 0.12 + lit * 0.3);
                if (K.Dull == 0) return c;
                K.Dim(info); return Grey(c, K.Dull);
            }
        }

        public sealed class Bronze : Mat
        {
            static readonly Ramp R = new("ead39c", "c9a35e", "a07a3e", "775628", "51391a", "2e200f", "1a1209");
            static readonly Ramp Patina = new("bfe8cf", "7fc4a6", "4f9a80", "2f6a58", "1a4036");
            public Bronze() { Chip = 0; Relief = 1; Moss = 0; }
            public override double Surf(double x, double s, Info c) => (KN.Vn(x * 7, s * 7, 31) - 0.5) * 0.008;
            public override C3 Shade(Info info)
            {
                double groove = KN.Clamp(-info.CarveH * 6, 0, 1), v = 0.9 - info.Lam * 1.0 + groove * 0.3;
                var c = R.At(v);
                double sp = Math.Pow(Math.Max(0, info.N0 * -0.35 + info.N1 * 0.5 + info.N2 * 0.8), 30);
                if (sp > 0.08) c = C3.Mix(c, new C3(255, 246, 214), Math.Min(0.6, sp));
                double pat = KN.Fbm(info.X * 2.5, info.S * 2.5, 33);
                if (groove > 0.15 || pat > 0.68) c = C3.Mix(c, Patina.At(0.9 - info.Lam * 0.7), KN.Clamp(groove * 1.4 + (pat - 0.68) * 3, 0, 0.85));
                return c;
            }
        }

        /// <summary>The sleeper's vines (ROOT's relief, a green ramp).</summary>
        public sealed class Vine : Mat
        {
            static readonly Ramp R = new("a9c46a", "7f9c45", "5c7a30", "405a21", "2a3d15", "18250c");
            public Vine() { Chip = 0; Relief = 1; Moss = 0; }
            public override double Surf(double x, double s, Info c) { var h = c.Hit; return Math.Sin(h.Along * 9 + h.Across * 2.2) * 0.012 + (KN.Vn(x * 9, s * 9, 35) - 0.5) * 0.02; }
            public override C3 Shade(Info info) => R.At(0.9 - info.Lam * 0.85 + (KN.Fbm(info.X * 3, info.S * 3, 39) - 0.5) * 0.25);
        }

        // ------------------------------------------------------------------ this picture's materials

        static readonly Ramp ShellStone = new("a39e98", "84807b", "66625e", "4c4946", "373533", "262423", "171615", "0d0c0c");
        static readonly Ramp HewnMoss = new("98b85a", "6f923c", "4f722b", "37531f", "243915", "15230c");
        static readonly C3 ShellTint = C3.Hex("5a4d44");

        /// <summary>KG6: the round-6 stone. Its moss is the picture's (set by <see cref="MossK"/>).</summary>
        public Kg6 KG;
        /// <summary>ST5 (KG_DARK) and its plate, bare core and fresh plate: the standing legs (round 5).</summary>
        public CrystalStone ST5;
        public Plate PlateM;
        public FreshPlate Fresh;
        public Core CoreM;
        public CrystalMat Crys;
        public Bronze BronzeM;
        public Vine VineM;

        T Dark<T>(T st, double chip, double moss) where T : Stone
        {
            st.StoneR = ShellStone; st.MossR = HewnMoss; st.Tint = ShellTint; st.HasTint = true; st.Gloss = 0.6; st.Relief = 1; st.Chip = chip; st.Moss = moss;
            return st;
        }

        void MakeMats()
        {
            KG = Dark(new Kg6(this), 0.02, 1.0);
            ST5 = Dark(new CrystalStone(this), 0.02, 1.0);
            PlateM = Dark(new Plate(this), 0.02, 1.0);
            Fresh = Dark(new FreshPlate(this), 0.01, 0);
            CoreM = Dark(new Core(this), 0.06, 0);
            Crys = new CrystalMat(this);
            BronzeM = new Bronze();
            VineM = new Vine();
        }

        /// <summary>The moss on KG6, as round 6's <c>set(dull, moss, wear)</c> scales it (HEWN.moss is 1).</summary>
        public double MossK { set => KG.Moss = value; }
    }
}
