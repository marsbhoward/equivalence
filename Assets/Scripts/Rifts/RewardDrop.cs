using UnityEngine;
using Convergence.Core;

namespace Convergence.Rifts
{
    /// <summary>
    /// A CLEARED FLOOR'S REWARD, standing on the ground in front of the doors (EXCHANGE-DEPTH.md 7-12): the mark its door
    /// carried, hanging in a beam. USE opens what it holds; the doors come once it is answered.
    /// </summary>
    public class RewardDrop : MonoBehaviour
    {
        const float Reach = 1.3f, MarkSize = DoorMarks.Size / 56.25f, FallSeconds = 0.35f;

        Transform _player;
        System.Action _open;
        LootBeam _beam;
        [SerializeField] SpriteRenderer _mark, _second;
        float _t;
        bool _done;

        /// <param name="second">A second mark beside the first (floor 1's lights and heavies).</param>
        public static RewardDrop Stand(Vector2 at, Transform parent, Transform player, DoorReward mark, DoorReward second, System.Action open)
        {
            var go = new GameObject("reward-drop");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = Arena.NearestFloor(at, 0.6f);
            var r = go.AddComponent<RewardDrop>();
            r._player = player;
            r._open = open;
            var c = new Color(1f, 0.86f, 0.52f);
            r._beam = LootBeam.Attach(go.transform, 0f, SortingOrders.Fx - 42);
            r._beam.Tint = c;
            Convergence.Art.Lighting.Glow.Attach(go, 1.5f, c, 0.8f);
            r._mark = Mark(go.transform, mark);
            if (second != DoorReward.None) r._second = Mark(go.transform, second);
            DepthSorted.Attach(go, 0f, isFixed: true, r._beam.GetComponent<SpriteRenderer>());
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Place, go.transform.position);
            r.Place();
            return r;
        }

        static SpriteRenderer Mark(Transform parent, DoorReward r)
        {
            var go = new GameObject("mark");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * MarkSize;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = DoorMarks.Get(r);
            sr.sortingOrder = SortingOrders.Fx - 40;
            return sr;
        }

        public void Close()
        {
            if (_done) return;
            _done = true;
            Combat.TexelFx.Star((Vector2)transform.position + Vector2.up * 0.62f, Combat.TexelFx.Gold, 9, 0.2f);
            Destroy(gameObject);
        }

        /// <summary>It drops in, then hangs, on whole texels.</summary>
        void Place()
        {
            float fall = Mathf.Clamp01(_t / FallSeconds);
            float y = 0.62f + 1.6f * (1f - fall) * (1f - fall) + (fall >= 1f ? 0.05f * Mathf.Sin((_t - FallSeconds) * 2.4f) : 0f);
            y = Mathf.Round(y * 56.25f) / 56.25f;
            float side = _second != null ? 0.46f : 0f;
            if (_mark != null) _mark.transform.localPosition = new Vector3(-side, y, 0f);
            if (_second != null) _second.transform.localPosition = new Vector3(side, y, 0f);
        }

        void Update()
        {
            if (_done) return;
            _t += Time.deltaTime;
            Place();
            bool near = _player != null && Vector2.Distance(_player.position, transform.position) <= Reach * GearPickup.ReachMul;
            if (_beam != null) _beam.Strength = (near ? 1.1f : 0.85f) + 0.15f * Mathf.Sin(_t * 2.6f);
            if (!near || _t < FallSeconds) return;
            Controls.OfferUse("TAKE IT");
            if (Controls.InteractTapped) _open?.Invoke();
        }
    }
}
