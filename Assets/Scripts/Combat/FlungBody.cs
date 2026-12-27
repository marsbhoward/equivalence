using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;

namespace Convergence.Combat
{
    /// <summary>
    /// THROWN BODY (EXCHANGE-DEPTH.md 16): the picture of an enemy a heavy just killed, spinning off along the blow and telling
    /// the player who it meets, until its distance or a wall ends it. The body itself is already gone; this copies its sprites.
    /// </summary>
    public class FlungBody : MonoBehaviour
    {
        [SerializeField] Vector2 _dir;
        [SerializeField] float _left, _speed, _radius, _lift, _far;
        [SerializeField] SpriteRenderer[] _parts;
        HashSet<Health> _met;
        System.Action<Health> _onMeet;

        public static void Launch(Transform dead, Vector2 dir, float far, float speed, float radius, System.Action<Health> onMeet)
        {
            var from = dead.Find("visual");
            if (from == null) from = dead;
            var go = new GameObject("flung.body");
            go.transform.position = dead.position;
            var b = go.AddComponent<FlungBody>();
            b._dir = dir; b._left = b._far = far; b._speed = speed; b._radius = radius; b._onMeet = onMeet;
            var spin = new GameObject("spin").transform;
            spin.SetParent(go.transform, false);
            var parts = new List<SpriteRenderer>();
            foreach (var src in from.GetComponentsInChildren<SpriteRenderer>())
            {
                // Its body only: not its shadow, a ring under it or a mark over its head.
                if (!src.enabled || src.sprite == null || src.sortingOrder < SortingOrders.ForDepth(dead.position.y) - 40 || src.sortingOrder >= SortingOrders.StatusOverlay) continue;
                var p = new GameObject(src.name).AddComponent<SpriteRenderer>();
                p.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
                p.transform.localScale = src.transform.lossyScale;
                p.transform.SetParent(spin, true);
                p.sprite = src.sprite; p.color = src.color; p.flipX = src.flipX; p.flipY = src.flipY;
                p.sharedMaterial = src.sharedMaterial;
                p.sortingOrder = src.sortingOrder;
                parts.Add(p);
            }
            b._parts = parts.ToArray();
        }

        void Update()
        {
            float dt = Time.deltaTime, step = Mathf.Min(_left, _speed * dt);
            Vector2 at = transform.position, next = at + _dir * step;
            bool wall = Arena.WallBetween(at, next + _dir * 0.3f) || Vector2.Distance(Arena.ShotClamp(next, 0.4f), next) > 0.001f;
            if (!wall) transform.position = next;
            _left -= step;
            float gone = 1f - _left / Mathf.Max(0.01f, _far);
            if (transform.childCount > 0)
            {
                var spin = transform.GetChild(0);
                spin.Rotate(0f, 0f, (_dir.x >= 0f ? -1f : 1f) * 640f * dt);
                spin.localPosition = new Vector3(0f, 0.55f * 4f * gone * (1f - gone), 0f);   // a low arc
            }
            float a = Mathf.Clamp01(_left / 0.8f);
            foreach (var p in _parts ?? System.Array.Empty<SpriteRenderer>())
                if (p != null) { var c = p.color; c.a = Mathf.Min(c.a, 0.35f + 0.65f * a); p.color = c; }
            _met ??= new HashSet<Health>();
            foreach (var e in new List<Enemies.EnemyController>(Enemies.EnemyRegistry.All))
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (hp == null || hp.IsDead || Vector2.Distance(hp.transform.position, transform.position) > _radius || !_met.Add(hp)) continue;
                _onMeet?.Invoke(hp);
            }
            if (!wall && _left > 0.001f) return;
            TexelFx.Puff(transform.position, wall ? TexelFx.Stone : TexelFx.Bone, 8, 5f, 0.35f);
            Destroy(gameObject);
        }
    }
}
