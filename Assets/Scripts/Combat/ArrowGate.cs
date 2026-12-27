using UnityEngine;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>GATE (EXCHANGE-DEPTH.md 19): two posts of light and the line between them. An arrow whose flight crosses the
    /// line hits twice as hard. One stands at a time.</summary>
    public class ArrowGate : MonoBehaviour
    {
        public static ArrowGate Current { get; private set; }
        [SerializeField] SpriteRenderer _line, _a, _b;
        [SerializeField] Vector2 _p, _q;
        [SerializeField] float _until, _litAt = -9f;
        static Sprite _post, _dot;

        public static void Stand(Vector2 at, Vector2 facing)
        {
            Close();
            var go = new GameObject("arrow-gate");
            go.transform.position = at;
            var g = go.AddComponent<ArrowGate>();
            var side = new Vector2(-facing.y, facing.x) * R.GateHalf;
            g._p = at - side; g._q = at + side; g._until = Time.time + R.GateSeconds;
            _dot = _dot != null ? _dot : Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
            g._line = Child(go, "line", SortingOrders.GroundFx, _dot);
            var by = g._q - g._p;
            g._line.transform.position = g._p;
            g._line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(by.y, by.x) * Mathf.Rad2Deg);
            g._line.transform.localScale = new Vector3(by.magnitude, 3f / 56.25f, 1f);
            g._a = Child(go, "post", 0, Post()); g._b = Child(go, "post", 0, Post());
            g._a.transform.position = g._p; g._b.transform.position = g._q;
            g._a.gameObject.AddComponent<DepthSorted>().Fixed = true;
            g._b.gameObject.AddComponent<DepthSorted>().Fixed = true;
            TexelFx.Star(g._p, TexelFx.Gold, 5, 0.16f);
            TexelFx.Star(g._q, TexelFx.Gold, 5, 0.16f);
            Current = g;
        }

        public static void Close() { if (Current != null) Destroy(Current.gameObject); Current = null; }

        static SpriteRenderer Child(GameObject of, string name, int order, Sprite s)
        {
            var go = new GameObject(name);
            go.transform.SetParent(of.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order;
            return sr;
        }

        static Sprite Post()
        {
            if (_post != null) return _post;
            const int w = 8, h = 44;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float half = y > h - 9 ? (h - y) * 0.42f : 3.6f, off = Mathf.Abs(x + 0.5f - w / 2f);
                if (off > half) continue;
                float up = y / (float)h;
                px[y * w + x] = off < 1.2f ? new Color32(255, 250, 226, 255) : new Color32(246, 190, 80, (byte)(235 - 110 * up));
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels32(px); tex.Apply();
            return _post = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 56.25f);
        }

        /// <summary>Does the way from <paramref name="a"/> to <paramref name="b"/> go between the posts?</summary>
        public static bool Crosses(Vector2 a, Vector2 b)
        {
            if (Current == null) return false;
            Vector2 p = Current._p, r = Current._q - p, s = b - a;
            float d = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(d) < 1e-6f) return false;
            var o = a - p;
            float t = (o.x * s.y - o.y * s.x) / d, u = (o.x * r.y - o.y * r.x) / d;
            return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }

        /// <summary>An arrow went through.</summary>
        public static void Lit() { if (Current != null) Current._litAt = Time.time; }

        void Update()
        {
            float left = _until - Time.time;
            if (left <= 0f) { if (Current == this) Current = null; Destroy(gameObject); return; }
            float hot = Mathf.Clamp01(1f - (Time.time - _litAt) / 0.25f), fade = left < 2f ? 0.45f + 0.55f * Mathf.PingPong(left * 3f, 1f) : 1f;
            _line.color = new Color(1f, 0.82f + 0.18f * hot, 0.38f + 0.6f * hot, (0.55f + 0.12f * Mathf.Sin(Time.time * 6f) + 0.35f * hot) * fade);
            _a.color = _b.color = new Color(1f, 1f, 1f, fade);
        }

        void OnDestroy() { if (Current == this) Current = null; }
    }
}
