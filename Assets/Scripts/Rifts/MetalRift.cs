using UnityEngine;
using Convergence.Core;

namespace Convergence.Rifts
{
    /// <summary>
    /// THE METAL RIFT (ALCHEMY.md, the tab1 pick 2026-12-17): a gold tear that stands in a cleared room on the
    /// floors the run planned for it (GameBootstrap.Alchemy), beside the door. [E] at it offers two metals
    /// other than the one carried: take one or neither. It is not an exit - the floor planner's exits and
    /// their counts are untouched. Gone once answered; the floor is remembered so a resume never offers it twice.
    /// </summary>
    public class MetalRift : MonoBehaviour
    {
        public const float Reach = 1.3f;
        static readonly Color Gilt = new(1f, 0.82f, 0.36f);

        Transform _player;
        System.Action _open;
        LootBeam _beam;
        Convergence.Art.Lighting.Glow _light;
        float _t;
        bool _done;

        public bool InReach => _player != null && !_done
            && Vector2.Distance(_player.position, transform.position) <= Reach * GearPickup.ReachMul;

        string _use = "METALS";

        public static MetalRift Stand(Vector2 at, Transform parent, Transform player, System.Action open,
                                      string use = "METALS", Color? tint = null)
        {
            var go = new GameObject("metal-rift");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = Arena.NearestFloor(at, 0.6f);
            var r = go.AddComponent<MetalRift>();
            r._player = player;
            r._open = open;
            r._use = use;
            var c = tint ?? Gilt;
            r._beam = LootBeam.Attach(go.transform, 0f, SortingOrders.Fx - 42);
            r._beam.Tint = c;
            r._light = Convergence.Art.Lighting.Glow.Attach(go, 1.4f, c, 0.9f);
            RiftShards.Attach(go.transform, 0.45f, 5, SortingOrders.Fx - 40, along: 0.5f);
            DepthSorted.Attach(go, 0f, isFixed: true, r._beam.GetComponent<SpriteRenderer>());
            return r;
        }

        /// <summary>Answered (a metal taken or both refused): the tear closes.</summary>
        public void Close()
        {
            if (_done) return;
            _done = true;
            RiftImplosion.At(transform.position, 0.6f);
            Destroy(gameObject);
        }

        void Update()
        {
            if (_done) return;
            _t += Time.deltaTime;
            bool near = InReach;
            if (_beam != null) _beam.Strength = (near ? 1.1f : 0.85f) + 0.15f * Mathf.Sin(_t * 2.6f);
            if (!near) return;
            Controls.OfferUse(_use);   // the touch USE button
            if (!Controls.InteractTapped) return;
            _open?.Invoke();
        }
    }
}
