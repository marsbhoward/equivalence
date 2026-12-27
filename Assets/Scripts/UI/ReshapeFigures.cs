using System.Collections.Generic;
using UnityEngine;

namespace Convergence.UI
{
    /// <summary>
    /// The drawings on the reshape screen (EXCHANGE-DEPTH.md 17): an attack seen from above, cut into a stone slab, and the same
    /// attack in brown ink on an alchemist's note with what a refinement adds to it in red. Also the slab and the paper.
    /// The lines come from the mock (ReshapeFigures.Data.cs is generated). No sheet is torn or stained like another.
    /// </summary>
    public static partial class ReshapeFigures
    {
        public const int W = 80, H = 54, SheetW = 106, SheetH = 174;

        struct Stroke { public int Width; public Vector2Int[] Points; }
        class Drawing { public Vector2Int? You; public Vector2Int[] Enemies; public Stroke[] Strokes; public int Length; }

        static Dictionary<string, Drawing> _drawings;
        static Dictionary<string, string> _data;

        public static bool Has(string key) => Find(key) != null;

        static Drawing Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            key = key.ToLowerInvariant();
            _drawings ??= new Dictionary<string, Drawing>();
            if (_drawings.TryGetValue(key, out var have)) return have;
            _data ??= Data();
            if (!_data.TryGetValue(key, out var text)) return null;
            var part = text.Split('|');
            var d = new Drawing { Enemies = Points(part[1], 0), You = part[0].Length > 0 ? Points(part[0], 0)[0] : null };
            var strokes = part[2].Split(';');
            d.Strokes = new Stroke[strokes.Length];
            for (int i = 0; i < strokes.Length; i++)
            {
                d.Strokes[i] = new Stroke { Width = strokes[i][0] - '0', Points = Points(strokes[i], 1) };
                d.Length += d.Strokes[i].Points.Length;
            }
            return _drawings[key] = d;
        }

        static Vector2Int[] Points(string s, int from)
        {
            var p = new Vector2Int[(s.Length - from) / 2];
            for (int i = 0; i < p.Length; i++)
                p[i] = new Vector2Int(Alphabet.IndexOf(s[from + i * 2]) + Low, Alphabet.IndexOf(s[from + i * 2 + 1]) + Low);
            return p;
        }

        // ------------------------------------------------------------------ the pen

        static Color32 C(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Color32[] _px;

        static void Dot(int x, int y, int w, Color32 c)
        {
            int o = w / 2;
            for (int b = y - o; b < y - o + w; b++)
                for (int a = x - o; a < x - o + w; a++)
                    if (a >= 0 && b >= 0 && a < W && b < H) _px[(H - 1 - b) * W + a] = c;
        }

        static void You(Vector2Int p, Color32 c)
        {
            for (int b = -3; b <= 3; b++)
                for (int a = -3; a <= 3; a++)
                    if (Mathf.Abs(a) + Mathf.Abs(b) <= 4) Dot(p.x + a, p.y + b, 1, c);
        }

        static void Ring(Vector2Int p, Color32 c, bool square)
        {
            for (int b = -3; b <= 3; b++)
                for (int a = -3; a <= 3; a++)
                {
                    int m = Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)), n = Mathf.Abs(a) + Mathf.Abs(b);
                    if (square ? m == 3 && n < 6 : m == 3 && n <= 4 || m == 2 && n == 4) Dot(p.x + a, p.y + b, 1, c);
                }
        }

        static void Begin()
        {
            if (_px == null || _px.Length != W * H) _px = new Color32[W * H];
            System.Array.Clear(_px, 0, _px.Length);
        }

        static void End(Texture2D tex) { tex.SetPixels32(_px); tex.Apply(false); }

        public static Texture2D NewTexture(int w, int h) => new(w, h, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

        /// <summary>Cut into stone. <paramref name="lit"/> is how far a light has run along the cut in the order the attack is made,
        /// 0 to 1; below 0 it is dark.</summary>
        public static void Carve(Texture2D tex, string key, float lit)
        {
            Begin();
            if (Find(key) is { } d)
            {
                Color32 cut = C(0x17161C), edge = C(0x6F6C78), gold = C(0xF0BD58), head = C(0xFFFBE8);
                foreach (var e in d.Enemies) { Ring(e, C(0x1B1A20), true); Dot(e.x, e.y, 3, C(0xB0503F)); }
                foreach (var s in d.Strokes) foreach (var p in s.Points) Dot(p.x + 1, p.y + 1, s.Width, edge);
                float run = lit < 0f ? 0f : lit * d.Length * 1.18f;
                int n = 0;
                foreach (var s in d.Strokes)
                    foreach (var p in s.Points) { Dot(p.x, p.y, s.Width, n >= run ? cut : run - n < 9f ? head : gold); n++; }
                if (d.You is { } you) You(you, C(0xE8EEF6));
            }
            End(tex);
        }

        /// <summary>In ink: the attack, and as much of what the step adds as <paramref name="drawn"/> says, 0 to 1.</summary>
        public static void Ink(Texture2D tex, string key, string step, float drawn)
        {
            Begin();
            Color32 ink = C(0x2E2117), red = C(0x8F2416);
            if (Find(key) is { } d)
            {
                for (int j = 0; j < d.Strokes.Length; j++)
                    for (int i = 0; i < d.Strokes[j].Points.Length; i++)
                        if (Noise(i, j, 3) > 0.05f) Dot(d.Strokes[j].Points[i].x, d.Strokes[j].Points[i].y, d.Strokes[j].Width, ink);   // the pen runs dry here and there
                foreach (var e in d.Enemies) { Dot(e.x, e.y, 5, C(0xCBB78D)); Ring(e, ink, false); Dot(e.x, e.y, 1, ink); }
                if (d.You is { } you) You(you, ink);
            }
            if (Find(step) is { } a)
            {
                if (drawn > 0.55f) foreach (var e in a.Enemies) { Ring(e, red, false); Dot(e.x, e.y, 1, red); }
                float left = drawn * a.Length;
                foreach (var s in a.Strokes) foreach (var p in s.Points) if (left-- > 0f) Dot(p.x, p.y, s.Width, red);
            }
            End(tex);
        }

        // ------------------------------------------------------------------ what they are drawn on

        static float Noise(int x, int y, int seed)
        {
            unchecked
            {
                int h = (int)(x * 374761393L + y * 668265263L + seed * 144665L);
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296f;
            }
        }

        static float Smooth(int x, int y, int cell, int seed)
        {
            int a = x / cell, b = y / cell;
            float u = x / (float)cell - a, v = y / (float)cell - b;
            return Mathf.Lerp(Mathf.Lerp(Noise(a, b, seed), Noise(a + 1, b, seed), u), Mathf.Lerp(Noise(a, b + 1, seed), Noise(a + 1, b + 1, seed), u), v);
        }

        static byte B(float v) => (byte)Mathf.Clamp(v, 0f, 255f);

        public static Texture2D Slab(int seed)
        {
            var px = new Color32[SheetW * SheetH];
            for (int y = 0; y < SheetH; y++)
                for (int x = 0; x < SheetW; x++)
                {
                    int cx = Mathf.Min(x, SheetW - 1 - x), cy = Mathf.Min(y, SheetH - 1 - y);
                    float chip = Noise(x / 3, y / 3, seed) * 2.4f;
                    if (cx + cy < 5 + chip || cx < chip * 0.6f || cy < chip * 0.6f) continue;
                    float v = 54f + Noise(x >> 1, y >> 1, seed + 3) * 7f + Noise(x, y, seed) * 4f - y * 0.062f;
                    if (cy < 4 && y < SheetH / 2) v += 26f;
                    if (cx < 3 && x < SheetW / 2) v += 12f;
                    if (cx < 4 && x > SheetW / 2) v -= 14f;
                    if (cy < 5 && y > SheetH / 2) v -= 22f;
                    px[(SheetH - 1 - y) * SheetW + x] = new Color32(B(v * 1.02f), B(v * 0.99f), B(v * 1.08f), 255);
                }
            return Made(px);
        }

        static readonly string[] Signs =
        {
            "..###..|.#...#.|#.....#|#..#..#|#.....#|.#...#.|..###..", "#.....#|.#...#.|..###..|.#...#.|..###..|...#...|.#####.|...#...",
            "...#...|..#.#..|.#...#.|#######|...#...|.#####.|...#...", "..###..|.#...#.|#.....#|#######|#.....#|.#...#.|..###..",
            "...#...|..#.#..|..#.#..|.#####.|.#...#.|#######",
        };

        public static Texture2D Paper(int seed)
        {
            var px = new Color32[SheetW * SheetH];
            float Torn(int t, int side)
            {
                int i = t / 5;
                return Mathf.Lerp(Noise(i, side, seed), Noise(i + 1, side, seed), t / 5f - i) * 3.2f + (Noise(t >> 2, side, seed + 9) > 0.86f ? 1.2f : 0f);
            }
            int fold = 12 + seed % 4, crease = 78 + seed % 9, stainX = 22 + seed * 7 % 62, stainY = SheetH - 30;
            for (int y = 0; y < SheetH; y++)
                for (int x = 0; x < SheetW; x++)
                {
                    float e = Mathf.Min(Mathf.Min(x - Torn(y, 1), SheetW - 1 - x - Torn(y, 2)), Mathf.Min(y - Torn(x, 3), SheetH - 1 - y - Torn(x, 4) * 1.5f));
                    if (e < 0f) continue;
                    int fx = SheetW - 3 - x, fy = SheetH - 4 - y, corner = fx + fy;
                    if (corner < fold) continue;
                    float v = (Smooth(x, y, 17, seed) - 0.5f) * 24f + (Smooth(x, y, 5, seed + 2) - 0.5f) * 9f + (Noise(x, y >> 1, seed + 4) - 0.5f) * 7f;
                    v -= e < 1f ? 62f : e < 2f ? 32f : e < 4f ? 13f : 0f;      // browned at the edge
                    if (y == crease) v -= 17f; else if (y == crease + 1) v += 11f;
                    float r = Mathf.Sqrt((x - stainX) * (x - stainX) + (y - stainY) * (y - stainY));
                    if (Mathf.Abs(r - 16f) < 1f && Noise(x >> 2, y >> 2, seed + 5) > 0.25f) v -= 17f; else if (r < 16f) v -= 4f;   // a flask stood here
                    if (corner < fold * 2 && fx < fold && fy < fold) v = corner < fold + 1 ? -70f : 20f;       // the corner folded over
                    px[(SheetH - 1 - y) * SheetW + x] = new Color32(B(203f + v), B(183f + v * 1.04f), B(141f + v * 1.05f), 255);
                }

            void Put(int x, int y, int w, int h, int rgb, float a)
            {
                for (int b = y; b < y + h; b++)
                    for (int c = x; c < x + w; c++)
                    {
                        int i = (SheetH - 1 - b) * SheetW + c;
                        px[i] = Color32.Lerp(px[i].a == 0 ? C(rgb) : px[i], C(rgb), a);
                    }
            }
            var sign = Signs[seed % Signs.Length].Split('|');
            for (int y = 0; y < sign.Length; y++)
                for (int x = 0; x < sign[y].Length; x++)
                    if (sign[y][x] == '#') Put(SheetW - 15 + x, 8 + y, 1, 1, 0x2E2117, 0.6f);
            const int nail = SheetW / 2 - 2;
            Put(nail, 9, 5, 1, 0x2E2117, 0.45f);
            Put(nail, 4, 4, 4, 0x26242B, 1f); Put(nail + 1, 3, 2, 6, 0x26242B, 1f); Put(nail - 1, 5, 6, 2, 0x26242B, 1f);
            Put(nail, 4, 2, 2, 0x8F8C99, 1f);
            return Made(px);
        }

        static Texture2D Made(Color32[] px)
        {
            var tex = NewTexture(SheetW, SheetH);
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }
    }
}
