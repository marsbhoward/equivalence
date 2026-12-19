using UnityEngine;

namespace Convergence.Art.Biomes
{
    /// <summary>
    /// The peaks' CHASM: a drop to the valley (2026-12-19, after round places2 - until now the
    /// Tower's dark shaft). Where a cell meets standing ground to its north, the far wall of the
    /// drop shows - granite in fracture planes, snow on its ledges, lost in the valley's haze by
    /// its foot; below it, the VALLEY far beneath, as the far layer paints it: snowfields in
    /// drifts, small snowy pines, a river winding through, all hazed. A snow cornice overhangs the
    /// north lip; the other lips are a rim of snow. Drawn in the cell's world position so the
    /// valley runs on from one cell into the next (the sky ruin's chasm does the same).
    /// </summary>
    public static partial class PeakArt
    {
        static readonly Color ValleySnow = new(0.76f, 0.81f, 0.90f), ValleyDrift = new(0.68f, 0.74f, 0.85f),
                              Pine = new(0.26f, 0.34f, 0.40f), PineSnow = new(0.88f, 0.91f, 0.97f),
                              River = new(0.50f, 0.62f, 0.79f), RiverLit = new(0.66f, 0.76f, 0.89f),
                              Haze = new(0.84f, 0.88f, 0.95f), CliffInk = new(0.12f, 0.13f, 0.17f);
        static readonly Color[] Granite =
        {
            new(0.12f, 0.13f, 0.17f), new(0.20f, 0.21f, 0.27f), new(0.32f, 0.35f, 0.42f), new(0.48f, 0.50f, 0.57f),
        };
        static readonly Color SnowLit = new(0.96f, 0.97f, 1f), SnowShade = new(0.69f, 0.75f, 0.84f);

        /// <summary>Smooth value noise in [0, 1] - the drifts' soft edges.</summary>
        static float Smooth(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi, u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        /// <summary>One chasm cell. <paramref name="open"/>: RoomWalls.Neighbours' bits for "is void" -
        /// a SET bit is a side that meets standing ground.</summary>
        public static Sprite ChasmCell(int open, int cellX, int cellY)
        {
            int key = 5000 + (open | (cellX & 63) << 4 | (cellY & 63) << 10);
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int N = 75;
            bool north = (open & 1) != 0, south = (open & 2) != 0, west = (open & 4) != 0, east = (open & 8) != 0;
            int face = north ? Mathf.RoundToInt(N * 0.6f) : 0;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int wx = cellX * N + x, wy = cellY * N + y;
                int fromTop = N - 1 - y;
                Color c;
                if (fromTop < face)
                {
                    // The far wall: fracture planes side by side, a lit arris on each one's left,
                    // snow lying on the ledges across it, fading into the haze toward its foot.
                    float k = fromTop / (float)face;
                    float w = 8f + 7f * Hash(wx / 11, 3, 5);
                    int plane = Mathf.FloorToInt(wx / w);
                    float inPlane = Mathf.Repeat(wx, w);
                    int t = Hash(plane, 1, 9) < 0.5f ? 1 : 2;
                    if (inPlane < 1.5f) t = 3; else if (inPlane > w - 1.2f) t = 0;
                    if (k > 0.35f) t = Mathf.Max(0, t - 1);
                    c = Granite[t];
                    int ledge = 7 + (int)(Hash(plane, 2, 9) * 6f);
                    if (fromTop % ledge == 0 && fromTop > 2) c = SnowShade;
                    else if (fromTop % ledge == ledge - 1) c = Granite[0];
                    if (k > 0.45f) c = Color.Lerp(c, Haze, Mathf.Pow((k - 0.45f) / 0.55f, 0.8f) * 0.85f);
                }
                else
                {
                    // The valley far below: drifts, pines, the river - in the haze.
                    float d = Smooth(wx / 23f, wy / 13f, 21) * 0.75f + Smooth(wx / 7f, wy / 5f, 22) * 0.25f;
                    c = d < 0.42f ? ValleyDrift : ValleySnow;
                    float rx = Mathf.Sin(wy / 170f) * 300f + Mathf.Sin(wy / 47f) * 90f;
                    float rd = Mathf.Abs(Mathf.Repeat(wx - rx + 600f, 1200f) - 600f);
                    if (rd < 3f) c = rd < 1f ? RiverLit : River;
                    else
                    {
                        // A pine: a small snowy triangle at a jittered spot on a 10-texel grid.
                        int gx = Mathf.FloorToInt(wx / 10f), gy = Mathf.FloorToInt(wy / 10f);
                        if (Hash(gx, gy, 31) < 0.22f && rd > 8f)
                        {
                            int px0 = gx * 10 + 2 + (int)(Hash(gx, gy, 32) * 5f), py0 = gy * 10 + 2 + (int)(Hash(gx, gy, 33) * 4f);
                            int dx = wx - px0, dy = wy - py0;
                            if (dy >= 0 && dy < 5 && Mathf.Abs(dx) <= (4 - dy) / 2) c = dy == 4 || (dy == 2 && dx < 0) ? PineSnow : Pine;
                            else if (dy == -1 && dx == 0) c = Pine;
                        }
                    }
                    c = Color.Lerp(c, Haze, 0.3f);
                }
                px[y * N + x] = c;
            }

            // The lips: a cornice of snow overhanging the north edge, wavy at its foot; a rim of snow
            // where the drop meets ground on the other sides. Drawn inside the void by less than
            // the edge margin, so drawn snow never promises footing the mask refuses.
            for (int i = 0; i < N; i++)
            {
                int wx = cellX * N + i, wy = cellY * N + i;
                if (north)
                {
                    int over = 3 + (int)(Hash(wx / 6, cellY, 41) * 4f);
                    for (int d = 0; d < over; d++) px[(N - 1 - d) * N + i] = d < 2 ? SnowLit : d == over - 1 ? SnowShade : Snow[3];
                    px[(N - 1 - over) * N + i] = CliffInk;
                }
                if (south) { px[i] = SnowLit; px[N + i] = SnowShade; }
                if (west) { px[i * N] = SnowLit; px[i * N + 1] = SnowShade; if (Hash(wy / 5, cellX, 42) < 0.4f) px[i * N + 2] = SnowShade; }
                if (east) { px[i * N + N - 1] = SnowLit; px[i * N + N - 2] = SnowShade; if (Hash(wy / 5, cellX, 43) < 0.4f) px[i * N + N - 3] = SnowShade; }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0f), N);
            s.hideFlags = HideFlags.HideAndDontSave;
            return _cache[key] = s;
        }
    }
}
