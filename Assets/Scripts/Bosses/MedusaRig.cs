using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.MedusaLook;
using P = Convergence.Bosses.MedusaPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Medusa at the player's density: her cached pieces (<see cref="MedusaPainter"/>) placed every frame from the look
    /// her fight sets. The coil spreads for the tail's heave; her upper body sinks and her head bows when she is open, the
    /// scales falling from her hand to the floor; the scales tip as her gaze fills, her free hand rising to the
    /// blindfold and tearing it down; her crown sways through its loop, rears when it hisses, hangs limp when she is open.
    /// Sorted by her root, never over the player.
    /// </summary>
    public class MedusaRig : MonoBehaviour
    {
        public enum L { Shadow, CoilBack, TailDown, CoilFront, Tip, FloorScales, Torso, Gem, ArmFree, ArmScales, Scales, Head, Tears, ArmRaised, Count }

        [SerializeField] MedusaFigure _source;
        [SerializeField] Transform _player, _coil, _up, _hd, _scalesPivot;
        [SerializeField] SpriteRenderer[] _r;
        [SerializeField] float _clock, _tipClock;

        /// <summary>The coil spreads about its middle (old texels above her root).</summary>
        const float CoilMid = 2f;
        static readonly Vector2 ScalesAt = new(-15f, 7f);   // the beam's pivot (lx, ly)

        public static MedusaRig Build(Transform parent, MedusaFigure source, Transform player)
        {
            var go = new GameObject("rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<MedusaRig>();
            rig._source = source; rig._player = player;
            Transform Group(string name, Transform under, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(under, false); t.localPosition = at; return t; }
            rig._coil = Group("coil", go.transform, new Vector3(0f, P.Units(CoilMid), 0f));
            rig._up = Group("upper", go.transform, Vector3.zero);
            rig._hd = Group("head", go.transform, Vector3.zero);
            var pivotAt = new Vector3(P.Units(ScalesAt.x), P.Units(P.Base - ScalesAt.y), 0f);
            rig._scalesPivot = Group("scales", rig._up, pivotAt);
            rig._r = new SpriteRenderer[(int)L.Count];
            for (int i = 0; i < rig._r.Length; i++)
            {
                var l = (L)i;
                Transform under = l switch
                {
                    L.CoilBack or L.CoilFront or L.Tip => rig._coil,
                    L.Torso or L.Gem or L.ArmFree or L.ArmScales or L.ArmRaised => rig._up,
                    L.Scales => rig._scalesPivot,
                    L.Head or L.Tears => rig._hd,
                    _ => go.transform,
                };
                var p = new GameObject(l.ToString()); p.transform.SetParent(under, false);
                if (under == rig._coil) p.transform.localPosition = new Vector3(0f, -P.Units(CoilMid), 0f);
                if (under == rig._scalesPivot) p.transform.localPosition = -pivotAt;
                rig._r[i] = p.AddComponent<SpriteRenderer>();
            }
            P.Pieces();
            rig.LateUpdate();
            return rig;
        }

        SpriteRenderer R(L l) => _r[(int)l];

        void Update() => P.PaintAhead();

        void Show(L l, Sprite s)
        {
            var r = R(l); if (r == null) return;
            r.sprite = s; r.enabled = s != null;
        }

        static int FrameAt(float clock)
        {
            int f = Mathf.FloorToInt(clock / T.LoopSeconds * P.Frames) % P.Frames;
            return f < 0 ? f + P.Frames : f;
        }

        void LateUpdate()
        {
            if (_source == null || _r == null || _coil == null) return;
            var set = P.Pieces();
            var o = _source.Look;
            float dt = Time.deltaTime, heave = Mathf.Clamp01(o.Loosen);
            _clock += dt; _tipClock += dt * (1f + heave * T.HeaveLash);

            // the coil, spreading for the heave; the tip flicking through its loop
            _coil.localScale = new Vector3(1f + heave * T.HeaveWide, 1f + heave * T.HeaveTall, 1f);
            Show(L.Shadow, set.Shadow); Show(L.CoilBack, set.CoilBack); Show(L.TailDown, set.TailDown); Show(L.CoilFront, set.CoilFront);
            Show(L.Tip, set.TipAt(FrameAt(_tipClock)));

            // open: her upper body sinks, her head bows; the scales fall from her hand and lie on the floor
            float drop = Mathf.Clamp01(o.DropScales), bow = Mathf.Clamp01(o.Bow);
            _up.localPosition = new Vector3(0f, -P.Snap(o.Sink), 0f);
            _hd.localPosition = new Vector3(P.Snap(bow * T.BowX), -P.Snap(o.Sink + bow * T.BowY), 0f);
            Show(L.FloorScales, drop >= 1f ? set.FloorScales : null);
            Show(L.Torso, set.Torso);
            Show(L.Gem, set.Gem[Mathf.Clamp(o.Gem, 0, 2)]);
            Show(L.ArmScales, drop > 0f ? set.ArmScalesDown : set.ArmScalesUp);
            if (drop < 1f)
            {
                Show(L.Scales, set.ScalesAt(Mathf.RoundToInt(Mathf.Clamp01(o.Tilt) * T.TiltSteps)));
                _scalesPivot.localPosition = new Vector3(P.Units(ScalesAt.x - drop * 6f), P.Units(P.Base - ScalesAt.y - drop * 36f), 0f);
                _scalesPivot.localRotation = Quaternion.Euler(0f, 0f, -drop * 1.2f * Mathf.Rad2Deg);
            }
            else Show(L.Scales, null);

            // the gaze: her free hand rises to the blindfold and tears it down; her eyes bare, the tears running
            bool down = o.FoldDown >= 0.5f;
            float up = Mathf.Clamp01(o.HandUp);
            int raised = up < 0.33f ? -1 : up < 0.66f ? 0 : down ? 2 : 1;
            Show(L.ArmFree, raised < 0 ? set.ArmFree : null);
            Show(L.ArmRaised, raised >= 0 ? set.RaisedAt(raised) : null);
            int crown = o.Limp > 0.3f ? 2 : o.Hiss > 0.3f ? 1 : 0;
            Show(L.Head, set.HeadAt(crown, o.ThirdOpen >= 0.5f, down, FrameAt(_clock)));
            int tears = down && o.Tears > 0f ? Mathf.Clamp(Mathf.CeilToInt(o.Tears * 4f), 1, 4) : 0;
            Show(L.Tears, tears > 0 ? set.TearsAt(tears) : null);
            Sort();
        }

        /// <summary>Sorted by her root (on the ground, whatever she does), never over the player.</summary>
        void Sort()
        {
            int top = SortingOrders.ForDepth(_source.transform.position.y);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int n = (int)L.Count, baseO = top - 2 * n - 4;
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null) _r[i].sortingOrder = baseO + i * 2;
        }

        /// <summary>Her figure as it stands, flattened into one frame (<see cref="MedusaPainter.W"/> by
        /// <see cref="MedusaPainter.H"/>, rows top down; the shadow left out) - what her death turns to stone.</summary>
        public void Flatten(Color[] c, float[] a)
        {
            System.Array.Clear(a, 0, a.Length);
            for (int i = (int)L.Shadow + 1; i < _r.Length; i++)
            {
                var r = _r[i]; if (r == null || !r.enabled || r.sprite == null) continue;
                var s = r.sprite; var tex = s.texture; var px = tex.GetPixels32();
                Vector2 off = transform.InverseTransformPoint(r.transform.position) * T.Ppu;
                int bx = Mathf.RoundToInt(P.CX + off.x - s.pivot.x), byUp = Mathf.RoundToInt(P.H - (P.TOP + P.Base * P.S) + off.y - s.pivot.y);
                int w = tex.width, h = tex.height;
                for (int ty = 0; ty < h; ty++)
                {
                    int fy = P.H - 1 - (byUp + ty); if (fy < 0 || fy >= P.H) continue;
                    for (int tx = 0; tx < w; tx++)
                    {
                        int fx = bx + tx; if (fx < 0 || fx >= P.W) continue;
                        var q = px[ty * w + tx]; if (q.a == 0) continue;
                        int j = fy * P.W + fx; float sa = q.a / 255f, o = a[j];
                        Color sc = q; sc.a = 1f;
                        if (sa >= 1f || o <= 0f) { c[j] = sc; a[j] = sa; }
                        else { float na = o + sa * (1f - o); c[j] = Color.LerpUnclamped(c[j], sc, sa / na); a[j] = na; }
                    }
                }
            }
        }
    }
}
