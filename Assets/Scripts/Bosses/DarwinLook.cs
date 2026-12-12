using System.Collections.Generic;
using UnityEngine;
using Convergence.Art;
using Convergence.Art.Lighting;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Darwin;

namespace Convergence.Bosses
{
    /// <summary>
    /// Darwin seen: one painted pose at a time (<see cref="DarwinPainter"/>), chosen from the fight's state, flipped to
    /// its facing. Poses are painted ONCE into cached sprites - the set for what it still holds is painted ahead, one a
    /// frame, through the opening pause and each break's moment (a break changes every pose) - and the old set is
    /// freed. The flying shield and the javelin are their own sprites; the broken pieces fly off and fade.
    /// </summary>
    public class DarwinLook : MonoBehaviour
    {
        public enum Pz { Stand, Walk0, Walk1, Walk2, Walk3, SwingWind, Cut, Planted, Bash, ThrowWind, Thrust, HighWind, LowWind, Pommel, JavelinWind, Guard, ChargeLow, SlamHigh, Reach, Down, Winded, Dash, FistGuard, Count }

        static Dictionary<int, Sprite> _painted;   // non-readonly, re-made after a domain reload
        static Sprite _shieldPiece, _spearPiece;
        static DarwinPose[] _poses;

        [SerializeField] Darwin _boss;
        [SerializeField] SpriteRenderer _body, _flash, _shield, _spear;
        [SerializeField] DarwinFloor _floor;
        [SerializeField] Glow _glow;
        [SerializeField] float _walked, _lastHp = -1f, _flashT, _dead = -1f;
        [SerializeField] Vector2 _lastAt;
        [SerializeField] int _warm, _warmMask = -1;
        [SerializeField] List<SpriteRenderer> _bits = new();
        [SerializeField] List<Vector4> _bitMotion = new();   // vx, vy, spin, age

        static int Key(Pz p, int mask, bool held, bool spearIn) => (int)p + mask * 32 + (held ? 0 : 256) + (spearIn ? 0 : 512);

        static Sprite Get(Pz p, int mask, bool held, bool spearIn)
        {
            _painted ??= new Dictionary<int, Sprite>();
            int k = Key(p, mask, held, spearIn);
            if (_painted.TryGetValue(k, out var s) && s != null) return s;
            s = DarwinPainter.Paint(Poses[(int)p], mask, held, spearIn);
            _painted[k] = s;
            return s;
        }

        static bool Has(Pz p, int mask, bool held, bool spearIn) => _painted != null && _painted.TryGetValue(Key(p, mask, held, spearIn), out var s) && s != null;

        /// <summary>Frees every painted pose of another mask (a break left them behind).</summary>
        static void FreeOthers(int mask)
        {
            if (_painted == null) return;
            var drop = new List<int>();
            foreach (var kv in _painted) if ((kv.Key / 32) % 8 != mask) drop.Add(kv.Key);
            foreach (int k in drop) { var s = _painted[k]; if (s != null) { if (s.texture != null) Destroy(s.texture); Destroy(s); } _painted.Remove(k); }
        }

        public static DarwinLook Build(Darwin boss, Transform room)
        {
            var go = new GameObject("darwin.look");
            go.transform.SetParent(room, false);
            var l = go.AddComponent<DarwinLook>();
            l._boss = boss;
            l._body = Layer(go.transform, "body");
            l._flash = Layer(go.transform, "flash");
            l._flash.enabled = false;
            var g = new GameObject("blade.light");
            g.transform.SetParent(go.transform, false);
            g.transform.localPosition = new Vector3(0.4f, 1.4f, 0f);
            l._glow = Glow.Attach(g, 1.6f, new Color(1f, 0.35f, 0.82f), 0.25f, 0.05f);
            l._shield = Layer(room, "darwin.shield"); l._shield.enabled = false;
            l._spear = Layer(room, "darwin.javelin"); l._spear.enabled = false;
            l._floor = DarwinFloor.Build(room, boss);
            l._lastAt = boss.At;
            l.Show();
            return l;
        }

        static SpriteRenderer Layer(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<SpriteRenderer>();
        }

        public void Cease() { if (this != null) Destroy(gameObject); }

        /// <summary>It falls: the look is handed to the floor and fades where it fell.</summary>
        public void Fall()
        {
            _dead = 0f;
            if (GameBootstrap.FloorRoot != null) transform.SetParent(GameBootstrap.FloorRoot, true);
            if (_floor != null) _floor.Dying();
            if (_shield != null) _shield.enabled = false;
            if (_spear != null) _spear.enabled = false;
        }

        /// <summary>A part broke: its piece flies off (the fight's break moment), and the new set starts painting.</summary>
        public void Broke(Darwin.Part p)
        {
            int face = _boss != null ? _boss.Facing : 1;
            Vector2 at = _boss != null ? _boss.At : (Vector2)transform.position;
            switch (p)
            {
                case Darwin.Part.Spear: Bit(Piece(true), at + new Vector2(-face * 0.3f, 1.3f), new Vector2(-face * 5f, 6f), 14f, 1f); break;
                case Darwin.Part.Shield:
                    for (int i = 0; i < 4; i++) Bit(Piece(false), at + new Vector2(face * 0.6f, 1.2f), new Vector2(face * (2f + i * 1.3f), 4f + i), (i - 1.5f) * 9f, 0.45f);
                    break;
                default:
                    for (int i = 0; i < 2; i++) Bit(Piece(false), at + new Vector2(0.2f * face, 2f), new Vector2((i == 0 ? -1f : 1f) * 2.5f, 6f), (i == 0 ? 8f : -8f), 0.3f);
                    break;
            }
            TexelFx.Rubble(at + Vector2.up * 1.2f, TexelFx.RubbleOf(true), 1f, 10, 1f);
        }

        void Bit(Sprite s, Vector2 at, Vector2 v, float spin, float scale)
        {
            var r = Layer(GameBootstrap.FloorRoot != null ? GameBootstrap.FloorRoot : transform.parent, "darwin.piece");
            r.sprite = s; r.transform.position = at; r.transform.localScale = Vector3.one * scale;
            r.sortingOrder = SortingOrders.ForDepth(at.y - 1.2f);
            _bits.Add(r); _bitMotion.Add(new Vector4(v.x, v.y, spin, 0f));
        }

        static Sprite Piece(bool spear)
        {
            if (spear) return _spearPiece != null ? _spearPiece : (_spearPiece = DarwinPainter.PaintPiece(true));
            return _shieldPiece != null ? _shieldPiece : (_shieldPiece = DarwinPainter.PaintPiece(false));
        }

        void Update()
        {
            if (_boss == null) return;
            // the poses for what it holds now are painted ahead, one a frame (the opening pause, each break's moment)
            int mask = _boss.BrokenMask;
            if (mask != _warmMask) { _warmMask = mask; _warm = 0; FreeOthers(mask); }
            if (_warm < (int)Pz.Count) { if (!Has((Pz)_warm, mask, true, true)) Get((Pz)_warm, mask, true, true); _warm++; }
            StepBits(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (_dead >= 0f) { Dying(); return; }
            if (_boss == null) { Destroy(gameObject); return; }
            Show();
        }

        Pz PoseNow(out Vector2 shake)
        {
            var b = _boss;
            shake = Vector2.zero;
            float moved = (b.At - _lastAt).magnitude;
            _lastAt = b.At;
            bool fists = b.Broken(Darwin.Part.Spear);
            switch (b.State)
            {
                case Darwin.St.Swing: return Pz.SwingWind;
                case Darwin.St.Swung: return Pz.Cut;
                case Darwin.St.Planted: return Pz.Planted;
                case Darwin.St.Bash: case Darwin.St.Shove: return Pz.Bash;
                case Darwin.St.ThrowTell: return Pz.ThrowWind;
                case Darwin.St.Move:
                    switch (b.MoveNow)
                    {
                        case Darwin.Mv.Delayed: case Darwin.Mv.Feint: case Darwin.Mv.Overhead: case Darwin.Mv.Haymaker: return Pz.HighWind;
                        case Darwin.Mv.Pommel: return Pz.Pommel;
                        case Darwin.Mv.Javelin: return Pz.JavelinWind;
                        case Darwin.Mv.Poke: return b.MoveP > 0.7f ? Pz.Thrust : Pz.LowWind;
                        default: return Pz.LowWind;
                    }
                case Darwin.St.MoveGap: return b.MoveNow == Darwin.Mv.Poke || b.MoveNow == Darwin.Mv.Jab ? Pz.Thrust : Pz.Cut;
                case Darwin.St.GrabTell: case Darwin.St.Grabbed: return Pz.Reach;
                case Darwin.St.Backspin: return (int)(b.StateT / 0.06f) % 2 == 0 ? Pz.Cut : Pz.LowWind;
                case Darwin.St.Flat: return Pz.Down;
                case Darwin.St.Beat: case Darwin.St.Reel:
                    shake = new Vector2(Mathf.Sin(Time.time * 50f), 0f) * (2f / T.Ppu) * Mathf.Clamp01(1f - b.StateT);
                    return Pz.Winded;
                case Darwin.St.Fatigue: case Darwin.St.Skid: case Darwin.St.GuardBreak: case Darwin.St.Catch: case Darwin.St.Pull:
                    return Pz.Winded;
                case Darwin.St.ChargeTell: case Darwin.St.Charge: return Pz.ChargeLow;
                case Darwin.St.Slam: return Pz.SlamHigh;
                case Darwin.St.DashTell: case Darwin.St.Dash: return Pz.Dash;
                case Darwin.St.Herd: if (b.Held && !b.Broken(Darwin.Part.Shield)) return Pz.Guard; break;
            }
            if (moved > 0.002f) { _walked += moved; return (Pz)((int)Pz.Walk0 + (int)(_walked / 0.3f) % 4); }
            return fists && b.Broken(Darwin.Part.Shield) ? Pz.FistGuard : Pz.Stand;
        }

        void Show()
        {
            var b = _boss;
            var p = PoseNow(out var shake);
            bool held = b.Held || b.Broken(Darwin.Part.Shield);
            bool spearIn = b.SpearOut == null;
            var sprite = Get(p, b.BrokenMask, held, spearIn);
            int face = b.Facing;
            transform.position = (Vector3)(b.At + shake);
            _body.sprite = sprite; _body.flipX = face < 0;
            _flash.sprite = PixelSprite.Silhouette(sprite); _flash.flipX = face < 0;

            // the hit flash: its health fell, or a part was struck
            var hp = b.Health;
            if (hp != null) { if (_lastHp >= 0f && hp.Current < _lastHp - 0.01f) _flashT = 0.1f; _lastHp = hp.Current; }
            if (b.PartFlash > 0.1f) _flashT = Mathf.Max(_flashT, 0.06f);
            _flashT -= Time.deltaTime;
            _flash.enabled = _flashT > 0f;
            _flash.color = new Color(1f, 1f, 1f, 0.85f);

            // the blade's light, while it holds the spear
            bool lit = !b.Broken(Darwin.Part.Spear) && spearIn;
            _glow.Intensity = lit ? 0.25f : 0f;
            _glow.transform.localPosition = new Vector3(0.5f * face, 1.5f, 0f);

            // sorted by its feet, never over the player
            int order = SortingOrders.ForDepth(b.At.y);
            var player = b.PlayerAt;
            if (player.y > -90f) order = Mathf.Min(order, SortingOrders.ForDepth(player.y) - 5);
            _body.sortingOrder = order; _flash.sortingOrder = order + 1;

            // the shield in flight, spinning edge-on and back
            var f = b.Shield;
            _shield.enabled = f != null;
            if (f != null)
            {
                _shield.sprite = Piece(false);
                _shield.transform.position = f.At + Vector2.up * 0.7f;
                _shield.transform.localScale = new Vector3(0.3f + 0.7f * Mathf.Abs(Mathf.Cos(f.Spin)), 1f, 1f);
                _shield.color = f.Rebound ? new Color(0.75f, 0.85f, 1f) : Color.white;
                _shield.sortingOrder = SortingOrders.ForDepth(f.At.y) + 2;
            }
            // the javelin flying home
            var s = b.SpearOut;
            _spear.enabled = s.HasValue;
            if (s.HasValue)
            {
                _spear.sprite = Piece(true);
                _spear.transform.position = s.Value + Vector2.up * 0.6f;
                var d = b.At - s.Value;
                _spear.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 180f);
                _spear.sortingOrder = SortingOrders.ForDepth(s.Value.y) + 2;
            }
        }

        void StepBits(float dt)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var r = _bits[i]; var m = _bitMotion[i];
                m.w += dt;
                if (r == null || m.w > 2.4f) { if (r != null) Destroy(r.gameObject); _bits.RemoveAt(i); _bitMotion.RemoveAt(i); continue; }
                if (m.w < 0.7f)
                {
                    m.y -= 16f * dt;
                    r.transform.position += new Vector3(m.x, m.y, 0f) * dt;
                    r.transform.Rotate(0f, 0f, m.z * 57.3f * dt);
                }
                r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(2.4f - m.w));
                _bitMotion[i] = m;
            }
        }

        void Dying()
        {
            _dead += Time.deltaTime;
            var b = _boss;
            int mask = b != null ? b.BrokenMask : 7;
            _body.sprite = Get(Pz.Down, mask, true, true);
            _flash.enabled = false;
            if (_glow != null) _glow.Intensity = 0f;
            float k = Mathf.Clamp01(_dead / T.DeathFall);
            if (_dead > 0.4f && _dead - Time.deltaTime <= 0.4f) TexelFx.Wisp(transform.position + Vector3.up * 1.2f, TexelFx.Bone);
            _body.color = new Color(1f, 1f, 1f, 1f - k * k);
            StepBits(Time.deltaTime);
            if (k >= 1f) Destroy(gameObject);
        }

        // ------------------------------------------------------------------ the poses (the look page's rig, y up, feet at 0)

        static DarwinPose[] Poses => _poses ??= MakePoses();

        static Vector2 V(float x, float y) => new(x, y);

        static DarwinPose[] MakePoses()
        {
            // the look page's "advance": the base most poses are leaned from
            var adv = new DarwinPose
            {
                Hip = V(0f, 1f), Chest = V(0.1f, 1.55f), Head = V(0.16f, 2.08f), FootF = V(0.42f, 0f), FootB = V(-0.38f, 0f), KneeF = V(0.38f, 0.52f), KneeB = V(-0.2f, 0.5f),
                ShF = V(0.3f, 1.72f), ElbowF = V(0.52f, 1.46f), HandF = V(0.66f, 1.3f), ShB = V(-0.12f, 1.74f), ElbowB = V(-0.22f, 1.4f), HandB = V(-0.02f, 1.2f),
                SpearA = 0.5f, SpearAt = 0.3f, ShieldC = V(0.74f, 1.25f), ShieldTilt = 0.06f, ShieldS = 1f, HasShield = true, Cape = 0.25f,
            };
            var p = new DarwinPose[(int)Pz.Count];
            // standing: the rest pose, the spear upright
            p[(int)Pz.Stand] = new DarwinPose
            {
                Hip = V(0f, 1.02f), Chest = V(0.06f, 1.58f), Head = V(0.1f, 2.1f), FootF = V(0.3f, 0f), FootB = V(-0.26f, 0f), KneeF = V(0.28f, 0.53f), KneeB = V(-0.12f, 0.52f),
                ShF = V(0.18f, 1.74f), ElbowF = V(0.34f, 1.44f), HandF = V(0.4f, 1.16f), ShB = V(-0.1f, 1.76f), ElbowB = V(-0.3f, 1.46f), HandB = V(-0.34f, 1.24f),
                SpearA = 1.52f, SpearAt = 0.24f, ShieldC = V(0.5f, 0.92f), ShieldTilt = 0.06f, ShieldS = 1f, HasShield = true, Cape = 0.15f,
            };
            // walking: the advance, the feet trading places
            for (int i = 0; i < 4; i++)
            {
                var w = adv; float ph = i * Mathf.PI / 2f, s = Mathf.Sin(ph), c = Mathf.Cos(ph);
                w.FootF = V(0.42f * s, Mathf.Max(0f, c) * 0.08f); w.FootB = V(-0.42f * s, Mathf.Max(0f, -c) * 0.08f);
                w.KneeF = V(0.3f * s + 0.08f, 0.52f + Mathf.Max(0f, c) * 0.05f); w.KneeB = V(-0.3f * s + 0.02f, 0.5f + Mathf.Max(0f, -c) * 0.05f);
                w.Hip.y += Mathf.Abs(c) * 0.02f; w.Chest.y += Mathf.Abs(c) * 0.02f; w.Head.y += Mathf.Abs(c) * 0.02f;
                w.Cape = 0.3f + 0.1f * Mathf.Abs(s);
                p[(int)Pz.Walk0 + i] = w;
            }
            // a swing's wind: the spear back over the shoulder
            var sw = adv; sw.HandB = V(-0.2f, 1.9f); sw.ElbowB = V(-0.36f, 1.66f); sw.SpearA = 2.6f; sw.SpearAt = 0.36f; sw.Chest = V(0.02f, 1.56f); sw.Head = V(0.08f, 2.08f); sw.Cape = 0.35f;
            p[(int)Pz.SwingWind] = sw;
            // the cut: swept through, low and forward
            var cut = adv; cut.HandB = V(0.5f, 1.12f); cut.ElbowB = V(0.2f, 1.3f); cut.SpearA = -0.35f; cut.SpearAt = 0.36f; cut.Chest = V(0.22f, 1.5f); cut.Head = V(0.3f, 2.02f); cut.FootF = V(0.6f, 0f); cut.KneeF = V(0.52f, 0.5f); cut.Cape = 0.55f;
            p[(int)Pz.Cut] = cut;
            // planted: the spear point-down beside it, the hand on the haft
            var pl = adv; pl.HandB = V(0.36f, 1.32f); pl.ElbowB = V(0.14f, 1.4f); pl.SpearA = -1.45f; pl.SpearAt = 0.26f; pl.Cape = 0.2f;
            p[(int)Pz.Planted] = pl;
            // the bash: the shield driven forward
            var bash = adv; bash.ShieldC = V(0.98f, 1.22f); bash.HandF = V(0.86f, 1.28f); bash.ElbowF = V(0.66f, 1.4f); bash.Chest = V(0.24f, 1.52f); bash.Head = V(0.3f, 2.04f); bash.FootF = V(0.66f, 0f); bash.KneeF = V(0.58f, 0.5f); bash.Cape = 0.5f;
            p[(int)Pz.Bash] = bash;
            // the throw's wind: the shield arm drawn back across the body
            var tw = adv; tw.ShieldC = V(-0.2f, 1.42f); tw.ShieldTilt = 0.5f; tw.HandF = V(-0.08f, 1.45f); tw.ElbowF = V(0.18f, 1.52f); tw.ShieldS = 0.95f; tw.Cape = 0.35f;
            p[(int)Pz.ThrowWind] = tw;
            // the thrust (the poke's strike): the look page's "poke"
            p[(int)Pz.Thrust] = new DarwinPose
            {
                Hip = V(0.1f, 0.92f), Chest = V(0.34f, 1.44f), Head = V(0.5f, 1.94f), FootF = V(0.86f, 0f), FootB = V(-0.62f, 0f), KneeF = V(0.76f, 0.5f), KneeB = V(-0.26f, 0.42f),
                ShF = V(0.48f, 1.6f), ElbowF = V(0.46f, 1.34f), HandF = V(0.36f, 1.16f), ShB = V(0.14f, 1.64f), ElbowB = V(0.5f, 1.46f), HandB = V(0.86f, 1.4f),
                SpearA = 0.03f, SpearAt = 0.26f, ShieldC = V(0.36f, 1.2f), ShieldTilt = -0.3f, ShieldS = 0.95f, HasShield = true, Cape = 0.7f,
            };
            // the high wind (delayed, overhead, a haymaker): the look page's "reckless"
            var hi = adv; hi.Chest = V(-0.02f, 1.56f); hi.Head = V(0.06f, 2.08f); hi.FootF = V(0.52f, 0f); hi.FootB = V(-0.44f, 0f); hi.KneeF = V(0.44f, 0.52f); hi.KneeB = V(-0.24f, 0.5f);
            hi.ShF = V(0.2f, 1.74f); hi.ElbowF = V(0.36f, 2.04f); hi.HandF = V(0.16f, 2.34f); hi.ShB = V(-0.2f, 1.76f); hi.ElbowB = V(-0.34f, 2f); hi.HandB = V(-0.14f, 2.26f);
            hi.SpearA = 2.5f; hi.SpearAt = 0.36f; hi.ShieldC = V(0.6f, 1.5f); hi.ShieldTilt = 0.2f; hi.Cape = 0.8f;
            p[(int)Pz.HighWind] = hi;
            // the low wind (quick, sweep, a jab or hook): drawn back at the hip
            var lo = adv; lo.HandB = V(-0.36f, 1.16f); lo.ElbowB = V(-0.36f, 1.42f); lo.SpearA = 0.25f; lo.SpearAt = 0.36f; lo.Chest = V(0.02f, 1.52f); lo.Head = V(0.1f, 2.04f); lo.Cape = 0.4f;
            p[(int)Pz.LowWind] = lo;
            // the pommel: the butt driven forward, a step in
            var pom = adv; pom.HandB = V(0.5f, 1.3f); pom.ElbowB = V(0.2f, 1.36f); pom.SpearA = Mathf.PI - 0.25f; pom.SpearAt = 0.18f; pom.Chest = V(0.22f, 1.52f); pom.Head = V(0.3f, 2.04f); pom.FootF = V(0.62f, 0f); pom.KneeF = V(0.54f, 0.5f);
            p[(int)Pz.Pommel] = pom;
            // the javelin's wind: the spear at the shoulder, drawn back
            var jw = adv; jw.HandB = V(-0.3f, 1.86f); jw.ElbowB = V(-0.42f, 1.6f); jw.SpearA = 0.08f; jw.SpearAt = 0.42f; jw.Chest = V(-0.02f, 1.54f); jw.Head = V(0.06f, 2.06f); jw.FootB = V(-0.56f, 0f); jw.KneeB = V(-0.3f, 0.46f); jw.Cape = 0.45f;
            p[(int)Pz.JavelinWind] = jw;
            // the guard (the shield fighter): the look page's "fighter"
            p[(int)Pz.Guard] = new DarwinPose
            {
                Hip = V(0f, 0.86f), Chest = V(0.18f, 1.38f), Head = V(0.28f, 1.88f), FootF = V(0.52f, 0f), FootB = V(-0.52f, 0f), KneeF = V(0.5f, 0.46f), KneeB = V(-0.2f, 0.4f),
                ShF = V(0.36f, 1.54f), ElbowF = V(0.56f, 1.36f), HandF = V(0.7f, 1.2f), ShB = V(-0.04f, 1.56f), ElbowB = V(-0.22f, 1.28f), HandB = V(-0.14f, 1.04f),
                SpearA = 0.4f, SpearAt = 0.3f, ShieldC = V(0.82f, 1.18f), ShieldTilt = 0f, ShieldS = 1.12f, HasShield = true, Cape = 0.4f,
            };
            // the charge: low behind the shield, driving
            var ch = p[(int)Pz.Guard]; ch.Hip = V(0.08f, 0.82f); ch.Chest = V(0.36f, 1.3f); ch.Head = V(0.5f, 1.76f); ch.FootF = V(0.7f, 0f); ch.FootB = V(-0.6f, 0f); ch.KneeF = V(0.64f, 0.44f); ch.KneeB = V(-0.22f, 0.36f);
            ch.ShF = V(0.52f, 1.46f); ch.ElbowF = V(0.76f, 1.3f); ch.HandF = V(0.9f, 1.16f); ch.ShieldC = V(1.02f, 1.12f); ch.ShB = V(0.14f, 1.5f); ch.Cape = 0.8f;
            p[(int)Pz.ChargeLow] = ch;
            // the slam: the shield raised high to drive down
            var sl = adv; sl.ShieldC = V(0.6f, 2.1f); sl.ShieldTilt = -0.4f; sl.HandF = V(0.5f, 2.1f); sl.ElbowF = V(0.46f, 1.86f); sl.Chest = V(0.06f, 1.58f); sl.Head = V(0.1f, 2.1f); sl.Cape = 0.3f;
            p[(int)Pz.SlamHigh] = sl;
            // reaching for you (the grab): the free hand out, the shield aside
            var re = adv; re.HandF = V(0.92f, 1.48f); re.ElbowF = V(0.62f, 1.6f); re.ShieldC = V(0.4f, 1f); re.ShieldTilt = 0.4f; re.Chest = V(0.22f, 1.52f); re.Head = V(0.32f, 2.04f); re.FootF = V(0.62f, 0f); re.KneeF = V(0.54f, 0.5f);
            p[(int)Pz.Reach] = re;
            // knocked down: slumped low, the head hanging
            var dn = adv; dn.Hip = V(-0.1f, 0.5f); dn.Chest = V(0.12f, 0.92f); dn.Head = V(0.32f, 1.28f); dn.FootF = V(0.6f, 0f); dn.FootB = V(-0.5f, 0f); dn.KneeF = V(0.36f, 0.36f); dn.KneeB = V(-0.38f, 0.28f);
            dn.ShF = V(0.28f, 1.06f); dn.ElbowF = V(0.48f, 0.74f); dn.HandF = V(0.62f, 0.42f); dn.ShB = V(-0.02f, 1.08f); dn.ElbowB = V(-0.26f, 0.8f); dn.HandB = V(-0.36f, 0.5f);
            dn.SpearA = -0.05f; dn.SpearAt = 0.3f; dn.ShieldC = V(0.74f, 0.42f); dn.ShieldTilt = 0.9f; dn.Cape = 0.1f;
            p[(int)Pz.Down] = dn;
            // winded (the openings): hunched, leaning on the spear
            var wd = adv; wd.Hip = V(0f, 0.9f); wd.Chest = V(0.22f, 1.38f); wd.Head = V(0.36f, 1.84f); wd.ShF = V(0.38f, 1.54f); wd.ElbowF = V(0.5f, 1.2f); wd.HandF = V(0.56f, 0.92f);
            wd.ShB = V(0.02f, 1.56f); wd.ElbowB = V(0.24f, 1.2f); wd.HandB = V(0.4f, 1.1f); wd.SpearA = -1.4f; wd.SpearAt = 0.3f; wd.ShieldC = V(0.66f, 0.78f); wd.ShieldTilt = 0.15f; wd.Cape = 0.15f;
            wd.KneeF = V(0.4f, 0.48f); wd.KneeB = V(-0.18f, 0.44f);
            p[(int)Pz.Winded] = wd;
            // the dash: the look page's "skull", spear low and forward
            p[(int)Pz.Dash] = new DarwinPose
            {
                Hip = V(0f, 0.96f), Chest = V(0.16f, 1.5f), Head = V(0.26f, 2.02f), FootF = V(0.6f, 0f), FootB = V(-0.48f, 0f), KneeF = V(0.52f, 0.5f), KneeB = V(-0.24f, 0.46f),
                ShF = V(0.36f, 1.66f), ElbowF = V(0.58f, 1.44f), HandF = V(0.7f, 1.3f), ShB = V(-0.04f, 1.68f), ElbowB = V(-0.24f, 1.36f), HandB = V(-0.12f, 1.12f),
                SpearA = -0.35f, SpearAt = 0.36f, ShieldC = V(0.78f, 1.28f), ShieldTilt = 0.12f, ShieldS = 1f, HasShield = true, Cape = 0.5f,
            };
            // fists up (both weapons gone): the look page's "last"
            p[(int)Pz.FistGuard] = new DarwinPose
            {
                Hip = V(0f, 0.94f), Chest = V(0.14f, 1.46f), Head = V(0.24f, 1.96f), FootF = V(0.5f, 0f), FootB = V(-0.44f, 0f), KneeF = V(0.48f, 0.48f), KneeB = V(-0.2f, 0.44f),
                ShF = V(0.32f, 1.62f), ElbowF = V(0.56f, 1.36f), HandF = V(0.68f, 1.62f), ShB = V(-0.02f, 1.64f), ElbowB = V(0.14f, 1.34f), HandB = V(0.4f, 1.74f),
                SpearA = 0.5f, SpearAt = 0.3f, HasShield = false, FistF = true, Cape = 0.45f,
            };
            return p;
        }
    }

    /// <summary>
    /// Darwin's floor, on the danger rung: every warning filling from both ends to the blow (the one floor-tell language) -
    /// cones, lines and discs, the grab's in the unparryable violet - and the shield's ricochet path, dotted, the whole of
    /// it during the wind-up and what is left of it in flight.
    /// </summary>
    public sealed class DarwinFloor : TexelPicture
    {
        static readonly Color32 Red = new(216, 69, 47, 255), Hot = new(255, 220, 180, 255);
        const float B = TexelFx.Body;

        [SerializeField] Darwin _boss;
        [SerializeField] bool _dying;

        public static DarwinFloor Build(Transform room, Darwin boss)
        {
            var go = new GameObject("darwin.floor");
            go.transform.SetParent(room, false);
            go.transform.position = Vector3.zero;
            int hw = Mathf.CeilToInt(Arena.HalfExtents.x * B) + 4, hh = Mathf.CeilToInt(Arena.HalfExtents.y * B) + 4;
            var f = Attach<DarwinFloor>(go.transform, "floor", Vector2.zero, hw, hh, hh, SortingOrders.GroundDanger, clip: true);
            f._boss = boss;
            return f;
        }

        public void Dying() => _dying = true;

        static bool Pincer(float d, float p) => d <= 2f / 3f * p || d >= 1f - 1f / 3f * p;

        protected override bool Draw()
        {
            var b = _boss;
            if (b == null || _dying) return false;
            foreach (var t in b.Tells) TellOf(t);
            Path(b);
            return true;
        }

        void TellOf(Darwin.Tell t)
        {
            var col = t.Violet ? (Color32)Tuning.UnparryableMark.Violet : Red;
            float f = Mathf.Clamp01(t.Flash / 0.22f);
            int cx = Mathf.RoundToInt(t.At.x * B), cy = Mathf.RoundToInt(t.At.y * B);
            if (t.Kind == 1)
            {
                float ux = Mathf.Cos(t.A), uy = Mathf.Sin(t.A), len = t.R * B, w = t.Half * B;
                for (float a = -0.4f * B; a < len; a += 0.7f)
                    for (float s = -w; s <= w; s += 0.7f)
                    {
                        int x = cx + Mathf.RoundToInt(ux * a - uy * s), y = cy + Mathf.RoundToInt(uy * a + ux * s);
                        float d = (a + 0.4f * B) / (len + 0.4f * B);
                        bool edge = Mathf.Abs(Mathf.Abs(s) - w) < 0.8f;
                        if (t.Done) { if (f > 0f) Over(x, y, Hot, 0.5f * f); }
                        else if (edge) Over(x, y, col, 0.9f);
                        else if (Pincer(d, t.P)) Over(x, y, col, 0.32f);
                    }
                return;
            }
            float R = t.R * B; int e = Mathf.CeilToInt(R);
            for (int dy = -e; dy <= e; dy++)
                for (int dx = -e; dx <= e; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / R;
                    if (d > 1f) continue;
                    bool edge = d > 0.96f;
                    if (t.Kind == 0)
                    {
                        if (d < 0.1f) continue;
                        float da = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, t.A * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        if (da > t.Half) continue;
                        edge = edge || da > t.Half - 1.2f / Mathf.Max(1f, d * R);
                    }
                    if (t.Done) { if (f > 0f) Over(cx + dx, cy + dy, Hot, 0.5f * f); }
                    else if (edge) Over(cx + dx, cy + dy, col, 0.9f);
                    else if (Pincer(d, t.P)) Over(cx + dx, cy + dy, col, 0.3f);
                }
        }

        void Path(Darwin b)
        {
            var path = b.ThrowPath;
            int from = 0; Vector2 start = default;
            float k = 1f;
            if (path != null) { k = b.ThrowP; start = path[0]; }
            else if (b.Shield != null && !b.Shield.Back) { path = b.Shield.Path; from = b.Shield.I; start = b.Shield.At; }
            if (path == null) return;
            float alpha = 0.35f + 0.5f * k;
            var prev = start; int n = 0;
            for (int i = Mathf.Max(1, from); i < path.Count; i++)
            {
                var a = prev * B; var c = path[i] * B; float L = Vector2.Distance(a, c);
                for (float s = 0f; s < L; s += 1.5f, n++) if (n % 3 != 2) { var q = Vector2.Lerp(a, c, s / L); Over(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), Red, alpha); }
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) Over(Mathf.RoundToInt(c.x) + dx, Mathf.RoundToInt(c.y) + dy, Red, alpha);
                prev = path[i];
            }
        }
    }
}
