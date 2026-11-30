using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.UnparryableMark;

namespace Convergence.Combat
{
    /// <summary>
    /// THE UNPARRYABLE MARK (the user's pick, 2026-11-25, off the real-footage mock
    /// https://claude.ai/artifact/8QzZGZm1uvE1tCqXeq8gKx): a shot a parry can't take wears a thin violet
    /// OUTLINE following its own silhouette, just inside its edge, and violet cracks across it that re-form
    /// every frame, with specks flicking at the edge. Drawn OVER the shot and never past it, so the shot keeps
    /// its size and shape; off the texel grid, so it reads as volatile rather than as part of the art. Only the
    /// exceptions are marked - a shot with no mark can be parried.
    ///
    /// The outline is traced from the shot's DRAWN art: a sprite's solid texels (<see cref="On"/>), or the
    /// texels a picture paints for it (<see cref="Layer.Mark"/>, Mercurius's volley). The mask is upsampled to
    /// about a screen pixel a texel and smoothed, so the line runs off the grid round the shape. Frames are
    /// drawn once per shape and cached; each shot starts at its own frame so a pattern never flickers in step.
    /// </summary>
    public class UnparryableMark : MonoBehaviour
    {
        SpriteRenderer _shot, _sr;
        EnemyProjectile _projectile;
        int _phase;

        /// <summary>Mark <paramref name="shot"/> (an <see cref="EnemyProjectile"/>'s renderer): the outline follows
        /// whichever of its frames is showing.</summary>
        public static UnparryableMark On(SpriteRenderer shot, EnemyProjectile projectile)
        {
            if (shot == null) return null;
            var go = new GameObject("unparryable");
            go.transform.SetParent(shot.transform, false);
            var m = go.AddComponent<UnparryableMark>();
            m._shot = shot; m._projectile = projectile;
            m._sr = go.AddComponent<SpriteRenderer>();
            m._phase = Mathf.Abs(shot.GetEntityId().GetHashCode()) % T.Frames;
            return m;
        }

        void LateUpdate()
        {
            bool show = _shot != null && _shot.enabled && _shot.sprite != null && _shot.gameObject.activeInHierarchy
                        && (_projectile == null || _projectile.Hostile);   // one turned back on the enemies is the player's now
            var frames = show ? ForSprite(_shot.sprite, Mathf.Abs(_shot.transform.lossyScale.x)) : null;
            _sr.enabled = frames != null;
            if (frames == null) return;
            // a child of the shot at its own pivot, unscaled: the outline turns, flips and scales with it
            _sr.sprite = frames[(Time.frameCount % frames.Length + _phase) % frames.Length];
            _sr.flipX = _shot.flipX; _sr.flipY = _shot.flipY;
            _sr.sortingLayerID = _shot.sortingLayerID;
            _sr.sortingOrder = _shot.sortingOrder + 1;
        }

        // ------------------------------------------------------------------ a picture's marks (one sprite each)

        /// <summary>A pool of marks for a picture that paints many shots itself (Mercurius's volley): each frame,
        /// <see cref="Begin"/>, one <see cref="Mark"/> per shot with the texels it painted, then <see cref="End"/>.</summary>
        public sealed class Layer
        {
            readonly Transform _root;
            readonly List<SpriteRenderer> _pool = new();
            readonly List<Vector2Int> _cells = new();
            int _used;

            public Layer(Transform parent)
            {
                _root = new GameObject("unparryable-marks").transform;
                _root.SetParent(parent, false);
            }

            public void Begin() => _used = 0;

            /// <summary>One shot: <paramref name="cells"/> the texels painted for it, relative to the texel whose
            /// lower-left corner is <paramref name="corner"/> in the world; <paramref name="ppu"/> the picture's
            /// texels a world unit. <paramref name="outlined"/>: the picture adds a one-texel dark outline round
            /// what it paints, which is part of the shot's edge.</summary>
            public void Mark(List<Vector2Int> cells, Vector2 corner, float ppu, bool outlined, int seed, int layer, int order)
            {
                var frames = ForCells(cells, ppu, outlined);
                if (frames == null) return;
                if (_used == _pool.Count)
                {
                    var go = new GameObject("mark");
                    go.transform.SetParent(_root, false);
                    _pool.Add(go.AddComponent<SpriteRenderer>());
                }
                var sr = _pool[_used++];
                sr.sprite = frames[((seed & 0x7fffffff) % frames.Length + Time.frameCount % frames.Length) % frames.Length];
                sr.transform.SetPositionAndRotation(new Vector3(corner.x, corner.y, 0f), Quaternion.identity);
                sr.transform.localScale = Vector3.one;
                var s = _root.lossyScale;   // the picture's root may sit under a scaled parent
                sr.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, Mathf.Abs(s.x)), 1f / Mathf.Max(1e-4f, Mathf.Abs(s.y)), 1f);
                sr.sortingLayerID = layer;
                sr.sortingOrder = order;
                sr.enabled = true;
            }

            public void End() { for (int i = _used; i < _pool.Count; i++) _pool[i].enabled = false; }
        }

        // ------------------------------------------------------------------ shapes -> frames, cached

        static Dictionary<Sprite, Sprite[]> _bySprite;
        static Dictionary<long, Sprite[]> _byCells;

        /// <summary>The frames for a sprite's silhouette (its solid texels), at <paramref name="scale"/> in the world.</summary>
        static Sprite[] ForSprite(Sprite sprite, float scale)
        {
            _bySprite ??= new Dictionary<Sprite, Sprite[]>();
            if (_bySprite.TryGetValue(sprite, out var set)) return set;
            set = null;
            try
            {
                var rect = sprite.textureRect;
                var px = sprite.texture.GetPixels32();
                int tw = sprite.texture.width, x0 = (int)rect.x, y0 = (int)rect.y, w = (int)rect.width, h = (int)rect.height;
                var mask = new bool[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        mask[y * w + x] = px[(y0 + y) * tw + x0 + x].a > T.SolidAlpha;
                set = Build(mask, w, h, sprite.pivot, sprite.pixelsPerUnit, sprite.pixelsPerUnit / Mathf.Max(1e-4f, scale));
            }
            catch (UnityException) { set = null; }   // not readable: no mark
            _bySprite[sprite] = set;
            return set;
        }

        /// <summary>The frames for painted texels (see <see cref="Layer.Mark"/>), keyed by the shape itself.</summary>
        static Sprite[] ForCells(List<Vector2Int> cells, float ppu, bool outlined)
        {
            if (cells == null || cells.Count == 0) return null;
            long key = outlined ? 1469598103934665603L : 7809847782465536322L;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var c in cells)
            {
                minX = Mathf.Min(minX, c.x); minY = Mathf.Min(minY, c.y); maxX = Mathf.Max(maxX, c.x); maxY = Mathf.Max(maxY, c.y);
            }
            int g = outlined ? 1 : 0;
            minX -= g; minY -= g; maxX += g; maxY += g;
            int w = maxX - minX + 1, h = maxY - minY + 1;
            var mask = new bool[w * h];
            foreach (var c in cells)
                for (int dy = -g; dy <= g; dy++)
                    for (int dx = -g; dx <= g; dx++)
                    {
                        if (dx != 0 && dy != 0) continue;   // the outline is the four neighbours
                        mask[(c.y + dy - minY) * w + (c.x + dx - minX)] = true;
                    }
            for (int i = 0; i < mask.Length; i++) key = (key ^ (mask[i] ? 1 : 0)) * 1099511628211L;
            key = (((key ^ w) * 1099511628211L) ^ h) * 1099511628211L ^ minX * 31L ^ minY * 131L ^ (long)(ppu * 100f) * 7L;
            _byCells ??= new Dictionary<long, Sprite[]>();
            if (_byCells.TryGetValue(key, out var set)) return set;
            set = Build(mask, w, h, new Vector2(-minX, -minY), ppu, ppu);
            _byCells[key] = set;
            return set;
        }

        /// <summary>
        /// The mark's frames for a silhouette: <paramref name="mask"/> (<paramref name="w"/> x <paramref name="h"/>
        /// texels), its pivot in texels from the lower-left corner, the sprite's pixels a unit, and its texels a WORLD
        /// unit (which sets the upsampling to about a screen pixel each).
        /// </summary>
        static Sprite[] Build(bool[] mask, int w, int h, Vector2 pivot, float spritePpu, float worldPpu)
        {
            int f = Mathf.Clamp(Mathf.RoundToInt(T.Ppu / Mathf.Max(1f, worldPpu)), 2, 10);
            const int Pad = 2;
            int W = w * f + Pad * 2, Hh = h * f + Pad * 2;
            // the silhouette, smoothed: bilinear over the texel mask, in at half
            var inside = new bool[W * Hh];
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f - Pad) / f - 0.5f, v = (y + 0.5f - Pad) / f - 0.5f;
                    int u0 = Mathf.FloorToInt(u), v0 = Mathf.FloorToInt(v);
                    float fu = u - u0, fv = v - v0;
                    float m = M(mask, w, h, u0, v0) * (1 - fu) * (1 - fv) + M(mask, w, h, u0 + 1, v0) * fu * (1 - fv)
                            + M(mask, w, h, u0, v0 + 1) * (1 - fu) * fv + M(mask, w, h, u0 + 1, v0 + 1) * fu * fv;
                    inside[y * W + x] = m >= 0.5f;
                }
            // depth inside: the distance to the nearest pixel outside
            var edge = new List<Vector2Int>();
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W; x++)
                    if (!In(inside, W, Hh, x, y) && (In(inside, W, Hh, x - 1, y) || In(inside, W, Hh, x + 1, y) || In(inside, W, Hh, x, y - 1) || In(inside, W, Hh, x, y + 1)))
                        edge.Add(new Vector2Int(x, y));
            if (edge.Count == 0) return null;
            var depth = new float[W * Hh];
            int coreI = -1; float coreD = 0f;
            for (int i = 0; i < depth.Length; i++)
            {
                if (!inside[i]) continue;
                int x = i % W, y = i / W;
                float best = float.MaxValue;
                foreach (var e in edge) { float dx = e.x - x, dy = e.y - y; float d2 = dx * dx + dy * dy; if (d2 < best) best = d2; }
                depth[i] = Mathf.Sqrt(best);
                if (depth[i] > coreD) { coreD = depth[i]; coreI = i; }
            }
            if (coreI < 0) return null;
            var core = new Vector2(coreI % W + 0.5f, coreI / W + 0.5f);

            var set = new Sprite[T.Frames];
            var cover = new float[W * Hh];
            var px = new Color32[W * Hh];
            int key = (W * 73856093) ^ (Hh * 19349663) ^ edge.Count;
            for (int fr = 0; fr < T.Frames; fr++)
            {
                System.Array.Clear(cover, 0, cover.Length);
                // the outline: a band just inside the edge, all the way round the shape
                for (int i = 0; i < cover.Length; i++)
                    if (inside[i]) cover[i] = Mathf.Clamp01(T.LinePx + 1.5f - depth[i]);
                Cracks(cover, inside, W, Hh, core, fr, key);
                var c = T.Violet;
                for (int i = 0; i < px.Length; i++) { c.a = (byte)(Mathf.Clamp01(inside[i] ? cover[i] : 0f) * 255f); px[i] = c; }
                var tex = new Texture2D(W, Hh, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                set[fr] = Sprite.Create(tex, new Rect(0, 0, W, Hh), new Vector2((pivot.x * f + Pad) / W, (pivot.y * f + Pad) / Hh),
                                        spritePpu * f, 0, SpriteMeshType.FullRect);
                set[fr].hideFlags = HideFlags.HideAndDontSave;
            }
            return set;
        }

        static float M(bool[] mask, int w, int h, int x, int y) => x >= 0 && y >= 0 && x < w && y < h && mask[y * w + x] ? 1f : 0f;
        static bool In(bool[] inside, int W, int H, int x, int y) => x >= 0 && y >= 0 && x < W && y < H && inside[y * W + x];

        static float Hash(int a, int b, int c) => FireArt.Hash(a, b, c);

        /// <summary>One frame's cracks from the shape's deepest point out to its edge (three or four, sometimes
        /// forking), and three specks flicking just inside the edge - all clipped to the shape.</summary>
        static void Cracks(float[] cover, bool[] inside, int W, int H, Vector2 core, int f, int key)
        {
            float Reach(float a)
            {
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float t = 0f;
                while (t < W + H) { var p = core + d * (t + 0.5f); if (!In(inside, W, H, Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) break; t += 0.5f; }
                return t;
            }
            int n = 3 + (Hash(f, key, 1) > 0.5f ? 1 : 0);
            for (int k = 0; k < n; k++)
            {
                float a0 = Hash(f, key, 10 + k) * Mathf.PI * 2f, reach = Reach(a0);
                if (reach < 1.5f) continue;
                float len = reach * (0.75f + Hash(f, key, 20 + k) * 0.25f);
                Vector2 prev = core;
                const int seg = 4;
                for (int j = 1; j <= seg; j++)
                {
                    float d = len * j / seg, jit = (Hash(f, key * 7 + k, 30 + j) - 0.5f) * len * 0.3f;
                    var dir = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                    var p = core + dir * d + new Vector2(-dir.y, dir.x) * jit;
                    Stroke(cover, W, H, prev, p, T.CrackPx * 0.5f);
                    if (j == 2 && Hash(f, key, 40 + k) > 0.55f)
                    {
                        float fa = a0 + (Hash(f, key, 50 + k) - 0.5f) * 1.6f, fl = len * (0.25f + Hash(f, key, 60 + k) * 0.2f);
                        Stroke(cover, W, H, p, p + new Vector2(Mathf.Cos(fa), Mathf.Sin(fa)) * fl, T.CrackPx * 0.35f);
                    }
                    prev = p;
                }
            }
            for (int k = 0; k < 3; k++)
            {
                int age = (f + Mathf.FloorToInt(Hash(key, k, 70) * 6f)) % 6;
                float a = Hash((f + Mathf.FloorToInt(Hash(key, k, 70) * 6f)) / 6, key, 80 + k) * Mathf.PI * 2f;
                float at = Mathf.Max(0f, Reach(a) - 1.5f);
                var p = core + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * at;
                Stroke(cover, W, H, p, p, T.SpeckPx * (1f - age / 6f) + 0.4f);
            }
        }

        /// <summary>Anti-aliased coverage of a capsule of half-width <paramref name="r"/>, kept as a max.</summary>
        static void Stroke(float[] cover, int W, int H, Vector2 a, Vector2 b, float r)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 2)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 2)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 2));
            var d = b - a; float dd = Mathf.Max(1e-6f, d.sqrMagnitude);
            float rr = Mathf.Max(0.5f, r), k = r < 0.5f ? r / 0.5f : 1f;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(q, d) / dd);
                    float cov = Mathf.Clamp01(rr + 0.5f - (q - d * t).magnitude) * k;
                    int i = y * W + x;
                    if (cov > cover[i]) cover[i] = cov;
                }
        }
    }
}
