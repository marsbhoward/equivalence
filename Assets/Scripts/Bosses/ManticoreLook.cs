using System.Collections.Generic;
using UnityEngine;
using Convergence.Art;
using Convergence.Art.Lighting;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Manticore;

namespace Convergence.Bosses
{
    /// <summary>
    /// The Manticore's look: the painted body (<see cref="ManticorePainter"/>, one sprite a pose, painted once a session
    /// and kept), its EYES drawn over it by step (the charge's tell - dull amber, brighter, white-hot with a light; crosses
    /// while it lies open), stars over it while open, and the floor (<see cref="ManticoreFloor"/>). Sorted by its feet
    /// among the columns, but never over the player (CLAUDE.md: nothing lies over the player).
    /// </summary>
    public class ManticoreLook : MonoBehaviour
    {
        enum P { Walk0, Walk1, Walk2, Walk3, Stand, Power, Gallop0, Gallop1, Daze, Open, Rear, Sweep, Roar, WingsUp, WingsDown, Count }

        static Dictionary<int, ManticorePainter.Painted> _painted;   // non-readonly, re-made after a domain reload

        [SerializeField] Manticore _boss;
        [SerializeField] SpriteRenderer _body, _flash, _eye, _stars;
        [SerializeField] ManticoreFloor _floor;
        [SerializeField] Glow _glow;
        [SerializeField] float _walked, _lastHp = -1f, _flashT, _dead = -1f, _braced;
        [SerializeField] Vector2 _lastAt;
        [SerializeField] int _warm;
        static Sprite[] _eyes;
        static Sprite _star;

        static readonly ManticorePose[] Poses =
        {
            ManticorePose.Of(ManticorePose.Legs.Walk, 0f, 0f, 0f, 0f, 0f, 0.15f, 1f, 0f, 0f),
            ManticorePose.Of(ManticorePose.Legs.Walk, 0f, 0.02f, 0f, 0f, 0f, 0.15f, 1f, 0f, 0.25f),
            ManticorePose.Of(ManticorePose.Legs.Walk, 0f, 0f, 0f, 0f, 0f, 0.15f, 1f, 0f, 0.5f),
            ManticorePose.Of(ManticorePose.Legs.Walk, 0f, 0.02f, 0f, 0f, 0f, 0.15f, 1f, 0f, 0.75f),
            ManticorePose.Of(ManticorePose.Legs.Stand, 0f, 0f, 0f, 0f, 0f, 0.15f, 1f, 0f),
            ManticorePose.Of(ManticorePose.Legs.Crouch, -0.05f, 0.18f, 0.05f, -0.22f, 0.15f, 0.4f, 1.25f, 0.3f),
            ManticorePose.Of(ManticorePose.Legs.Gallop, -0.05f, 0.08f, 0.25f, -0.1f, 0.2f, -0.15f, 0.6f, 0.15f, 0f),
            ManticorePose.Of(ManticorePose.Legs.Gallop, -0.02f, 0.14f, 0.22f, -0.12f, 0.2f, 0.1f, 0.7f, 0.15f, 1f),
            ManticorePose.Of(ManticorePose.Legs.Stand, 0f, 0.12f, 0.1f, -0.3f, 0.35f, -0.2f, 0.8f, 0.25f),
            ManticorePose.Of(ManticorePose.Legs.Slump, 0f, 0.62f, 0.05f, -0.5f, 0.45f, -0.35f, 0.15f, 0.2f),
            ManticorePose.Of(ManticorePose.Legs.Rear, 0.3f, 0f, 0f, 0.05f, -0.2f, 0.4f, 1.1f, 0.5f),
            ManticorePose.Of(ManticorePose.Legs.Stand, -0.05f, 0.1f, 0.05f, -0.1f, 0.1f, 0.2f, 0.2f, 0.4f),
            ManticorePose.Of(ManticorePose.Legs.Rear, 0.3f, 0f, -0.05f, 0.15f, -0.75f, 1f, 1.1f, 1f),
            ManticorePose.Of(ManticorePose.Legs.Stand, 0.1f, 0f, 0f, 0.05f, -0.15f, 1f, 1f, 0.5f),
            ManticorePose.Of(ManticorePose.Legs.Stand, -0.05f, 0.1f, 0f, 0f, 0f, -0.4f, 1f, 0.3f),
        };

        static ManticorePainter.Painted Get(P p)
        {
            _painted ??= new Dictionary<int, ManticorePainter.Painted>();
            if (_painted.TryGetValue((int)p, out var got) && got.Sprite != null) return got;
            var painted = ManticorePainter.Paint(Poses[(int)p]);
            _painted[(int)p] = painted;
            return painted;
        }

        static bool Has(P p) => _painted != null && _painted.TryGetValue((int)p, out var got) && got.Sprite != null;

        public static ManticoreLook Build(Manticore boss, Transform room)
        {
            var go = new GameObject("manticore.look");
            go.transform.SetParent(room, false);
            var l = go.AddComponent<ManticoreLook>();
            l._boss = boss;
            l._body = Layer(go.transform, "body");
            l._flash = Layer(go.transform, "flash");
            l._eye = Layer(go.transform, "eye");
            l._stars = Layer(go.transform, "stars");
            l._flash.enabled = false;
            var lg = new GameObject("eye.light");
            lg.transform.SetParent(l._eye.transform, false);
            l._glow = Glow.Attach(lg, 1.5f, new Color(1f, 0.82f, 0.45f), 0.2f, 0.05f);
            l._floor = ManticoreFloor.Build(room, boss);   // in the room, not on the moving look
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

        /// <summary>A charge ended: <paramref name="column"/> as Manticore.EndCharge's.</summary>
        public void Ended(int column)
        {
            if (column >= 0) TexelFx.Rubble(_boss.At + _boss.ChargeDir * 0.9f, TexelFx.RubbleOf(true), 0.8f, 10, 1.1f);
            else TexelFx.Rubble(_boss.At, TexelFx.RubbleOf(false), 0.2f, 6, 0.7f);
        }

        /// <summary>The player held against the wings.</summary>
        public void Braced() => _braced = 0.5f;

        /// <summary>It falls: the look is handed to the floor and fades where it lay.</summary>
        public void Fall(Manticore boss)
        {
            _dead = 0f;
            if (GameBootstrap.FloorRoot != null) transform.SetParent(GameBootstrap.FloorRoot, true);
            if (_floor != null) _floor.Dying();
        }

        void Update()
        {
            // the poses are painted ahead, one a frame, through the floor's opening pause
            if (_warm < (int)P.Count) { if (!Has((P)_warm)) Get((P)_warm); _warm++; }
        }

        void LateUpdate()
        {
            if (_dead >= 0f) { Dying(); return; }
            if (_boss == null) { Destroy(gameObject); return; }
            Show();
        }

        P PoseNow(out bool closed, out Vector2 shake)
        {
            var b = _boss;
            closed = false; shake = Vector2.zero;
            float moved = (b.At - _lastAt).magnitude;
            _lastAt = b.At;
            switch (b.State)
            {
                case Manticore.St.Power:
                    if (b.Eye > 0.6f) shake = new Vector2(Mathf.Sin(Time.time * 60f) > 0f ? 1f : -1f, 0f) / T.Ppu;
                    return P.Power;
                case Manticore.St.Charge: return (int)(b.StateT / 0.08f) % 2 == 0 ? P.Gallop0 : P.Gallop1;
                case Manticore.St.Dazed:
                case Manticore.St.Stagger:
                    shake = new Vector2(Mathf.Sin(Time.time * 40f), 0f) * (1.5f / T.Ppu) * Mathf.Clamp01(1f - b.StateT);
                    return P.Daze;
                case Manticore.St.Open: closed = true; return P.Open;
                case Manticore.St.Stamp: return b.StateT > T.StampTell - 0.08f ? P.Power : P.Rear;
                case Manticore.St.Sweep: return P.Sweep;
                case Manticore.St.Roar: return P.Roar;
                case Manticore.St.Wings: return b.StateT < T.WingFlourish ? P.WingsUp : P.WingsDown;
                default:
                    if (moved > 0.002f) { _walked += moved; return (P)((int)(_walked / 0.35f) % 4); }
                    return P.Stand;
            }
        }

        void Show()
        {
            var b = _boss;
            var p = PoseNow(out bool closed, out var shake);
            var painted = Get(p);
            int face = b.Facing;
            transform.position = (Vector3)(b.At + shake);
            _body.sprite = painted.Sprite;
            _body.flipX = face < 0;
            _flash.sprite = PixelSprite.Silhouette(painted.Sprite);
            _flash.flipX = face < 0;

            // the hit flash: its health fell since last frame
            var hp = b.Health;
            if (hp != null)
            {
                if (_lastHp >= 0f && hp.Current < _lastHp - 0.01f) _flashT = 0.1f;
                _lastHp = hp.Current;
            }
            _flashT -= Time.deltaTime;
            _flash.enabled = _flashT > 0f;
            _flash.color = new Color(1f, 1f, 1f, 0.85f);

            // the eyes
            float e = b.Eye;
            int level = closed ? 4 : e >= 0.95f ? 3 : e > 0.6f ? 2 : e > 0.3f ? 1 : 0;
            if (b.State == Manticore.St.Charge) level = 3;
            _eye.sprite = EyeSprite(level);
            _eye.transform.localPosition = new Vector3(painted.Eye.x * face, painted.Eye.y, 0f);
            _glow.Intensity = closed ? 0f : level == 3 ? 0.8f : 0.12f + 0.18f * level;
            _glow.Radius = 1.2f + 0.6f * level;

            // stars while it lies open
            _stars.enabled = closed;
            if (closed)
            {
                _stars.sprite = StarSprite();
                float a = Time.time * 3f;
                _stars.transform.localPosition = new Vector3(painted.Eye.x * face + Mathf.Cos(a) * 0.45f, painted.Eye.y + 0.7f + Mathf.Sin(a) * 0.12f, 0f);
            }

            // sorted by its feet among the columns, never over the player
            int order = SortingOrders.ForDepth(b.At.y);
            var player = b.PlayerAt;
            if (player.y > -90f) order = Mathf.Min(order, SortingOrders.ForDepth(player.y) - 5);
            _body.sortingOrder = order; _flash.sortingOrder = order + 1; _eye.sortingOrder = order + 2; _stars.sortingOrder = order + 3;
            _braced -= Time.deltaTime;
        }

        void Dying()
        {
            _dead += Time.deltaTime;
            var painted = Get(P.Open);
            _body.sprite = painted.Sprite;
            _eye.sprite = EyeSprite(4);
            _flash.enabled = false; _stars.enabled = false;
            if (_glow != null) _glow.Intensity = 0f;
            float k = Mathf.Clamp01(_dead / T.DeathFall);
            if (_dead > 0.4f && _dead - Time.deltaTime <= 0.4f) TexelFx.Wisp(transform.position + Vector3.up * 1.2f, TexelFx.Bone);
            var c = new Color(1f, 1f, 1f, 1f - k * k);
            _body.color = c; _eye.color = c;
            if (k >= 1f) Destroy(gameObject);
        }

        // ------------------------------------------------------------------ the eyes and stars, drawn once

        static Sprite EyeSprite(int level)
        {
            if (_eyes == null || _eyes.Length != 5) _eyes = new Sprite[5];
            if (_eyes[level] != null) return _eyes[level];
            const int S = 31, C = 15;
            var px = new Color32[S * S];
            void Put(int x, int y, Color32 c, float a = 1f)
            {
                if (x < 0 || y < 0 || x >= S || y >= S) return;
                var o = px[y * S + x];
                px[y * S + x] = o.a == 0 ? new Color32(c.r, c.g, c.b, (byte)(255 * a)) : Color32.Lerp(o, c, a);
            }
            if (level == 4)
            {
                var shut = new Color32(40, 30, 20, 255);
                for (int i = -2; i <= 2; i++) { Put(C + i, C + i, shut); Put(C + i, C - i, shut); }
            }
            else
            {
                Color32 col = level == 3 ? new Color32(255, 252, 226, 255) : level == 2 ? new Color32(255, 228, 90, 255) : level == 1 ? new Color32(232, 185, 42, 255) : new Color32(176, 130, 30, 255);
                if (level >= 2)
                {
                    float r = level == 3 ? 12f : 10f, a = level == 3 ? 0.45f : 0.3f;
                    for (float t = 0f; t < Mathf.PI * 2f; t += 0.08f) Put(C + Mathf.RoundToInt(Mathf.Cos(t) * r), C + Mathf.RoundToInt(Mathf.Sin(t) * r * 0.8f), new Color32(255, 230, 90, 255), a);
                }
                for (int y = -1; y <= 1; y++) for (int x = -2; x <= 2; x++) Put(C + x, C + y, col);
                Put(C + 1, C + 1, new Color32(20, 14, 10, 255));
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(px); tex.Apply();
            _eyes[level] = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), T.Ppu);
            _eyes[level].hideFlags = HideFlags.HideAndDontSave;
            return _eyes[level];
        }

        static Sprite StarSprite()
        {
            if (_star != null) return _star;
            const int S = 23;
            var px = new Color32[S * S];
            var c = new Color32(255, 224, 138, 255);
            for (int k = 0; k < 3; k++)
            {
                int cx = 4 + k * 7, cy = k == 1 ? 15 : 7;
                for (int i = -3; i <= 3; i++) { px[cy * S + cx + i] = c; px[(cy + i) * S + cx] = c; }
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(px); tex.Apply();
            _star = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), T.Ppu);
            _star.hideFlags = HideFlags.HideAndDontSave;
            return _star;
        }
    }

    /// <summary>
    /// The Manticore's floor, on the danger rung: the venom pools (green, rippling, fading as they dry) and where each
    /// glob will land (a disc filling from both ends, the one floor-tell language), the globs in flight with their
    /// shadows, the stamp's ring and the tail's cone (filling the same way), the columns' lines (the spire's beam), and
    /// the player's venom stacks as green pips round their feet.
    /// </summary>
    public sealed class ManticoreFloor : TexelPicture
    {
        static readonly Color32 Red = new(216, 69, 47, 255), Hot = new(255, 220, 180, 255);
        static readonly Color32 Green = new(150, 214, 70, 255), GreenDark = new(52, 96, 24, 255), GreenLight = new(206, 246, 150, 255);
        const float B = TexelFx.Body;

        [SerializeField] Manticore _boss;
        [SerializeField] bool _dying;

        public static ManticoreFloor Build(Transform room, Manticore boss)
        {
            var go = new GameObject("manticore.floor");
            go.transform.SetParent(room, false);
            go.transform.position = Vector3.zero;
            int hw = Mathf.CeilToInt(Arena.HalfExtents.x * B) + 4, hh = Mathf.CeilToInt(Arena.HalfExtents.y * B) + 4;
            var f = Attach<ManticoreFloor>(go.transform, "floor", Vector2.zero, hw, hh, hh, SortingOrders.GroundDanger, clip: true);
            f._boss = boss;
            return f;
        }

        public void Dying() => _dying = true;

        static bool Pincer(float d, float p) => d <= 2f / 3f * p || d >= 1f - 1f / 3f * p;

        protected override bool Draw()
        {
            var b = _boss;
            if (b == null || _dying) return false;
            foreach (var p in b.Pools) Pool(p);
            foreach (var g in b.Globs) Landing(g);
            if (b.StampP >= 0f || b.StampFlash > 0f) Disc(b.TellAt, T.StampR, b.StampP, b.StampFlash);
            if (b.SweepP >= 0f || b.SweepFlash > 0f) Cone(b.TellAt, T.SweepR, b.SweepAngle, T.SweepHalf, b.SweepP, b.SweepFlash);
            Lines(b);
            foreach (var g in b.Globs) Flight(g);
            Stacks(b);
            return true;
        }

        void Pool(Manticore.Pool p)
        {
            float fade = Mathf.Clamp01((p.Life - p.T) / 1.2f) * Mathf.Clamp01(p.T / 0.15f);
            if (fade <= 0f) return;
            float rx = T.PoolR * B, ry = T.PoolR / 1.3f * B;
            int cx = Mathf.RoundToInt(p.At.x * B), cy = Mathf.RoundToInt(p.At.y * B), s = p.Seed;
            for (int dy = -Mathf.CeilToInt(ry * 1.2f); dy <= ry * 1.2f; dy++)
                for (int dx = -Mathf.CeilToInt(rx * 1.2f); dx <= rx * 1.2f; dx++)
                {
                    float ang = Mathf.Atan2(dy / ry, dx / rx);
                    float n = 1f + 0.08f * Mathf.Sin(ang * 3f + s) + 0.06f * Mathf.Sin(ang * 7f + s * 2) + 0.04f * Mathf.Sin(ang * 11f + s * 3);
                    float d = Mathf.Sqrt(dx * dx / (rx * rx) + dy * dy / (ry * ry)) / n;
                    if (d > 1f) continue;
                    bool rim = d > 0.86f;
                    float ripple = Mathf.Sin(d * 14f - Age * 3f + s) > 0.92f ? 0.25f : 0f;
                    Over(cx + dx, cy + dy, rim ? Green : ripple > 0f ? GreenLight : GreenDark, (rim ? 0.85f : 0.55f + ripple) * fade);
                }
        }

        void Landing(Manticore.Glob g)
        {
            float p = Mathf.Clamp01(g.T / T.GlobFlight);
            if (g.T < 0f) return;
            int cx = Mathf.RoundToInt(g.To.x * B), cy = Mathf.RoundToInt(g.To.y * B);
            float R = T.PoolR * B;
            int e = Mathf.CeilToInt(R);
            for (int dy = -e; dy <= e; dy++)
                for (int dx = -e; dx <= e; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy * 1.69f) / R;
                    if (d <= 1f && Pincer(d, p)) Over(cx + dx, cy + dy, Green, 0.3f);
                }
            for (float a = 0f, k = 0; a < Mathf.PI * 2f; a += 0.9f / R, k++)
                if (k % 3 != 0) Over(cx + Mathf.RoundToInt(Mathf.Cos(a) * R), cy + Mathf.RoundToInt(Mathf.Sin(a) * R / 1.3f), Green, 0.9f);
        }

        void Flight(Manticore.Glob g)
        {
            if (g.T < 0f) return;
            float p = Mathf.Clamp01(g.T / T.GlobFlight);
            var at = Vector2.Lerp(g.From, g.To, p);
            float z = Mathf.Sin(p * Mathf.PI) * 2.2f + (1f - p) * 1.5f;
            int sx = Mathf.RoundToInt(at.x * B), sy = Mathf.RoundToInt(at.y * B);
            for (int dy = -1; dy <= 1; dy++) for (int dx = -3; dx <= 3; dx++) Over(sx + dx, sy + dy, new Color32(0, 0, 0, 255), 0.35f);   // its shadow
            int gy = sy + Mathf.RoundToInt(z * B);
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                    if (dx * dx + dy * dy <= 10) Over(sx + dx, gy + dy, dx + dy > 1 ? GreenDark : dx + dy < -2 ? GreenLight : Green, 1f);
        }

        void Disc(Vector2 at, float radius, float p, float flash)
        {
            int cx = Mathf.RoundToInt(at.x * B), cy = Mathf.RoundToInt(at.y * B);
            float R = radius * B;
            int e = Mathf.CeilToInt(R);
            bool done = p < 0f;
            float f = Mathf.Clamp01(flash / 0.22f);
            for (int dy = -e; dy <= e; dy++)
                for (int dx = -e; dx <= e; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / R;
                    if (d > 1f) continue;
                    if (done) Over(cx + dx, cy + dy, Hot, 0.5f * f);
                    else if (Pincer(d, p)) Over(cx + dx, cy + dy, Red, 0.32f);
                }
            if (done) return;
            for (float a = 0f, k = 0; a < Mathf.PI * 2f; a += 0.9f / R, k++)
                if (k % 3 != 0) Over(cx + Mathf.RoundToInt(Mathf.Cos(a) * R), cy + Mathf.RoundToInt(Mathf.Sin(a) * R), Red, 0.95f);
        }

        void Cone(Vector2 at, float radius, float angle, float half, float p, float flash)
        {
            int cx = Mathf.RoundToInt(at.x * B), cy = Mathf.RoundToInt(at.y * B);
            float R = radius * B;
            int e = Mathf.CeilToInt(R);
            bool done = p < 0f;
            float f = Mathf.Clamp01(flash / 0.22f);
            for (int dy = -e; dy <= e; dy++)
                for (int dx = -e; dx <= e; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / R;
                    if (d > 1f || d < 0.12f) continue;
                    float da = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                    if (da > half) continue;
                    bool edge = d > 0.97f || da > half - 1.2f / Mathf.Max(1f, d * R);
                    if (done) Over(cx + dx, cy + dy, Hot, 0.5f * f);
                    else if (edge) Over(cx + dx, cy + dy, Red, 0.95f);
                    else if (Pincer(d, p)) Over(cx + dx, cy + dy, Red, 0.32f);
                }
        }

        void Lines(Manticore b)
        {
            int n = b.Lines;
            if (n == 0) return;
            float inner = Manticore.ColumnR * B, outer = T.LineReach * B;
            for (int i = 0; i < 4; i++)
            {
                if (!b.ColumnStanding(i)) continue;
                var c = b.ColumnAt(i) * B;
                for (int k = 0; k < n; k++)
                {
                    float a = b.LineAngle(i, k), ux = Mathf.Cos(a), uy = Mathf.Sin(a);
                    Beam(c.x + ux * inner, c.y + uy * inner, c.x + ux * outer, c.y + uy * outer, true, 1f,
                         TexelFx.Danger[3], TexelFx.Danger[1], TexelFx.Danger[0], Age + i * 0.3f);
                }
            }
        }

        void Stacks(Manticore b)
        {
            int n = b.Stacks;
            if (n <= 0) return;
            var at = b.PlayerAt * B;
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.PI * (1.25f + 0.5f * (k + 0.5f) / T.VenomCap);   // an arc across the front of their feet
                int x = Mathf.RoundToInt(at.x + Mathf.Cos(a) * 18f), y = Mathf.RoundToInt(at.y + Mathf.Sin(a) * 9f);
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) Over(x + dx, y + dy, (dx | dy) == 0 ? GreenLight : Green, 1f);
            }
        }
    }
}
