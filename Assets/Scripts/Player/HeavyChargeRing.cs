using UnityEngine;
using Convergence.Core;

namespace Convergence.Player
{
    /// <summary>
    /// The COMBAT DEPTH prototype's heavy charge (COMBAT-DEPTH.md; the user's pick on mock heavy1): a gold ring on
    /// the ground round the feet closing onto a faint mark as the charge fills, turning WHITE and thick for the
    /// perfect window. THE RADIUS IS THE CLOCK, as the guard ring's is. On the ground (GroundFx), so it never lies
    /// over a body. Attached once, switched off between charges; plain Object references survive a reload.
    /// </summary>
    public class HeavyChargeRing : MonoBehaviour
    {
        const float From = 0.95f, To = 0.34f;
        static readonly Color Gold = new(0.91f, 0.71f, 0.25f, 0.95f);

        PlayerController _pc;
        SpriteRenderer _ring, _mark;
        Transform _feet;
        static Sprite _thin, _thick;

        public static HeavyChargeRing Attach(PlayerController pc)
        {
            if (pc == null) return null;
            var have = pc.GetComponentInChildren<HeavyChargeRing>(true);
            if (have != null) { have._pc = pc; return have; }
            var go = new GameObject("heavy-charge-ring");
            go.transform.SetParent(pc.transform, false);
            var r = go.AddComponent<HeavyChargeRing>();
            r._pc = pc;
            r._ring = Make(go.transform, "ring", SortingOrders.GroundFx + 1);
            r._mark = Make(go.transform, "mark", SortingOrders.GroundFx);
            return r;
        }

        static SpriteRenderer Make(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        /// <summary>A ring one unit across, <paramref name="thick"/> texels of 96 wide - hard-edged, as the mock's.</summary>
        static Sprite RingSprite(int thick)
        {
            const int N = 96;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * N + x] = d <= N / 2f && d > N / 2f - thick ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }

        void LateUpdate()
        {
            if (_pc == null || _ring == null) return;
            bool on = _pc.HeavyCharging;
            _ring.enabled = _mark.enabled = on;
            if (!on) return;
            if (_thin == null) _thin = RingSprite(3);
            if (_thick == null) _thick = RingSprite(6);
            _mark.sprite = _thin;

            if (_feet == null) _feet = Combat.ReleaseCanvas.ShadowOf(_pc.transform);
            transform.position = _feet.position;
            bool perfect = _pc.HeavyInWindow;
            float r = Mathf.Lerp(From, To, _pc.HeavyCharge01) * 2f;
            _ring.transform.localScale = new Vector3(r, r, 1f);
            _ring.sprite = perfect ? _thick : _thin;
            // Full and past the window: the gold again, held at the mark - the release is late.
            _ring.color = perfect ? Color.white : Gold;
            _mark.transform.localScale = new Vector3(To * 2f, To * 2f, 1f);
            _mark.color = new Color(1f, 1f, 1f, perfect ? 0f : 0.35f);
        }
    }
}
