using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Rifts
{
    /// <summary>
    /// A Rift's tear on the texel grid (the user's picks, group 4, 2026-10-26 - "shimmering rim",
    /// "drawn, then squeezed"). The aperture the hub is glimpsed through is cut from the SAME
    /// curve the rim is drawn on (Spr.TearHalfWidth), at body density, so the hole and its edge
    /// can never disagree. No halo: the room's light pool round the tear (its Glow) is the glow.
    /// </summary>
    public static class RiftShape
    {
        public static int HalfHeight => Mathf.RoundToInt(Rift.Height * 0.5f * TexelFx.Body);

        /// <summary>Half the tear's width, in texels, at row <paramref name="y"/> from its middle.</summary>
        public static float HalfWidth(int y, float squeezeW = 1f, float squeezeH = 1f)
        {
            float hh = HalfHeight * Mathf.Max(0.01f, squeezeH);
            if (Mathf.Abs(y) > hh) return -1f;
            return Spr.TearHalfWidth(y / hh) * Rift.Width * 0.5f * TexelFx.Body * squeezeW;
        }

        static Sprite _aperture;

        /// <summary>The mask the view is seen through: the tear, filled, one texel inside the rim.</summary>
        public static Sprite Aperture
        {
            get
            {
                if (_aperture != null) return _aperture;
                int hh = HalfHeight, hw = Mathf.CeilToInt(Rift.Width * 0.5f * TexelFx.Body);
                int w = hw * 2 + 1, h = hh * 2 + 1;
                var px = new Color32[w * h];
                for (int y = -hh; y <= hh; y++)
                {
                    float half = HalfWidth(y);
                    for (int x = -hw; x <= hw; x++)
                        if (half > 0f && Mathf.Abs(x) <= half) px[(y + hh) * w + x + hw] = new Color32(255, 255, 255, 255);
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                tex.SetPixels32(px);
                tex.Apply();
                return _aperture = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), TexelFx.Body, 0, SpriteMeshType.FullRect);
            }
        }
    }

    /// <summary>
    /// The tear's shape while it opens (the user's pick, 2026-12-07: "point, line, tear"), shared by the rim and the
    /// aperture so they cannot disagree. <c>t</c> counts <see cref="Tuning.RiftOpening.Seconds"/> from the point of light
    /// (negative while the air is drawn in; past 1 it stands open).
    /// </summary>
    public static class RiftOpening
    {
        static float EaseOut3(float p) { p = Mathf.Clamp01(p); return 1f - (1f - p) * (1f - p) * (1f - p); }
        static float BackOut(float p)
        {
            p = Mathf.Clamp01(p); float c1 = Tuning.RiftOpening.Overshoot, c3 = c1 + 1f, q = p - 1f;
            return 1f + c3 * q * q * q + c1 * q * q;
        }

        /// <param name="sw">The width, a share of the tear's (0 before the line).</param>
        /// <param name="sh">The height, a share of the tear's.</param>
        /// <param name="white">How far the rim is lit white (it cools to its shimmer once open).</param>
        /// <param name="pool">The room's light pool, a share of its full strength.</param>
        public static void At(float t, out float sw, out float sh, out float white, out float pool)
        {
            const float pt = Tuning.RiftOpening.Point, rip = Tuning.RiftOpening.Rip, line = Tuning.RiftOpening.LineWidth;
            if (t < pt) { sw = sh = 0f; white = 1f; pool = Mathf.Clamp01(t / pt) * 0.15f; return; }
            if (t < rip)
            {
                float p = (t - pt) / (rip - pt);
                sw = line; sh = Mathf.Max(0.05f, EaseOut3(p)); white = 1f; pool = 0.15f + p * 0.2f; return;
            }
            if (t < 1f)
            {
                float p = (t - rip) / (1f - rip);
                sw = line + (1f - line) * BackOut(p); sh = 1f; white = 1f - p * 0.85f; pool = 0.35f + 0.65f * p * p * (3f - 2f * p); return;
            }
            sw = sh = 1f; pool = 1f;
            white = 0.15f * Mathf.Clamp01(1f - (t - 1f) * Tuning.RiftOpening.Seconds / Tuning.RiftOpening.WhiteFade);
        }

        /// <summary>Seconds since the rip (negative before it).</summary>
        public static float SinceRip(float t) => (t - Tuning.RiftOpening.Rip) * Tuning.RiftOpening.Seconds;

        /// <summary>The hub's light spilling out at the rip: 1 at the rip, fading to 0.</summary>
        public static float Spill(float t)
        {
            float s = SinceRip(t);
            return s < 0f ? 0f : Mathf.Clamp01(1f - s / Tuning.RiftOpening.Spill);
        }
    }

    /// <summary>
    /// The tear's lit edge: white-cyan texels shimmering one by one round the tear with a cyan line
    /// inside them, and flakes drifting up off its sides. Sealed (a Red Rift), it throbs ember and
    /// wound-red instead. When the tear OPENS (a Collapsing Rift holding, a Red Rift broken) the rim
    /// is drawn again up both sides from the foot, white.
    ///
    /// It also draws the tear's first opening (<see cref="RiftOpening"/>): the air drawn in to a point, the point of
    /// light, the white line, the rim as the line is pulled apart, and at the rip the hub's light washing the opening,
    /// slivers blown off and a burst of flakes. A Red Rift does all of it in ember; a Collapsing one flickers through it.
    /// </summary>
    public class RiftRim : TexelPicture
    {
        [SerializeField] Rift _r;
        [SerializeField] float _openAt = -10f;

        static readonly Color32 Ember = new(255, 56, 41, 255), Wound = new(140, 15, 20, 255);
        static readonly Color32 HotRift = new(255, 255, 255, 255), HotEmber = new(255, 214, 190, 255), SpillC = new(255, 240, 216, 255), SpillEmber = new(255, 176, 150, 255), Grit = new(112, 108, 122, 255);
        static readonly Color32[] EmberRamp = { new(255, 230, 214, 255), new(255, 150, 120, 255), new(255, 56, 41, 255), new(190, 30, 26, 255), new(140, 15, 20, 255), new(70, 8, 10, 255) };

        /// <summary>The rim drawn up both sides from the foot, now.</summary>
        public void Open() => _openAt = Age;

        static float H(int a, int b, int c = 0) => FireArt.Hash(a, b, c);

        protected override bool Draw()
        {
            if (_r == null) _r = GetComponentInParent<Rift>();
            if (_r == null) return false;
            float a = _r.RimAlpha;
            if (a <= 0f) return false;
            bool sealedRed = _r.Sealed;
            var ramp = sealedRed ? EmberRamp : TexelFx.Rift;
            var hot = sealedRed ? HotEmber : HotRift;
            int hh = RiftShape.HalfHeight;
            float t = _r.OpenT, since = RiftOpening.SinceRip(t);
            RiftOpening.At(t, out float sw, out float sh, out float white, out _);

            // the air drawn in to where it will tear
            if (t < 0f)
            {
                float q = Mathf.Clamp01(1f + t * Tuning.RiftOpening.Seconds / Tuning.RiftOpening.Air);
                for (int k = 0; k < Tuning.RiftOpening.AirFlecks; k++)
                {
                    float a0 = H(k, 81) * 6.283f, r = (26f + H(k, 82) * 20f) * (1f - q * q), ang = a0 + q * 1.3f;
                    float x = Mathf.Cos(ang) * r, y = Mathf.Sin(ang) * r * 1.2f;
                    var c = k % 3 != 0 ? Grit : ramp[2];
                    Over(Mathf.RoundToInt(x), Mathf.RoundToInt(y), c, a * (0.35f + 0.6f * q));
                    Over(Mathf.RoundToInt(x - Mathf.Cos(ang) * 1.5f), Mathf.RoundToInt(y - Mathf.Sin(ang) * 1.8f), c, a * (0.35f + 0.6f * q) * 0.4f);
                }
                return true;
            }

            // the point of light: growing, then shrinking into the line
            if (t < Tuning.RiftOpening.Rip)
            {
                float pt = Tuning.RiftOpening.Point, p = t < pt ? t / pt : (t - pt) / (Tuning.RiftOpening.Rip - pt);
                float fr = t < pt ? 1f + p * 4f : 5f * (1f - p), fa = t < pt ? 0.4f + 0.6f * p : 1f - p;
                Flare(fr, a * fa, ramp, hot);
            }

            // the hub's light spilling out at the rip, over the opening
            float spill = RiftOpening.Spill(t);
            if (spill > 0f)
                for (int y = -hh; y <= hh; y++)
                {
                    float half = RiftShape.HalfWidth(y, sw, sh); if (half <= 0f) continue;
                    int f = Mathf.FloorToInt(half);
                    for (int x = -f; x <= f; x++) Over(x, y, sealedRed ? SpillEmber : SpillC, a * spill * Tuning.RiftOpening.SpillAlpha * (sealedRed ? 0.7f : 1f));
                }

            float open = Mathf.Clamp01((Age - _openAt) / 0.6f);
            bool opening = Age - _openAt < 0.9f;
            int frame = Mathf.FloorToInt(Age * 10f);
            float throb = 0.5f + 0.5f * Mathf.Sin(Age * 1.6f);
            float hhNow = Mathf.Max(1f, hh * sh);

            if (sw > 0f)
            {
                float prev = -1f;
                for (int y = -hh; y <= hh; y++)
                {
                    float half = RiftShape.HalfWidth(y, sw, sh);
                    if (half <= 0f) { prev = -1f; continue; }
                    float s = (y + hh) / (2f * hh);                 // 0 at the foot, 1 at the top
                    float tip = Mathf.Clamp01((1f - Mathf.Abs(y / hhNow)) * 6f);
                    int edge = Mathf.RoundToInt(half);
                    // Join to the row below, so the curve has no gaps where it widens fast.
                    int from = prev < 0f ? edge : Mathf.Min(edge, Mathf.RoundToInt(prev)), to = prev < 0f ? edge : Mathf.Max(edge, Mathf.RoundToInt(prev));
                    prev = half;
                    for (int side = -1; side <= 1; side += 2)
                        for (int e = from; e <= to; e++)
                        {
                            Color32 outer, inner;
                            if (sealedRed)
                            {
                                outer = Lerp(Wound, Ember, throb); inner = Wound;
                            }
                            else
                            {
                                outer = H(e * side, y, frame) > 0.3f ? ramp[0] : ramp[2];
                                inner = ramp[2];
                                // The tracer: rows below the climbing front lit white as it passes.
                                if (opening && s < open) outer = inner = ramp[0];
                            }
                            if (white > 0f) { outer = Lerp(outer, hot, white); inner = Lerp(inner, hot, white * 0.85f); }
                            Over(side * e, y, outer, a * tip);
                            Over(side * (e - 1), y, inner, a * tip * 0.9f);
                        }
                }
            }

            // slivers blown off as it is pulled apart
            if (since >= 0f && since < Tuning.RiftOpening.SliverSeconds)
                for (int k = 0; k < Tuning.RiftOpening.Slivers; k++)
                {
                    int side = k % 2 == 1 ? 1 : -1;
                    float y0 = (H(k, 21) - 0.5f) * hh * 1.3f, v = 26f + H(k, 22) * 30f, d = v * (1f - Mathf.Exp(-since * 4f)) / 4f;
                    float x = side * (2f + d), y = y0 + since * 6f - since * since * 14f, fade = 1f - since / Tuning.RiftOpening.SliverSeconds;
                    var c = At(ramp, 0.05f + since);
                    for (int j = 0; j < 3; j++) Over(Mathf.RoundToInt(x - side * j), Mathf.RoundToInt(y), c, a * fade * (1f - j * 0.3f));
                }
            // and a burst of flakes thrown off the rim
            if (since >= 0f && since < Tuning.RiftOpening.BurstSeconds)
                for (int k = 0; k < Tuning.RiftOpening.BurstFlakes; k++)
                {
                    float y0 = (H(k, 71) - 0.5f) * hh * 1.6f, v = 14f + H(k, 72) * 24f, d = v * (1f - Mathf.Exp(-since * 2.5f)) / 2.5f;
                    int side = k % 2 == 1 ? 1 : -1, yi = Mathf.RoundToInt(y0);
                    float half = Mathf.Max(1f, RiftShape.HalfWidth(yi));
                    Over(side * Mathf.RoundToInt(half + 1f + d), Mathf.RoundToInt(y0 + since * 7f), At(ramp, 0.05f + since * 0.6f), a * (1f - since / Tuning.RiftOpening.BurstSeconds));
                }

            // Flakes drifting up and out off the sides, once it is open.
            float drift = t >= 1f ? 1f : Mathf.Clamp01((t - 0.6f) / 0.4f);
            if (drift > 0f)
                for (int k = 0; k < 8; k++)
                {
                    float age = Mathf.Repeat(Age * 0.5f + H(k, 3), 1f);
                    int side = H(k, 4) > 0.5f ? 1 : -1;
                    int y0 = Mathf.RoundToInt(-hh * 0.6f + H(k, 5) * hh * 1.3f);
                    float half = Mathf.Max(0f, RiftShape.HalfWidth(y0, sw, sh));
                    int x = side * Mathf.RoundToInt(half + 2f + age * 6f + H(k, 6) * 3f), y = y0 + Mathf.RoundToInt(age * 10f);
                    Over(x, y, sealedRed ? Ember : At(ramp, 0.1f + age * 0.7f), a * drift * (1f - age));
                }
            return true;
        }

        /// <summary>A four-armed point of light at the tear's middle.</summary>
        void Flare(float r, float alpha, Color32[] ramp, Color32 hot)
        {
            if (alpha <= 0f) return;
            Over(0, 0, hot, alpha);
            int n = Mathf.RoundToInt(r);
            for (int k = 1; k <= n; k++)
            {
                var c = At(ramp, k / (r + 1f) * 0.6f);
                float fa = alpha * (1f - k / (r + 1f));
                int ky = Mathf.RoundToInt(k * 1.4f);
                Over(k, 0, c, fa); Over(-k, 0, c, fa); Over(0, ky, c, fa); Over(0, -ky, c, fa);
            }
            if (r > 2f) { var d = At(ramp, 0.3f); for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) Over(sx, sy, d, alpha * 0.6f); }
        }
    }
}
