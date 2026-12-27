using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using Convergence.Hazards;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>
    /// A disc that is out and STAYS out (EXCHANGE-DEPTH.md 19): Lodged's where they stopped, Grindstone's on the floor,
    /// Saw's pair, In Step's in the air. It flies out, stays, comes home; what it does to whoever it meets is the player's
    /// (PlayerController.ReshapeDisc), told through <see cref="Stays"/> each frame and <see cref="Met"/> on the way home.
    /// A hand is empty while one that <see cref="_hides"/> is out. Delegates are lost to a domain reload: it only comes home.
    /// </summary>
    public class PlacedDisc : MonoBehaviour
    {
        public enum Leg { Out, Stay, Home }
        public Leg State { get; private set; }

        static List<PlacedDisc> _all;
        public static List<PlacedDisc> All { get { _all ??= new(); _all.RemoveAll(d => d == null || d._over); return _all; } }

        [SerializeField] Transform _owner;
        [SerializeField] SpriteRenderer _sr;
        [SerializeField] Vector2 _to, _on;
        [SerializeField] bool _hides, _over;
        [SerializeField] float _trail, _spin;
        [SerializeField] Health _body;
        Art.Gear.ICharacterRig _rig;
        HashSet<Health> _met;
        int _nth;

        /// <summary>Its spin against a thrown disc's; 0 lies still.</summary>
        public float Spin = 1f;
        public float HomeSpeed = R.PlaceHomeSpeed;
        public float StayedAt { get; private set; }
        /// <summary>The body it is stuck in, followed while it lives.</summary>
        public Health Body => _body;
        /// <summary>Told each frame it is out and staying (In Step's, on the way out too).</summary>
        public System.Action<PlacedDisc> Stays;
        /// <summary>A body met on the way home, and how many before it.</summary>
        public System.Action<PlacedDisc, Health, int> Met;
        public System.Action Back;

        /// <summary>Off the hand (the rig's next disc) and out to a spot.</summary>
        public static PlacedDisc Throw(GameObject owner, Art.Gear.ICharacterRig rig, Vector2 to, float scale = 1f)
        {
            Sprite sprite = null; Color tint = Color.white; Vector2 size = Vector2.one * 0.45f;
            rig?.TryGetDiscVisual(-1, out sprite, out tint, out size);
            var d = New(owner, rig, owner.transform.position, sprite != null ? sprite : Spr.Circle, tint, size * ThrownDisc.FlightScale * scale, true);
            d._to = to;
            d.State = Leg.Out;
            return d;
        }

        /// <summary>A thrown disc that has stopped here, in a body or in the floor. The hand keeps its own.</summary>
        public static PlacedDisc Lodge(GameObject owner, SpriteRenderer was, Vector2 at, Health body, Vector2 along)
        {
            var d = New(owner, null, at, was.sprite, was.color, Vector2.one, false);
            d._sr.transform.localScale = Vector3.one;
            d.transform.localScale = was.transform.lossyScale;
            DiscVisual.Centre(d._sr);
            d._body = body != null && !body.IsDead ? body : null;
            d._on = (d._body != null ? Vector2.zero : (Vector2)Vector3.zero) - along * 0.08f + Vector2.up * (d._body != null ? 0.22f : 0f);
            d.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            d.Spin = 0f;
            d.Settle();
            return d;
        }

        static PlacedDisc New(GameObject owner, Art.Gear.ICharacterRig rig, Vector2 at, Sprite sprite, Color tint, Vector2 want, bool hides)
        {
            var go = new GameObject("placed-disc");
            go.transform.position = at;
            var d = go.AddComponent<PlacedDisc>();
            d._owner = owner.transform;
            d._rig = rig;
            d._sr = DiscVisual.Add(go);
            d._sr.sprite = sprite;
            d._sr.color = tint;
            d._sr.sortingOrder = SortingOrders.Fx - 1;
            var n = sprite.bounds.size;
            // Round, however the hand was holding it: the rig squashes a disc it draws edge on.
            float s = Mathf.Max(want.x / Mathf.Max(0.001f, n.x), want.y / Mathf.Max(0.001f, n.y));
            if (want != Vector2.one) go.transform.localScale = new Vector3(s, s, 1f);
            DiscVisual.Centre(d._sr);
            d._hides = hides && rig != null;
            if (d._hides) rig.SetWeaponVisible(false);
            All.Add(d);
            return d;
        }

        public Vector2 At => transform.position;
        /// <summary>Moved by the player's steps (In Step), kept to the room.</summary>
        public void Carry(Vector2 by) => transform.position = Arena.ShotClamp((Vector2)transform.position + by, 0.35f);

        /// <summary>On the floor among the bodies, not over them.</summary>
        public void OnGround()
        {
            var depth = gameObject.AddComponent<DepthSorted>();
            depth.FootOffset = -0.05f;
        }

        void Settle()
        {
            State = Leg.Stay;
            StayedAt = Time.time;
        }

        public void Recall()
        {
            if (State == Leg.Home) return;
            State = Leg.Home;
            _met = new HashSet<Health>();
            _nth = 0;
            Spin = 1f;
            if (TryGetComponent<DepthSorted>(out var depth)) Destroy(depth);
            _sr.sortingOrder = SortingOrders.Fx - 1;
            if (_body != null && !_body.IsDead) Meet(_body);
            _body = null;
        }

        void Meet(Health hp)
        {
            if (_met == null || !_met.Add(hp)) return;
            Met?.Invoke(this, hp, _nth++);
        }

        void Update()
        {
            if (_owner == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            if (Spin != 0f) { _spin += 1080f * Spin * dt; transform.localRotation = Quaternion.Euler(0f, 0f, _spin); }
            Vector2 at = transform.position;
            switch (State)
            {
                case Leg.Out:
                {
                    var next = Vector2.MoveTowards(at, _to, R.PlaceSpeed * dt);
                    Trail();
                    var sight = HazardQuery.CheckCrossing(at, next);
                    if (sight == SightResult.Nulled) { Recall(); return; }
                    if (sight != SightResult.Blocked) transform.position = next;
                    if (sight == SightResult.Blocked || Vector2.Distance(next, _to) < 0.02f) Settle();
                    Stays?.Invoke(this);
                    break;
                }
                case Leg.Stay:
                    if (_body != null)
                    {
                        if (_body.IsDead) _body = null;   // it drops where they fell
                        else transform.position = (Vector2)_body.transform.position + _on;
                    }
                    if (Stays == null && _hides) { Recall(); return; }   // a reload: nobody is minding it
                    Stays?.Invoke(this);
                    break;
                default:
                {
                    Vector2 home = _owner.position;
                    var next = Vector2.MoveTowards(at, home, HomeSpeed * dt);
                    transform.position = next;
                    Trail();
                    if (Met != null) foreach (var hp in Bodies(next, R.LodgedRadius)) Meet(hp);
                    if (Vector2.Distance(next, home) < 0.35f) { Back?.Invoke(); Gone(); }
                    break;
                }
            }
        }

        void Trail()
        {
            _trail -= Time.deltaTime;
            if (_trail > 0f) return;
            _trail = 0.035f;
            AfterImage.Of(_sr, new Color(0.85f, 0.9f, 1f, 0.45f), 0.14f);
        }

        /// <summary>In the hand at once, or gone with its floor.</summary>
        public void Gone()
        {
            if (_over) return;
            _over = true;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            _over = true;
            if (_hides) _rig?.SetWeaponVisible(true);
        }

        static readonly Collider2D[] _touch = new Collider2D[24];

        /// <summary>Every living enemy or boss whose body is within <paramref name="r"/> of a spot.</summary>
        public static List<Health> Bodies(Vector2 at, float r)
        {
            var list = new List<Health>();
            int n = Physics2D.OverlapCircleNonAlloc(at, r, _touch);
            for (int i = 0; i < n; i++)
            {
                var c = _touch[i];
                if (c == null || c.GetComponentInParent<Enemies.EnemyController>() == null && c.GetComponentInParent<Bosses.Boss>() == null) continue;
                var hp = c.GetComponentInParent<Health>();
                if (hp != null && !hp.IsDead && !list.Contains(hp)) list.Add(hp);
            }
            return list;
        }
    }
}
