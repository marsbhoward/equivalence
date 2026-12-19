using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;

namespace Convergence.Hazards
{
    /// <summary>
    /// TALL PIECES AT THE EDGES (the user's pick, round dress1, 2026-12-19): Hades puts its height
    /// where the room meets its edge - pillars along the lips and in the back corners - so the
    /// frame is held at its sides and the fighting ground stays open. Ours were a lattice over
    /// the middle only. These are permanent pillars (trees in the forest), always whole, stood
    /// flush against the side lips (weighted there, where they are seen) and in the north wall's
    /// two corners. Real columns: a collider, the see-through fade with a body behind, the
    /// Hades looks and their rolls (fire, ring). Never cracked, so nothing can break them; not in
    /// the field's column list, so no force field anchors to them.
    ///
    /// Flush means no pocket: the gap left between a pillar and the barrier is far narrower than
    /// a body. Enemies arriving from that edge step past them (<see cref="Near"/>, asked by
    /// GameBootstrap.EdgePointOnce).
    /// </summary>
    public static class EdgePieces
    {
        /// <summary>This floor's pieces (centre, radius) - re-laid every floor; empty is fine after a
        /// reload (it only steers arrivals).</summary>
        static List<(Vector2 at, float r)> _spots = new();

        public static void Clear() => (_spots ??= new()).Clear();

        /// <summary>Is <paramref name="p"/> within <paramref name="margin"/> of an edge piece?</summary>
        public static bool Near(Vector2 p, float margin)
        {
            if (_spots == null) return false;
            foreach (var (at, r) in _spots)
                if ((p - at).sqrMagnitude < (r + margin) * (r + margin)) return true;
            return false;
        }

        /// <summary>Lay the floor's edge pieces, clear of the spire, the circle, the door's path and
        /// every column already standing. Seeded from the floor: no UnityEngine.Random.</summary>
        public static void Lay(Transform parent, int seed, Vector2? spire, Vector2? circle)
        {
            Clear();
            if (!Tuning.EdgePieces.Enabled || parent == null) return;
            var rng = new System.Random(seed * 41 + 13);
            var inner = Arena.Inner;
            var standing = new List<(Vector2 at, float r)>();
            foreach (Transform c in parent)
                if (c.TryGetComponent<Column>(out var col)) standing.Add((c.position, col.Radius));

            // Down each side, flush against the lip.
            for (float y = -inner.y + Tuning.EdgePieces.SideFrom; y <= inner.y - Tuning.EdgePieces.SideTo; y += Tuning.EdgePieces.SideStep)
                foreach (float s in new[] { -1f, 1f })
                {
                    if (rng.NextDouble() > Tuning.EdgePieces.SideChance) continue;
                    var size = rng.NextDouble() < Tuning.EdgePieces.MediumShare ? ColumnSize.Medium : ColumnSize.Small;
                    float r = Column.RadiusFor(size);
                    float jitter = (float)(rng.NextDouble() - 0.5) * Tuning.EdgePieces.Jitter;
                    Try(parent, new Vector2(s * (inner.x - r - Tuning.EdgePieces.Flush), y + jitter), size, -s, spire, circle, standing);
                }

            // The north wall's two corners.
            foreach (float s in new[] { -1f, 1f })
            {
                if (rng.NextDouble() > Tuning.EdgePieces.CornerChance) continue;
                var size = rng.NextDouble() < Tuning.EdgePieces.MediumShare ? ColumnSize.Medium : ColumnSize.Small;
                float r = Column.RadiusFor(size);
                Try(parent, new Vector2(s * (inner.x - Tuning.EdgePieces.CornerIn), Arena.NorthWallFoot - r - Tuning.EdgePieces.Flush),
                    size, -s, spire, circle, standing);
            }
        }

        /// <summary>Stand one at <paramref name="at"/>, or walk it in along <paramref name="inward"/>
        /// (a shaped room's lip may sit further in) until it fits; give up past a few steps.</summary>
        static void Try(Transform parent, Vector2 at, ColumnSize size, float inward, Vector2? spire, Vector2? circle,
                        List<(Vector2 at, float r)> standing)
        {
            float r = Column.RadiusFor(size);
            for (int k = 0; k < 10; k++)   // a grown room's lip may sit three cells in
            {
                var p = at + new Vector2(inward * k * 0.5f, 0f);
                if (!Fits(p, r, spire, circle, standing)) continue;
                Column.Spawn(p, size, false, parent, tall: true).name = $"column.{size}.edge";
                standing.Add((p, r));
                _spots.Add((p, r));
                return;
            }
        }

        static bool Fits(Vector2 p, float r, Vector2? spire, Vector2? circle, List<(Vector2 at, float r)> standing)
        {
            if (!Arena.OnFloor(p, r) || Arena.NearTierEdge(p, r + 0.2f) || Arena.OnIsland(p, r)) return false;
            if (FloorPits.At(p) != null) return false;
            float keep = Tuning.EdgePieces.Keep;
            if (spire.HasValue && (p - spire.Value).sqrMagnitude < keep * keep) return false;
            if (circle.HasValue && (p - circle.Value).sqrMagnitude < keep * keep) return false;
            if ((p - Arena.SouthSpawnPoint).sqrMagnitude < keep * keep) return false;
            if (Mathf.Abs(p.x) < Tuning.Regions.PathWidth * 0.5f + r + 0.5f && p.y > 0f) return false;   // the door
            foreach (var (q, qr) in standing)
                if ((p - q).sqrMagnitude < (r + qr + Tuning.EdgePieces.Gap) * (r + qr + Tuning.EdgePieces.Gap)) return false;
            return Physics2D.OverlapCircle(p, r * 0.9f) == null;   // a wall block, the player
        }
    }
}
