using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.MercuriusLook;
using P = Convergence.Bosses.MercuriusPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Mercurius at the player's density: its cached pieces (<see cref="MercuriusPainter"/>) placed every frame from the
    /// look its fight sets. Gathering, the limb it will spend lifts (a foreleg raised, the others rising a little), the
    /// foam turns on its coil and the sequence's shape circles its head. Pouring its pattern, the limb is gone into the
    /// SPOUT (the user's pick): a spiral of water climbing round its body from the coil, the limb's bronze pieces riding it.
    /// In the recovery it BOWS and its water pales (the user's pick): a see-through limb of water stands where the limb was,
    /// and its six pieces lift out of the floor's water, nearest first, to fit onto it; each hit bursts one away, to fall
    /// and sink. Kept gone, the stump is crusted over with patina; regrown, the limb snaps back in a ring of spray. At the
    /// cap it slides down under the floor's water (a mask at the surface) and comes up again. Its death: the water drains
    /// from the top, the skull riding it down into the puddle, dark-eyed, and tips over. Sorted by its root, never over
    /// the player.
    /// </summary>
    public class MercuriusRig : MonoBehaviour
    {
        enum Sl
        {
            Shadow, Ripple, Puddle, Fallen, WingL, WingR, GhostWings, ChipsWings, Halo, GhostHalo, ChipsHalo, IconsBack,
            CoilBack, SpoutBack, ChipsSpoutBack, Tail, GhostTail, ChipsTail, Body, Foam, Armour, GhostArmour, ChipsArmour,
            ClawL, ClawR, Stumps, GhostClaw, ChipsClaw, SpoutFront, ChipsSpoutFront, Skull, IconsFront, Spray, Ring, Waterline, Count,
        }
        const int Fallen = 12;

        [SerializeField] MercuriusFigure _source;
        [SerializeField] Transform _player, _body;
        [SerializeField] SpriteRenderer _shadow, _ripple, _puddle, _wingL, _wingR, _halo, _coilBack, _spoutB, _spoutF, _tail, _bodyR, _foam, _armour, _clawL, _clawR, _skull, _ghost, _spray, _ring, _waterline;
        [SerializeField] SpriteRenderer[] _stumps, _chips, _icons, _fallen;
        [SerializeField] SpriteMask _mask;
        [SerializeField] float _clock, _sprayAge = 99f, _ringAge = 99f;
        [SerializeField] Vector2 _sprayAt, _ringAt;
        [SerializeField] int _lastPieces, _lastLimb = -1;
        [SerializeField] int _pendLimb = -1, _pendPieces, _pendFrame;
        // every renderer and its sorting slot (arrays, so a domain reload keeps them)
        [SerializeField] SpriteRenderer[] _all = new SpriteRenderer[0];
        [SerializeField] int[] _slots = new int[0];
        // the pieces knocked away or dropped: where each is, its sprite, and how long it has lain in the water
        [SerializeField] Vector2[] _fallAt;
        [SerializeField] float[] _fallLay;
        readonly Vector2[] _chipNow = new Vector2[P.PieceCount];

        public static MercuriusRig Build(Transform parent, MercuriusFigure source, Transform player)
        {
            var go = new GameObject("rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<MercuriusRig>();
            rig._source = source; rig._player = player;
            rig._body = new GameObject("body").transform; rig._body.SetParent(go.transform, false);
            SpriteRenderer Make(string name, Sl slot, bool moves = true)
            {
                var p = new GameObject(name); p.transform.SetParent(moves ? rig._body : go.transform, false);
                var r = p.AddComponent<SpriteRenderer>();
                // set once, never switched: a sprite whose mask interaction changes at runtime can be batched with
                // another's texture (every part drawn as the wing) until its sprite is set again
                if (moves) r.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                System.Array.Resize(ref rig._all, rig._all.Length + 1); System.Array.Resize(ref rig._slots, rig._slots.Length + 1);
                rig._all[^1] = r; rig._slots[^1] = (int)slot; return r;
            }
            rig._shadow = Make("shadow", Sl.Shadow, false);
            rig._ripple = Make("ripple", Sl.Ripple, false);
            rig._puddle = Make("puddle", Sl.Puddle, false);
            rig._wingL = Make("wing.l", Sl.WingL); rig._wingR = Make("wing.r", Sl.WingR);
            rig._halo = Make("halo", Sl.Halo);
            rig._coilBack = Make("coil.back", Sl.CoilBack);
            rig._spoutB = Make("spout.back", Sl.SpoutBack);
            rig._tail = Make("tail", Sl.Tail);
            rig._bodyR = Make("torso", Sl.Body);
            rig._foam = Make("foam", Sl.Foam);
            rig._armour = Make("armour", Sl.Armour);
            rig._clawL = Make("claw.l", Sl.ClawL); rig._clawR = Make("claw.r", Sl.ClawR);
            rig._stumps = new SpriteRenderer[4];
            for (int k = 0; k < 4; k++) rig._stumps[k] = Make("stump" + k, Sl.Stumps);
            rig._ghost = Make("limb.water", Sl.GhostClaw);
            rig._chips = new SpriteRenderer[P.PieceCount];
            for (int k = 0; k < P.PieceCount; k++) rig._chips[k] = Make("piece" + k, Sl.ChipsClaw);
            rig._spoutF = Make("spout.front", Sl.SpoutFront);
            rig._skull = Make("skull", Sl.Skull);
            rig._icons = new SpriteRenderer[T.Icons];
            for (int k = 0; k < T.Icons; k++) rig._icons[k] = Make("shape" + k, Sl.IconsFront);
            rig._spray = Make("spray", Sl.Spray);
            rig._ring = Make("ring", Sl.Ring);
            rig._waterline = Make("waterline", Sl.Waterline, false);
            rig._fallen = new SpriteRenderer[Fallen]; rig._fallAt = new Vector2[Fallen]; rig._fallLay = new float[Fallen];
            for (int k = 0; k < Fallen; k++) { rig._fallen[k] = Make("fallen" + k, Sl.Fallen, false); rig._fallLay[k] = -1f; }
            // the floor's water: what sinks under it is hidden (the mask stays at the surface)
            var mgo = new GameObject("surface"); mgo.transform.SetParent(go.transform, false);
            rig._mask = mgo.AddComponent<SpriteMask>();
            rig._mask.sprite = MaskSprite();
            rig._mask.isCustomRangeActive = true;
            mgo.transform.localPosition = At(0f, T.WaterU - T.MaskPark);
            mgo.transform.localScale = new Vector3(P.Snap(140f), P.Snap(150f + T.MaskPark), 1f);
            P.Pieces();
            rig._lastPieces = 0;
            rig.LateUpdate();
            return rig;
        }

        static Sprite _maskSprite;   // non-readonly: re-made after a domain reload
        /// <summary>A unit square, its pivot at its bottom middle.</summary>
        static Sprite MaskSprite()
        {
            if (_maskSprite != null) return _maskSprite;
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply(false);
            _maskSprite = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 4f);
            return _maskSprite;
        }

        void Update() => P.PaintAhead();

        static void Show(SpriteRenderer r, Sprite s)
        {
            if (r == null) return;
            r.sprite = s; r.enabled = s != null;
        }
        static Vector3 At(float x, float u) => new(P.Snap(x), P.Snap(u), 0f);
        static void Place(SpriteRenderer r, Sprite s, float x, float u) { Show(r, s); if (r != null) r.transform.localPosition = At(x, u); }
        static bool Gone(int lost, int limb) => (lost & (1 << limb)) != 0;

        /// <summary>Which way a limb's pieces rise from the floor's water: out to its own side.</summary>
        static float Side(Vector2 c) => c.x < -0.5f ? -1f : 1f;

        void LateUpdate()
        {
            if (_source == null || _body == null) return;
            var set = P.Pieces();
            var o = _source.Look;
            float dt = Time.deltaTime;
            _clock += dt;
            const int all = (1 << Mercurius.LimbCount) - 1;
            bool dying = o.Drain > 0f, core = o.Lost == all;
            bool pale = !dying && (o.Sag >= T.PaleFrom || o.Immune);
            float sag = WreathePainter.Sm(o.Sag), bob = Mathf.Round(Mathf.Sin(_clock * T.BobRate)) / P.S;
            Vector2 head = new(sag * T.HeadLean, -sag * T.HeadDrop + bob), wings = new(0f, -sag * T.WingDrop + bob);
            // gone into the spout while it pours (a regrowing limb winds back in at once: it is sagging then)
            int spin = o.Spinning >= 0 && o.Spin >= 0.3f && o.Sag <= 0.01f ? o.Spinning : -1;
            bool spout = spin >= 0 && o.Sag < 0.01f && !dying;
            float Up(int limb) => o.Raised == limb ? o.Raise * T.RaiseUp : 0f;
            bool Shown(int limb) => !Gone(o.Lost, limb) && spin != limb && !dying;

            // the regroup: under the floor's water, the mask at its surface
            _body.localPosition = At(o.Shake * 0.5f, -o.Sink * T.SinkDepth);
            SetMask(o.Sink > 0.001f);
            Show(_waterline, o.Sink > 0.02f && o.Sink < 0.98f ? set.Waterline : null);

            Show(_shadow, o.Sink < 0.98f ? set.Shadow : null);
            int level = dying ? Mathf.Clamp(Mathf.FloorToInt(o.Drain * T.DrainSteps), 0, T.DrainSteps) : -1;
            Show(_puddle, dying ? set.PuddleAt(level) : null);

            // the coil's foam as it gathers and pours
            bool turning = !dying && o.Sink < 0.5f && ((o.Raised >= 0 && o.Raise > 0f) || (o.Spinning >= 0 && o.Spin > 0f));
            int ff = Mathf.FloorToInt(_clock * T.FoamRate) % T.FoamFrames;
            Show(_foam, turning ? set.FoamAt(ff) : null);
            Show(_ripple, turning ? set.RippleAt(ff) : null);

            // its parts
            Place(_wingL, Shown(Mercurius.Wings) ? set.PartAt(P.Part.WingL, pale) : null, wings.x, wings.y + Up(Mercurius.Wings));
            Place(_wingR, Shown(Mercurius.Wings) ? set.PartAt(P.Part.WingR, pale) : null, wings.x, wings.y + Up(Mercurius.Wings));
            Place(_halo, Shown(Mercurius.Halo) ? set.PartAt(P.Part.Halo, false) : null, head.x, head.y + Up(Mercurius.Halo));
            Place(_tail, Shown(Mercurius.Tail) ? set.PartAt(P.Part.Tail, pale) : null, 0f, Up(Mercurius.Tail));
            Place(_armour, Shown(Mercurius.Armour) ? set.PartAt(P.Part.Armour, false) : null, 0f, Up(Mercurius.Armour));
            bool liftL = o.Raised == Mercurius.ClawL && o.Raise >= 0.5f, liftR = o.Raised == Mercurius.ClawR && o.Raise >= 0.5f;
            Place(_clawL, Shown(Mercurius.ClawL) ? (liftL ? set.LiftedAt(-1) : set.PartAt(P.Part.ClawL, false)) : null, 0f, 0f);
            Place(_clawR, Shown(Mercurius.ClawR) ? (liftR ? set.LiftedAt(1) : set.PartAt(P.Part.ClawR, false)) : null, 0f, 0f);
            if (dying)
            {
                Place(_coilBack, set.DrainedAt(level, false), 0f, 0f);
                Place(_bodyR, set.DrainedAt(level, true), 0f, 0f);
                // the skull rides the water down from the top of its neck into the puddle, then tips over
                float drop = Mathf.Clamp(54f - P.DrainLevel(level), 0f, P.JawU - 3f);
                int tip = Mathf.Clamp(Mathf.RoundToInt(WreathePainter.Sm(o.Topple) * T.ToppleSteps), 0, T.ToppleSteps);
                Place(_skull, level >= T.DrainSteps ? set.ToppleAt(tip) : set.PartAt(P.Part.Skull, false), 0f, -drop);
            }
            else
            {
                Place(_coilBack, set.PartAt(P.Part.CoilBack, pale), 0f, 0f);
                Place(_bodyR, set.PartAt(P.Part.Body, pale), 0f, 0f);
                Place(_skull, set.PartAt(P.Part.Skull, false), head.x, head.y);
            }
            // the stumps, crusted over: where a foreleg or the wings are gone (or gone into the spout); none on the core
            bool Stump(int limb) => !dying && !core && (Gone(o.Lost, limb) || spin == limb);
            Place(_stumps[P.StumpClawL], Stump(Mercurius.ClawL) ? set.StumpAt(P.StumpClawL, pale) : null, 0f, 0f);
            Place(_stumps[P.StumpClawR], Stump(Mercurius.ClawR) ? set.StumpAt(P.StumpClawR, pale) : null, 0f, 0f);
            Place(_stumps[P.StumpWingL], Stump(Mercurius.Wings) ? set.StumpAt(P.StumpWingL, pale) : null, 0f, 0f);
            Place(_stumps[P.StumpWingR], Stump(Mercurius.Wings) ? set.StumpAt(P.StumpWingR, pale) : null, 0f, 0f);

            // the pattern: the spout, the spent limb's pieces riding it
            int sf = Mathf.FloorToInt(_clock * T.SpoutTurns * T.SpoutFrames) % T.SpoutFrames;
            Show(_spoutB, spout ? set.SpoutAt(sf, false) : null);
            Show(_spoutF, spout ? set.SpoutAt(sf, true) : null);

            // the recovery: the limb of water, its pieces rising to it; a hit bursts one away
            int limb = o.PieceLimb;
            if (limb != _lastLimb)
            {
                // the recovery over: kept gone or regrown is known a frame later (the fight sets Lost in its Update)
                if (_lastLimb >= 0) { _pendLimb = _lastLimb; _pendPieces = _lastPieces; _pendFrame = Time.frameCount; }
                _lastLimb = limb; _lastPieces = limb >= 0 ? o.Pieces : 0;
            }
            if (_pendLimb >= 0 && Time.frameCount > _pendFrame)
            {
                if (Gone(o.Lost, _pendLimb)) for (int i = 0; i < _pendPieces; i++) Drop(set, _pendLimb, i);   // kept gone: they fall
                else { _ringAge = 0f; _ringAt = Centre(set, _pendLimb); }   // regrown: a ring of spray
                _pendLimb = -1;
            }
            Vector2 limbOff = limb == Mercurius.Halo ? head : limb == Mercurius.Wings ? wings : Vector2.zero;
            if (limb >= 0 && !dying)
            {
                for (int i = o.Pieces; i < _lastPieces; i++) { Drop(set, limb, i); _sprayAge = 0f; _sprayAt = _chipNow[i]; }
                _lastPieces = o.Pieces;
                Place(_ghost, set.GhostOf(limb), limbOff.x, limbOff.y);
                SetSlot(_ghost, GhostSlot(limb));
                for (int i = 0; i < P.PieceCount; i++)
                {
                    var r = _chips[i];
                    if (i >= o.Pieces) { Show(r, null); continue; }
                    var c = set.ChipCentre(limb, i) + limbOff;
                    float p = WreathePainter.Sm((o.Gather - T.RiseStart - i * T.RiseStagger) / T.RiseSpan);
                    var start = new Vector2(c.x + Side(c) * T.RiseOut, T.WaterU + 0.5f);
                    var at = Vector2.Lerp(start, c, p);
                    _chipNow[i] = at;
                    Place(r, set.ChipOf(limb, i), at.x - c.x + limbOff.x, at.y - c.y + limbOff.y);
                    SetSlot(r, ChipSlot(limb));
                }
            }
            else
            {
                Show(_ghost, null);
                for (int i = 0; i < P.PieceCount; i++)
                {
                    var r = _chips[i];
                    if (!spout || i >= P.PieceCount) { Show(r, null); continue; }
                    // riding the spout
                    var c = set.ChipCentre(spin, i);
                    var q = P.SpoutAt(0.12f + i * 0.15f, sf / (float)T.SpoutFrames * Mathf.PI * 2f);
                    Place(r, set.ChipOf(spin, i), q.x - c.x, q.y + 1.6f - c.y);
                    SetSlot(r, Mathf.Sin(q.z) < 0f ? Sl.ChipsSpoutFront : Sl.ChipsSpoutBack);
                }
            }

            // the bursts: a hit on the water limb, a regrown limb's ring
            _sprayAge += dt; _ringAge += dt;
            Place(_spray, _sprayAge < T.SpraySeconds ? set.Spray : null, _sprayAt.x, _sprayAt.y - 30f);
            Place(_ring, _ringAge < T.RingSeconds ? set.RegrowRing : null, _ringAt.x, _ringAt.y - 30f);

            // the pieces knocked away or dropped: they fall into the floor's water and sink
            for (int k = 0; k < Fallen; k++)
            {
                var r = _fallen[k];
                if (r.sprite == null || !r.enabled) continue;
                var at = _fallAt[k];
                if (_fallLay[k] < 0f) { at.y -= T.FallSpeed * dt; if (at.y <= T.WaterU) { at.y = T.WaterU; _fallLay[k] = 0f; } }
                else { _fallLay[k] += dt; at.y = T.WaterU - _fallLay[k] / T.SinkSeconds * 1.5f; }
                _fallAt[k] = at;
                if (_fallLay[k] >= T.SinkSeconds) { Show(r, null); continue; }
                r.color = new Color(1f, 1f, 1f, _fallLay[k] < 0f ? 1f : 1f - _fallLay[k] / T.SinkSeconds);
                var piece = (Vector3)r.transform.localPosition;
                r.transform.localPosition = new Vector3(piece.x, P.Snap(at.y - _fallBase[k]), 0f);
            }

            // the sequence's shape circling its head: the tell
            for (int k = 0; k < T.Icons; k++)
            {
                var r = _icons[k];
                if (dying || o.Sink >= 0.5f) { Show(r, null); continue; }
                float a = _clock * T.IconTurn + k * Mathf.PI * 2f / T.Icons;
                Place(r, set.IconOf(o.Shape), Mathf.Cos(a) * T.IconRx + head.x, Mathf.Sin(a) * T.IconRu + head.y);
                SetSlot(r, Mathf.Sin(a) > 0f ? Sl.IconsBack : Sl.IconsFront);
            }
            Sort();
        }

        // where a fallen piece's sprite sits in its limb (u of its centre), so it can be moved to lie at the surface
        readonly float[] _fallBase = new float[Fallen];

        /// <summary>A piece knocked away or dropped: it falls from where it is into the floor's water.</summary>
        void Drop(P.Set set, int limb, int i)
        {
            int k = System.Array.FindIndex(_fallen, r => r.sprite == null || !r.enabled);
            if (k < 0) return;
            var c = set.ChipCentre(limb, i); var at = _chipNow[i];
            if (at == Vector2.zero) at = c;
            var r = _fallen[k];
            Show(r, set.ChipOf(limb, i));
            _fallAt[k] = at; _fallLay[k] = -1f; _fallBase[k] = c.y;
            r.color = Color.white;
            r.transform.localPosition = At(at.x - c.x, at.y - c.y);
        }
        static Vector2 Centre(P.Set set, int limb)
        {
            var s = Vector2.zero;
            for (int i = 0; i < P.PieceCount; i++) s += set.ChipCentre(limb, i);
            return s / P.PieceCount;
        }
        static Sl GhostSlot(int limb) => limb switch
        {
            Mercurius.Wings => Sl.GhostWings, Mercurius.Halo => Sl.GhostHalo, Mercurius.Tail => Sl.GhostTail, Mercurius.Armour => Sl.GhostArmour, _ => Sl.GhostClaw,
        };
        static Sl ChipSlot(int limb) => limb switch
        {
            Mercurius.Wings => Sl.ChipsWings, Mercurius.Halo => Sl.ChipsHalo, Mercurius.Tail => Sl.ChipsTail, Mercurius.Armour => Sl.ChipsArmour, _ => Sl.ChipsClaw,
        };

        void SetSlot(SpriteRenderer r, Sl s) { int i = System.Array.IndexOf(_all, r); if (i >= 0) _slots[i] = (int)s; }

        /// <summary>Under the floor's water, everything that moves with it shows only above the surface.</summary>
        /// <summary>The mask is always on (its sprites never change interaction): at the floor's water while it sinks,
        /// parked below everything it draws while it stands.</summary>
        void SetMask(bool on)
        {
            if (_mask != null) _mask.transform.localPosition = At(0f, on ? T.WaterU : T.WaterU - T.MaskPark);
        }

        /// <summary>Sorted by its root, never over the player.</summary>
        void Sort()
        {
            int top = SortingOrders.ForDepth(_source.transform.position.y);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int baseO = top - 2 * (int)Sl.Count - 4;
            for (int i = 0; i < _all.Length; i++) if (_all[i] != null) _all[i].sortingOrder = baseO + _slots[i] * 2;
            if (_mask != null) { _mask.backSortingOrder = baseO - 1; _mask.frontSortingOrder = top; }
        }

        /// <summary>DEV/tests: its figure as it stands, flattened into one frame (<see cref="MercuriusPainter.W"/> by
        /// <see cref="MercuriusPainter.H"/>, rows top down), everything it shows drawn in its sorting order (the mask
        /// ignored).</summary>
        public void Flatten(Color[] c, float[] a)
        {
            System.Array.Clear(a, 0, a.Length);
            var all = new List<SpriteRenderer>(_all);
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
                        int j = fy * P.W + fx; float sa = q.a / 255f * tint, oa = a[j];
                        Color sc = q; sc.a = 1f;
                        if (sa >= 1f || oa <= 0f) { c[j] = sc; a[j] = sa; }
                        else { float na = oa + sa * (1f - oa); c[j] = Color.LerpUnclamped(c[j], sc, sa / na); a[j] = na; }
                    }
                }
            }
        }
    }
}
