using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Biomes;
using Convergence.Core;

namespace Convergence.Hazards
{
    /// <summary>
    /// The floor's regions (Hazards.FloorRegions), drawn at the floor's density in the place's dark
    /// stone with gold - the same stone and gold as the pillars, so a room's pieces belong together.
    /// The inlay is a ROSETTE, not a sigil: the game's transmutation circle is a ring on the floor
    /// you act on, and nothing decorative may read as one.
    /// </summary>
    static partial class ColumnArt
    {
        static readonly Dictionary<int, Sprite> _regions = new();

        static Sprite Cached(int kind, System.Func<Sprite> make)
        {
            int key = kind << 4 | (int)Biome.Current;
            if (_regions.TryGetValue(key, out var s) && s != null) return s;
            return _regions[key] = make();
        }

        /// <summary>The round inlay: a key band, two courses of radial flagstones, a gold ring, a rosette.</summary>
        public static Sprite Inlay() => Cached(1, () =>
        {
            var st = StonesOf(Biome.Current).dark;
            var tones = new[] { st.M, Color.Lerp(st.M, st.L, 0.4f), Color.Lerp(st.M, st.S, 0.25f), Color.Lerp(st.M, st.L, 0.2f) };
            float R = Tuning.Regions.InlayRadius * RingPpu;
            var rng = new System.Random(4117);
            var tone = new Dictionary<int, Color>();
            var g = new Grid();
            int n = Mathf.CeilToInt(R) + 1;
            for (int y = -Mathf.CeilToInt(n * Squash) - 1; y <= Mathf.CeilToInt(n * Squash) + 1; y++)
            for (int x = -n; x <= n; x++)
            {
                float dx = x + 0.5f, dy = y + 0.5f;
                float r = Mathf.Sqrt(dx * dx + (dy / Squash) * (dy / Squash));
                if (r > R) continue;
                float f = r / R, a = (Mathf.Atan2(dy / Squash, dx) + Mathf.PI) / (2f * Mathf.PI);
                Color c;
                if (f > 0.88f)
                {                                                           // the band
                    float arc = a * 2f * Mathf.PI * R;
                    c = st.D;
                    if (Mathf.Abs(f - 0.905f) < 0.008f || Mathf.Abs(f - 0.965f) < 0.008f) c = GoldM;
                    else if (f > 0.92f && f < 0.95f && Mathf.FloorToInt(arc) % 10 < 3) c = GoldD;
                    if (f > 0.985f || f < 0.892f) c = st.S;
                }
                else if (f > 0.52f)
                {                                                           // radial flagstones
                    int course = f < 0.70f ? 0 : 1, segs = 18 + course * 8;
                    float pos = a * segs + course * 0.5f;
                    bool joint = (pos - Mathf.Floor(pos)) * 2f * Mathf.PI * r / segs < 1f || Mathf.Abs(f - 0.70f) < 0.01f || f > 0.875f;
                    int k = course * 64 + (int)pos % segs;
                    if (!tone.ContainsKey(k)) tone[k] = tones[rng.Next(tones.Length)];
                    c = joint ? st.S : tone[k];
                }
                else if (f > 0.47f) c = f > 0.485f && f < 0.505f ? GoldM : st.S;   // the gold ring
                else
                {                                                           // the rosette: eight petals round a gold boss
                    float petal = Mathf.Abs(Mathf.Sin(a * Mathf.PI * 8f));
                    c = f < 0.47f * (0.55f + 0.45f * petal) ? Color.Lerp(st.M, st.L, 0.3f + 0.4f * (1f - f / 0.47f)) : st.D;
                    if (Mathf.Abs(f - 0.24f) < 0.012f) c = GoldM;
                    if (f < 0.07f) c = GoldL;
                }
                g.Set(x, y, c);
            }
            return g.ToSprite(RingPpu);
        });

        /// <summary>One chunk of the key border, pivoted at its centre - chunks laid end to end meet in step.</summary>
        public static Sprite BorderChunk() => Cached(2, () =>
        {
            var st = StonesOf(Biome.Current).dark;
            int L = Tuning.Regions.BorderChunkTexels, W = Tuning.Regions.BorderTexels;
            var g = new Grid();
            for (int y = 0; y < W; y++)
            for (int x = 0; x < L; x++)
            {
                Color c;
                if (y < 2 || y >= W - 2) c = st.S;
                else if (y == 2 || y == W - 3) c = GoldD;
                else
                {
                    int ky = Mathf.Clamp((W - 4 - y) * 6 / (W - 6), 0, 5);
                    c = KeyRowsFloor[ky][x % 8] == '#' ? GoldM : st.D;
                }
                g.Set(x - L / 2, y - W / 2, c);
            }
            return g.ToSprite(RingPpu);
        });

        static readonly string[] KeyRowsFloor = { "#######.", "......#.", "####..#.", "#..#..#.", "#.##..#.", "#.....#." };

        /// <summary>Big flagstones in running courses with bronze edging - the path from the door.</summary>
        public static Sprite PathSlabs() => Cached(3, () =>
        {
            var st = StonesOf(Biome.Current).dark;
            var tones = new[] { st.M, Color.Lerp(st.M, st.L, 0.35f), Color.Lerp(st.M, st.S, 0.25f), Color.Lerp(st.M, st.L, 0.15f) };
            int w = Mathf.RoundToInt(Tuning.Regions.PathWidth * RingPpu), h = Mathf.RoundToInt(Tuning.Regions.PathLength * RingPpu);
            var rng = new System.Random(733);
            var g = new Grid();
            int y0 = 0;
            while (y0 < h)
            {
                int y1 = Mathf.Min(h, y0 + rng.Next(14, 21));
                int x = -rng.Next(0, 21);
                while (x < w)
                {
                    int ww = rng.Next(22, 35);
                    Color c0 = tones[rng.Next(tones.Length)];
                    for (int yy = y0; yy < y1; yy++)
                    for (int xx = Mathf.Max(0, x); xx < Mathf.Min(w, x + ww); xx++)
                    {
                        Color c = yy - y0 < 1 || xx - x < 1 ? st.S : yy - y0 < 3 ? Color.Lerp(c0, st.L, 0.5f) : c0;
                        g.Set(xx - w / 2, yy - h / 2, c);
                    }
                    x += ww;
                }
                y0 = y1;
            }
            for (int yy = 0; yy < h; yy++)
                foreach (int xx in new[] { 0, 1, w - 2, w - 1 })
                    g.Set(xx - w / 2, yy - h / 2, xx == 1 || xx == w - 2 ? GoldD : st.S);
            return g.ToSprite(RingPpu);
        });
    }
}
