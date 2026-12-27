using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Core;

namespace Convergence.Combat
{
    /// <summary>
    /// A pixel-art SMEAR behind a greatsword's blade: the area the blade swept over the last few
    /// hundredths of a second, rasterised flat into one point-filtered texture at body density.
    /// Hand-animated pixel games draw the same thing as dedicated smear frames; here the swing is
    /// continuous, so the "frame" is rebuilt every frame from where the blade actually went.
    ///
    /// NOT the crescent Spr.Slice used to throw on every swing (removed - it read as a wash over
    /// the character). That was a soft, bilinear shape sized to the REACH; this covers only the
    /// blade's own path, on the texel grid, in two flat tones with hard edges - the swing's own
    /// animation drawn faster, not an effect laid over it. It also grows and shrinks with the
    /// blade's speed for free: slow frames sweep a sliver, the fast middle of a swing a fan.
    ///
    /// Basics smear the outer blade only; finishers smear most of it, for longer, in the warm
    /// finisher tones, ON TOP of the WeaponTrail they already draw - so a finisher still reads as
    /// the big one (see Tuning.Smear).
    ///
    /// Inside FIRE'S IGNITE window the smear is FLAME (the user's pick, 2026-10-25): white and
    /// yellow at the blade, orange, then red and broken at the trailing edge, over a longer
    /// window and more of the blade so a basic's reads too (Tuning.FireFx.Smear*).
    ///
    /// The blade is measured off the weapon layer's own transform and sprite, AFTER the rig has
    /// posed it: the sprite's pivot is its GRIP, local +Y runs up the blade (WeaponTrail's own
    /// geometry). Samples are kept relative to the player, so a smear travels with a character
    /// who swings while walking rather than being left on the floor behind them.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class SwingSmear : MonoBehaviour
    {
        struct Sample
        {
            public Vector2 Grip;      // relative to the player
            public float Angle;       // of the blade, degrees, UNWRAPPED against the previous sample
            public float Length;      // world length from grip to blade top
            public float Time;
        }

        const int Capacity = 64;

        /// <summary>The motion sheet's clock (Editor/MotionSheet steps its figures by hand); -1 in play.</summary>
        public static float DevClock = -1f;
        static float Now => DevClock >= 0f ? DevClock : Time.time;

        /// <summary>Half the canvas in world units: shoulder offset + a full greatsword at the
        /// arena's visual scale + a lunge, with room to spare.</summary>
        const float HalfExtent = 2.4f;

        [SerializeField] SpriteRenderer _weapon;
        [SerializeField] SpriteRenderer _sr;
        [SerializeField] Texture2D _tex;

        // Non-readonly and null-guarded: see "Domain reload traps" in CLAUDE.md.
        Sample[] _samples;
        Color32[] _px;
        int _count;
        int _size;
        float _recordUntil;
        bool _finisher;
        bool _flame;
        /// <summary>When the blade last moved (the arc fades from then).</summary>
        float _movedAt;
        /// <summary>The sample this arc starts from: the last time the blade turned the other way (the backswing ends).</summary>
        int _arcFrom;
        /// <summary>Which way the blade last turned fast (+1/-1, 0 = not yet); a fast turn the other way is the cut.</summary>
        float _turnDir;
        bool _reversed;
        float _startedAt;
        /// <summary>Seconds after the start that the cut begins (-1: a share of the window, ArcWindUpShare).</summary>
        float _cutAfter = -1f;

        /// <param name="cutAfter">When the cut starts, seconds from now; -1 leaves it to the window's share
        /// (ArcWindUpShare). A swing whose follow-through runs long (the combo's last hit) passes the rig's strike
        /// start, or the share would put the arc's first frame after the contact.</param>
        /// <param name="goesOn">This swing carries straight on from the last (a spin's next turn): the arc runs on.</param>
        public static void Play(ICharacterRig rig, Transform player, float seconds, bool finisher, bool flame = false,
                                float cutAfter = -1f, bool goesOn = false)
        {
            if (rig == null || player == null || seconds <= 0f) return;
            // A weapon art draws no smear - its element's picture is its own (ElementArtFx); Ignite's flame still smears.
            // It ENDS the last basic's, which would otherwise follow the blade up into the art's wind-up.
            if (finisher && !flame)
            {
                var last = player.GetComponentInChildren<SwingSmear>(true);
                if (last != null) last._recordUntil = Mathf.Min(last._recordUntil, Now);
                return;
            }
            var weapon = rig.WeaponRenderer;
            if (weapon == null) return;

            var s = player.GetComponentInChildren<SwingSmear>(true);
            if (s == null)
            {
                var go = new GameObject("weapon.smear");
                go.transform.SetParent(player, false);
                s = go.AddComponent<SwingSmear>();
            }

            if (goesOn && s.enabled && s._count > 0 && s._weapon == weapon) { s._recordUntil = Now + seconds; return; }
            s._weapon = weapon;
            s._finisher = finisher;
            s._flame = flame;
            // Cleared, never continued: between swings the arm returns toward rest, and joining
            // the last swing's end to this one's start would smear a fan across the body.
            s._count = 0;
            s._recordUntil = Now + seconds;
            s._movedAt = Now;
            s._arcFrom = 0;
            s._turnDir = 0f;
            s._reversed = false;
            s._startedAt = Now;
            s._cutAfter = cutAfter;
            s.enabled = true;
        }

        /// <summary>Which way the last swing's blade went round on screen: 1 against the clock, -1 with it, 0 not known.</summary>
        public static int TurnOf(Transform player)
        {
            var s = player != null ? player.GetComponentInChildren<SwingSmear>(true) : null;
            return s != null ? System.Math.Sign(s._turnDir) : 0;
        }

        void EnsureCanvas()
        {
            _samples ??= new Sample[Capacity];
            int size = Mathf.CeilToInt(HalfExtent * 2f * Tuning.Smear.Ppu);
            if (_tex != null && _px != null && _size == size && _sr != null) return;

            _size = size;
            _px = new Color32[size * size];
            if (_tex == null || _tex.width != size)
            {
                _tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
            }
            _tex.SetPixels32(_px);
            _tex.Apply();

            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = Sprite.Create(_tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                                       Tuning.Smear.Ppu);
        }

        void LateUpdate()
        {
            EnsureCanvas();
            float now = Now;
            float window = _finisher ? Tuning.Smear.FinisherWindow : Tuning.Smear.BasicWindow;
            if (_flame) window = Mathf.Max(window, Tuning.FireFx.SmearWindow);

            // Out, not merely enabled: the eight-way figure draws the blade and switches its renderer off.
            if (now <= _recordUntil && PrimitiveCharacterRig.Shows(_weapon))
                Record(now);

            // A basic's ARC keeps the whole swing and fades after it (Tuning.Smear.Arc*).
            if (!_flame)
            {
                // fades from when the blade stopped (or recording ended), gone ArcFadeSeconds later
                float still = Mathf.Min(_movedAt, Mathf.Max(_recordUntil, _count > 0 ? _samples[_count - 1].Time : now));
                float fade = 1f - Mathf.Clamp01((now - still) / Tuning.Smear.ArcFadeSeconds);
                // the wind-up draws nothing: the arc waits for the cut (a reversal), or for a swing with no backswing
                float windUp = _cutAfter >= 0f ? _cutAfter : (_recordUntil - _startedAt) * Tuning.Smear.ArcWindUpShare;
                bool cutting = _reversed || now - _startedAt > windUp;
                if (_count < 2 || fade <= 0f || !cutting)
                {
                    if (_sr != null) _sr.enabled = false;
                    if (now > _recordUntil) { _count = 0; enabled = false; }
                    return;
                }
                Clear();
                DrawArc(fade);
                Upload();
                Show();
                return;
            }

            // Drop samples older than the window, but always keep the pair that spans its edge,
            // so a slow frame rate still has two samples to draw between.
            int keepFrom = 0;
            for (int i = 0; i < _count - 1; i++)
                if (now - _samples[i + 1].Time > window) keepFrom = i + 1;
            if (keepFrom > 0)
            {
                System.Array.Copy(_samples, keepFrom, _samples, 0, _count - keepFrom);
                _count -= keepFrom;
            }

            bool live = _count >= 2 && now - _samples[_count - 1].Time <= window;
            if (!live)
            {
                _sr.enabled = false;
                if (now > _recordUntil) { _count = 0; enabled = false; }
                return;
            }

            Clear();
            Draw(now, window);
            Upload();
            Show();
        }

        void Show()
        {
            _sr.enabled = true;
            if (_weapon != null)
            {
                _sr.sharedMaterial = _weapon.sharedMaterial;
                _sr.sortingLayerID = _weapon.sortingLayerID;
                // Behind the blade, so the weapon is never drawn through its own smear.
                _sr.sortingOrder = _weapon.sortingOrder - 1;
            }
        }

        /// <summary>
        /// The ARC: a crescent round the grip from where this swing began to the blade (at most ArcSpanDegrees back),
        /// ArcInner..ArcOuter of the blade out, its band swelling toward the blade - stepped in ArcTones by how far
        /// back round the swing a texel lies. Every texel on the smear's grid.
        /// </summary>
        void DrawArc(float fade)
        {
            var last = _samples[_count - 1];
            float a1 = last.Angle, a0 = _samples[Mathf.Clamp(_arcFrom, 0, _count - 1)].Angle;
            float dir = a1 >= a0 ? 1f : -1f;
            if (Mathf.Abs(a1 - a0) > Tuning.Smear.ArcSpanDegrees) a0 = a1 - dir * Tuning.Smear.ArcSpanDegrees;
            float span = Mathf.Max(1f, Mathf.Abs(a1 - a0));
            float ppu = Tuning.Smear.Ppu, half = _size * 0.5f;
            var c = last.Grip * ppu + new Vector2(half, half);
            float r1 = last.Length * Tuning.Smear.ArcOuter * ppu, r0 = last.Length * Tuning.Smear.ArcInner * ppu;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r1)), x1 = Mathf.Min(_size - 1, Mathf.CeilToInt(c.x + r1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r1)), y1 = Mathf.Min(_size - 1, Mathf.CeilToInt(c.y + r1));
            var tones = Tuning.Smear.ArcTones;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - c.x, dy = y + 0.5f - c.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < r0 || d > r1) continue;
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    // how far back round the swing from the blade: 0 at the blade, 1 at the arc's start
                    float back = Mathf.Repeat((a1 - ang) * dir, 360f);
                    if (back > span) continue;
                    float fl = back / span, thick = (d - r0) / (r1 - r0);
                    if (Mathf.Sin(Mathf.PI * thick) * (1f - fl * 0.85f) < 0.25f + fl * 0.3f) continue;
                    int tone = fl < 0.06f ? 0 : fl < 0.18f ? 1 : fl < 0.36f ? 2 : fl < 0.6f ? 3 : 4;
                    var col = tones[tone];
                    col.a = (byte)(col.a * fade);
                    if (col.a == 0) continue;
                    _px[y * _size + x] = col;
                }
        }

        void Record(float now)
        {
            var wt = _weapon.transform;
            float top = _weapon.sprite.bounds.max.y;
            Vector2 grip = wt.TransformPoint(Vector3.zero);
            Vector2 tip = wt.TransformPoint(new Vector3(0f, top, 0f));
            var along = tip - grip;
            if (along.sqrMagnitude < 1e-6f) return;

            float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            if (_count > 0)
                angle = _samples[_count - 1].Angle + Mathf.DeltaAngle(_samples[_count - 1].Angle, angle);
            if (_count > 0)
            {
                var prev = _samples[_count - 1];
                float dt = Mathf.Max(1e-4f, now - prev.Time), turn = angle - prev.Angle;
                // moving = turning faster than ArcMovingDegPerSec; a reversal (the backswing turning into the cut)
                // starts the arc afresh
                if (Mathf.Abs(turn) / dt > Tuning.Smear.ArcMovingDegPerSec)
                {
                    _movedAt = now;
                    float sign = Mathf.Sign(turn);
                    if (_turnDir != 0f && sign != _turnDir) { _arcFrom = _count - 1; _reversed = true; }
                    _turnDir = sign;
                }
            }

            if (_count == Capacity)
            {
                System.Array.Copy(_samples, 1, _samples, 0, Capacity - 1);
                _count--;
                _arcFrom = Mathf.Max(0, _arcFrom - 1);
            }
            _samples[_count++] = new Sample
            {
                Grip = grip - (Vector2)transform.position,
                Angle = angle,
                Length = along.magnitude,
                Time = now,
            };
        }

        void Draw(float now, float window)
        {
            float from = _finisher ? Tuning.Smear.FinisherFrom : Tuning.Smear.BasicFrom;
            if (_flame) from = Mathf.Min(from, Tuning.FireFx.SmearFrom);
            float to = _finisher ? Tuning.Smear.FinisherTo : Tuning.Smear.BasicTo;
            Color32 lead = _finisher ? Tuning.Smear.FinisherLead : Tuning.Smear.BasicLead;
            Color32 tail = _finisher ? Tuning.Smear.FinisherTail : Tuning.Smear.BasicTail;

            // Oldest first, so the newest (bright) quads overwrite the tail where they overlap.
            for (int i = 0; i < _count - 1; i++)
            {
                var a = _samples[i];
                var b = _samples[i + 1];
                // One sub-step per few degrees, so a fast frame sweeps an ARC, not a chord.
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(b.Angle - a.Angle) / 4f), 1, 24);

                Segment(a, from, to, now, window, out var p0, out var q0);
                for (int k = 1; k <= steps; k++)
                {
                    float f = (float)k / steps;
                    var s = new Sample
                    {
                        Grip = Vector2.Lerp(a.Grip, b.Grip, f),
                        Angle = Mathf.Lerp(a.Angle, b.Angle, f),
                        Length = Mathf.Lerp(a.Length, b.Length, f),
                        Time = Mathf.Lerp(a.Time, b.Time, f),
                    };
                    Segment(s, from, to, now, window, out var p1, out var q1);

                    float age = Mathf.Clamp01((now - s.Time) / window);
                    var colour = age <= Tuning.Smear.LeadFraction ? lead : tail;
                    Triangle(p0, q0, q1, colour, _flame ? age : -1f);
                    Triangle(p0, q1, p1, colour, _flame ? age : -1f);
                    p0 = p1; q0 = q1;
                }
            }
        }

        /// <summary>The smeared span of the blade at sample <paramref name="s"/>, inner end
        /// <paramref name="inner"/> and outer end <paramref name="outer"/>, narrowing toward the
        /// tip as the sample ages.</summary>
        static void Segment(Sample s, float from, float to, float now, float window,
                            out Vector2 inner, out Vector2 outer)
        {
            float age = Mathf.Clamp01((now - s.Time) / window);
            float lo = Mathf.Lerp(from, to, age * Tuning.Smear.Taper);
            float rad = s.Angle * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            inner = s.Grip + dir * (s.Length * lo);
            outer = s.Grip + dir * (s.Length * to);
        }

        /// <summary>Fills a triangle in <paramref name="colour"/> - or, given a FLAME age (0 new,
        /// 1 the oldest), in the fire ramp for that age, breaking up toward the tail.</summary>
        void Triangle(Vector2 a, Vector2 b, Vector2 c, Color32 colour, float flameAge = -1f)
        {
            bool flame = flameAge >= 0f;
            int frame = Mathf.FloorToInt(Now * 20f);
            if (flame) colour = FireArt.At(0.18f + Mathf.Clamp01(flameAge) * 0.82f);   // yellow at the blade, never white
            float ppu = Tuning.Smear.Ppu;
            float half = _size * 0.5f;
            // World offsets to texel space; texel (i, j) has its centre at (i + 0.5, j + 0.5).
            var A = a * ppu + new Vector2(half, half);
            var B = b * ppu + new Vector2(half, half);
            var C = c * ppu + new Vector2(half, half);

            float area = (B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x);
            if (Mathf.Abs(area) < 1e-4f) return;

            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x))));
            int x1 = Mathf.Min(_size - 1, Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y))));
            int y1 = Mathf.Min(_size - 1, Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))));

            float sign = Mathf.Sign(area);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var P = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = ((B.x - A.x) * (P.y - A.y) - (B.y - A.y) * (P.x - A.x)) * sign;
                    float w1 = ((C.x - B.x) * (P.y - B.y) - (C.y - B.y) * (P.x - B.x)) * sign;
                    float w2 = ((A.x - C.x) * (P.y - C.y) - (A.y - C.y) * (P.x - C.x)) * sign;
                    if (w0 < 0f || w1 < 0f || w2 < 0f) continue;
                    if (flame && flameAge > 0.45f && FireArt.Hash(x, y, frame) < (flameAge - 0.45f) * 1.6f) continue;
                    _px[y * _size + x] = colour;
                }
        }

        void Clear()
        {
            System.Array.Clear(_px, 0, _px.Length);
        }

        void Upload()
        {
            _tex.SetPixels32(_px);
            _tex.Apply();
        }

        void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
        }
    }
}
