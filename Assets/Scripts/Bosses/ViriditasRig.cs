using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.ViriditasLook;
using P = Convergence.Bosses.ViriditasPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Viriditas at the player's density: its cached pieces (<see cref="ViriditasPainter"/>) placed every frame from the
    /// look its fight sets. Its legs step three at a time as it walks; it rears for the stomp, the upper body rising, the
    /// front legs lifting and reaching, the horn lengthening; curling, the upper body sinks and it turns to the seed,
    /// spinning as it rolls; in the grab its legs clamp forward. Split open, the halves of its shell slide from the seam
    /// over the gold body, its head bowed. The lotus opens on its back, the blossoms in its seams; the ward's beetles crawl
    /// round it, in front and behind; dazed, stars circle it. Sorted by its feet, never over the player.
    /// </summary>
    public class ViriditasRig : MonoBehaviour
    {
        public enum L { Shadow, Glow, LegB0, LegB1, LegB2, LegB3, Gold, ShellL, ShellR, Lotus, LegF0, LegF1, Head, Seed, Count }
        /// <summary>Each part's sorting slot, back to front; the ward's beetles behind it sit after the glow, those in
        /// front after the head, then the stars and the blossoms.</summary>
        static readonly int[] Slot = { 0, 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 };
        const int SlotBugBack = 2, SlotBugFront = 15, SlotStars = 16, SlotFlowers = 17, Slots = 18;
        const int Bugs = 16, Stars = 3;

        [SerializeField] ViriditasFigure _source;
        [SerializeField] Transform _player, _upper, _halfL, _halfR;
        [SerializeField] SpriteRenderer[] _r, _bugs, _stars, _flowers;
        [SerializeField] bool[] _bugFront;
        [SerializeField] bool _grove;
        [SerializeField] float _clock;

        public static ViriditasRig Build(Transform parent, ViriditasFigure source, Transform player, bool grove)
        {
            var go = new GameObject("rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<ViriditasRig>();
            rig._source = source; rig._player = player; rig._grove = grove;
            Transform Group(string name, Transform under) { var t = new GameObject(name).transform; t.SetParent(under, false); return t; }
            rig._upper = Group("upper", go.transform);
            rig._halfL = Group("half.l", rig._upper);
            rig._halfR = Group("half.r", rig._upper);
            SpriteRenderer Make(string name, Transform under) { var p = new GameObject(name); p.transform.SetParent(under, false); return p.AddComponent<SpriteRenderer>(); }
            rig._r = new SpriteRenderer[(int)L.Count];
            for (int i = 0; i < rig._r.Length; i++)
            {
                var l = (L)i;
                Transform under = l switch
                {
                    L.ShellL => rig._halfL,
                    L.ShellR => rig._halfR,
                    L.Gold or L.Lotus or L.Head => rig._upper,
                    _ => go.transform,
                };
                rig._r[i] = Make(l.ToString(), under);
            }
            rig._bugs = new SpriteRenderer[Bugs]; rig._bugFront = new bool[Bugs];
            for (int i = 0; i < Bugs; i++) rig._bugs[i] = Make("bug" + i, rig._upper);
            rig._stars = new SpriteRenderer[Stars];
            for (int i = 0; i < Stars; i++) rig._stars[i] = Make("star" + i, rig._upper);
            rig._flowers = new SpriteRenderer[P.Seams];
            for (int i = 0; i < P.Seams; i++) rig._flowers[i] = Make("flower" + i, rig._upper);
            P.Pieces(grove);
            rig.LateUpdate();
            return rig;
        }

        void Update() => P.PaintAhead();

        static void Show(SpriteRenderer r, Sprite s)
        {
            if (r == null) return;
            r.sprite = s; r.enabled = s != null;
        }
        void Show(L l, Sprite s) => Show(_r[(int)l], s);
        static Vector3 At(float x, float y) => new(P.Snap(x), P.Snap(y), 0f);

        /// <summary>Walking, three legs lift together: the left front, the right middle and the left back, then the others.</summary>
        static bool FirstTripod(int li) => li == 0 || li == 3 || li == 4;

        void LateUpdate()
        {
            if (_source == null || _r == null || _upper == null) return;
            var set = P.Pieces(_grove);
            var o = _source.Look;
            _clock += Time.deltaTime;
            bool seed = o.Curl >= 0.5f;
            float rear = Mathf.Clamp01(o.Rear), split = Mathf.Clamp01(o.Split), grab = Mathf.Clamp01(o.Grab);
            float sink = seed ? 0f : Mathf.Clamp01(o.Curl * 2f) * T.CurlSink, ox = split * T.SplitApart;
            _upper.localPosition = At(0f, rear * T.Lift - sink);
            _halfL.localPosition = At(-ox, 0f);
            _halfR.localPosition = At(ox, 0f);

            Show(L.Shadow, seed ? set.SeedShadow : set.Shadow);
            if (seed)
            {
                for (int i = (int)L.Glow; i < (int)L.Seed; i++) Show((L)i, null);
                float turn = o.Roll / (Mathf.PI * 2f) * T.RollFrames;
                int f = Mathf.RoundToInt(turn) % T.RollFrames; if (f < 0) f += T.RollFrames;
                Show(L.Seed, set.SeedAt(f));
            }
            else
            {
                Show(L.Seed, null);
                int rp = Mathf.RoundToInt(rear * T.RearSteps);
                bool first = Mathf.Sin(_clock * T.WalkRate) > 0f;
                for (int li = 0; li < P.Legs; li++)
                {
                    int pose = grab > 0.5f ? P.GrabPose : o.Walk && rp == 0 && FirstTripod(li) == first ? P.StepPose : rp;
                    Show(li < 4 ? L.LegB0 + li : L.LegF0 + (li - 4), set.LegAt(li, pose));
                }
                bool open = split > 0.05f;
                Show(L.ShellL, set.ShellAt(-1, open));
                Show(L.ShellR, set.ShellAt(1, open));
                Show(L.Gold, split > 0.15f ? set.GoldBody : null);
                Show(L.Glow, split > 0.15f ? set.Glow : null);
                _r[(int)L.Glow].color = new Color(1f, 1f, 1f, WreathePainter.Sm(split));
                Show(L.Head, set.HeadAt(split >= 0.5f ? P.SplitHead : rp));
                int lotus = P.LotusStep(Mathf.Max(o.Bloom, o.Flowered ? T.Enraged : 0f));
                Show(L.Lotus, lotus > 0 ? set.LotusAt(lotus) : null);
            }

            // the blossoms in its seams, riding their halves; split open, those on the seam go to alternate halves
            int flowers = seed ? 0 : Mathf.Min(o.Flowers, P.Seams);
            for (int i = 0; i < P.Seams; i++)
            {
                var r = _flowers[i];
                if (i >= flowers) { Show(r, null); continue; }
                float x = P.SeamAt[i].x, dx = x == 0f ? (ox > 0.01f ? (i % 2 == 1 ? 1f : -1f) * (ox + 0.4f) : 0f) : Mathf.Sign(x) * ox;
                r.transform.localPosition = At(dx, 0f);
                Show(r, set.FlowerAt(i));
            }

            // the ward: beetles crawling round and round it; those behind it show at its edges
            int bugs = Mathf.FloorToInt(Bugs * Mathf.Clamp01(o.Ward) + 0.5f), step = Mathf.FloorToInt(_clock * 10f) & 1;
            for (int i = 0; i < Bugs; i++)
            {
                var r = _bugs[i];
                if (i >= bugs) { Show(r, null); continue; }
                float a = _clock * (0.7f + WreathePainter.Hash(i, 1) * 0.5f) + i * 0.9f;
                float x = Mathf.Cos(a) * (13f + WreathePainter.Hash(i, 2) * 9f), u = 7f + WreathePainter.Hash(i, 3) * 31f;
                float dir = a + Mathf.PI / 2f + (WreathePainter.Hash(i, 4) - 0.5f) * 1.2f;
                int h = Mathf.RoundToInt(dir / (Mathf.PI * 2f) * T.BugHeadings) % T.BugHeadings; if (h < 0) h += T.BugHeadings;
                _bugFront[i] = Mathf.Sin(a) > -0.1f;
                r.transform.localPosition = At(x, u - P.BugU);
                Show(r, set.BugAt(h, step, _bugFront[i]));
            }

            // dazed: stars circling over it
            for (int k = 0; k < Stars; k++)
            {
                var r = _stars[k];
                if (!o.Dazed) { Show(r, null); continue; }
                float a = _clock * 5f + k * 2.1f;
                r.transform.localPosition = At(Mathf.Cos(a) * 10f, (seed ? T.SeedStarsUp : T.StarsUp) + Mathf.Sin(a) * 2f - T.StarsUp);
                Show(r, set.StarAt(Mathf.Sin(a) > 0f));
            }
            Sort();
        }

        /// <summary>Sorted by its feet, never over the player.</summary>
        void Sort()
        {
            int top = SortingOrders.ForDepth(_source.transform.position.y);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int baseO = top - 2 * Slots - 4;
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null) _r[i].sortingOrder = baseO + Slot[i] * 2;
            for (int i = 0; i < _bugs.Length; i++) if (_bugs[i] != null) _bugs[i].sortingOrder = baseO + (_bugFront[i] ? SlotBugFront : SlotBugBack) * 2;
            foreach (var r in _stars) if (r != null) r.sortingOrder = baseO + SlotStars * 2;
            foreach (var r in _flowers) if (r != null) r.sortingOrder = baseO + SlotFlowers * 2;
        }

        /// <summary>DEV/tests: its figure as it stands, flattened into one frame (<see cref="ViriditasPainter.W"/> by
        /// <see cref="ViriditasPainter.H"/>, rows top down), everything it shows drawn in its sorting order.</summary>
        public void Flatten(Color[] c, float[] a)
        {
            System.Array.Clear(a, 0, a.Length);
            var all = new System.Collections.Generic.List<SpriteRenderer>(_r);
            all.AddRange(_bugs); all.AddRange(_stars); all.AddRange(_flowers);
            all.RemoveAll(r => r == null || !r.enabled || r.sprite == null);
            all.Sort((x, y) => x.sortingOrder.CompareTo(y.sortingOrder));
            foreach (var r in all)
            {
                var s = r.sprite; var tex = s.texture; var px = tex.GetPixels32();
                Vector2 off = transform.InverseTransformPoint(r.transform.position) * T.Ppu;
                int bx = Mathf.RoundToInt(P.CX + off.x - s.pivot.x), byUp = Mathf.RoundToInt(P.AnchorUp + off.y - s.pivot.y);
                int w = tex.width, h = tex.height; float tint = r.color.a;
                for (int ty = 0; ty < h; ty++)
                {
                    int fy = P.H - 1 - (byUp + ty); if (fy < 0 || fy >= P.H) continue;
                    for (int tx = 0; tx < w; tx++)
                    {
                        int fx = bx + tx; if (fx < 0 || fx >= P.W) continue;
                        var q = px[ty * w + tx]; if (q.a == 0) continue;
                        int j = fy * P.W + fx; float sa = q.a / 255f * tint, o = a[j];
                        Color sc = q; sc.a = 1f;
                        if (sa >= 1f || o <= 0f) { c[j] = sc; a[j] = sa; }
                        else { float na = o + sa * (1f - o); c[j] = Color.LerpUnclamped(c[j], sc, sa / na); a[j] = na; }
                    }
                }
            }
        }
    }
}
