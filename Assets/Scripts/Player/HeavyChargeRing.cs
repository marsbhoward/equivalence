using UnityEngine;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// THE HEAVY'S TIMING, on the ground round the feet (COMBAT-DEPTH.md; the ring the user's pick on mock heavy1, the
    /// band and the verdict after their playthroughs, 2026-12-23: "difficult to tell if the timing was actually correct").
    ///
    ///   THE BAND     where the ring must be let go: exactly as WIDE as the perfect window is long, the ring crossing it at
    ///                one speed. (It was a line the ring reached as the window OPENED, so letting go as they met was
    ///                early half the time.)
    ///   THE RING     gold, closing; white and thick inside the band; past it, rust, and closing on.
    ///   THE VERDICT  the ring stays where it was let go. Perfect: white, rays thrown off the band. Early or late: the gap
    ///                between ring and band filled in, outside it in gold or inside it in rust. Place says it before colour.
    ///   CADENCE      the band in five parts, one lit gold a beat, and a thin arc outside it running down while the chain
    ///                waits for the next press. A miss: the lit parts go rust and break outward. The finale: all five white.
    ///
    /// THE RADIUS IS THE CLOCK, at the same speed on every heavy: a quicker beat only starts nearer the band. One
    /// point-filtered texture at half the figure's density, redrawn only while something shows; under every body
    /// (GroundFx). The buffers are plain arrays, rebuilt after a domain reload.
    /// </summary>
    public class HeavyChargeRing : MonoBehaviour
    {
        const float Ppu = 56.25f;
        const int N = 156;
        /// <summary>The band's middle, units from the feet, and how fast the ring closes on it, units a second.</summary>
        const float Band = 0.58f, Speed = 1.15f, Innermost = 0.34f;
        const float Half = Speed * D.PerfectWindow * 0.5f;
        const float VerdictSeconds = 0.45f, BreakSeconds = 0.6f, RaySeconds = 0.24f, Rays = 12f;
        const float Px = 1f / Ppu;

        static readonly Color32 Clear = new(0, 0, 0, 0);
        static readonly Color Gold = new(0.96f, 0.76f, 0.28f), Rust = new(0.86f, 0.33f, 0.22f), Dark = new(0.05f, 0.04f, 0.07f);

        PlayerController _pc;
        [SerializeField] SpriteRenderer _sr;
        [SerializeField] Texture2D _tex;
        Transform _feet;
        Color32[] _px;
        float[] _rad, _turn;   // each texel's distance from the middle (units), and its turn from the bottom, clockwise, 0..1

        public static HeavyChargeRing Attach(PlayerController pc)
        {
            if (pc == null) return null;
            var have = pc.GetComponentInChildren<HeavyChargeRing>(true);
            if (have != null) { have._pc = pc; return have; }
            var go = new GameObject("heavy-charge-ring");
            go.transform.SetParent(pc.transform, false);
            var r = go.AddComponent<HeavyChargeRing>();
            r._pc = pc;
            r._sr = go.AddComponent<SpriteRenderer>();
            r._sr.sortingOrder = SortingOrders.GroundFx + 1;
            r._sr.enabled = false;
            return r;
        }

        static float RadiusAt(float t, float open) => Mathf.Max(Innermost, Band + Speed * (open + D.PerfectWindow * 0.5f - t));

        void LateUpdate()
        {
            if (_pc == null || _sr == null) return;
            float now = Time.time;
            bool charging = _pc.HeavyCharging;
            float verdictAge = now - _pc.HeavyVerdictAt;
            bool verdict = !charging && _pc.LastHeavyVerdict != PlayerController.HeavyVerdict.None && verdictAge < VerdictSeconds;
            int beats = _pc.CadenceOn ? _pc.CadenceBeat : 0;
            bool broke = now - _pc.CadenceBrokeAt < BreakSeconds, finished = now - _pc.CadenceFinishedAt < VerdictSeconds;
            bool whirl = _pc.Whirling;
            bool on = _pc.DepthActive && (whirl || charging || verdict || beats > 0 || broke || finished);
            _sr.enabled = on;
            if (!on) return;

            Ready();
            if (_feet == null) _feet = Combat.ReleaseCanvas.ShadowOf(_pc.transform);
            // On whole texels, or the ring crawls as the feet move.
            Vector2 at = _feet.position;
            transform.position = new Vector3(Mathf.Round(at.x * Ppu) * Px, Mathf.Round(at.y * Ppu) * Px, 0f);

            Draw(charging, verdict, verdictAge, beats, broke ? now - _pc.CadenceBrokeAt : -1f, finished);
        }

        void Ready()
        {
            if (_tex == null)
            {
                _tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "heavy-timing" };
                _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), Ppu);
            }
            if (_px != null && _px.Length == N * N && _rad != null && _turn != null) return;
            _px = new Color32[N * N];
            _rad = new float[N * N];
            _turn = new float[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f;
                _rad[y * N + x] = Mathf.Sqrt(dx * dx + dy * dy) * Px;
                _turn[y * N + x] = Mathf.Repeat(Mathf.Atan2(-dx, -dy) / (2f * Mathf.PI), 1f);   // the bottom 0, round by the left
            }
        }

        static Color32 A(Color c, float a) => new((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(Mathf.Clamp01(a) * 255f));

        void Draw(bool charging, bool verdict, float age, int beats, float brokeAge, bool finished)
        {
            bool cadence = _pc.CadenceOn;
            // WHIRLWIND: the band is the art meter, running down round the ring; the last of it in rust.
            bool whirl = _pc.Whirling;
            float meter = whirl ? _pc.ArtMeter / D.MeterCap : 0f;
            var meterC = A(meter < 0.2f ? Rust : Gold, 0.95f);
            float now = Time.time;
            var said = _pc.LastHeavyVerdict;
            bool perfect = verdict && said == PlayerController.HeavyVerdict.Perfect;
            bool early = verdict && said == PlayerController.HeavyVerdict.Early, late = verdict && said == PlayerController.HeavyVerdict.Late;
            float fade = verdict ? 1f - Mathf.Clamp01((age - VerdictSeconds * 0.55f) / (VerdictSeconds * 0.45f)) : 1f;

            // The ring: where the clock is, or where it was stopped.
            bool ring = charging || verdict;
            float t = charging ? _pc.HeavyChargeElapsed : _pc.HeavyVerdictElapsed, open = charging ? _pc.HeavyOpen : _pc.HeavyVerdictOpen;
            float r = RadiusAt(t, open);
            bool chain = cadence && (beats > 0 || brokeAge >= 0f || finished);
            bool inside = charging && _pc.HeavyInWindow || perfect;
            bool past = charging && !inside && t > open || late;
            float half = inside ? 2.5f * Px : 1.5f * Px;
            if (chain && perfect && !finished && age > 0.16f) ring = false;   // the parts held show again before the next beat
            var ringC = A(inside ? Color.white : past ? Rust : Gold, fade);
            var edge = A(Dark, 0.55f * fade);

            // The gap a miss left, filled in as far as the band.
            float gapLo = early ? Band + Half : r, gapHi = early ? r : Band - Half;
            var gap = A(early ? Gold : Rust, brokeAge >= 0f ? 0f : 0.28f * fade);   // a chain breaking says it itself

            // The band.
            float bandA = charging || whirl ? 1f : chain ? 1f : fade;
            // All of it white while the ring is in it; a chain then goes back at once to showing what it holds.
            bool blaze = inside && (charging || !chain || age < 0.10f);
            var idle = A(Color.white, (blaze ? 0.75f : 0.24f) * bandA);
            var rim = A(Dark, 0.45f * bandA);
            int parts = cadence ? R.CadenceBeats : 1;
            int lit = finished ? parts : brokeAge >= 0f ? _pc.CadenceEndedWith : beats;
            var litC = finished ? A(Color.white, fade) : brokeAge >= 0f ? A(Rust, 1f - brokeAge / BreakSeconds) : A(Gold, 0.95f);
            // The part just won is white for a moment.
            bool fresh = perfect && !finished && beats > 0 && age < 0.22f;
            float slide = brokeAge >= 0f ? 0.30f * Mathf.Sqrt(brokeAge / BreakSeconds) : 0f;
            float split = 1.5f * Px;

            float link = beats > 0 && !charging ? _pc.CadenceLink01 : 0f;
            var linkC = A(Color.white, 0.8f);

            // Rays off the band, thrown outward by a perfect release.
            float ray = perfect ? Mathf.Clamp01(age / RaySeconds) : 1f;
            float rayLo = Band + Half + 0.10f + 0.30f * ray, rayHi = rayLo + 0.30f * (1f - ray);
            // The finale: a second ring thrown off the band.
            float wave = finished ? Mathf.Clamp01((now - _pc.CadenceFinishedAt) / 0.32f) : 1f, waveR = Band + 0.74f * (1f - (1f - wave) * (1f - wave));
            var waveC = A(Gold, 1f - wave * 0.6f);
            var rayC = A(Color.white, 1f);

            for (int i = 0; i < _px.Length; i++)
            {
                float d = _rad[i];
                if (d < 0.28f || d > 1.37f) { _px[i] = Clear; continue; }
                float a = _turn[i];
                Color32 c = Clear;

                float f = a * parts + 0.5f;
                int part = (int)f % parts;
                bool seam = parts > 1 && Mathf.Abs(f - Mathf.Round(f)) * 2f * Mathf.PI * d / parts < split;
                bool isLit = cadence && part < lit;
                float off = isLit ? slide : 0f;
                float b = Mathf.Abs(d - Band - off);
                if (b <= Half) { if (!seam) c = isLit ? (fresh && part == beats - 1 ? rayC : litC) : idle; }
                else if (b <= Half + Px) c = rim;
                if (whirl && b <= Half && a < meter) c = meterC;

                if (link > 0f && d > Band + Half + 3f * Px && d <= Band + Half + 5f * Px && a < link) c = linkC;
                if ((early || late) && d > gapLo && d < gapHi) c = gap;
                if (ring)
                {
                    float q = Mathf.Abs(d - r);
                    if (q <= half) c = ringC;
                    else if (q <= half + Px) c = edge;
                }
                if (ray < 1f && d > rayLo && d < rayHi)
                {
                    float w = a * Rays;
                    if (Mathf.Abs(w - Mathf.Round(w)) * 2f * Mathf.PI * d / Rays < 2f * Px) c = rayC;
                }
                if (wave < 1f && Mathf.Abs(d - waveR) < 2f * Px) c = waveC;
                _px[i] = c;
            }
            _tex.SetPixels32(_px);
            _tex.Apply(false);
        }

        void OnDestroy()
        {
            if (_sr != null && _sr.sprite != null) Destroy(_sr.sprite);
            if (_tex != null) Destroy(_tex);
        }
    }
}
