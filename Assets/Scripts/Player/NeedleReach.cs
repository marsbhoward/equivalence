using UnityEngine;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// NEEDLE's measure (EXCHANGE-DEPTH.md 12): where the thrust's tip will land, a small arc on the ground ahead of the
    /// feet, faint until the body aimed at stands in it, then gold. Shown only near an enemy.
    /// </summary>
    public class NeedleReach : MonoBehaviour
    {
        const float Ppu = 56.25f, HalfAngle = 15f;
        [SerializeField] SpriteRenderer _sr;
        [SerializeField] float _drawnFor = -1f;
        PlayerController _pc;

        public static NeedleReach Attach(PlayerController pc)
        {
            var go = new GameObject("needle-reach");
            go.transform.SetParent(pc.transform, false);
            var n = go.AddComponent<NeedleReach>();
            n._pc = pc;
            n._sr = go.AddComponent<SpriteRenderer>();
            n._sr.sortingOrder = SortingOrders.GroundFx;
            return n;
        }

        void LateUpdate()
        {
            if (_pc == null) _pc = GetComponentInParent<PlayerController>();
            var t = _pc != null && _pc.Targeting != null ? _pc.Targeting.Target : null;
            float range = _pc != null ? _pc.NeedleRange : 0f;
            bool on = _pc != null && _pc.NeedleOn && t != null && !t.IsDead
                      && Vector2.Distance(t.transform.position, _pc.transform.position) < range * 1.8f;
            _sr.enabled = on;
            if (!on) return;
            if (Mathf.Abs(range - _drawnFor) > 0.02f) Draw(range);
            var to = (Vector2)t.transform.position - (Vector2)_pc.transform.position;
            var facing = _pc.Facing;
            transform.position = Combat.ReleaseCanvas.Feet(_pc.transform);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
            bool held = to.magnitude >= range * R.NeedleTipFrom && to.magnitude <= range * 1.08f && Vector2.Angle(facing, to) < 22f;
            _sr.color = held ? new Color(1f, 0.80f, 0.32f, 1f) : new Color(1f, 1f, 1f, 0.45f);
        }

        void Draw(float range)
        {
            _drawnFor = range;
            float a = HalfAngle * Mathf.Deg2Rad, lo = range * R.NeedleTipFrom;
            int x0 = Mathf.FloorToInt(lo * Mathf.Cos(a) * Ppu) - 1, w = Mathf.CeilToInt(range * Ppu) + 2 - x0, hh = Mathf.CeilToInt(range * Mathf.Sin(a) * Ppu) + 2, h = hh * 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + x0 + 0.5f) / Ppu, dy = (y - hh + 0.5f) / Ppu, d = Mathf.Sqrt(dx * dx + dy * dy), g = Mathf.Abs(Mathf.Atan2(dy, dx));
                byte al = 0;
                if (g <= a && d >= lo && d <= range)
                {
                    bool line = d < lo + 2f / Ppu || d > range - 2f / Ppu || (a - g) * d < 2f / Ppu;
                    al = line ? (byte)230 : (byte)40;
                }
                px[y * w + x] = new Color32(255, 255, 255, al);
            }
            tex.SetPixels32(px); tex.Apply();
            if (_sr.sprite != null) { Destroy(_sr.sprite.texture); Destroy(_sr.sprite); }
            _sr.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(-x0 / (float)w, 0.5f), Ppu);
        }
    }
}
