using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Biomes;

namespace Convergence.Hazards
{
    /// <summary>How a stone column is dressed, rolled per column. Append only.</summary>
    public enum ColumnLook { Restyle, Elysium }

    /// <summary>
    /// The pillars after Hades (the user's picks, round dress2 2026-12-19, mock
    /// https://claude.ai/artifact/QF6RtjfbpUe3p8cLkkhjiH): the round drum and footprint KEPT -
    /// that is what sets ours apart - drawn with Hades' light: a hard edge between the lit and the
    /// shadowed side (four flat tones, not a ramp), a cool rim light on the shadowed edge, ink
    /// strokes in the shadow, the cap's shadow cast down the shaft, an ink line where each part
    /// meets the next, and a heavy stepped base. Each column rolls one of two looks in its place's
    /// own stone:
    /// - RESTYLE: the place's dark stone, a gold key band under the cap and a gold neck ring;
    /// - ELYSIUM: the place's pale stone, deep flutes, a gold neck ring.
    /// A tall one may roll FIRE (a bronze bowl on the cap, the flame a separate animated sprite,
    /// a Glow round its foot); a broken one has a fallen drum beside it; a cracked (breakable) one
    /// is lighter, as the cracked walls are, and its fissures glow like embers. A column may also
    /// roll a RING of paving round its foot, drawn at the floor's density.
    /// </summary>
    static partial class ColumnArt
    {
        /// <summary>Four flat tones dark to light, the top's three, the cool rim light.</summary>
        struct Stone4 { public Color D, S, M, L, Top, TopL, TopR, Rim; public bool Pale; }

        static Color C(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);

        static readonly Color Ink = C(18, 13, 22);
        static readonly Color GoldL = C(255, 226, 150), GoldM = C(222, 176, 86), GoldD = C(146, 100, 42), GoldUnder = C(90, 60, 26);
        static readonly Color Ember = C(255, 150, 60), EmberLip = C(255, 200, 120);
        static readonly Color[] Bronze = { C(70, 44, 24), C(128, 84, 38), C(186, 128, 56), C(236, 184, 98) };

        static Stone4 St(Color d, Color s, Color m, Color l, Color top, Color topL, Color topR, Color rim, bool pale = false) =>
            new() { D = d, S = s, M = m, L = l, Top = top, TopL = topL, TopR = topR, Rim = rim, Pale = pale };

        static readonly Stone4 Slate = St(C(27, 23, 36), C(46, 41, 58), C(76, 70, 88), C(116, 108, 120),
                                         C(104, 97, 110), C(136, 128, 138), C(80, 74, 90), C(112, 146, 196));
        static readonly Stone4 MarbleStone = St(C(74, 70, 86), C(112, 108, 116), C(166, 160, 150), C(212, 204, 186),
                                               C(214, 208, 194), C(232, 226, 212), C(184, 178, 168), C(156, 200, 240), true);
        static readonly Stone4 SkySlate = St(C(42, 44, 60), C(70, 74, 94), C(108, 114, 132), C(150, 156, 170),
                                            C(140, 146, 160), C(176, 182, 194), C(118, 124, 140), C(170, 210, 250));
        static readonly Stone4 SaltPink = St(C(98, 80, 94), C(140, 118, 130), C(184, 160, 166), C(222, 200, 200),
                                            C(232, 214, 212), C(246, 234, 230), C(204, 186, 188), C(200, 220, 255), true);
        static readonly Stone4 SaltWhite = St(C(112, 108, 124), C(160, 156, 166), C(208, 204, 204), C(240, 236, 232),
                                             C(246, 244, 240), C(255, 254, 250), C(222, 218, 214), C(196, 220, 255), true);

        // The caves: dark violet rock rimmed in the crystals' teal, and a pale limestone like a stalagmite's.
        static readonly Stone4 CaveRock = St(C(22, 20, 28), C(40, 37, 48), C(66, 62, 76), C(98, 94, 108),
                                            C(90, 86, 100), C(118, 114, 128), C(68, 64, 78), C(110, 230, 214));
        static readonly Stone4 CaveLime = St(C(68, 64, 70), C(106, 102, 104), C(148, 144, 138), C(188, 182, 170),
                                            C(184, 178, 168), C(204, 198, 188), C(158, 152, 146), C(130, 232, 220), true);
        // The peaks: dark granite and a pale grey stone, SNOW on every top, an ice-blue rim.
        static readonly Stone4 PeakGranite = St(C(30, 32, 42), C(50, 54, 68), C(82, 88, 106), C(122, 128, 146),
                                               C(214, 224, 240), C(238, 244, 252), C(176, 190, 214), C(190, 226, 255));
        static readonly Stone4 PeakPale = St(C(78, 86, 106), C(118, 126, 144), C(164, 172, 188), C(204, 210, 222),
                                            C(222, 230, 244), C(244, 248, 254), C(184, 196, 220), C(196, 230, 255), true);

        /// <summary>The place's two stones: (dark - Restyle, pale - Elysium).</summary>
        static (Stone4 dark, Stone4 pale) StonesOf(BiomeKind place) => place switch
        {
            BiomeKind.SkyRuin => (SkySlate, MarbleStone),
            BiomeKind.SaltFlats => (SaltPink, SaltWhite),
            BiomeKind.Caves => (CaveRock, CaveLime),
            BiomeKind.SnowyPeaks => (PeakGranite, PeakPale),
            _ => (Slate, MarbleStone),
        };

        /// <summary>Cracked is LIGHTER and warmer - the cracked walls' rule; pale stone only a touch.</summary>
        static Stone4 Lighter(Stone4 s)
        {
            Color F(Color c) => s.Pale ? new Color(Mathf.Min(1f, c.r * 1.06f + 0.016f), Mathf.Min(1f, c.g * 1.05f + 0.012f), Mathf.Min(1f, c.b * 1.02f), 1f)
                                       : new Color(Mathf.Min(1f, c.r * 1.25f + 0.075f), Mathf.Min(1f, c.g * 1.24f + 0.068f), Mathf.Min(1f, c.b * 1.2f + 0.06f), 1f);
            return new Stone4 { D = F(s.D), S = F(s.S), M = F(s.M), L = F(s.L), Top = F(s.Top), TopL = F(s.TopL), TopR = F(s.TopR), Rim = s.Rim, Pale = s.Pale };
        }

        static Stone4 StoneFor(ColumnLook look, bool cracked)
        {
            var (dark, pale) = StonesOf(Biome.Current);
            var s = look == ColumnLook.Elysium ? pale : dark;
            return cracked ? Lighter(s) : s;
        }

        // ---- proportions shared by the drawing and the flame's placement (texels) ----

        static float PlinthTop(float R) => Mathf.Max(6f, R * 0.13f);
        static float TorusTop(float R) => PlinthTop(R) + Mathf.Max(7f, R * 0.15f);
        static float BowlHeight(float R) => Mathf.Max(6f, R * 0.22f);
        static float BowlRadius(float R) => R * 0.46f;
        /// <summary>Where the bowl's mouth sits on a tall column of drawn height H (texels).</summary>
        static float BowlMouth(float R, float H) => H + R * Squash * 0.2f + BowlHeight(R) * 1.6f;

        /// <summary>The flame's foot above the column's footprint, in world units.</summary>
        public static float FlameBase(ColumnSize size, bool cracked)
        {
            float R = Column.RadiusFor(size) * Ppu;
            return BowlMouth(R, HeightOf(ColumnStyle.Tall, size, cracked) * Ppu) / Ppu;
        }

        static void HadesTall(Grid g, float R, float H, ColumnLook look, bool cracked, bool fire, System.Random rng)
        {
            var st = StoneFor(look, cracked);
            float b1 = PlinthTop(R), b2 = TorusTop(R);
            float shaftR = R * 0.74f, capH = Mathf.Max(10f, R * 0.24f), neck = H - capH;
            float cast = Mathf.Max(8f, R * 0.4f);
            bool restyle = look == ColumnLook.Restyle;

            g.StoneDrum(R * 1.04f, 0f, b1, st, hatch: false);                      // the plinth
            g.StoneTorus(R * 0.92f, b1, b2, st);                                     // the torus moulding
            if (restyle)
            {
                float kh = Mathf.Max(7f, R * 0.16f);
                g.StoneDrum(shaftR, b2, neck, st, keyLo: neck - kh - 4f, keyHi: neck - 4f, cast: cast,
                            seams: new[] { b2 + (neck - b2) / 2.4f });
            }
            else
                g.StoneDrum(shaftR, b2, neck, st, flutes: R > 40f ? 5 : 4, cast: cast,
                            seams: new[] { b2 + (neck - b2) / 3f, b2 + (neck - b2) * 2f / 3f });
            g.Underline(shaftR, b2, 1);
            g.StoneDrum(shaftR * 1.06f, neck, neck + 3f, st, gold: true, hatch: false);   // the gold neck ring
            neck += 3f;
            g.StoneTorus(shaftR * 1.12f, neck, neck + capH * 0.45f, st);            // the echinus
            g.StoneDrum(R * 0.98f, neck + capH * 0.45f, H, st, hatch: false);       // the abacus
            g.Underline(R * 0.98f, neck + capH * 0.45f, 2);
            g.Underline(shaftR * 1.12f, neck, 2);
            if (fire) g.Bowl(R, H + R * Squash * 0.2f);
            if (cracked)
            {
                g.ChipTop(R * 0.55f, R * 0.3f, rng);
                g.ChipSide(neck * 0.55f, R * 0.17f, -1, rng);
                g.StoneRubble(rng, R, st, 4);
            }
            g.Outline(restyle ? 3 : 2);
            if (cracked)
                g.Fissures(rng, 3, (int)(-shaftR * 0.7f), (int)(shaftR * 0.6f), (int)neck, (int)b2, EmberLip, Ember);
        }

        static void HadesBroken(Grid g, float R, float H, ColumnLook look, bool cracked, System.Random rng)
        {
            var st = StoneFor(look, cracked);
            float b1 = PlinthTop(R), b2 = TorusTop(R), shaftR = R * 0.74f;
            int side = rng.NextDouble() < 0.5 ? -1 : 1;

            // The break: a slant across the shaft plus a ragged walk, steeper and rougher cracked.
            int n = (int)shaftR + 2;
            var noise = new float[2 * n + 1];
            float v = 0f;
            for (int i = 0; i < noise.Length; i++)
            {
                v = Mathf.Clamp(v + Range(rng, -1.6f, 1.6f), -3f, 3f);
                noise[i] = v * (cracked ? 2f : 1f);
            }
            float slope = shaftR * (cracked ? 0.55f : 0.32f) * side;
            float Jag(float u) => slope * u + noise[Mathf.Clamp(Mathf.RoundToInt(u * shaftR) + n, 0, noise.Length - 1)];

            // The drum that fell, beside the foot on the side the break leans away from.
            g.FallenDrum(-side * R * 1.2f, -R * Squash * 0.35f, shaftR * 0.56f, R * 0.6f, st,
                         look == ColumnLook.Elysium ? 4 : 0);
            g.StoneDrum(R * 1.04f, 0f, b1, st, hatch: false);
            g.StoneTorus(R * 0.92f, b1, b2, st);
            g.StoneDrum(shaftR, b2, H, st, flutes: look == ColumnLook.Elysium ? (R > 40f ? 5 : 4) : 0,
                        seams: new[] { b2 + (H - b2) * 0.5f }, jag: Jag, fracture: rng);
            g.Underline(shaftR, b2, 1);
            if (cracked) g.ChipSide(b2 + (H - b2) * 0.45f, R * 0.18f, -side, rng);
            g.StoneRubble(rng, R, st, cracked ? 5 : 3);
            g.Outline(look == ColumnLook.Restyle ? 3 : 2);
            if (cracked)
                g.Fissures(rng, 3, (int)(-shaftR * 0.7f), (int)(shaftR * 0.6f), (int)(H - Mathf.Abs(slope)), (int)b2, EmberLip, Ember);
        }

        // ---- the flame: its own frames, so it moves ----

        public const int FlameFrames = 4;
        static readonly Dictionary<int, Sprite[]> _flames = new();

        /// <summary>The fire in a tall column's bowl, <see cref="FlameFrames"/> frames, pivoted at the
        /// bowl's mouth. Tongues lean and stretch frame to frame - Fire's explosive character, kept small.</summary>
        public static Sprite[] Flame(ColumnSize size)
        {
            int key = (int)size;
            if (_flames.TryGetValue(key, out var f) && f != null && f[0] != null) return f;
            float br = BowlRadius(Column.RadiusFor(size) * Ppu);
            f = new Sprite[FlameFrames];
            for (int i = 0; i < FlameFrames; i++) f[i] = FlameFrame(br, i);
            return _flames[key] = f;
        }

        static Sprite FlameFrame(float br, int frame)
        {
            var g = new Grid();
            // (offset across the bowl, height, width) per tongue - the tall middle one drawn last
            var tongues = new[] { (-0.45f, 0.75f, 0.42f), (0.42f, 0.9f, 0.4f), (-0.15f, 0.6f, 0.3f), (0.25f, 0.55f, 0.28f), (0f, 1.25f, 0.55f) };
            for (int t = 0; t < tongues.Length; t++)
            {
                var (ox, hk, wk) = tongues[t];
                float wave = Mathf.Sin(frame * Mathf.PI * 0.5f + t * 1.7f);
                float cx = ox * br, hgt = br * hk * 1.15f * (1f + 0.14f * wave), w = br * wk;
                for (int ty = -2; ty < Mathf.CeilToInt(hgt); ty++)
                {
                    float fy = ty / hgt;
                    float half = w * Mathf.Sin(Mathf.PI * Mathf.Clamp01((fy + 0.15f) / 1.15f)) * Mathf.Pow(Mathf.Max(0f, 1f - fy), 0.4f);
                    float lean = Mathf.Sin(fy * 2.4f + frame * Mathf.PI * 0.5f + t) * w * 0.35f;
                    for (int tx = Mathf.FloorToInt(cx + lean - half); tx <= Mathf.CeilToInt(cx + lean + half); tx++)
                    {
                        float d = Mathf.Abs(tx + 0.5f - cx - lean) / Mathf.Max(0.5f, half);
                        if (d > 1f) continue;
                        Color c = d < 0.35f && fy < 0.45f ? C(255, 248, 214) : d < 0.7f && fy < 0.7f ? C(255, 204, 80)
                                : fy < 0.88f ? C(244, 118, 34) : C(176, 52, 22);
                        g.Set(tx, ty, c);
                    }
                }
            }
            return g.ToSprite();
        }

        // ---- the paving ring round a column's foot, at the floor's density ----

        public const float RingPpu = 37.5f;
        static readonly Dictionary<int, Sprite> _rings = new();

        public static Sprite Ring(ColumnSize size, int variant)
        {
            var place = Biome.Current;
            int key = (int)size | (variant & 3) << 2 | (int)place << 4;
            if (_rings.TryGetValue(key, out var s) && s != null) return s;
            var st = StonesOf(place).dark;
            float R = Column.RadiusFor(size) * RingPpu;
            float rin = R * (size == ColumnSize.Small ? 1.15f : size == ColumnSize.Medium ? 1.1f : 1.08f);
            float rout = R * (size == ColumnSize.Small ? 1.7f : size == ColumnSize.Medium ? 1.6f : 1.5f);
            int courses = size == ColumnSize.Large ? 2 : 1;
            var rng = new System.Random(key * 7919 + 17);
            var tones = new[] { st.M, Color.Lerp(st.M, st.L, 0.4f), Color.Lerp(st.M, st.S, 0.25f), Color.Lerp(st.M, st.L, 0.2f) };
            Color joint = st.S;
            Color lit = st.L;
            var tone = new Dictionary<int, Color>();
            var g = new Grid();
            int n = Mathf.CeilToInt(rout) + 1;
            for (int y = -Mathf.CeilToInt(n * Squash) - 1; y <= Mathf.CeilToInt(n * Squash) + 1; y++)
            for (int x = -n; x <= n; x++)
            {
                float dx = x + 0.5f, dy = y + 0.5f;
                float r = Mathf.Sqrt(dx * dx + (dy / Squash) * (dy / Squash));
                if (r < rin || r > rout) continue;
                float f = (r - rin) / (rout - rin);
                int course = Mathf.Min(courses - 1, (int)(f * courses));
                float a = (Mathf.Atan2(dy / Squash, dx) + Mathf.PI) / (2f * Mathf.PI);
                int segs = 14 + course * 6;
                float pos = a * segs + course * 0.5f;
                int stone = (int)pos % segs;
                float fc = f * courses - course;
                float arc = (pos - Mathf.Floor(pos)) * 2f * Mathf.PI * r / segs;
                bool isJoint = fc < 0.07f || r > rout - 1.2f || arc < 1f;
                int k = course * 64 + stone;
                if (!tone.ContainsKey(k)) tone[k] = tones[rng.Next(tones.Length)];
                Color c = isJoint ? joint : fc < 0.2f && dy < 0f ? lit : tone[k];
                if (!isJoint && rout - r < 2.2f) c = r > rout - 1.2f ? GoldD : GoldM;     // a bronze rim
                g.Set(x, y, c);
            }
            return _rings[key] = g.ToSprite(RingPpu);
        }

        sealed partial class Grid
        {
            public void Set(int x, int y, Color c) => Put(x, y, c);

            static int Band(float u, int shift, out int raw)
            {
                float n = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                float l = -0.85f * u + 0.5f * n;
                raw = l > 0.66f ? 3 : l > 0.30f ? 2 : l > -0.12f ? 1 : 0;
                return Mathf.Clamp(raw + shift, 0, 3);
            }

            static Color Tone4(in Stone4 st, int k) => k switch { 0 => st.D, 1 => st.S, 2 => st.M, _ => st.L };
            static int Mod(int a, int m) => ((a % m) + m) % m;

            /// <summary>
            /// An upright drum y0..y1, Hades-lit: four flat tones split by a hard terminator, a cool rim
            /// on the shadowed edge, ink strokes in the shadow. keyLo/keyHi put a gold key (meander)
            /// band round it, following the curve; gold paints the whole face gold; cast darkens the
            /// rows under the part above (its overhang's shadow).
            /// </summary>
            public void StoneDrum(float r, float y0, float y1, in Stone4 st, int flutes = 0, float keyLo = float.NaN, float keyHi = float.NaN,
                                  bool gold = false, bool hatch = true, float cast = 0f, float[] seams = null,
                                  System.Func<float, float> jag = null, System.Random fracture = null)
            {
                int n = Mathf.CeilToInt(r);
                bool key = !float.IsNaN(keyLo);
                for (int tx = -n; tx < n; tx++)
                {
                    float u = (tx + 0.5f) / r;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float dy = r * Squash * Mathf.Sqrt(1f - u * u);
                    float top = y1 + (jag != null ? jag(u) : 0f);
                    int bottom = Mathf.FloorToInt(y0 - dy);
                    for (int ty = bottom; ty < Mathf.CeilToInt(top - dy); ty++)
                    {
                        int shift = 0;
                        if (flutes > 0 && Mathf.Abs(u) < 0.9f && Mod(tx, flutes) == 0) shift--;
                        if (cast > 0f && ty + dy > top - cast - 2f * (1f - Mathf.Abs(u))) shift--;
                        if (seams != null)
                            foreach (float s in seams)
                                if (Mathf.Abs(ty - (s - dy)) < 0.5f) shift--;
                        int k = Band(u, shift, out _);
                        Color c = Tone4(st, k);
                        bool inKey = key && ty >= keyLo - dy && ty < keyHi - dy;
                        if (gold) c = k >= 3 ? GoldL : k == 2 ? GoldM : k == 1 ? GoldD : GoldUnder;
                        else if (inKey)
                        {
                            float arc = Mathf.Asin(Mathf.Clamp(u, -1f, 1f)) * r;
                            int kx = Mod(Mathf.FloorToInt(arc), 8);
                            int ky = Mathf.Clamp(Mathf.FloorToInt(keyHi - dy - 1f - ty) * 6 / Mathf.Max(1, (int)(keyHi - keyLo)), 0, 5);
                            c = KeyRows[ky][kx] == '#' ? (k >= 3 ? GoldL : k >= 2 ? GoldM : GoldD) : Tone4(st, Mathf.Max(0, k - 1));
                        }
                        else if (hatch && k == 1 && Mod(tx * 5 + Mathf.FloorToInt(ty / 4f) * 3, 7) == 0 && Mod(ty, 6) < 3) c = st.D;
                        if (!gold && k == 0 && u > 0.86f) c = st.Rim;
                        Put(tx, ty, c);
                    }
                    for (int ty = Mathf.FloorToInt(top - dy); ty < Mathf.CeilToInt(top + dy); ty++)
                    {
                        float yy = ty + 0.5f - top;
                        if (Mathf.Abs(yy) > dy) continue;
                        Color c = gold ? (yy < -dy + 2.2f ? GoldM : GoldD) : yy < -dy + 2.2f ? st.TopL : yy > dy - 2.2f ? st.TopR : st.Top;
                        if (fracture != null && fracture.NextDouble() < 0.22)
                            c = Color.Lerp(c, fracture.NextDouble() < 0.6 ? st.S : st.TopL, 0.8f);
                        Put(tx, ty, c);
                    }
                }
            }

            static readonly string[] KeyRows = { "#######.", "......#.", "####..#.", "#..#..#.", "#.##..#.", "#.....#." };

            /// <summary>A rounded moulding: shaded top-lit as well as left-lit.</summary>
            public void StoneTorus(float r, float y0, float y1, in Stone4 st)
            {
                int n = Mathf.CeilToInt(r);
                for (int tx = -n; tx < n; tx++)
                {
                    float u = (tx + 0.5f) / r;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float dy = r * Squash * Mathf.Sqrt(1f - u * u);
                    for (int ty = Mathf.FloorToInt(y0 - dy); ty < Mathf.CeilToInt(y1 - dy); ty++)
                    {
                        float v = (ty + dy - y0) / Mathf.Max(1f, y1 - y0);
                        int k = Band(u, v > 0.6f ? 1 : v < 0.3f ? -1 : 0, out _);
                        Put(tx, ty, k == 0 && u > 0.86f ? st.Rim : Tone4(st, k));
                    }
                    for (int ty = Mathf.FloorToInt(y1 - dy); ty < Mathf.CeilToInt(y1 + dy); ty++)
                    {
                        float yy = ty + 0.5f - y1;
                        if (Mathf.Abs(yy) > dy) continue;
                        Put(tx, ty, yy < -dy + 2.2f ? st.TopL : yy < dy - 2.2f ? st.Top : st.TopR);
                    }
                }
            }

            /// <summary>An ink line along the front of a drum's bottom edge, where it sits on what's below.</summary>
            public void Underline(float r, float y, int w)
            {
                int n = Mathf.CeilToInt(r);
                for (int tx = -n; tx < n; tx++)
                {
                    float u = (tx + 0.5f) / r;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float dy = r * Squash * Mathf.Sqrt(1f - u * u);
                    for (int k = 0; k < w; k++) Put(tx, Mathf.FloorToInt(y - dy) + k, Ink);
                }
            }

            /// <summary>A bronze bowl on the cap, its mouth glowing; the flame is its own sprite.</summary>
            public void Bowl(float R, float y0)
            {
                float br = BowlRadius(R), bh = BowlHeight(R), sr = Mathf.Max(3f, R * 0.12f);
                for (int tx = -(int)sr; tx < (int)sr; tx++)
                for (int ty = (int)(y0 - 2f); ty < (int)(y0 + bh * 0.6f); ty++)
                {
                    float u = (tx + 0.5f) / sr;
                    Put(tx, ty, Bronze[u < -0.4f ? 3 : u < 0.2f ? 2 : 1]);
                }
                float top = y0 + bh * 1.6f;
                int n = Mathf.CeilToInt(br);
                for (int tx = -n; tx < n; tx++)
                {
                    float u = (tx + 0.5f) / br;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float dy = br * Squash * Mathf.Sqrt(1f - u * u);
                    float depth = bh * (0.35f + 0.65f * Mathf.Sqrt(1f - u * u));
                    for (int ty = Mathf.FloorToInt(top - dy - depth); ty < Mathf.CeilToInt(top - dy); ty++)
                        Put(tx, ty, Bronze[Band(u, 0, out _)]);
                    for (int ty = Mathf.FloorToInt(top - dy); ty < Mathf.CeilToInt(top + dy); ty++)
                    {
                        float yy = ty + 0.5f - top;
                        if (Mathf.Abs(yy) > dy) continue;
                        Put(tx, ty, yy < -dy + 1.5f ? Bronze[3] : yy > dy - 1.5f ? C(60, 30, 18) : C(255, 140, 40));
                    }
                }
            }

            /// <summary>A drum fallen from the shaft, sitting on the floor beside the foot, its top a cut face.</summary>
            public void FallenDrum(float cx, float cy, float r, float h, in Stone4 st, int flutes)
            {
                var piece = new Grid();
                piece.StoneDrum(r, 0f, h, st, flutes: flutes, hatch: false, jag: u => -u * h * 0.35f);
                int ox = Mathf.RoundToInt(cx), oy = Mathf.RoundToInt(cy);
                foreach (var kv in piece._px)
                {
                    var p = new Vector2Int(kv.Key.x + ox, kv.Key.y + oy);
                    if (!_px.ContainsKey(p)) { _px[p] = kv.Value; _rubble.Add(p); }
                }
            }

            /// <summary>Stones fallen in front of the foot, in the column's stone.</summary>
            public void StoneRubble(System.Random rng, float r, in Stone4 st, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = Range(rng, Mathf.PI * 1.05f, Mathf.PI * 1.95f);
                    float d = r * Range(rng, 1f, 1.35f);
                    float cx = d * Mathf.Cos(a), cy = d * Squash * Mathf.Sin(a);
                    float s = Range(rng, 3f, 6.5f);
                    for (int x = (int)(cx - s); x <= (int)(cx + s); x++)
                    for (int y = (int)(cy - s); y <= (int)(cy + s); y++)
                    {
                        float ex = (x - cx) / s, ey = (y - cy) / (s * 0.75f);
                        if (ex * ex + ey * ey >= 1f || Has(x, y)) continue;
                        _rubble.Add(new Vector2Int(x, y));
                        Put(x, y, y > cy + s * 0.15f ? st.TopL : st.S);
                    }
                }
            }
        }
    }
}
