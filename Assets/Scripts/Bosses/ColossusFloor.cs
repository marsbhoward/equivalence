using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Colossus;

namespace Convergence.Bosses
{
    /// <summary>
    /// The Colossus's floor, at body density over the whole room, redrawn every frame: the warnings in the one
    /// floor-tell language (two fills meeting two-thirds of the way as the blow lands - SortingOrders' danger
    /// layer), the wave step's rings, and the shadows of everything it lifts. A lifted foot's shadow tightens and
    /// darkens as it comes down. Also builds the still ground under it - the room has lain under it a long time.
    /// </summary>
    public class ColossusFloor : TexelPicture
    {
        static readonly Color32 Red = new(216, 69, 47, 255), Hot = new(255, 220, 180, 255), Pale = new(230, 240, 255, 255),
                                Rim = new(233, 220, 194, 255), Black = new(0, 0, 0, 255);

        [SerializeField] Colossus _boss;
        const float B = TexelFx.Body;

        public static ColossusFloor Build(Transform look, Colossus boss)
        {
            var go = new GameObject("colossus.floor");
            go.transform.SetParent(look, false);
            go.transform.position = Vector3.zero;
            int hw = Mathf.CeilToInt(Arena.HalfExtents.x * B) + 4, hh = Mathf.CeilToInt(Arena.HalfExtents.y * B) + 4;
            var f = Attach<ColossusFloor>(go.transform, "floor", Vector2.zero, hw, hh, hh, SortingOrders.GroundDanger, clip: true);
            f._boss = boss;
            return f;
        }

        Colossus Boss => _boss;

        static bool Pincer(float d, float p) => d <= 2f / 3f * p || d >= 1f - 1f / 3f * p;

        protected override bool Draw()
        {
            var b = Boss;
            if (b == null) return false;
            bool any = false;
            any |= Shadows(b);
            foreach (var t in b.Tells) { Tell(t); any = true; }
            foreach (var w in b.Waves) { if (w.Delay <= 0f) { Ring(w); any = true; } }
            return any;
        }

        // ------------------------------------------------------------------ shadows

        bool Shadows(Colossus b)
        {
            if (b.Dormant) return false;
            foreach (var f in b.Feet)
            {
                if (b.KneelK > 0f) continue;
                if (f.Z > 0.01f) Ellipse(f.At.x, f.At.y, T.FootW + 0.6f, T.FootD + 0.7f, f.Z);
                else Soft(f.At.x - 1.33f, f.At.y + 0.4f, f.At.x + 2.15f, f.At.y - 1.04f, 0.45f);
            }
            if (b.KneelK > 0f)
                foreach (var f in b.Feet)
                    Soft(f.At.x - 1.09f, f.At.y - 1.2f, f.At.x + 1.69f, f.At.y - 2.96f + (1f - b.KneelK) * 1.9f, 0.45f * b.KneelK);
            foreach (var f in b.Fists)
            {
                if (f.St == Colossus.FistSt.Waiting) continue;
                if (f.Z > 0.01f) Ellipse(f.At.x, f.At.y, T.FistW + 0.4f, T.FistD + 0.4f, f.Z);
                else Soft(f.At.x - 1.16f, f.At.y + 0.6f, f.At.x + 1.92f, f.At.y - 1.19f, 0.45f);
            }
            return true;
        }

        /// <summary>The shadow under something lifted: smaller and fainter the higher it is.</summary>
        void Ellipse(float x, float y, float w, float d, float z)
        {
            float k = Mathf.Clamp(1f - z / 9f, 0.35f, 1f), a = 0.18f + 0.3f * k;
            float rx = w / 2f * (0.7f + 0.3f * k) * B, ry = d / 2f * (0.7f + 0.3f * k) * B;
            int cx = Mathf.RoundToInt(x * B), cy = Mathf.RoundToInt(y * B);
            for (int dy = -Mathf.CeilToInt(ry); dy <= ry; dy++)
            {
                int half = Mathf.RoundToInt(rx * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy / (ry * ry))));
                for (int dx = -half; dx < half; dx++) Over(cx + dx, cy + dy, Black, a);
            }
        }

        /// <summary>A contact shadow cast down and to the right, its edges soft.</summary>
        void Soft(float x0, float yTop, float x1, float yBot, float a)
        {
            int ax = Mathf.RoundToInt(x0 * B), bx = Mathf.RoundToInt(x1 * B), ay = Mathf.RoundToInt(yBot * B), by = Mathf.RoundToInt(yTop * B);
            for (int y = ay; y < by; y++)
                for (int x = ax; x < bx; x++)
                {
                    int e = Mathf.Min(Mathf.Min(x - ax, bx - x), Mathf.Min(y - ay, by - y));
                    Over(x, y, Black, a * Mathf.Clamp01(e / 9f));
                }
        }

        // ------------------------------------------------------------------ the warnings

        void Tell(Colossus.Tell t)
        {
            float flash = Mathf.Clamp01(t.Flash / 0.22f);
            switch (t.Kind)
            {
                case Colossus.TellKind.Disc:
                {
                    int cx = Mathf.RoundToInt(t.At.x * B), cy = Mathf.RoundToInt(t.At.y * B);
                    float R = t.Radius * B;
                    int e = Mathf.CeilToInt(R);
                    for (int dy = -e; dy <= e; dy++)
                        for (int dx = -e; dx <= e; dx++)
                        {
                            float d = Mathf.Sqrt(dx * dx + dy * dy) / R;
                            if (d > 1f) continue;
                            if (t.Done) Over(cx + dx, cy + dy, Hot, 0.5f * flash);
                            else if (Pincer(d, t.P)) Over(cx + dx, cy + dy, Red, 0.32f);
                        }
                    if (!t.Done)
                        for (float a = 0f, k = 0; a < Mathf.PI * 2f; a += 0.9f / R, k++)
                            if (k % 3 != 0) Over(cx + Mathf.RoundToInt(Mathf.Cos(a) * R), cy + Mathf.RoundToInt(Mathf.Sin(a) * R), Red, 0.95f);
                    break;
                }
                case Colossus.TellKind.Rect:
                {
                    int x0 = Mathf.RoundToInt((t.At.x - t.W / 2f) * B), x1 = Mathf.RoundToInt((t.At.x + t.W / 2f) * B);
                    int y0 = Mathf.RoundToInt((t.At.y - t.D / 2f) * B), y1 = Mathf.RoundToInt((t.At.y + t.D / 2f) * B);
                    float hx = (x1 - x0) / 2f, hy = (y1 - y0) / 2f, mx = (x0 + x1) / 2f, my = (y0 + y1) / 2f;
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            if (t.Done) { Over(x, y, Hot, 0.55f * flash); continue; }
                            float u = Mathf.Max(Mathf.Abs((x + 0.5f - mx) / hx), Mathf.Abs((y + 0.5f - my) / hy));
                            if (Pincer(u, t.P)) Over(x, y, Red, 0.36f);
                        }
                    if (!t.Done)
                    {
                        for (int x = x0; x < x1; x += 3) { Over(x, y0, Red, 0.95f); Over(x + 1, y0, Red, 0.95f); Over(x, y1 - 1, Red, 0.95f); Over(x + 1, y1 - 1, Red, 0.95f); }
                        for (int y = y0; y < y1; y += 3) { Over(x0, y, Red, 0.95f); Over(x0, y + 1, Red, 0.95f); Over(x1 - 1, y, Red, 0.95f); Over(x1 - 1, y + 1, Red, 0.95f); }
                    }
                    break;
                }
                case Colossus.TellKind.Lane:
                    if (!t.Done) Lane(t);
                    break;
                case Colossus.TellKind.Arc:
                    Arc(t, Mathf.Clamp01(t.Flash / 0.18f));
                    break;
            }
        }

        /// <summary>The wave step's tell: ripples rolling out round the foot, faster as it nears; each opening a
        /// pale lane out to the room's edge - where to stand when the ring rolls out.</summary>
        void Lane(Colossus.Tell t)
        {
            float cx = t.At.x * B, cy = t.At.y * B;
            for (int y = -Cy; y < H - Cy; y += 2)
                for (int x = -Cx; x < W - Cx; x += 2)
                {
                    float ox = x + 1 - cx, oy = y + 1 - cy, d = Mathf.Sqrt(ox * ox + oy * oy) / B, a = Mathf.Atan2(oy, ox);
                    bool gap = false;
                    foreach (var g in t.Gaps) if (Colossus.AngDiffOf(a, g) < T.WaveGap) gap = true;
                    if (gap)
                    {
                        if (d > 1.2f && ((x + y) & 7) == 0) Cell(x, y, Pale, 0.22f);
                        continue;
                    }
                    float ring = (d * 1.6f - t.P * 6f) % 1f;
                    if (d < 16f && d > 1.4f && ring > 0f && ring < 0.12f + 0.25f * t.P) Cell(x, y, Red, 0.12f + 0.3f * t.P);
                }
            foreach (var g in t.Gaps)
                foreach (int e in new[] { -1, 1 })
                {
                    float a = g + e * T.WaveGap;
                    for (float d = 1.4f; d < 16f; d += 0.12f)
                    {
                        if (Mathf.FloorToInt(d * 4f) % 3 == 0) continue;
                        Over(Mathf.RoundToInt(cx + Mathf.Cos(a) * d * B), Mathf.RoundToInt(cy + Mathf.Sin(a) * d * B), Pale, 0.85f);
                    }
                }
        }

        /// <summary>A swat: the curved strip of floor the hand will cross, round the body's pivot. Two fills meet
        /// two-thirds along it, from the arm's own end and the far end; an arrow at the start shows the way.</summary>
        void Arc(Colossus.Tell t, float flash)
        {
            var c = T.SwatPivot;
            float lo = Mathf.Min(t.A0, t.A1), hi = Mathf.Max(t.A0, t.A1);
            float rOut = (t.R + T.SwatHalf) * B;
            int y0 = Mathf.Max(-Cy, Mathf.FloorToInt(c.y * B - rOut)), y1 = Mathf.Min(H - Cy, Mathf.CeilToInt(c.y * B));
            for (int y = y0; y < y1; y += 2)
                for (int x = -Cx; x < W - Cx; x += 2)
                {
                    float ux = (x + 1) / B - c.x, uy = c.y - (y + 1) / B;
                    float r = Mathf.Sqrt(ux * ux + uy * uy), a = Mathf.Atan2(ux, uy);
                    if (a < lo || a > hi) continue;
                    float off = Mathf.Abs(r - t.R);
                    if (off > T.SwatHalf) continue;
                    if (!t.Done && off > T.SwatHalf - 0.12f) { if (((x + y) % 6 + 6) % 6 < 4) Cell(x, y, Red, 0.95f, 1); continue; }
                    float d = (a - t.A0) / (t.A1 - t.A0);
                    if (t.Done) Cell(x, y, Hot, 0.4f * flash);
                    else if (Pincer(d, t.P)) Cell(x, y, Red, 0.32f);
                }
            if (!t.Done)
            {
                float a0 = t.A0 - t.From * 0.06f;
                int ax = Mathf.RoundToInt((c.x + t.R * Mathf.Sin(a0)) * B), ay = Mathf.RoundToInt((c.y - t.R * Mathf.Cos(a0)) * B);
                for (int i = 0; i < 9; i++)
                {
                    int h = 8 - i;
                    for (int j = -h; j <= h; j++) Over(ax - t.From * i, ay + j, Pale, 0.9f);
                }
            }
        }

        void Cell(int x, int y, Color32 c, float a, int h = 2)
        {
            for (int j = 0; j < h; j++) { Over(x, y + j, c, a); Over(x + 1, y + j, c, a); }
        }

        /// <summary>A wave step's ring rolling out, broken at its opening, a pale lip on each edge.</summary>
        void Ring(Colossus.Wave w)
        {
            float cx = w.At.x * B, cy = w.At.y * B, R = w.R * B, th = T.WaveThick * B;
            if (R < 1f) return;
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.6f / Mathf.Max(R, 8f))
            {
                if (Colossus.AngDiffOf(a, w.Gap) < T.WaveGap) continue;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (float k = -th; k <= th; k += 1f)
                {
                    bool edge = Mathf.Abs(k) > th - 2f;
                    Over(Mathf.RoundToInt(cx + ca * (R + k)), Mathf.RoundToInt(cy + sa * (R + k)), edge ? Rim : Red, edge ? 1f : 0.75f);
                }
            }
        }

        // ------------------------------------------------------------------ the still ground

        /// <summary>The ground it has lain on a long time, built once at body density: cracked slabs and a few
        /// missing round the feet, moss grown out over the floor. Darkening and pale lips only, so it sits on any
        /// biome's floor.</summary>
        public static SpriteRenderer Ground(Transform look)
        {
            int x0 = Mathf.RoundToInt(-Arena.HalfExtents.x * B), x1 = -x0, y0 = Mathf.RoundToInt(-1.2f * B), y1 = Mathf.RoundToInt(4.6f * B);
            int w = x1 - x0, h = y1 - y0;
            var px = new Color32[w * h];
            void Put(int x, int y, Color32 c, float a)
            {
                x -= x0; y -= y0;
                if (x < 0 || y < 0 || x >= w || y >= h) return;
                var o = px[y * w + x];
                if (o.a == 0) { c.a = (byte)(a * 255f); px[y * w + x] = c; return; }
                float oa = o.a / 255f, na = a + oa * (1f - a), k = a / na;
                px[y * w + x] = new Color32((byte)(c.r * k + o.r * (1f - k)), (byte)(c.g * k + o.g * (1f - k)), (byte)(c.b * k + o.b * (1f - k)), (byte)(na * 255f));
            }
            var dark = new Color32(0, 0, 0, 255);
            var lip = new Color32(200, 205, 214, 255);
            // cracked and missing slabs, one unit each, nearest the feet most
            for (int ty = 0; ty < 5; ty++)
                for (int tx = -11; tx < 11; tx++)
                {
                    float near = Mathf.Min(Mathf.Min(Mathf.Abs(tx + 0.5f + 4.2f), Mathf.Abs(tx + 0.5f - 4.2f)), Mathf.Abs(tx + 0.5f) + 1f) + ty * 0.7f;
                    float hv = ColossusPainter.Hash(tx, ty, 404);
                    if (hv > 0.55f - near * 0.13f) continue;
                    int sx0 = Mathf.RoundToInt(tx * B), sx1 = Mathf.RoundToInt((tx + 1) * B), sy1 = Mathf.RoundToInt((4 - ty) * B), sy0 = Mathf.RoundToInt((3 - ty) * B);
                    if (hv < 0.07f && near < 2.2f)
                    {
                        for (int y = sy0 + 1; y < sy1 - 2; y++)
                            for (int x = sx0 + 2; x < sx1 - 1; x++)
                                Put(x, y, y < sy0 + 4 ? lip : dark, y < sy0 + 4 ? 0.35f : y > sy1 - 6 ? 0.85f : 0.65f);
                        continue;
                    }
                    for (int k = 0; k < 2 + (hv < 0.25f ? 1 : 0); k++)
                    {
                        float x = sx0 + (sx1 - sx0) * ColossusPainter.Hash(k, tx * 7 + ty, 405), y = sy1 - 1;
                        float a = -Mathf.PI / 2f + (ColossusPainter.Hash(k, tx + ty, 406) - 0.5f) * 1.2f;
                        for (int i = 0; i < 60 && y > sy0 + 1 && x > sx0 && x < sx1; i++)
                        {
                            a += (ColossusPainter.Hash(i, k + tx * 3 + ty * 11, 407) - 0.5f) * 0.5f;
                            x += Mathf.Cos(a); y += Mathf.Sin(a);
                            Put(Mathf.RoundToInt(x), Mathf.RoundToInt(y), dark, 0.6f);
                            Put(Mathf.RoundToInt(x) - 1, Mathf.RoundToInt(y) + 1, lip, 0.18f);
                        }
                    }
                }
            // moss grown out over the floor round each foot
            foreach (float fx in new[] { -4.2f, 4.2f })
            {
                float cx = fx * B, cy = 2.6f * B, rx = 4.4f * B, ry = 1.6f * B;
                for (int y = Mathf.FloorToInt(cy - ry); y < cy + ry; y++)
                    for (int x = Mathf.FloorToInt(cx - rx); x < cx + rx; x++)
                    {
                        float e = ((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry);
                        if (e > 1f) continue;
                        float m = ColossusPainter.Fbm(x * 0.06f, y * 0.06f, 61) + (1f - e) * 0.45f;
                        if (m < 0.92f) continue;
                        var c = ColossusPainter.Moss[m < 0.96f ? 0 : ColossusPainter.Fbm(x * 0.2f, y * 0.2f, 62) < 0.5f ? 1 : 2];
                        Put(x, y, c, 0.9f);
                    }
            }
            // the toppled block's shadow, down and to the right of where it lies (the Knight's block, round 6)
            for (int y = Mathf.RoundToInt(2.2f * B); y < Mathf.RoundToInt(2.6f * B); y++)
                for (int x = Mathf.RoundToInt(-1.3f * B); x < Mathf.RoundToInt(1.85f * B); x++)
                    Put(x, y, dark, 0.35f);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(px);
            tex.Apply();
            var go = new GameObject("colossus.ground");
            go.transform.SetParent(look, false);
            go.transform.position = new Vector3(x0 / B, y0 / B, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, B, 0, SpriteMeshType.FullRect);
            sr.sortingOrder = SortingOrders.GroundCarved;
            go.AddComponent<OwnedTexture>().Tex = tex;
            return sr;
        }
    }

    /// <summary>Frees a texture made at runtime with its object.</summary>
    public class OwnedTexture : MonoBehaviour
    {
        public Texture2D Tex;
        void OnDestroy()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) Destroy(sr.sprite);
            if (Tex != null) Destroy(Tex);
        }
    }
}
