using UnityEngine;
using Convergence.Art.Biomes;

namespace Convergence.Hazards
{
    /// <summary>
    /// NATURAL PILLARS for the caves and the peaks (the user's picks, round places2 2026-12-19,
    /// mock https://claude.ai/artifact/Xa7kgCCod35UpNxWnQKePo). The forest's pillars are trees; these
    /// places stood worked columns in their own stone. Each stands on exactly the column's footprint
    /// (the collider never changes), drawn with the Hades pillars' light (four flat tones, a hard
    /// terminator, a cool rim, ink strokes in the shadow) at the same 75 a unit. The column's look
    /// roll (dark Restyle / pale Elysium) picks between the place's two:
    /// - caves: a CRYSTAL CRAG (a faceted spire of the violet rock, teal crystal shot through it) or
    ///   a STALAGMITE CLUSTER (pale limestone, one tall cone with two fused at its foot);
    /// - peaks: a GRANITE TOR (slabs stacked in steps, snow on every tread) or an ICE PILLAR (a prism
    ///   of blue ice in hard facets, frost banked at its foot).
    /// No fire bowl, no paving ring and no inlay round any of them (they ask <see cref="IsNatural"/>).
    /// A cracked one is lighter (the cracked rule) and fissured: the caves' cracks glow teal, the
    /// peaks' are dark with a snow-white lip.
    /// </summary>
    static partial class ColumnArt
    {
        /// <summary>True where this place's pillars are natural: no fire bowl, no paving ring, no inlay.</summary>
        public static bool IsNatural => Biome.Is(BiomeKind.Caves) || Biome.Is(BiomeKind.SnowyPeaks);

        static readonly Color[] TealK = { C(18, 58, 62), C(42, 138, 132), C(98, 228, 212), C(210, 255, 246) };
        static readonly Stone4 IceStone = St(C(58, 92, 142), C(104, 152, 202), C(160, 204, 238), C(222, 242, 255),
                                             C(222, 230, 244), C(244, 248, 254), C(184, 196, 220), C(232, 252, 255), true);
        static readonly Color[] IceK = { C(58, 92, 142), C(104, 152, 202), C(176, 216, 244), C(236, 248, 255) };
        static readonly Color SnowL = C(244, 248, 255), SnowM = C(214, 224, 240), SnowS = C(176, 190, 214);

        static float Hash01(int a, int b, int s)
        {
            unchecked
            {
                uint n = (uint)(a * 374761393 + b * 668265263 + s * 982451653);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xFFFF) / 65536f;
            }
        }

        /// <summary>A smooth wander in [-1, 1] along t: what roughens a profile.</summary>
        static float Wander(float t, int s)
        {
            int i = Mathf.FloorToInt(t);
            float f = t - i, k = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash01(i, 7, s), Hash01(i + 1, 7, s), k) * 2f - 1f;
        }

        static Sprite Natural(ColumnStyle style, ColumnSize size, bool cracked, int variant, ColumnLook look)
        {
            bool caves = Biome.Is(BiomeKind.Caves);
            // `which` was the round's candidate number; kept in the seed so the pictures are the mock's.
            int which = caves ? (look == ColumnLook.Elysium ? 3 : 2) : (look == ColumnLook.Elysium ? 2 : 1);
            int seed = ((int)size * 31 + variant * 7 + (cracked ? 101 : 0) + (int)style * 13 + which * 57 + (caves ? 0 : 5000)) * 7919 + 977;
            var rng = new System.Random(seed);
            float R = Column.RadiusFor(size) * Ppu;
            float H = HeightOf(style, size, cracked) * Ppu;
            bool tall = style == ColumnStyle.Tall;
            var g = new Grid();
            var (dark, paleStone) = StonesOf(Biome.Current);
            Stone4 Pick(Stone4 s) => cracked ? Lighter(s) : s;

            bool pale = look == ColumnLook.Elysium;
            if (caves)
            {
                if (pale) g.Cluster(R, H, tall, Pick(paleStone), seed, rng);
                else g.CrystalCrag(R, H, tall, Pick(dark), seed, rng);
            }
            else
            {
                if (pale) g.IcePillar(R, H, tall, Pick(IceStone), seed, rng);
                else g.GraniteCrag(R, H, tall, Pick(dark), seed, rng);
            }
            if (cracked) g.StoneRubble(rng, R, Pick(caves ? paleStone : dark), 4);
            g.Outline(2);
            if (cracked)
            {
                Color lip = caves ? TealK[3] : SnowL, crack = caves ? TealK[2] : Ink;
                g.Fissures(rng, 3, (int)(-R * 0.4f), (int)(R * 0.35f), (int)(H * 0.8f), (int)(R * 0.2f), lip, crack);
            }
            return g.ToSprite();
        }

        sealed partial class Grid
        {
            /// <summary>
            /// A rough upright body. half(y) is its half-width at height y (texels up from the foot),
            /// cx(y) its centre; drawn from the foot's near curve up to <paramref name="top"/>, lit by
            /// the Hades band. facet tilts the band in diagonal planes (rock), strata darkens a row
            /// every so often, hatch puts the ink strokes in the shadow.
            /// </summary>
            public void Body(System.Func<float, float> half, float top, in Stone4 st, int seed,
                             System.Func<float, float> cx = null, float facet = 0f, int strata = 0, bool hatch = true,
                             float y0 = 0f)
            {
                float r0 = half(y0);
                int lo = Mathf.FloorToInt(y0 - r0 * Squash) - 1;
                for (int ty = lo; ty < Mathf.CeilToInt(top); ty++)
                {
                    float y = Mathf.Max(y0, ty + 0.5f);
                    float w = half(y);
                    if (w < 0.6f) continue;
                    float c = cx != null ? cx(y) : 0f;
                    for (int tx = Mathf.FloorToInt(c - w); tx <= Mathf.CeilToInt(c + w); tx++)
                    {
                        float u = (tx + 0.5f - c) / w;
                        if (Mathf.Abs(u) >= 1f) continue;
                        if (ty < y0 && y0 - ty > r0 * Squash * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u))) continue;   // the foot's near curve
                        int shift = 0;
                        float uu = u;
                        if (facet > 0f)
                        {
                            int plane = Mathf.FloorToInt((ty + tx * 0.6f) / 13f), col = Mathf.FloorToInt((tx - c) / Mathf.Max(6f, w * 0.55f) + 4f);
                            uu = Mathf.Clamp(u + (Hash01(plane, col, seed) - 0.5f) * 2f * facet, -0.99f, 0.99f);
                        }
                        if (strata > 0 && Mod(ty + Mathf.RoundToInt(Wander(tx / 9f, seed + 3) * 2f), strata) == 0) shift--;
                        int k = Band(uu, shift, out _);
                        Color col4 = Tone4(st, k);
                        if (hatch && k == 1 && Mod(tx * 5 + Mathf.FloorToInt(ty / 4f) * 3, 7) == 0 && Mod(ty, 6) < 3) col4 = st.D;
                        if (k == 0 && u > 0.84f) col4 = st.Rim;
                        Put(tx, ty, col4);
                    }
                }
            }

            /// <summary>A crystal: a prism from (x0, y0) along angle a, len long, w wide, its point the
            /// last third - lit face, mid, shade, a white edge down its spine.</summary>
            public void Crystal(float x0, float y0, float a, float len, float w, Color[] ramp = null)
            {
                float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                var K = ramp ?? TealK;
                for (float t = 0f; t < len; t += 0.5f)
                {
                    float f = t / len, half = w * (f < 0.66f ? 1f : (1f - f) / 0.34f);
                    for (float s = -half; s <= half; s += 0.5f)
                    {
                        int x = Mathf.RoundToInt(x0 + dx * t - dy * s), y = Mathf.RoundToInt(y0 + dy * t + dx * s);
                        float v = s / Mathf.Max(0.5f, half);
                        Color c = v > 0.35f ? K[3] : v > -0.2f ? K[2] : K[1];
                        if (Mathf.Abs(v) < 0.18f && f > 0.15f && f < 0.8f) c = K[3];
                        Put(x, y, c);
                    }
                }
            }

            void CrystalCluster(float x, float y, float dir, float size, System.Random rng)
            {
                int n = 3 + rng.Next(2);
                for (int i = 0; i < n; i++)
                {
                    float a = dir + Range(rng, -0.55f, 0.55f);
                    Crystal(x + Range(rng, -2f, 2f), y + Range(rng, -2f, 2f), a, size * Range(rng, 0.6f, 1.1f), Mathf.Max(2f, size * 0.17f));
                }
            }

            /// <summary>Drip rings round a limestone body: a darker groove, the row over it lit.</summary>
            void DripRings(float top, int seed, int every)
            {
                var keys = new System.Collections.Generic.List<Vector2Int>(_px.Keys);
                foreach (var p in keys)
                {
                    if (p.y < 6 || p.y > top - 4 || _rubble.Contains(p)) continue;
                    int ring = p.y + Mathf.RoundToInt(Wander(p.x / 7f, seed) * 2.5f);
                    if (Mod(ring, every) == 0 && Has(p.x, p.y + 1)) Put(p.x, p.y, Darker(_px[p]));
                }
            }

            static Color Darker(Color c) => new(c.r * 0.78f, c.g * 0.78f, c.b * 0.82f, 1f);

            // ---------------------------------------------------------------- the caves

            public void CrystalCrag(float R, float H, bool tall, in Stone4 st, int seed, System.Random rng)
            {
                float top = tall ? H : H * 0.92f;
                float Half(float y)
                {
                    float f = y / top;
                    float w = R * (tall ? Mathf.Lerp(1.0f, 0.34f, Mathf.Pow(f, 0.9f)) : Mathf.Lerp(1.02f, 0.55f, f));
                    w += Wander(y / 14f, seed) * R * 0.12f;                     // a lumpy, stepped edge
                    if (f > 0.9f) w *= Mathf.Max(0f, 1f - (f - 0.9f) / 0.1f * 0.8f);
                    return w;
                }
                float Lean(float y) => Wander(y / 30f, seed + 1) * R * 0.12f;
                Body(Half, top, st, seed, Lean, facet: 0.32f, strata: 29);
                // Crystal shot through it: a cluster jutting from each side, one crowning it.
                CrystalCluster(-Half(top * 0.38f) * 0.8f + Lean(top * 0.38f), top * 0.38f, Mathf.PI * 0.78f, R * 0.62f, rng);
                CrystalCluster(Half(top * 0.62f) * 0.7f + Lean(top * 0.62f), top * 0.62f, Mathf.PI * 0.2f, R * 0.5f, rng);
                CrystalCluster(Lean(top * 0.9f), top * 0.86f, Mathf.PI * 0.5f, R * (tall ? 0.6f : 0.75f), rng);
            }

            public void Cluster(float R, float H, bool tall, in Stone4 st, int seed, System.Random rng)
            {
                // Two small cones fused at the foot, drawn first; the tall one over them.
                foreach (var (ox, hk, rk) in new[] { (-R * 0.62f, 0.42f, 0.46f), (R * 0.6f, 0.3f, 0.4f) })
                {
                    float h = H * hk * (tall ? 1f : 1.4f), r = R * rk;
                    Body(y => r * Mathf.Pow(Mathf.Max(0f, 1f - y / h), 0.75f), h, st, seed + (int)ox, y => ox, y0: -R * Squash * 0.3f);
                }
                float top = tall ? H : H * 0.9f;
                if (tall)
                    Body(y => R * 0.74f * Mathf.Pow(Mathf.Max(0f, 1f - y / top), 0.85f) + Wander(y / 10f, seed) * R * 0.05f, top, st, seed);
                else
                {
                    // Snapped: the cone's stump, its break a lit, rough face.
                    float Half(float y) => R * 0.74f * Mathf.Pow(Mathf.Max(0f, 1f - y / (H * 1.9f)), 0.85f);
                    Body(Half, top - 6f, st, seed);
                    StoneDrum(Half(top - 6f), top - 6f, top, st, hatch: false, jag: u => u * R * 0.2f + Wander(u * 4f, seed) * 3f);
                }
                DripRings(top, seed, 17);
            }

            // ---------------------------------------------------------------- the peaks

            public void GraniteCrag(float R, float H, bool tall, in Stone4 st, int seed, System.Random rng)
            {
                // A tor: slabs of granite stacked in steps, each narrower and set off the last, the
                // tread of every step under snow - the snow left showing in front of the step above.
                float[] hk = tall ? new[] { 0.42f, 0.33f, 0.25f } : new[] { 0.62f, 0.38f };
                float[] wk = tall ? new[] { 1.0f, Range(rng, 0.66f, 0.76f), Range(rng, 0.42f, 0.52f) } : new[] { 1.0f, Range(rng, 0.6f, 0.72f) };
                int sideStep = rng.NextDouble() < 0.5 ? -1 : 1;
                float y = 0f, x = 0f, sum = 0f;
                foreach (var h in hk) sum += h;
                float total = H - R * Squash * 0.5f;
                for (int i = 0; i < hk.Length; i++)
                {
                    float w = R * wk[i], h = total * hk[i] / sum, ox = x, y0 = y; int si = seed + i * 17;
                    Body(yy => w * (1f - 0.12f * (yy - y0) / h) + Wander(yy / 8f, si) * R * 0.05f, y0 + h, st, si,
                         yy => ox + Wander(yy / 20f, si + 1) * R * 0.04f, facet: 0.34f, y0: y0);
                    // The snow lies on the lit side of each tread and thins out toward the shade.
                    SnowCap(ox, w * 0.9f, y0 + h, si, slope: Range(rng, -0.16f, 0.22f), reach: Range(rng, 0.15f, 0.75f));
                    y = y0 + h;
                    x += sideStep * R * Range(rng, 0.1f, 0.22f);
                    sideStep = -sideStep;
                }
            }

            /// <summary>Snow lying on a flat top at height y, w wide: lit, shaded to the right, its
            /// front edge hanging over the face a few texels in pillows.</summary>
            public void SnowCap(float cx, float w, float y, int seed, float slope = 0f, float reach = 1f)
            {
                int n = Mathf.CeilToInt(w);
                for (int tx = Mathf.FloorToInt(cx) - n; tx <= Mathf.CeilToInt(cx) + n; tx++)
                {
                    float u = (tx + 0.5f - cx) / w;
                    if (Mathf.Abs(u) >= 1f || u > reach + Wander(tx / 3f, seed + 2) * 0.15f) continue;
                    float dy = w * Squash * Mathf.Sqrt(1f - u * u);
                    float top = y - u * w * slope + Wander(u * 4f, seed + 5) * 1.5f;
                    float hang = 2f + Mathf.Abs(Wander(tx / 4f, seed + 8)) * 4f;
                    for (int ty = Mathf.FloorToInt(top - dy - hang); ty < Mathf.CeilToInt(top + dy); ty++)
                    {
                        float yy = ty + 0.5f - top;
                        if (yy > dy) continue;
                        Color c = u > 0.5f ? SnowS : u > 0.05f ? SnowM : SnowL;
                        if (yy < -dy) c = u > 0.3f ? SnowS : SnowM;                 // the pillow over the edge
                        Put(tx, ty, c);
                    }
                }
            }

            public void IcePillar(float R, float H, bool tall, in Stone4 st, int seed, System.Random rng)
            {
                // A prism: three faces seen, split by hard vertical edges (lit, mid, shade).
                float top = tall ? H * 0.86f : H * 0.8f;
                float w = R * 0.8f;
                int lo = Mathf.FloorToInt(-w * Squash) - 1;
                for (int ty = lo; ty < Mathf.CeilToInt(top + w * 0.9f); ty++)
                for (int tx = -Mathf.CeilToInt(w); tx <= Mathf.CeilToInt(w); tx++)
                {
                    float u = (tx + 0.5f) / w;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float foot = -w * Squash * Mathf.Sqrt(1f - u * u) * 0.7f;
                    // The crown: a tall pyramid point on the tall one, a sheared slant on the short.
                    float crown = tall ? top + w * 0.9f * (1f - Mathf.Abs(u)) - (u > 0.2f ? (u - 0.2f) * w * 0.3f : 0f)
                                       : top + Wander(u * 4f, seed) * 6f - u * w * 0.35f;
                    if (ty < foot || ty >= crown) continue;
                    int face = u < -0.42f ? 3 : u < 0.36f ? 2 : 1;                 // three faces, hard edges
                    if (ty > top - 2f && tall) face = u < 0f ? 3 : 1;              // the point's two planes
                    Color c = Tone4(st, face);
                    if (Mathf.Abs(u + 0.42f) < 0.05f || Mathf.Abs(u - 0.36f) < 0.05f) c = st.L;   // the lit arrises
                    if (face == 2 && Mod(tx * 3 + ty / 7, 11) == 0 && ty % 9 < 6) c = st.L;      // streaks inside the ice
                    if (face == 1 && u > 0.84f) c = st.Rim;
                    if (face == 3 && Hash01(tx, ty / 3, seed) < 0.06f) c = Color.white;          // glints
                    Put(tx, ty, c);
                }
                // Frost banked round the foot.
                for (int tx = -Mathf.CeilToInt(R); tx <= Mathf.CeilToInt(R); tx++)
                {
                    float u = (tx + 0.5f) / R;
                    if (Mathf.Abs(u) >= 1f) continue;
                    float foot = -R * Squash * Mathf.Sqrt(1f - u * u);
                    float h = 8f + 9f * (1f - Mathf.Abs(u)) + Wander(tx / 5f, seed + 4) * 3f;
                    for (int ty = Mathf.FloorToInt(foot); ty < foot + h; ty++) Put(tx, ty, ty > foot + h - 2.5f ? SnowL : u > 0.4f ? SnowS : SnowM);
                }
                if (!tall)
                    for (int i = 0; i < 3; i++)
                        Crystal(Range(rng, -R, R) * 1.1f, -R * Squash * Range(rng, 0.6f, 1f), Range(rng, 0.3f, 2.8f), R * 0.35f, 2f, IceK);
            }
        }
    }
}
