using UnityEngine;
using Convergence.Art.Biomes;
using Convergence.Core;

namespace Convergence.Hazards
{
    /// <summary>
    /// The floor laid in REGIONS, not one tile wall to wall (the user's note after Hades, picks round
    /// dress2 2026-12-19): a round INLAY at the Large column (else, sometimes, the widest open spot
    /// near the middle), a key-pattern BORDER along the foot of the north wall, a slab PATH from the
    /// north door so the way out reads before it opens. Pictures only, on the floor-detail layer,
    /// placed after the room's hazards from the floor's scene seed on a System.Random. The forest
    /// lays its own ground and the caves and the peaks are natural (ColumnArt.IsNatural); this is
    /// for the worked places - the Tower, the sky ruin, the salt flats. Drawn by ColumnArt.Regions.
    /// </summary>
    public static class FloorRegions
    {
        const float Ppu = ColumnArt.RingPpu;

        public static void Lay(Transform parent, int seed, Vector2? spire, Vector2? circle)
        {
            // The forest lays its own ground; the caves and the peaks stand natural pillars on bare rock
            // and snow, so worked paving - gold key, slabs, a rosette - would be the Tower's there.
            if (!Tuning.Regions.Enabled || parent == null || Biome.Is(BiomeKind.Forest) || ColumnArt.IsNatural) return;
            var root = new GameObject("regions").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(seed * 13 + 7);
            var door = Arena.NorthDoorPoint;
            float top = Arena.NorthWallFoot;

            // The path from the north door, if the ground under it is whole.
            float pw = Tuning.Regions.PathWidth, pl = Tuning.Regions.PathLength;
            var pathAt = new Vector2(door.x, top - pl * 0.5f);
            bool path = true;
            for (float y = top - 0.3f; y > top - pl; y -= 0.5f)
                for (float x = -pw * 0.5f + 0.2f; x <= pw * 0.5f - 0.2f; x += pw * 0.5f - 0.2f)
                    if (!Clear(new Vector2(door.x + x, y))) path = false;
            if (path) Put(root, "path", ColumnArt.PathSlabs(), pathAt);

            // The key border along the wall's foot, broken where the path meets the wall.
            float chunk = Tuning.Regions.BorderChunkTexels / Ppu, inner = Arena.Inner.x;
            float by = top - Tuning.Regions.BorderInset;
            for (float x = -inner + chunk * 0.5f; x <= inner - chunk * 0.5f + 0.01f; x += chunk)
            {
                if (path && Mathf.Abs(x - door.x) < pw * 0.5f + chunk * 0.5f) continue;
                var p = new Vector2(x, by);
                if (Clear(p) && Clear(p + Vector2.left * chunk * 0.45f) && Clear(p + Vector2.right * chunk * 0.45f))
                    Put(root, "border", ColumnArt.BorderChunk(), p);
            }

            // The inlay: round the Large column, else sometimes in the widest open spot near the middle.
            Vector2? at = null;
            foreach (var c in parent.GetComponentsInChildren<Column>())
                if (c.Size == ColumnSize.Large && !c.Broken) { at = c.transform.position; break; }
            if (at == null && rng.NextDouble() < Tuning.Regions.InlayOpenChance) at = OpenSpot(parent, spire, circle, door);
            if (at != null && Far(at.Value, spire) && Far(at.Value, circle))
                Put(root, "inlay", ColumnArt.Inlay(), at.Value);
        }

        static bool Clear(Vector2 p) => Arena.OnFloor(p, 0.05f) && FloorPits.At(p) == null;

        static bool Far(Vector2 p, Vector2? q) => q == null || (p - q.Value).magnitude >= Tuning.Regions.InlayAvoid;

        /// <summary>The point nearest the middle whose whole inlay lies on open floor, clear of columns.</summary>
        static Vector2? OpenSpot(Transform parent, Vector2? spire, Vector2? circle, Vector2 door)
        {
            float R = Tuning.Regions.InlayRadius + Tuning.Regions.InlayClear;
            var columns = parent.GetComponentsInChildren<Column>();
            Vector2? best = null; float bestD = float.MaxValue;
            var inner = Arena.Inner;
            for (float x = -inner.x + R; x <= inner.x - R; x += 0.5f)
            for (float y = -inner.y + R * ColumnArt.Squash + 0.5f; y <= inner.y - R * ColumnArt.Squash - 0.5f; y += 0.5f)
            {
                var p = new Vector2(x, y);
                float d = p.sqrMagnitude;
                if (d >= bestD || !Far(p, spire) || !Far(p, circle) || (p - door).magnitude < R + 1f) continue;
                bool ok = Clear(p);
                for (int i = 0; i < 12 && ok; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    ok = Clear(p + new Vector2(Mathf.Cos(a) * R, Mathf.Sin(a) * R * ColumnArt.Squash));
                }
                foreach (var c in columns)
                {
                    if (!ok) break;
                    var q = (Vector2)c.transform.position - p;
                    float e = (q.x * q.x) / (R * R) + (q.y * q.y) / (R * R * ColumnArt.Squash * ColumnArt.Squash);
                    if (e < 1.4f) ok = false;
                }
                if (ok) { best = p; bestD = d; }
            }
            return best;
        }

        static void Put(Transform root, string name, Sprite sprite, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortingOrders.FloorDetail;
            sr.color = Biome.GroundTint;   // laid in the ground, so as dark as it (round dress1)
        }
    }
}
