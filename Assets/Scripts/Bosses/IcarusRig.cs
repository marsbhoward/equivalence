using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Icarus;
using Pc = Convergence.Bosses.IcarusPainter.Piece;

namespace Convergence.Bosses
{
    /// <summary>
    /// Icarus seen at the player's density: his pieces (<see cref="IcarusPainter"/>), each painted once into a cached
    /// sprite, placed and turned on his joints every frame from the look his canvas holds (<see cref="IcarusCanvas.Current"/>),
    /// mirrored to his facing. The wing is painted per upper-arm angle step and lift (<see cref="T.WingSteps"/>,
    /// <see cref="T.WingLifts"/>) - at most one a frame, the nearest painted one turned into place meanwhile - with a white
    /// copy over it for the fan's glint and the enrage's heat. Sorted by his feet, never over the player.
    /// </summary>
    public class IcarusRig : MonoBehaviour
    {
        enum L { Cape, WingB, WingBTint, ThighL, ShinL, FootL, ThighR, ShinR, FootR, Torso, UpperL, ForeL, ElbowL, WingF, WingFTint, UpperR, ForeR, ElbowR, Shawl, Pauldron, Blade, Star, HandR, HandL, Helm, Count }

        static Sprite[] _pieces;                          // non-readonly: re-made after a domain reload
        static Dictionary<int, Sprite> _wing, _wingMask;

        [SerializeField] IcarusCanvas _source;
        [SerializeField] Transform _root, _player;
        [SerializeField] SpriteRenderer[] _r;
        [SerializeField] int _warm;
        [SerializeField] Vector2 _star;
        bool _paintedThisFrame;

        /// <summary>Where the star sits on the blade, in the world.</summary>
        public Vector2 StarWorld => _star;

        static float Sc => T.RigTexels / T.Ppu;

        public static IcarusRig Build(Transform parent, IcarusCanvas source, Transform player)
        {
            var go = new GameObject("rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<IcarusRig>();
            rig._source = source; rig._player = player;
            var root = new GameObject("root").transform;
            root.SetParent(go.transform, false);
            rig._root = root;
            rig._r = new SpriteRenderer[(int)L.Count];
            for (int i = 0; i < rig._r.Length; i++)
            {
                var p = new GameObject(((L)i).ToString());
                p.transform.SetParent(root, false);
                rig._r[i] = p.AddComponent<SpriteRenderer>();
            }
            Pieces();
            rig.LateUpdate();
            return rig;
        }

        static Sprite[] Pieces()
        {
            if (_pieces != null && _pieces.Length == (int)Pc.Count && _pieces[0] != null) return _pieces;
            _pieces = new Sprite[(int)Pc.Count];
            for (int i = 0; i < _pieces.Length; i++) _pieces[i] = IcarusPainter.PaintPiece((Pc)i);
            return _pieces;
        }

        static int WingKey(bool back, int step, int lift) => step + lift * 64 + (back ? 0 : 4096);

        static bool HasWing(int key) => _wing != null && _wing.TryGetValue(key, out var s) && s != null;

        static void PaintWing(bool back, int step, int lift)
        {
            _wing ??= new Dictionary<int, Sprite>(); _wingMask ??= new Dictionary<int, Sprite>();
            float ang = step * Mathf.PI * 2f / T.WingSteps, lf = 0.55f * lift / Mathf.Max(1, T.WingLifts - 1);
            IcarusPainter.PaintWing(back, ang, lf, out var s, out var m);
            int k = WingKey(back, step, lift);
            _wing[k] = s; _wingMask[k] = m;
        }

        /// <summary>The wing sprite for this arm: the exact step if painted (or paintable this frame), else the nearest
        /// painted one; <paramref name="residual"/> is what is left to turn.</summary>
        Sprite Wing(bool back, float angle, int lift, out float residual, out Sprite mask)
        {
            float step = Mathf.PI * 2f / T.WingSteps;
            int want = ((Mathf.RoundToInt(angle / step) % T.WingSteps) + T.WingSteps) % T.WingSteps;
            int key = WingKey(back, want, lift);
            if (!HasWing(key) && !_paintedThisFrame) { PaintWing(back, want, lift); _paintedThisFrame = true; }
            for (int d = 0; d <= T.WingSteps / 2; d++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int st = ((want + s * d) % T.WingSteps + T.WingSteps) % T.WingSteps;
                    for (int lv = 0; lv < T.WingLifts; lv++)
                    {
                        int li = lift + (lv % 2 == 0 ? lv / 2 : -(lv + 1) / 2);
                        if (li < 0 || li >= T.WingLifts) continue;
                        int k = WingKey(back, st, li);
                        if (!HasWing(k)) continue;
                        residual = angle - st * step;
                        residual = Mathf.Atan2(Mathf.Sin(residual), Mathf.Cos(residual));
                        mask = _wingMask[k];
                        return _wing[k];
                    }
                    if (d == 0) break;
                }
            residual = 0f; mask = null;
            return null;
        }

        void Update()
        {
            _paintedThisFrame = false;
            // the wing in his guard and his high guard is painted ahead, one a frame (the fight's opening)
            int n = T.WingSteps * 2 * 2;
            while (_warm < n)
            {
                int i = _warm++;
                bool back = (i & 1) == 0; int step = (i >> 1) % T.WingSteps, lift = (i >> 1) / T.WingSteps == 0 ? 0 : T.WingLifts - 1;
                if (HasWing(WingKey(back, step, lift))) continue;
                PaintWing(back, step, lift); _paintedThisFrame = true;
                break;
            }
        }

        void Put(L layer, Sprite s, Vector2 at, float deg)
        {
            var r = _r[(int)layer]; if (r == null) return;
            r.sprite = s; r.enabled = s != null;
            r.transform.localPosition = at;
            r.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
        }

        void Limb(L layer, Pc piece, Vector2 a, Vector2 b) => Put(layer, _pieces[(int)piece], a, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg + 90f);

        void LateUpdate()
        {
            if (_source == null || _r == null || _root == null) return;
            Pieces();
            var o = _source.Current; if (o.Dir == 0) o.Dir = 1;
            bool shown = _source.FigureShown;
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null && !shown) _r[i].enabled = false;
            var j = IcarusJoints.From(o);
            _root.localPosition = new Vector3(o.Shake / TexelFx.Body, o.Lift * IcarusCanvas.Ppu37 / TexelFx.Body, 0f);
            _root.localScale = new Vector3(o.Dir * Sc, Sc, 1f);
            _star = _root.TransformPoint(j.Grip + j.D * 0.2f);
            if (!shown) return;

            Put(L.Cape, _pieces[(int)Pc.Cape], j.ShR, 0f);
            Limb(L.ThighL, Pc.ThighL, j.HipL, j.KneeL); Limb(L.ShinL, Pc.ShinL, j.KneeL, j.FootL + Vector2.up * 0.1f); Put(L.FootL, _pieces[(int)Pc.FootL], j.FootL, 0f);
            Limb(L.ThighR, Pc.ThighR, j.HipR, j.KneeR); Limb(L.ShinR, Pc.ShinR, j.KneeR, j.FootR + Vector2.up * 0.1f); Put(L.FootR, _pieces[(int)Pc.FootR], j.FootR, 0f);
            Put(L.Torso, _pieces[(int)Pc.Torso], j.S, 0f);
            Limb(L.UpperL, Pc.UpperL, j.ShL, j.ElL); Limb(L.ForeL, Pc.ForeL, j.ElL, j.HandL); Put(L.ElbowL, _pieces[(int)Pc.ElbowL], j.ElL, 0f);
            Limb(L.UpperR, Pc.UpperR, j.ShR, j.ElR); Limb(L.ForeR, Pc.ForeR, j.ElR, j.HandR); Put(L.ElbowR, _pieces[(int)Pc.ElbowR], j.ElR, 0f);
            Put(L.Shawl, _pieces[(int)Pc.Shawl], j.S, 0f);
            Put(L.Pauldron, _pieces[(int)Pc.Pauldron], j.ShR, 0f);
            float bladeDeg = Mathf.Atan2(j.D.y, j.D.x) * Mathf.Rad2Deg;
            Put(L.Blade, _pieces[(int)Pc.Blade], j.Grip, bladeDeg);
            Put(L.Star, _pieces[(int)(o.StarGone ? Pc.Socket : Pc.Star)], j.Grip, bladeDeg);
            Put(L.HandR, _pieces[(int)Pc.HandR], j.HandR, 0f);
            Put(L.HandL, _pieces[(int)Pc.HandL], j.HandL, 0f);
            Put(L.Helm, _pieces[(int)Pc.Helm], j.Head, 0f);

            // the wing: both layers on the upper arm's angle, the glint (white) or the heat (ember) laid over
            float arm = Mathf.Atan2(j.ElL.y - j.ShL.y, j.ElL.x - j.ShL.x);
            int lift = Mathf.Clamp(Mathf.RoundToInt(j.WingLift / 0.55f * (T.WingLifts - 1)), 0, T.WingLifts - 1);
            var tint = o.Glint * 0.6f >= o.Heat * 0.6f ? new Color(1f, 1f, 1f, o.Glint * 0.6f) : new Color(1f, 0.38f, 0.13f, o.Heat * 0.6f);
            for (int w = 0; w < 2; w++)
            {
                bool back = w == 0;
                var s = Wing(back, arm, lift, out float res, out var mask);
                L layer = back ? L.WingB : L.WingF, tl = back ? L.WingBTint : L.WingFTint;
                Put(layer, s, j.ShL, res * Mathf.Rad2Deg);
                Put(tl, tint.a > 0.01f ? mask : null, j.ShL, res * Mathf.Rad2Deg);
                if (_r[(int)tl] != null) _r[(int)tl].color = tint;
            }

            // sorted by his feet (on the ground, whatever his lift), never over the player
            float feet = transform.parent != null ? transform.parent.position.y : transform.position.y;
            int top = SortingOrders.ForDepth(feet);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int baseO = top - 3 * (int)L.Count - 4;
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null) _r[i].sortingOrder = baseO + i * 3;
            // the fan: the wing sweeps across his front, under the blade and the fists
            if (j.WingFront)
            {
                int over = baseO + (int)L.Pauldron * 3 + 1;
                _r[(int)L.WingB].sortingOrder = over; _r[(int)L.WingBTint].sortingOrder = over + 1;
            }
            _source.SetOverlayOrder(top - 1);
        }
    }
}
