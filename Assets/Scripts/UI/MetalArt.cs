using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;

namespace Convergence.UI
{
    /// <summary>
    /// The run start's procedural pictures (mock https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C, settled with the
    /// user 2026-12-18): the seven planetary signs, a metal's banner, the stone tablets of the stake, the metal inlaid
    /// in them - the rim, and the one straight line in from the rim to each side of the item box that then runs round
    /// it in the element's character - and the sheen's streak. Texel art, point-filtered: every texture here is drawn
    /// a texel at a time and shown at <see cref="Texel"/> canvas units a texel.
    ///
    /// Caches are plain fields, null-guarded and refilled lazily (domain reload: dictionaries come back empty).
    /// </summary>
    public static class MetalArt
    {
        /// <summary>Canvas units (1920x1080 reference) a texel of these pictures covers.</summary>
        public const float Texel = 3f;

        static Dictionary<MetalKind, Sprite> _signs;
        static Dictionary<MetalKind, Sprite> _banners;
        static Sprite _streak;

        // ------------------------------------------------------------------ the signs

        /// <summary>A metal's planetary sign, white strokes on clear, 48 texels square (tint it).
        /// The shapes are the mock's 24-unit glyphs, drawn at two texels a unit.</summary>
        public static Sprite Sign(MetalKind m)
        {
            _signs ??= new Dictionary<MetalKind, Sprite>();
            if (_signs.TryGetValue(m, out var s) && s != null) return s;
            const int G = 48;
            var px = new bool[G * G];
            var pts = SignPoints(m);
            const float half = 2.2f;   // a stroke two units wide, square-capped, at two texels a unit
            foreach (var p in pts)
            {
                float x = p.x * 2f, y = p.y * 2f;
                for (int ty = Mathf.RoundToInt(y - half); ty < Mathf.RoundToInt(y + half); ty++)
                    for (int tx = Mathf.RoundToInt(x - half); tx < Mathf.RoundToInt(x + half); tx++)
                        if (tx >= 0 && ty >= 0 && tx < G && ty < G) px[(G - 1 - ty) * G + tx] = true;
            }
            s = Make(G, G, (x, y) => px[y * G + x] ? Color.white : Color.clear);
            _signs[m] = s;
            return s;
        }

        /// <summary>A metal's sign as points along its strokes, in the mock's 24-unit glyph space (y down) - drawn
        /// here at two texels a unit, and by TouchIcons.Metal at the touch buttons' size.</summary>
        public static List<Vector2> SignPoints(MetalKind m)
        {
            var pts = new List<Vector2>();
            void Line(float x0, float y0, float x1, float y1)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(new(x0, y0), new(x1, y1)) * 10f) + 1;
                for (int i = 0; i <= n; i++) pts.Add(Vector2.Lerp(new(x0, y0), new(x1, y1), i / (float)n));
            }
            void Arc(float cx, float cy, float r, float a0, float a1, float keepMaxX = 99f)
            {
                int n = Mathf.CeilToInt(Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * r * 10f) + 1;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    var p = new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a));
                    if (p.x <= keepMaxX) pts.Add(p);
                }
            }
            void Circle(float cx, float cy, float r) => Arc(cx, cy, r, 0f, 360f);
            void Cubic(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
            {
                for (int i = 0; i <= 120; i++)
                {
                    float t = i / 120f, u = 1f - t;
                    pts.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
                }
            }
            switch (m)
            {
                case MetalKind.Lead:
                    Line(8, 3, 8, 21); Line(4.5f, 6.5f, 11.5f, 6.5f);
                    Cubic(new(8, 13), new(10.5f, 8.5f), new(17, 9), new(17, 14));
                    Cubic(new(17, 14), new(17, 17.5f), new(14, 19), new(14, 21.5f));
                    break;
                case MetalKind.Tin:
                    Cubic(new(4, 8.5f), new(4, 4.5f), new(11, 4), new(11, 8.5f));
                    Cubic(new(11, 8.5f), new(11, 12.5f), new(7, 16), new(4.5f, 18));
                    Line(4.5f, 18, 20, 18); Line(15.5f, 4, 15.5f, 21);
                    break;
                case MetalKind.Iron:
                    Circle(10, 14, 6); Line(14.4f, 9.6f, 20, 4); Line(15, 4, 20, 4); Line(20, 4, 20, 9);
                    break;
                case MetalKind.Gold:
                    Circle(12, 12, 8); Line(12, 11.5f, 12, 12.5f);
                    break;
                case MetalKind.Copper:
                    Circle(12, 9, 5.5f); Line(12, 14.5f, 12, 22); Line(8.5f, 18.5f, 15.5f, 18.5f);
                    break;
                case MetalKind.Quicksilver:
                    Circle(12, 12, 4.5f); Line(12, 16.5f, 12, 22); Line(9, 19.5f, 15, 19.5f);
                    Arc(12, 3, 4.5f, 0f, 180f);
                    break;
                default: // the Moon: the left of two circles, a crescent outline
                    Arc(13.04f, 12, 9, 0f, 360f, 16.01f);
                    Arc(22.98f, 12, 11, 0f, 360f, 16f);
                    break;
            }
            return pts;
        }

        // ------------------------------------------------------------------ the banner

        /// <summary>A metal's cloth banner, 140 x 236 texels: the cloth darkening down from the metal's own
        /// colour, its edges in the metal, a swallow-tail notch at the foot. Shown untinted.</summary>
        public static Sprite Banner(MetalKind m)
        {
            _banners ??= new Dictionary<MetalKind, Sprite>();
            if (_banners.TryGetValue(m, out var s) && s != null) return s;
            const int W = 140, H = 236;
            var metal = Metals.Colour(m);
            var top = Color.Lerp(new Color(0.102f, 0.078f, 0.125f), metal, 0.30f);
            var foot = new Color(0.078f, 0.059f, 0.098f);
            var edge = Color.Lerp(foot, metal, 0.55f);
            s = Make(W, H, (x, y) =>
            {
                int fromTop = H - 1 - y;
                // the notch: the foot rises to a point at the middle, 10% of the height
                float notch = H * 0.10f * (1f - Mathf.Abs(x - (W - 1) * 0.5f) / ((W - 1) * 0.5f));
                if (y < notch) return Color.clear;
                var c = Color.Lerp(top, foot, Mathf.Clamp01(fromTop / (H * 0.62f)));
                if (x == 0 || x == W - 1) c = edge;
                return c;
            });
            _banners[m] = s;
            return s;
        }

        /// <summary>The sheen's streak: a soft diagonal band, white, to be tinted and swept across a face.</summary>
        public static Sprite Streak => _streak != null ? _streak : _streak = Make(48, 48, (x, y) =>
        {
            float d = Mathf.Abs((x - 24f) * 0.9f + (y - 24f) * 0.45f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d / 7f));
        }, FilterMode.Bilinear);

        // ------------------------------------------------------------------ the stake's tablets

        /// <summary>A slab of the door's stone, w x h texels: a cool grey falling darker down, faint courses
        /// every three texels, a lit top edge and a shadowed foot.</summary>
        public static Sprite Stone(int w, int h) => Make(w, h, (x, y) =>
        {
            int fromTop = h - 1 - y;
            var c = Color.Lerp(new Color(0.471f, 0.482f, 0.522f), new Color(0.329f, 0.341f, 0.373f), fromTop / (float)h);
            if (fromTop % 3 == 0) c = Color.Lerp(c, Color.white, 0.03f);
            if (fromTop < 1) c = new Color(0.604f, 0.616f, 0.651f);
            else if (fromTop >= h - 2) c = new Color(0.239f, 0.251f, 0.278f);
            return c;
        });

        /// <summary>The rim inlaid round a tablet's face: a two-texel band <paramref name="inset"/> texels in.</summary>
        public static Sprite Rim(int w, int h, int inset) => Make(w, h, (x, y) =>
        {
            bool inX = x >= inset && x < w - inset, inY = y >= inset && y < h - inset;
            bool band = inX && inY && (x < inset + 2 || x >= w - inset - 2 || y < inset + 2 || y >= h - inset - 2);
            return band ? Color.white : Color.clear;
        });

        /// <summary>
        /// THE LINE (the user's sketches, 2026-12-18): straight in from the rim (at <paramref name="rimX"/> texels) to
        /// each side of the item box, then round the box in the element's character - Fire straight with cut corners,
        /// Water waves rounded at the corners, Earth square, Air rounded at the top with a curl at each lower corner.
        /// One line for every metal. <paramref name="box"/> is the item box in texels, y measured DOWN from the top.
        /// Returned as the left and right halves of one picture, so each can pour in from its own rim.
        /// </summary>
        public static (Sprite Left, Sprite Right) Line(ElementType el, int w, int h, RectInt box, int rimX)
        {
            var px = new bool[w * h];
            float u = w / 20f, cx = w * 0.5f, pad = 1.1f * u;
            float L = box.x - pad, T = box.y - pad, B = box.y + box.height + pad, mid = box.y + box.height * 0.5f;
            var left = new List<Vector2>();
            void Seg(Vector2 a, Vector2 b)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(a, b) * 3f) + 1;
                for (int i = 0; i <= n; i++) left.Add(Vector2.Lerp(a, b, i / (float)n));
            }
            void Quad(Vector2 a, Vector2 c, Vector2 b)
            {
                for (int i = 0; i <= 40; i++) { float t = i / 40f, s = 1f - t; left.Add(s * s * a + 2f * s * t * c + t * t * b); }
            }
            Seg(new(rimX, mid), new(L, mid));   // the straight line in from the rim
            for (int k = 0; k < 2; k++)          // up round the top corner, then down round the foot
            {
                bool up = k == 0;
                float E = up ? T : B, sgn = up ? 1f : -1f;
                switch (el)
                {
                    case ElementType.Earth:
                        Seg(new(L, mid), new(L, E)); Seg(new(L, E), new(cx, E));
                        break;
                    case ElementType.Fire:
                    {
                        float c = 0.9f * u;
                        Seg(new(L, mid), new(L, E + sgn * c)); Seg(new(L, E + sgn * c), new(L + c, E)); Seg(new(L + c, E), new(cx, E));
                        break;
                    }
                    case ElementType.Water:
                    {
                        float A = 0.4f * u, kk = Mathf.PI * 2f / (3.4f * u), r = 1.2f * u, ye = E + sgn * r;
                        Vector2 prev = new(L, mid);
                        for (float y = mid; up ? y > ye : y < ye; y -= sgn * 0.25f)
                        {
                            var p = new Vector2(L - A * Mathf.Sin(kk * (y - mid)), y);
                            Seg(prev, p); prev = p;
                        }
                        Seg(prev, new(L, ye));
                        Quad(new(L, ye), new(L, E), new(L + r, E));
                        prev = new(L + r, E);
                        for (float x = L + r; x < cx; x += 0.25f)
                        {
                            var p = new Vector2(x, E - sgn * A * Mathf.Sin(kk * (x - L - r)));
                            Seg(prev, p); prev = p;
                        }
                        Seg(prev, new(cx, E));
                        break;
                    }
                    default: // Air
                    {
                        float c = 1.2f * u;
                        if (up) { Seg(new(L, mid), new(L, T + c)); Quad(new(L, T + c), new(L, T), new(L + c, T)); Seg(new(L + c, T), new(cx, T)); }
                        else
                        {
                            float r = 0.75f * u;
                            Seg(new(L, mid), new(L, B));
                            for (int i = 0; i <= 80; i++)   // a curl outside the corner: one turn round (L - r, B)
                            {
                                float a = i / 80f * Mathf.PI * 2f;
                                left.Add(new Vector2(L - r + r * Mathf.Cos(a), B + r * Mathf.Sin(a)));
                            }
                            Seg(new(L, B), new(cx, B));
                        }
                        break;
                    }
                }
            }
            void Stamp(Vector2 p)
            {
                int x0 = Mathf.FloorToInt(p.x - 0.5f), y0 = Mathf.FloorToInt(p.y - 0.5f);
                for (int ty = y0; ty < y0 + 2; ty++)
                    for (int tx = x0; tx < x0 + 2; tx++)
                        if (tx >= 0 && ty >= 0 && tx < w && ty < h) px[(h - 1 - ty) * w + tx] = true;
            }
            foreach (var p in left) { Stamp(p); Stamp(new Vector2(w - p.x, p.y)); }
            var tex = MakeTexture(w, h, (x, y) => px[y * w + x] ? Color.white : Color.clear);
            int half = w / 2;
            return (Sprite.Create(tex, new Rect(0, 0, half, h), new Vector2(0.5f, 0.5f), 1f),
                    Sprite.Create(tex, new Rect(half, 0, w - half, h), new Vector2(0.5f, 0.5f), 1f));
        }

        // ------------------------------------------------------------------ helpers

        static Sprite Make(int w, int h, System.Func<int, int, Color> at, FilterMode filter = FilterMode.Point)
        {
            var tex = MakeTexture(w, h, at, filter);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
        }

        static Texture2D MakeTexture(int w, int h, System.Func<int, int, Color> at, FilterMode filter = FilterMode.Point)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = at(x, y);
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Destroys a sprite made per screen (the tablets' stone, rim and line) with its texture.</summary>
        public static void Free(Sprite s)
        {
            if (s == null) return;
            var t = s.texture;
            Object.Destroy(s);
            if (t != null) Object.Destroy(t);
        }
    }
}
