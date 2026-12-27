using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>COUNTED ARROWS (EXCHANGE-DEPTH.md 19): an arrow lying where it fell, until the player walks over it.</summary>
    public class FallenArrow : MonoBehaviour
    {
        static List<FallenArrow> _all;
        public static List<FallenArrow> All { get { _all ??= new(); _all.RemoveAll(a => a == null || a._over); return _all; } }

        [SerializeField] Transform _owner;
        [SerializeField] SpriteRenderer _ring;
        [SerializeField] Vector2 _from, _to;
        [SerializeField] float _born;
        [SerializeField] bool _over;
        const float Flight = 0.16f;

        public static void Drop(Transform owner, Sprite arrow, Vector2 from, Vector2 along, int seed)
        {
            // Past the body it struck, a little to one side by its number: they never lie in one heap.
            float k = Mathf.Repeat(seed * 0.618034f, 1f), side = Mathf.Repeat(seed * 0.414214f, 1f) - 0.5f;
            var dir = along.sqrMagnitude > 1e-5f ? along.normalized : Vector2.right;
            var to = from + dir * Mathf.Lerp(R.CountedPastMin, R.CountedPastMax, k) + new Vector2(-dir.y, dir.x) * side * 0.9f;
            var most = Arena.Inner - Vector2.one * 0.4f;   // never past an open edge: nobody could fetch it
            to = new Vector2(Mathf.Clamp(to.x, -most.x, most.x), Mathf.Clamp(to.y, -most.y, most.y));
            if (!Arena.OnFloor(to, 0.25f)) to = Arena.NearestFloor(to, 0.3f);
            var go = new GameObject("fallen-arrow");
            var a = go.AddComponent<FallenArrow>();
            a._owner = owner; a._from = from; a._to = to; a._born = Time.time;
            var pic = new GameObject("pic");
            pic.transform.SetParent(go.transform, false);
            var sr = pic.AddComponent<SpriteRenderer>();
            sr.sprite = arrow != null ? arrow : Spr.Capsule;
            float s = arrow != null ? Tuning.Player.ArenaVisualScale : 0.3f;
            pic.transform.localScale = arrow != null ? new Vector3(s, s, 1f) : new Vector3(0.5f, 0.11f, 1f);
            // Point down in the floor, leaning the way it flew.
            pic.transform.localRotation = Quaternion.Euler(0f, 0f, dir.x >= 0f ? -62f : -118f);
            pic.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            sr.sortingOrder = SortingOrders.Fx - 1;
            var ring = new GameObject("ring");
            ring.transform.SetParent(go.transform, false);
            a._ring = ring.AddComponent<SpriteRenderer>();
            a._ring.sprite = TexelFx.RingSprite(0.2f);
            a._ring.sortingOrder = SortingOrders.GroundFx;
            go.transform.position = from;
            All.Add(a);
        }

        void Update()
        {
            if (_owner == null) { Destroy(gameObject); return; }
            float k = Mathf.Clamp01((Time.time - _born) / Flight);
            transform.position = Vector2.Lerp(_from, _to, k);
            if (_ring != null) _ring.color = new Color(1f, 0.80f, 0.32f, k < 1f ? 0f : 0.55f + 0.3f * Mathf.Sin(Time.time * 5f));
            if (k < 1f || Vector2.Distance(_owner.position, _to) > R.CountedFetch) return;
            _owner.GetComponent<Player.PlayerController>()?.ArrowFetched(_to);
            _over = true;
            Destroy(gameObject);
        }
    }
}
