using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>
    /// TOSS UP (EXCHANGE-DEPTH.md 19): a disc knocked high off the body it hit, coming down on a ring on the floor. The
    /// player standing there sends it straight out again; anyone else, it lies a moment and comes back to the hand.
    /// </summary>
    public class TossedDisc : MonoBehaviour
    {
        static List<TossedDisc> _all;
        public static List<TossedDisc> All { get { _all ??= new(); _all.RemoveAll(d => d == null || d._over); return _all; } }

        [SerializeField] SpriteRenderer _sr, _shadow;
        [SerializeField] Transform _owner;
        [SerializeField] Vector2 _from, _spot;
        [SerializeField] float _at, _spin, _fellAt;
        [SerializeField] bool _over, _lies;
        Art.Gear.ICharacterRig _rig;
        /// <summary>Tosses running, this one counted.</summary>
        public int Power;
        System.Func<TossedDisc, bool> _landed;

        public Vector2 Spot => _spot;
        public bool Falling => !_lies;
        public float Fall01 => Mathf.Clamp01((Time.time - _at) / R.TossAir);

        /// <param name="landed">Down: true when the player took it (it goes out again as a new throw).</param>
        public static TossedDisc Up(GameObject owner, Art.Gear.ICharacterRig rig, SpriteRenderer was, Vector2 from, Vector2 spot, int power,
                                    System.Func<TossedDisc, bool> landed)
        {
            var go = new GameObject("tossed-disc");
            go.transform.position = from;
            go.transform.localScale = was.transform.lossyScale;
            var d = go.AddComponent<TossedDisc>();
            d._owner = owner.transform; d._rig = rig; d._from = from; d._spot = spot; d._at = Time.time; d.Power = power; d._landed = landed;
            d._sr = DiscVisual.Add(go);
            d._sr.transform.localScale = Vector3.one;
            d._sr.sprite = was.sprite;
            d._sr.color = was.color;
            d._sr.sortingOrder = SortingOrders.Fx + 1;
            DiscVisual.Centre(d._sr);
            var sh = new GameObject("shadow");
            d._shadow = sh.AddComponent<SpriteRenderer>();
            d._shadow.sprite = Spr.Circle;
            d._shadow.color = new Color(0f, 0f, 0f, 0.35f);
            d._shadow.sortingOrder = SortingOrders.GroundFx + 1;
            rig?.SetWeaponVisible(false);
            All.Add(d);
            return d;
        }

        void Update()
        {
            if (_owner == null) { Gone(); return; }
            float dt = Time.deltaTime;
            if (_lies)
            {
                if (_shadow != null) _shadow.enabled = false;
                if (Time.time < _fellAt + R.TossLies) return;
                _spin += 1080f * dt;
                transform.localRotation = Quaternion.Euler(0f, 0f, _spin);
                transform.position = Vector2.MoveTowards(transform.position, _owner.position, R.PlaceHomeSpeed * dt);
                if (Vector2.Distance(transform.position, _owner.position) < 0.35f) Gone();
                return;
            }
            float k = Fall01;
            _spin += 900f * dt;
            transform.localRotation = Quaternion.Euler(0f, 0f, _spin);
            var ground = Vector2.Lerp(_from, _spot, k);
            transform.position = ground + Vector2.up * (R.TossHigh * 4f * k * (1f - k));
            float s = Mathf.Lerp(0.16f, 0.30f, k);
            _shadow.transform.position = ground;
            _shadow.transform.localScale = new Vector3(s, s * 0.55f, 1f);
            if (k < 1f) return;
            if (_landed != null && _landed(this)) { Gone(); return; }
            _lies = true;
            _fellAt = Time.time;
            _sr.sortingOrder = SortingOrders.GroundFx + 2;
            transform.localRotation = Quaternion.identity;
            TexelFx.Dust(_spot, TexelFx.Stone, 0.35f);
            Audio.Sfx.Play(Audio.Sound.Thud, _spot, 0.45f);
        }

        public void Gone()
        {
            if (_over) return;
            _over = true;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            _over = true;
            _rig?.SetWeaponVisible(true);
            if (_shadow != null) Destroy(_shadow.gameObject);
        }
    }
}
