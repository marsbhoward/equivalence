using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Combat
{
    /// <summary>
    /// MARKS (EXCHANGE-DEPTH.md 12): the cuts the player's lights have left on a body, drawn on it one by one, waiting for a
    /// heavy to open them (PlayerController.Reshape). They close after a while without a new one. Full, they pulse.
    /// </summary>
    public class CutMarks : MonoBehaviour
    {
        static List<CutMarks> _all;
        public static List<CutMarks> All { get { _all ??= new(); _all.RemoveAll(m => m == null); return _all; } }

        [SerializeField] Health _hp;
        [SerializeField] SpriteRenderer[] _lines;
        [SerializeField] float _lastAt, _low, _tall, _wide;
        public Health Body => _hp;
        public int Count { get; private set; }

        // Where each lies on the body, as shares of its half width and its height, and its tilt.
        static readonly Vector3[] At =
        {
            new(-0.30f, 0.62f, 35f), new(0.34f, 0.40f, -40f), new(0.12f, 0.80f, -30f), new(-0.45f, 0.34f, -48f),
            new(0.50f, 0.66f, 42f), new(-0.05f, 0.22f, 28f), new(-0.02f, 0.50f, -18f), new(0.36f, 0.16f, 50f),
            // Refined to Deeper (Tuning.Reshape.DeeperCap).
            new(-0.52f, 0.78f, 15f), new(0.20f, 0.56f, 60f), new(-0.28f, 0.44f, 5f), new(0.55f, 0.28f, -20f), new(-0.40f, 0.14f, -35f), new(0.10f, 0.92f, 24f),
        };
        static Sprite _slash;

        public static void Add(Health hp, int n)
        {
            if (hp == null || hp.IsDead) return;
            CutMarks m = null;
            foreach (var x in All) if (x._hp == hp) m = x;
            if (m == null)
            {
                var go = new GameObject("status.cuts");
                go.transform.SetParent(hp.transform, false);
                m = go.AddComponent<CutMarks>();
                m._hp = hp;
                m.Measure();
                hp.Died += _ => { if (m != null) m.PassOn(); };
                All.Add(m);
            }
            int was = m.Count;
            m.Count = Mathf.Min(R.MarksCapNow, m.Count + n);
            m._lastAt = Time.time;
            for (int i = was; i < m.Count; i++) TexelFx.Glint(m.Place(i), TexelFx.Gold, 4, 0.12f);
        }

        /// <summary>How many cuts this body holds.</summary>
        public static int On(Health hp)
        {
            foreach (var m in All) if (m._hp == hp) return m.Count;
            return 0;
        }

        void Measure()
        {
            Vector2 feet = ReleaseCanvas.Feet(_hp.transform), at = _hp.transform.position;
            float top = OverHead.Top(_hp.transform, out float t, out _) ? t : at.y + 0.6f;
            _low = feet.y - at.y;
            _tall = Mathf.Clamp(top - feet.y, 0.5f, 2.4f);
            _wide = Mathf.Clamp(_tall * 0.42f, 0.25f, 0.9f);
        }

        Vector2 Place(int i)
        {
            var p = At[i % At.Length];
            return (Vector2)_hp.transform.position + new Vector2(p.x * _wide, _low + p.y * _tall);
        }

        void LateUpdate()
        {
            if (_hp != null && _hp.IsDead) PassOn();
            if (_hp == null || _hp.IsDead || Time.time - _lastAt > R.MarksSeconds) { Destroy(gameObject); return; }
            _lines ??= new SpriteRenderer[At.Length];
            if (_lines.Length < At.Length) System.Array.Resize(ref _lines, At.Length);
            if (_slash == null) _slash = Slash();
            transform.rotation = Quaternion.identity;
            float left = R.MarksSeconds - (Time.time - _lastAt);
            bool full = Count >= R.MarksCapNow;
            float a = left < 1.5f ? (Mathf.Repeat(left * 5f, 1f) < 0.5f ? 0.35f : 0.9f) : 1f;   // closing: it flickers
            for (int i = 0; i < Count; i++)
            {
                if (_lines[i] == null)
                {
                    var go = new GameObject("status.cut");
                    go.transform.SetParent(transform, false);
                    _lines[i] = go.AddComponent<SpriteRenderer>();
                    _lines[i].sprite = _slash;
                    _lines[i].sortingOrder = SortingOrders.StatusOverlay;
                }
                var s = _lines[i].transform;
                s.position = Place(i);
                s.rotation = Quaternion.Euler(0f, 0f, At[i % At.Length].z);
                var size = _hp.transform.lossyScale;
                s.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(size.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(size.y)), 1f);
                _lines[i].color = full && Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f ? new Color(1f, 1f, 1f, a) : new Color(1f, 0.82f, 0.38f, a);
            }
        }

        /// <summary>Refined to Passed On: a body that dies with cuts on it leaves them to the nearest one.</summary>
        void PassOn()
        {
            int n = Count;
            Count = 0;
            if (n == 0 || !R.Has(ReshapeStep.PassedOn)) return;
            Health next = null;
            float best = R.PassedOnReach;
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (hp == null || hp == _hp || hp.IsDead) continue;
                float d = Vector2.Distance(hp.transform.position, transform.position);
                if (d < best) { best = d; next = hp; }
            }
            if (next == null) return;
            for (int i = 0; i < Mathf.Min(n, 6); i++) TexelFx.Mote(Place(i), next.transform.position, TexelFx.Gold, 0.22f + 0.03f * i, null, SortingOrders.GroundFx + 2);
            Add(next, n);
        }

        /// <summary>The cuts opened: a line thrown through the body from each. Returns how many there were; they are gone.</summary>
        public int Open()
        {
            int n = Count;
            for (int i = 0; i < n; i++)
            {
                float d = At[i % At.Length].z * Mathf.Deg2Rad;
                TexelFx.Cut(Place(i), TexelFx.Gold, new Vector2(Mathf.Cos(d), Mathf.Sin(d)), 0.45f);
            }
            if (n > 0) TexelFx.Star((Vector2)_hp.transform.position + Vector2.up * (_low + _tall * 0.5f), TexelFx.Gold, Mathf.Min(7, 3 + n / 2), 0.14f);
            Count = 0;
            Destroy(gameObject);
            return n;
        }

        /// <summary>A slim cut, thick in the middle, dark-edged: white, to be tinted.</summary>
        static Sprite Slash()
        {
            const int W = 23, H = 7;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = Mathf.Abs(x - W / 2) / (W / 2f), half = 1.6f * (1f - u * u);
                float d = Mathf.Abs(y - H / 2);
                px[y * W + x] = d <= half - 0.4f ? new Color32(255, 255, 255, 255) : d <= half + 0.9f && u < 0.98f ? new Color32(26, 14, 18, 235) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 56.25f);
        }
    }
}
