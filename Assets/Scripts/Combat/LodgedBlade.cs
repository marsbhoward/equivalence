using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using Convergence.Hazards;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>
    /// The heavies' THROWN BLADE (EXCHANGE-DEPTH.md 12): the sword spins out through everyone in line and stands in the
    /// ground where it lands, until the player walks to it (the ring round it is how near) or calls it home through whoever
    /// is between. Wanderblade's own blade is <see cref="ThrownBlade"/>, which never stays out. What it hits and what the
    /// hand does are the player's (PlayerController.Reshape); this flies, stands and reports.
    /// </summary>
    public class LodgedBlade : MonoBehaviour
    {
        public enum Leg { Out, Stuck, Home }
        public Leg State { get; private set; }

        [SerializeField] Transform _owner, _pic;
        [SerializeField] SpriteRenderer _sr, _ring;
        [SerializeField] Vector2 _dir, _last;
        [SerializeField] float _left, _trail, _stuckAt, _born, _grindAt;
        int _nth;
        HashSet<Health> _hit;
        System.Action<Health, Leg, int, Vector2> _onHit;
        System.Action<bool> _onBack;
        bool _done;

        /// <summary><paramref name="onHit"/>: body, which way, how many before it on this way, the line. <paramref name="onBack"/>: in the
        /// hand again - true when the player walked to it.</summary>
        public static LodgedBlade Launch(Transform owner, Vector2 dir, float distance, Sprite sprite, Color tint, Vector2 size,
                                         System.Action<Health, Leg, int, Vector2> onHit, System.Action<bool> onBack)
        {
            var go = new GameObject("lodged.blade");
            go.transform.position = (Vector2)owner.position + dir * 0.5f;
            var b = go.AddComponent<LodgedBlade>();
            b._owner = owner; b._dir = dir; b._left = distance - 0.5f; b._onHit = onHit; b._onBack = onBack;
            b._last = owner.position; b._born = Time.time;
            var pic = new GameObject("pic");
            pic.transform.SetParent(go.transform, false);
            b._pic = pic.transform;
            b._sr = pic.AddComponent<SpriteRenderer>();
            b._sr.sprite = sprite != null ? sprite : Spr.Capsule;
            b._sr.color = tint;
            b._sr.sortingOrder = SortingOrders.Fx - 1;
            var n = b._sr.sprite.bounds.size;
            var s = new Vector3(size.x / Mathf.Max(0.001f, n.x), size.y / Mathf.Max(0.001f, n.y), 1f);
            pic.transform.localScale = s;
            pic.transform.localPosition = -Vector3.Scale(b._sr.sprite.bounds.center, s);
            Art.Gear.KindledMarks.On(b._sr);
            return b;
        }

        /// <summary>Called home: it bites on the way.</summary>
        public void Recall()
        {
            if (State == Leg.Home) return;
            State = Leg.Home;
            _hit?.Clear();
            _nth = 0;
            if (_ring != null) _ring.enabled = false;
            _sr.sortingOrder = SortingOrders.Fx - 1;
            TexelFx.Star(transform.position, TexelFx.Steel, 4, 0.12f);
        }

        void Update()
        {
            if (_owner == null) { Back(false); return; }
            float dt = Time.deltaTime;
            Vector2 at = transform.position;
            if (State == Leg.Stuck)
            {
                if (_ring != null)
                {
                    var c = _ring.color; c.a = 0.45f + 0.25f * Mathf.Sin((Time.time - _stuckAt) * 5f); _ring.color = c;
                }
                if (R.Has(ReshapeStep.Restless) && Time.time - _grindAt >= R.RestlessEvery) { _grindAt = Time.time; Grind(); }
                if (Time.time > PassUntil && Vector2.Distance(_owner.position, at) <= R.FetchRadius) Back(true);
                return;
            }

            transform.Rotate(0f, 0f, (State == Leg.Out ? -1f : 1f) * 1080f * dt);
            _trail -= dt;
            if (_trail <= 0f) { _trail = 0.04f; AfterImage.Of(_sr, new Color(0.85f, 0.9f, 1f, 0.5f), 0.16f); }

            if (State == Leg.Out)
            {
                float step = Mathf.Min(_left, R.ThrowSpeed * dt);
                var next = Arena.ShotClamp(at + _dir * step, 0.35f);
                _left -= step;
                var sight = HazardQuery.CheckCrossing(at, next);
                if (sight == SightResult.Nulled) { Recall(); return; }
                bool wall = sight == SightResult.Blocked || Vector2.Distance(next, at + _dir * step) > 0.001f;
                if (sight != SightResult.Blocked) transform.position = next;
                Sweep();
                if (wall || _left <= 0.001f) Lodge();
            }
            else
            {
                var to = (Vector2)_owner.position - at;
                float len = R.RecallSpeed * dt;
                if (to.magnitude <= len + 0.25f) { Back(false); return; }
                transform.position = at + to.normalized * len;
                _dir = to.normalized;
                Sweep();
            }
        }

        void Lodge()
        {
            // Over a drop there is nothing to stand in: it comes straight back.
            if (Arena.DeepInChasm(transform.position)) { Recall(); return; }
            State = Leg.Stuck;
            _stuckAt = Time.time;
            transform.rotation = Quaternion.Euler(0f, 0f, 180f + (_dir.x >= 0f ? 14f : -14f));   // point down, leaning the way it flew
            // It stands with its point in the floor: the picture's bottom half sunk a little.
            float half = _sr.bounds.extents.y;
            transform.position += Vector3.up * (half * 0.78f - 0.15f);
            _sr.sortingOrder = 0;
            var depth = _pic.gameObject.AddComponent<DepthSorted>();
            depth.FootOffset = -half;
            Vector2 foot = (Vector2)transform.position + Vector2.down * half * 0.78f;
            GroundCracks.Spawn(foot);
            TexelFx.Dust(foot, TexelFx.Stone, 0.5f);
            Audio.Sfx.Play(Audio.Sound.Thud, foot, 0.8f);
            var r = new GameObject("ring");
            r.transform.position = foot;
            r.transform.SetParent(transform, true);
            r.transform.rotation = Quaternion.identity;
            _ring = r.AddComponent<SpriteRenderer>();
            _ring.sprite = TexelFx.RingSprite(R.FetchRadius);
            _ring.sortingOrder = SortingOrders.GroundFx;
            _ring.color = new Color(1f, 0.85f, 0.45f, 0.6f);
            Foot = foot;
        }

        /// <summary>The player is dancing through it (Round the Blade): not picked up before this.</summary>
        [System.NonSerialized] public float PassUntil;

        /// <summary>Where its point stands.</summary>
        public Vector2 Foot { get; private set; }

        /// <summary>Refined to Restless: it cuts whoever stands round it, again and again.</summary>
        void Grind()
        {
            int n = 0;
            foreach (var col in Physics2D.OverlapCircleAll(Foot, R.RestlessRadius))
            {
                var hp = col.GetComponent<Health>();
                if (hp == null || hp.IsDead || col.transform == _owner) continue;
                _onHit?.Invoke(hp, Leg.Stuck, n++, ((Vector2)hp.transform.position - Foot).normalized);
            }
            float a = (Time.time - _stuckAt) * 2.4f;
            var along = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f);
            TexelFx.Cut(Foot + new Vector2(-along.y, along.x) * 0.25f, n > 0 ? TexelFx.Gold : TexelFx.Steel, along, R.RestlessRadius * 0.8f);
        }

        void Sweep()
        {
            _hit ??= new HashSet<Health>();
            foreach (var col in Physics2D.OverlapCircleAll(transform.position, R.ThrowRadius))
            {
                var hp = col.GetComponent<Health>();
                if (hp == null || hp.IsDead || col.transform == _owner || !_hit.Add(hp)) continue;
                _onHit?.Invoke(hp, State, _nth++, _dir);
            }
        }

        void LateUpdate()
        {
            Vector2 now = transform.position;
            if (State != Leg.Stuck) Clash.CutShots(_last, now, Tuning.Clash.ShotCutRadius);
            _last = now;
        }

        void Back(bool walked)
        {
            if (_done) return;
            _done = true;
            _onBack?.Invoke(walked);
            Destroy(gameObject);
        }
    }
}
