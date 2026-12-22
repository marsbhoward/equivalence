using UnityEngine;
using Convergence.Core;

namespace Convergence.Combat
{
    /// <summary>
    /// The armour an enemy has left, as a ring standing UPRIGHT round the creature (the user's
    /// call, 2026-10-26 - it first lay on the floor, "ground segments", but a creature has no
    /// shadow child to find its feet by, so it floated at the waist): an ellipse round the body's
    /// drawn silhouette, split into one arc per bar remaining, so losing a bar reflows the ring
    /// into fewer, wider arcs - "how much is left" reads as arc width. One bar is a whole ring;
    /// none hides it. Texel-drawn at body density, sorted under the body (DepthSorted re-bases it
    /// with the creature's own layers), so only the ring's edge round the silhouette shows.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class ArmorRing : MonoBehaviour
    {
        const float Ppu = TexelFx.Body;
        const int Pad = 3;   // texels between the silhouette and the ring
        const int Reach = 9; // texels outside the ring the shards fly in from
        public const string ChildName = "armor-ring";
        /// <summary>World units of empty canvas round the ring (room for the shards) - for anything measuring the body's top.</summary>
        public const float Slack = Reach / (float)Ppu;

        [SerializeField] EnemyArmor _armor;
        [SerializeField] SpriteRenderer _sr;
        [SerializeField] float _radius;
        [SerializeField] int _rx, _ry;   // measured once, off the first frame drawn
        int _shownBars = -1;
        Texture2D _tex;
        Color32[] _px;
        int _w, _h;

        static readonly Color32 Steel = new(196, 202, 211, 255), SteelDark = new(93, 101, 115, 255);
        static readonly Color32 Bright = new(255, 255, 255, 255), Track = new(66, 73, 88, 255);

        /// <summary>How a lost bar comes back (mock round ring1): Wind - it draws round from one end; Meet - it
        /// grows from both ends and closes in the middle; Shards - pieces rise off the floor and lock on.</summary>
        public enum RefillLook { Wind, Meet, Shards }
        [System.NonSerialized] public RefillLook Look = RefillLook.Shards;   // the user's pick
        /// <summary>Every bar keeps its own place and a lost one leaves its dark track, rather than the bars left
        /// closing up into fewer, wider arcs. While the armour comes back the places always show.</summary>
        [System.NonSerialized] public bool KeepsPlaces;
        const float ClosedFlashSeconds = 0.18f;
        const int Pieces = 6;   // shards to a bar
        float _closedAt = -9f, _wasBuilding = -1f;
        int _wasBars = -1, _state = int.MinValue;

        public static ArmorRing Attach(GameObject go, EnemyArmor armor, float radius)
        {
            var ring = go.AddComponent<ArmorRing>();
            ring._armor = armor;
            ring._radius = radius;
            var ringGo = new GameObject(ChildName);
            ringGo.transform.SetParent(go.transform, false);
            ring._sr = ringGo.AddComponent<SpriteRenderer>();
            // Behind the body (re-based with the creature's layers by DepthSorted).
            ring._sr.sortingOrder = SortingOrders.Enemy - 1;
            ring.Refresh();
            return ring;
        }

        void LateUpdate() => Refresh();

        /// <summary>Fog III: armour rings are hidden. Set by the run's ledger, reset at run end.</summary>
        public static bool Hidden;

        void Refresh()
        {
            if (_armor == null || _sr == null) return;
            if (Hidden) { _sr.enabled = false; _shownBars = -1; return; }
            int bars = _armor.BarsRemaining, total = _armor.TotalBars;
            float cue = _armor.Cue, build = _armor.Building;
            if (bars >= total) cue = build = -1f;   // only the chipped bar is being made good
            bool back = cue >= 0f || build >= 0f;
            if (_wasBars >= 0 && bars > _wasBars) _closedAt = Time.time;
            bool dropped = _wasBuilding > 0.04f && build < 0f && bars <= _wasBars;
            _wasBars = bars; _wasBuilding = build;
            var body = Body();
            _sr.enabled = (bars > 0 || back) && body != null;
            if (dropped && body != null)
            {
                // What was built breaks off where it stood, outward from the ring.
                float a = (bars + 0.5f) / Mathf.Max(1, total) * Mathf.PI * 2f;
                var way = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                var on = (Vector2)_sr.transform.position + new Vector2(way.x * _rx, way.y * _ry) / Ppu;
                TexelFx.Chips(on, new[] { Bright, Steel, SteelDark }, way, 2.2f, 12, 34f, 0.4f);
            }
            if (!_sr.enabled) return;

            var prof = BurnEmbers.ProfileOf(body.sprite);
            int minCol = int.MaxValue, maxCol = -1, low = int.MaxValue;
            for (int x = 0; x < prof.W; x++)
            {
                if (prof.Top[x] < 0) continue;
                minCol = Mathf.Min(minCol, x); maxCol = Mathf.Max(maxCol, x);
                low = Mathf.Min(low, prof.Bottom[x]);
            }
            if (maxCol < 0) { _sr.enabled = false; return; }
            if (_rx <= 0)
            {
                _rx = Mathf.CeilToInt((maxCol - minCol + 1) / 2f) + Pad;
                _ry = Mathf.CeilToInt((prof.Highest - low + 1) / 2f) + Pad;
                _shownBars = -1;
            }
            float lit = Mathf.Clamp01(1f - (Time.time - _closedAt) / ClosedFlashSeconds);
            // Redrawn on a step of its own state, never every frame.
            int state = bars + 64 * (cue < 0f ? 0 : 1 + (int)(cue * 30f)) + 4096 * (build < 0f ? 0 : 1 + (int)(build * 60f)) + 524288 * Mathf.CeilToInt(lit * 3f);
            if (bars != _shownBars || state != _state) { _shownBars = bars; _state = state; Draw(bars, total, cue, build, lit); }

            // Centred on the silhouette's middle, on the texel grid.
            float ppu = body.sprite.pixelsPerUnit, sy = Mathf.Abs(body.transform.lossyScale.y);
            var at = new Vector2(body.bounds.center.x, body.bounds.min.y + (low + prof.Highest + 1) * 0.5f / ppu * sy);
            _sr.transform.SetPositionAndRotation(new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, 0f), Quaternion.identity);
            var s = transform.lossyScale;
            _sr.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, Mathf.Abs(s.x)), 1f / Mathf.Max(1e-4f, Mathf.Abs(s.y)), 1f);
        }

        /// <summary>The creature's biggest drawn sprite.</summary>
        SpriteRenderer Body()
        {
            SpriteRenderer best = null;
            float area = 0f;
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r == null || r == _sr || !r.enabled || r.sprite == null || r.sortingOrder >= SortingOrders.StatusOverlay) continue;
                if (r.name.StartsWith("status.") || r.name.StartsWith("ledger.") || r.name == HitFlash.ChildName) continue;
                float a = r.bounds.size.x * r.bounds.size.y;
                if (a > area) { area = a; best = r; }
            }
            return best;
        }

        void Draw(int bars, int total, float cue, float build, float lit)
        {
            int hw = _rx + 1 + Reach, hh = _ry + 1 + Reach;
            if (_tex == null || _w != hw * 2 + 1 || _h != hh * 2 + 1)
            {
                if (_sr.sprite != null) Destroy(_sr.sprite);
                if (_tex != null) Destroy(_tex);
                _w = hw * 2 + 1; _h = hh * 2 + 1;
                _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                _px = new Color32[_w * _h];
                _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, _w, _h), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            }
            System.Array.Clear(_px, 0, _px.Length);
            bool back = cue >= 0f || build >= 0f, places = back || KeepsPlaces || _armor.Regrows;
            int slots = places ? Mathf.Max(bars, total) : bars;
            float gap = slots > 1 ? 0.06f : 0f;
            float thick = 1.5f / Mathf.Min(_rx, _ry);
            for (int y = -_ry - 1; y <= _ry + 1; y++)
                for (int x = -_rx - 1; x <= _rx + 1; x++)
                {
                    float nx = x / (float)_rx, ny = y / (float)_ry;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d > 1f || d < 1f - thick) continue;
                    // One arc per bar from the top, a small gap between (none when one bar is left).
                    float seg = Mathf.Repeat((Mathf.Atan2(nx, ny)) / (Mathf.PI * 2f), 1f) * slots;
                    int slot = Mathf.Min(slots - 1, Mathf.FloorToInt(seg));
                    float f = seg - slot;
                    if (f < gap || f > 1f - gap) continue;
                    var steel = y > 0 ? Steel : SteelDark;   // lit from above
                    Color32 c;
                    if (slot < bars) c = lit > 0f && slot == bars - 1 ? (lit > 0.4f ? Bright : Steel) : steel;
                    else
                    {
                        c = Track;
                        if (slot == bars && back) c = Refill((f - gap) / (1f - 2f * gap), cue, build, steel);
                    }
                    Put(x, y, c);
                }
            if (Look == RefillLook.Shards && back) Shards(bars, slots, gap, cue, build);
            _tex.SetPixels32(_px);
            _tex.Apply();
        }

        /// <summary>A texel of the bar coming back, <paramref name="f"/> along its arc.</summary>
        Color32 Refill(float f, float cue, float build, Color32 steel)
        {
            // The cue: the lost bar's place blinks three times, its two ends (or its first) white.
            bool blink = cue >= 0f && Mathf.Repeat(cue * 3f, 1f) < 0.5f;
            switch (Look)
            {
                case RefillLook.Wind:
                    if (build < 0f) return !blink ? Track : f < 0.14f ? Bright : SteelDark;
                    return f < build - 0.06f ? steel : f < build ? Bright : Track;
                case RefillLook.Meet:
                    float e = Mathf.Min(f, 1f - f) * 2f;   // 0 at the ends, 1 in the middle
                    if (build < 0f) return !blink ? Track : e < 0.2f ? Bright : SteelDark;
                    return e < build - 0.10f ? steel : e < build ? Bright : Track;
                default:
                    if (build < 0f) return Track;
                    int piece = Mathf.Min(Pieces - 1, (int)(f * Pieces));
                    float lands = (piece + 1f) / Pieces;
                    return build < lands ? Track : build < lands + 0.08f ? Bright : steel;
            }
        }

        /// <summary>The pieces of the bar on their way: lifted off the floor over the cue, hung outside the ring,
        /// then pulled on one after another.</summary>
        void Shards(int bars, int slots, float gap, float cue, float build)
        {
            for (int i = 0; i < Pieces; i++)
            {
                float lands = (i + 1f) / Pieces, k = build < 0f ? 0f : Mathf.Clamp01((build - lands + 0.18f) / 0.18f);
                if (build >= lands) continue;
                float f = gap + (i + 0.5f) / Pieces * (1f - 2f * gap);
                float a = (bars + f) / slots * Mathf.PI * 2f;
                float bob = Mathf.Sin((cue >= 0f ? cue * 6f : 6f + build * 9f) + i * 1.9f);
                float far = Mathf.Lerp(Reach - 2f + bob, 0f, k * k);
                var at = new Vector2(Mathf.Sin(a) * (_rx + far), Mathf.Cos(a) * (_ry + far));
                if (cue >= 0f)
                {
                    float up = Mathf.Clamp01(cue * 1.6f - i * 0.1f);
                    if (up <= 0f) continue;
                    at.y = Mathf.Lerp(-_ry - 3f, at.y, 1f - (1f - up) * (1f - up));   // off the floor
                }
                int px = Mathf.RoundToInt(at.x), py = Mathf.RoundToInt(at.y);
                var c = k > 0.3f ? Bright : Steel;
                Put(px, py, c); Put(px + 1, py, c); Put(px, py - 1, SteelDark); Put(px + 1, py + 1, c); Put(px + 1, py - 1, SteelDark);
            }
        }

        void Put(int x, int y, Color32 c)
        {
            int px = x + _w / 2, py = y + _h / 2;
            if (px >= 0 && py >= 0 && px < _w && py < _h) _px[py * _w + px] = c;
        }

        void OnDestroy()
        {
            if (_sr != null && _sr.sprite != null) Destroy(_sr.sprite);
            if (_tex != null) Destroy(_tex);
        }
    }
}
