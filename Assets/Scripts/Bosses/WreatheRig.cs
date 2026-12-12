using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.WreatheLook;
using P = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// The Wreathe at the player's density: its cached pieces (<see cref="WreathePainter"/>) placed every frame from the
    /// look its source holds. The teleport squeezes the body up into the hood and drops the hood; opening swaps the
    /// body for its strands, spreading and bobbing, the heart under them; the death lifts the strands away and drops
    /// the hood last. What moves every frame - the guard, the peeling smoke, the streamers, the prelude's rings - is
    /// drawn into two small textures, one behind the body and one in front. Sorted by its root, never over the player.
    /// The enraged double is a second rig on the same source: a beat behind, tinted, with no overlays.
    /// </summary>
    public class WreatheRig : MonoBehaviour
    {
        enum L { Shadow, Halo, OverBack, Heart, Robe, Strand0, Stole = Strand0 + P.Bands, Sleeves, Mantle, Hood, OverFront, Count }

        [SerializeField] WreatheSource _source;
        [SerializeField] Transform _player, _root, _body, _hood;
        [SerializeField] SpriteRenderer[] _r;
        [SerializeField] bool _double;
        [SerializeField] Texture2D _backTex, _frontTex;
        P.Plane _back, _front;          // re-made lazily after a domain reload
        Color32[] _px;

        public static WreatheRig Build(Transform parent, WreatheSource source, Transform player, bool asDouble = false)
        {
            var go = new GameObject(asDouble ? "rig.double" : "rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<WreatheRig>();
            rig._source = source; rig._player = player; rig._double = asDouble;
            rig._root = new GameObject("root").transform; rig._root.SetParent(go.transform, false);
            rig._body = new GameObject("body").transform; rig._body.SetParent(rig._root, false);
            rig._hood = new GameObject("hood").transform; rig._hood.SetParent(rig._root, false);
            rig._r = new SpriteRenderer[(int)L.Count];
            for (int i = 0; i < rig._r.Length; i++)
            {
                var l = (L)i;
                if (asDouble && (l == L.OverBack || l == L.OverFront || l == L.Shadow)) continue;
                Transform parentT = l == L.Halo || l == L.Hood ? rig._hood
                                  : l == L.Shadow || l == L.OverBack || l == L.OverFront ? rig._root
                                  : rig._body;
                var p = new GameObject(l.ToString()); p.transform.SetParent(parentT, false);
                rig._r[i] = p.AddComponent<SpriteRenderer>();
                if (asDouble) rig._r[i].color = T.DoubleTint;
            }
            P.Pieces();
            rig.LateUpdate();
            return rig;
        }

        SpriteRenderer R(L l) => _r[(int)l];

        void Update() => P.PaintAhead();

        void Show(L l, Sprite s, float alpha = 1f)
        {
            var r = R(l); if (r == null) return;
            r.sprite = s; r.enabled = s != null && alpha > 0.004f;
            var c = _double ? T.DoubleTint : Color.white; c.a *= alpha; r.color = c;
        }

        void LateUpdate()
        {
            if (_source == null || _r == null || _root == null) return;
            var set = P.Pieces();
            var o = _source.Current;
            if (_double)
            {
                if (!o.Doubled || o.Death > 0f) { foreach (var r in _r) if (r != null) r.enabled = false; return; }
                o.Clock -= T.DoubleLag; o.Prelude = -1f; o.Rings = 0;
                _root.localPosition = new Vector3(P.Units(Mathf.Sin(o.Clock * 2.4f) * T.DoubleSway + T.DoubleOffset), 0f, 0f);
            }
            float t = o.Clock, blink = o.Blink, open = o.Open, death = o.Death;
            if (blink >= 1f) { foreach (var r in _r) if (r != null) r.enabled = false; return; }

            // the teleport: the body squeezes up into the hood (about its neck), the hood drops and is gone
            float neck = P.Units(P.Hover + P.Height - 14f), squash = 1f - blink;
            _body.localScale = new Vector3(1f, squash, 1f);
            _body.localPosition = new Vector3(0f, neck * blink, 0f);
            float hoodF = death > 0f ? Mathf.Clamp01((death - 0.55f) / 0.45f) : 0f;
            _hood.localPosition = new Vector3(P.Units(blink * 3f + hoodF * 4f), P.Units(-blink * 30f + open * 3f - hoodF * 32f), 0f);
            bool hoodOn = blink <= 0.75f && hoodF < 1f;
            float hoodA = 1f - hoodF * 0.6f;
            Show(L.Hood, hoodOn ? (o.TurnedAway ? set.HoodBack : set.HoodFront) : null, hoodA);
            Show(L.Halo, hoodOn ? set.Halo[Mathf.Sin(t * 3f) > 0f ? 0 : 1] : null, hoodA);
            Show(L.Shadow, set.Shadow, 1f);
            if (R(L.Shadow) != null) R(L.Shadow).transform.localScale = new Vector3(Mathf.Max(0f, 1f - Mathf.Max(blink, death)), 1f, 1f);

            // the body whole, or its strands: open, they spread and bob, the heart under them; dying, they rise and thin
            float strands = death > 0f ? 1f : P.Sm(open / T.StrandSwap), whole = 1f - strands;
            Show(L.Robe, set.Robe[P.RobeIndex(set, t)], whole);
            Show(L.Stole, set.Stole, whole); Show(L.Sleeves, set.Sleeves, whole); Show(L.Mantle, set.Mantle, whole);
            for (int b = 0; b < P.Bands; b++)
            {
                var r = R(L.Strand0 + b); if (r == null) continue;
                float x, y, a = strands;
                if (death > 0f)
                {
                    float sp = 0.4f + P.Hash(b * 4, 9) * 1.2f;
                    x = Mathf.Sin(t * 4f + b) * death * 3f; y = death * death * 40f * sp;
                    a *= (1f - death * 0.5f) * Mathf.Clamp01(1.15f - death * 1.1f);
                }
                else { x = (b - P.Bands / 2 + 0.5f) * T.StrandSpread * open; y = -Mathf.Sin(b + t * 3f) * T.StrandBob * open; }
                r.transform.localPosition = new Vector3(P.Units(x), P.Units(y), 0f);
                Show(L.Strand0 + b, set.Strands[b], a);
            }
            Show(L.Heart, open > 0.3f && death <= 0f ? set.Heart[o.HeartBeat ? 1 : 0] : null, P.Sm((open - 0.3f) / 0.2f));

            if (!_double) Overlays(set, o, t, blink, open, death);
            Sort();
        }

        void Overlays(P.Set set, WreatheLook o, float t, float blink, float open, float death)
        {
            _back ??= new P.Plane(P.OverX0, P.OverW, P.H);
            _front ??= new P.Plane(P.OverX0, P.OverW, P.H);
            _back.Clear(); _front.Clear();
            float a = Mathf.Clamp01(1f - blink * 2f) * (1f - death);   // gone by the teleport's halfway
            if (a > 0.01f)
            {
                P.Peels(_back, t, a);
                if (open <= 0f && o.Rings > 0)
                {
                    P.Guard(_back, t, o.Rings, _source.CutSince, false, a);
                    P.Guard(_front, t, o.Rings, _source.CutSince, true, a);
                }
                if (death <= 0f) P.Streamers(_front, t, set.Hem[P.RobeIndex(set, t)], a * (1f - open * 0.5f));
            }
            if (o.Prelude >= 0f) P.Prelude(_front, o.Prelude);
            if (death > 0.85f) P.Wink(_front, death);
            Upload(ref _backTex, _back, L.OverBack);
            Upload(ref _frontTex, _front, L.OverFront);
        }

        void Upload(ref Texture2D tex, P.Plane p, L layer)
        {
            if (tex == null)
            {
                tex = new Texture2D(p.Wd, p.Ht, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "wreathe." + layer };
                var s = Sprite.Create(tex, new Rect(0, 0, p.Wd, p.Ht), new Vector2((P.CX - P.OverX0) / (float)p.Wd, (P.H - (P.TOP + (P.Height + P.Hover) * P.S)) / (float)p.Ht), T.Ppu, 0, SpriteMeshType.FullRect);
                R(layer).sprite = s;
            }
            if (_px == null || _px.Length != p.A.Length) _px = new Color32[p.A.Length];
            for (int y = 0; y < p.Ht; y++)
            {
                int src = y * p.Wd, dst = (p.Ht - 1 - y) * p.Wd;   // rows bottom up
                for (int x = 0; x < p.Wd; x++)
                {
                    float a = p.A[src + x];
                    if (a <= 0f) { _px[dst + x] = default; continue; }
                    var c = p.C[src + x]; c.a = a; _px[dst + x] = c;
                }
            }
            tex.SetPixels32(_px); tex.Apply(false);
            R(layer).enabled = true; R(layer).color = Color.white;
        }

        /// <summary>Sorted by its root (on the ground, whatever it does), never over the player; the double one band behind.</summary>
        void Sort()
        {
            int top = SortingOrders.ForDepth(_source.transform.position.y);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int n = (int)L.Count, baseO = top - 2 * n - 4 - (_double ? 2 * n + 2 : 0);
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null) _r[i].sortingOrder = baseO + i * 2;
        }

        void OnDestroy()
        {
            if (_backTex != null) Destroy(_backTex);
            if (_frontTex != null) Destroy(_frontTex);
        }
    }
}
