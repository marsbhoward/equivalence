using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>
    /// FUSE (EXCHANGE-DEPTH.md 19): a heavy arrow standing in a body, burning down. Each light that hits the body adds to it;
    /// it goes off when its time is up, or at once if the body dies. The blast is the player's (PlayerController.ReshapeBow).
    /// </summary>
    public class ArrowFuse : MonoBehaviour
    {
        static List<ArrowFuse> _all;
        public static List<ArrowFuse> All { get { _all ??= new(); _all.RemoveAll(f => f == null || f._over); return _all; } }

        [SerializeField] Health _hp;
        [SerializeField] SpriteRenderer _ring, _spark;
        [SerializeField] float _until, _tickAt;
        [SerializeField] bool _over;
        [SerializeField] Vector2 _last;
        /// <summary>The full draw it came from, in basics; lights added since.</summary>
        public float Worth;
        public int Lights { get; private set; }
        System.Action<ArrowFuse, Vector2> _blast;

        public float Radius => R.FuseRadius + R.FuseRadiusLight * Lights;

        public static ArrowFuse On(Health hp) => All.Find(f => f._hp == hp);

        public static void Stick(Health hp, Sprite arrow, Vector2 along, float worth, System.Action<ArrowFuse, Vector2> blast)
        {
            if (hp == null || hp.IsDead) return;
            // One a body: a second heavy is as good as two lights, and burns no longer.
            if (On(hp) is { } have) { have.Worth += worth * 0.5f; have.Add(); have.Add(); return; }
            var go = new GameObject("arrow-fuse");
            var f = go.AddComponent<ArrowFuse>();
            f._hp = hp; f.Worth = worth; f._blast = blast; f._until = Time.time + R.FuseSeconds;
            f._last = hp.transform.position;
            go.transform.position = f._last;
            var a = new GameObject("arrow");
            a.transform.SetParent(go.transform, false);
            var sr = a.AddComponent<SpriteRenderer>();
            sr.sprite = arrow != null ? arrow : Spr.Capsule;
            float s = arrow != null ? Tuning.Player.ArenaVisualScale : 0.3f;
            a.transform.localScale = new Vector3(s, s, 1f);
            a.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            a.transform.localPosition = -(Vector3)along * 0.22f + Vector3.up * 0.2f;
            sr.sortingOrder = SortingOrders.Fx - 1;
            f._ring = Child(go.transform, "ring", SortingOrders.GroundFx);
            f._spark = Child(go.transform, "spark", SortingOrders.Fx);
            f._spark.sprite = Spr.Circle;
            f._spark.transform.localPosition = -(Vector3)along * 0.5f + Vector3.up * 0.2f;
            All.Add(f);
        }

        static SpriteRenderer Child(Transform of, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(of, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A light hit its carrier.</summary>
        public void Add()
        {
            if (Lights >= R.FuseMost) return;
            Lights++;
            TexelFx.Glint(transform.position + Vector3.up * 0.3f, TexelFx.Fire, 5, 0.14f);
        }

        void Update()
        {
            bool dead = _hp == null || _hp.IsDead;
            if (!dead) transform.position = _last = _hp.transform.position;
            float left = _until - Time.time;
            if (dead || left <= 0f)
            {
                _over = true;
                _blast?.Invoke(this, _last);
                Destroy(gameObject);
                return;
            }
            // Quicker as it burns down.
            float beat = Mathf.Lerp(0.12f, 0.5f, Mathf.Clamp01(left / R.FuseSeconds));
            bool lit = Mathf.Repeat(left, beat) < beat * 0.5f;
            _ring.sprite = TexelFx.RingSprite(Radius);
            _ring.color = new Color(1f, lit ? 0.62f : 0.45f, 0.25f, lit ? 0.8f : 0.35f);
            float s = 0.10f + 0.022f * Lights;
            _spark.transform.localScale = new Vector3(s, s, 1f);
            _spark.color = lit ? new Color(1f, 0.95f, 0.7f) : new Color(1f, 0.55f, 0.2f);
            if (Time.time >= _tickAt) { _tickAt = Time.time + beat; Audio.Sfx.Play(Audio.Sound.FuseTick, _last, 0.5f); }
        }

        public void Gone() { _over = true; Destroy(gameObject); }
    }
}
