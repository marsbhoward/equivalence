using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// What a reshape asks the player to look for, on the floor or over its head (EXCHANGE-DEPTH.md 12):
    ///   DANCER   a gold point over the body the next pass goes through; none when every body in reach has been danced.
    ///   CHARGE   the line the run will take while the heavy charges, pale where a body would be hit softly, gold where hard.
    ///   LEAP     the ring where it comes down, and a gold sword point over every body in reach that it would kill.
    /// (Needle's own is NeedleReach.) Everything is point-filtered at half the figure's density.
    /// </summary>
    public class ReshapeGround : MonoBehaviour
    {
        const float Ppu = 56.25f, Px = 1f / Ppu;
        static readonly Color Pale = new(1f, 1f, 1f, 0.6f);

        PlayerController _pc;
        [SerializeField] SpriteRenderer _lane;
        [SerializeField] Texture2D _tex;
        [SerializeField] List<SpriteRenderer> _rings = new();
        int _used;
        float _laneFor = -1f;

        public static ReshapeGround For(PlayerController pc)
        {
            if (pc._reshapeGround != null) return pc._reshapeGround;
            var g = pc.GetComponentInChildren<ReshapeGround>(true);
            if (g == null)
            {
                var go = new GameObject("reshape-ground");
                go.transform.SetParent(pc.transform, false);
                g = go.AddComponent<ReshapeGround>();
            }
            g._pc = pc;
            return pc._reshapeGround = g;
        }

        SpriteRenderer New(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = SortingOrders.GroundFx;
            return sr;
        }

        void Ring(Vector2 at, float radius, Color c)
        {
            while (_rings.Count <= _used) _rings.Add(New("ring"));
            var sr = _rings[_used++];
            sr.enabled = true;
            sr.sprite = TexelFx.RingSprite(radius);
            sr.color = c;
            sr.transform.position = new Vector3(Mathf.Round(at.x * Ppu) * Px, Mathf.Round(at.y * Ppu) * Px, 0f);
        }

        /// <summary>Over a body's head: how far above its middle, kept from its picture's own height (which bobs).</summary>
        void Over(Health hp, bool kill)
        {
            _tops ??= new Dictionary<Health, float>();
            if (_tops.Count > 64) _tops.Clear();
            if (!_tops.TryGetValue(hp, out float top))
                _tops[hp] = top = OverHead.Top(hp.transform, out float y, out _) ? y - hp.transform.position.y : 0.5f;
            while (_marks.Count <= _overs) _marks.Add(New("mark"));
            var sr = _marks[_overs++];
            sr.enabled = true;
            sr.sprite = Glyph(kill);
            sr.sortingOrder = SortingOrders.StatusOverlay + 40;
            float bob = Mathf.Round(Mathf.Sin(Time.time * 7f) * 1.5f) * Px;
            sr.transform.position = new Vector3(Mathf.Round(hp.transform.position.x * Ppu) * Px, Mathf.Round((hp.transform.position.y + top + OverHead.PipsAt + 0.03f) * Ppu) * Px + bob, 0f);
        }

        Dictionary<Health, float> _tops;
        [SerializeField] List<SpriteRenderer> _marks = new();
        int _overs;
        [System.NonSerialized] Sprite _next, _kill;

        /// <summary>The two marks, gold in a dark edge: a point down (the next to dance with), a sword point down (a leap kills).</summary>
        Sprite Glyph(bool kill)
        {
            if ((kill ? _kill : _next) is { } have && have != null) return have;
            var rows = kill
                ? new[] { "...##...", "...##...", "...##...", ".######.", ".######.", "..####..", "..####..", "..####..", "..####..", "..####..", "..####..", "...##...", "...##..." }
                : new[] { "##......##", "###....###", ".###..###.", "..######..", "...####...", "....##...." };
            int w = rows[0].Length + 2, h = rows.Length + 2;
            var px = new Color32[w * h];
            bool At(int x, int y) => y >= 0 && y < rows.Length && x >= 0 && x < rows[0].Length && rows[y][x] == '#';
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int gx = x - 1, gy = h - 2 - y;
                if (At(gx, gy)) px[y * w + x] = gy < rows.Length / 2 ? new Color32(255, 232, 160, 255) : new Color32(242, 184, 72, 255);
                else if (At(gx - 1, gy) || At(gx + 1, gy) || At(gx, gy - 1) || At(gx, gy + 1)) px[y * w + x] = new Color32(24, 14, 10, 235);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels32(px); tex.Apply();
            var made = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), Ppu);
            if (kill) _kill = made; else _next = made;
            return made;
        }

        void LateUpdate()
        {
            if (_pc == null) _pc = GetComponentInParent<PlayerController>();
            _used = 0;
            _overs = 0;
            bool lane = false;
            if (_pc != null && _pc.Health != null && !_pc.Health.IsDead)
            {
                if (_pc.DancerOn) Dance();
                if (_pc.Patience01 > 0f) Wait(_pc.Patience01);
                if (_pc.RunsHeavies && _pc.HeavyCharging) { lane = true; Lane(_pc.ChargeReachNow); }
                if (_pc.LeapsHeavies && (_pc.HeavyCharging || _pc.LeapFree)) Leap();
            }
            if (_pc != null) Effects();
            if (_pc != null && _pc.Health != null && !_pc.Health.IsDead) DiscBow(); else HideShapes();
            if (_lane != null) _lane.enabled = lane;
            for (int i = _used; i < _rings.Count; i++) if (_rings[i] != null) _rings[i].enabled = false;
            for (int i = _overs; i < _marks.Count; i++) if (_marks[i] != null) _marks[i].enabled = false;
        }

        // ---- the effects (EXCHANGE-DEPTH.md 16): a brand, the floor's cracks, a free art, the thread between dancers ----

        [SerializeField] List<SpriteRenderer> _threads = new();
        [System.NonSerialized] Sprite _dot;

        void Effects()
        {
            if (_pc.Branded is { } b && b != null) Ring(ReleaseCanvas.Feet(b.transform), 0.62f, new Color(1f, 0.30f, 0.18f, 0.65f + 0.3f * Mathf.Sin(Time.time * 9f)));
            foreach (var c in _pc.Cracks)
                Ring(c.At, Tuning.ReshapeFx.CrackNear, new Color(1f, 0.80f, 0.32f, 0.55f * Mathf.Clamp01((c.Until - Time.time) / 1.5f)));
            if (_pc.EncoreReady) Ring(Feet, 0.6f, new Color(1f, 0.80f, 0.32f, 0.6f + 0.35f * Mathf.Sin(Time.time * 6f)));
            var tied = _pc.Threaded;
            int n = 0;
            for (int i = 1; i < tied.Count; i++)
            {
                Vector2 a = tied[i - 1].transform.position + Vector3.up * 0.15f, z = tied[i].transform.position + Vector3.up * 0.15f, by = z - a;
                while (_threads.Count <= n) _threads.Add(New("thread"));
                var sr = _threads[n++];
                sr.enabled = true;
                sr.sortingOrder = SortingOrders.Fx - 2;   // tied round them, so over them
                sr.sprite = _dot != null ? _dot : _dot = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
                sr.color = new Color(0.92f, 0.12f, 0.18f, 0.95f);
                sr.transform.position = a;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(by.y, by.x) * Mathf.Rad2Deg);
                sr.transform.localScale = new Vector3(by.magnitude, 2f * Px, 1f);
            }
            for (int i = n; i < _threads.Count; i++) if (_threads[i] != null) _threads[i].enabled = false;
        }

        void Dance()
        {
            var next = _pc.DancePartner();
            if (next != null && !_pc.AlreadyDanced(next)) Over(next, false);
        }

        /// <summary>One Stroke refined to Patience: a ring closing on the feet as the wait pays, gold when it has paid in full.</summary>
        void Wait(float k)
            => Ring(Feet, Mathf.Lerp(0.95f, 0.45f, k), k >= 1f ? new Color(1f, 0.80f, 0.32f, 0.95f) : new Color(1f, 1f, 1f, 0.2f + 0.3f * k));

        Transform _own;
        Vector2 Feet { get { if (_own == null) _own = ReleaseCanvas.ShadowOf(_pc.transform); return _own.position; } }

        void Leap()
        {
            float far = _pc.LeapFarNow, reach = _pc.LeapRadius;
            var lift = Feet - (Vector2)_pc.transform.position;
            Ring(_pc.LeapTo(far) + lift, reach, _pc.LeapFree ? new Color(1f, 0.80f, 0.32f, 0.35f + 0.6f * _pc.LeapFree01) : Pale);
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (hp == null || Vector2.Distance(hp.transform.position, _pc.transform.position) > R.LeapFar + R.LeapPerfect + reach) continue;
                if (_pc.LeapWouldKill(hp)) Over(hp, true);
            }
        }

        void Lane(float far)
        {
            if (_lane == null) _lane = New("lane");
            var feet = Feet;
            var f = _pc.Facing;
            _lane.transform.position = feet;
            _lane.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(f.y, f.x) * Mathf.Rad2Deg);
            far += R.ChargePoint;
            float bank = _pc.RunBank, k0 = far + bank * 100f;
            if (_tex != null && Mathf.Abs(k0 - _laneFor) < Px) return;
            _laneFor = k0;
            int w = Mathf.CeilToInt((R.OpenRoadFar + R.ChargePerfect + R.ChargePoint) * Ppu) + 2, h = Mathf.CeilToInt(R.ChargeHalf * 2f * Ppu) | 1, mid = h / 2;
            if (_tex == null)
            {
                _tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "charge-lane" };
                _lane.sprite = Sprite.Create(_tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), Ppu);
            }
            var px = new Color32[w * h];
            float end = far * Ppu;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w && x <= end; x++)
            {
                // The distance run when a body here is met: a point's reach less than where it stands.
                float k = Mathf.Clamp01((x * Px - R.ChargePoint + bank) / R.ChargeFarNow);
                int off = Mathf.Abs(y - mid);
                bool edge = off >= mid - 1, tip = x > end - 2f;
                bool chevron = Mathf.Repeat(x + off, 28f) < 3f && off < mid - 4 && x > 22;
                float a = edge || tip ? 0.55f + 0.4f * k : chevron ? 0.25f + 0.7f * k : 0.05f + 0.10f * k;
                var c = Color.Lerp(new Color(0.86f, 0.90f, 1f), new Color(1f, 0.76f, 0.26f), Mathf.Clamp01(k * 1.5f - 0.2f));
                c.a = a;
                px[y * w + x] = c;
            }
            _tex.SetPixels32(px);
            _tex.Apply(false);
        }

        // ---- the discs and the bow (EXCHANGE-DEPTH.md 19) ----

        static readonly Color Gold = new(1f, 0.80f, 0.32f), Steel = new(0.72f, 0.80f, 0.95f);
        [SerializeField] SpriteRenderer _arc, _pips, _aim;
        [System.NonSerialized] Sprite _arcPic, _dash;
        [System.NonSerialized] Sprite[] _pipPics;

        void HideShapes()
        {
            if (_arc != null) _arc.enabled = false;
            if (_pips != null) _pips.enabled = false;
            if (_aim != null) _aim.enabled = false;
        }

        void DiscBow()
        {
            HideShapes();
            Color A(Color c, float a) { c.a = a; return c; }
            float now = Time.time;
            // CATCH: a ring closing on the hand in exactly the time the disc takes; gold and thick when a press will catch it.
            float home = _pc.CatchIn01;
            if (home >= 0f)
            {
                bool ready = _pc.CatchReady;
                Ring(Feet, 0.42f, A(Steel, 0.5f));
                Ring(Feet, 0.42f + 0.75f * home, ready ? A(Color.white, 1f) : A(Gold, 0.85f));
                if (ready) Ring(Feet, 0.46f, A(Gold, 1f));
            }
            if (_pc.Bracing) Ring(Feet, 0.42f, new Color(0.86f, 0.33f, 0.22f, 0.8f));
            // TOSS UP: where each one falls, and when.
            foreach (var t in TossedDisc.All)
            {
                if (!t.Falling) continue;
                bool on = Vector2.Distance(_pc.transform.position, t.Spot) <= R.TossNear;
                Ring(t.Spot, 0.5f, on ? A(Color.white, 1f) : A(Gold, 0.9f));
                Ring(t.Spot, 0.5f + 0.45f * (1f - t.Fall01), A(Gold, 0.35f + 0.4f * t.Fall01));
            }
            if (_pc.GrindDisc is { } g) { Ring(g.At, R.GrindRadius, A(Gold, 0.45f + 0.2f * Mathf.Sin(now * 10f))); Ring(g.At, R.GrindFetch, A(Steel, 0.35f)); }
            if (_pc.Sawing) Ring(_pc.SawAt, R.SawRadius, A(Color.Lerp(Steel, Gold, _pc.SawHeat01 * 1.5f), 0.4f + 0.5f * _pc.SawHeat01));
            if (_pc.StepDisc is { } s) Ring(s.At + Vector2.down * 0.12f, R.StepRadius, A(Gold, 0.5f));
            if (_pc.LineOn) Row();
            // PLANTED: a ring that fills in as the shots quicken.
            if (_pc.Planted01 > 0f) Ring(Feet, 0.46f, A(Gold, 0.25f + 0.7f * _pc.Planted01));
            if (_pc.WeakBody is { } weak) Side(weak);
            float beat = _pc.Beat01;
            if (beat >= 0f)
            {
                bool said = now - _pc.BeatSaidAt < 0.16f;
                Ring(Feet, 0.46f, said ? _pc.BeatSaidGood ? A(Color.white, 1f) : new Color(0.86f, 0.33f, 0.22f, 1f) : A(Steel, 0.65f));
                Ring(Feet, 0.46f + 0.8f * (1f - beat), A(_pc.Beats > 0 ? Gold : Steel, 0.25f + 0.65f * beat));
            }
            if (_pc.CountedOn) Quiver(_pc.Quiver, now - _pc.QuiverDryAt < 0.3f);
            // NERVE: the line to the target, pale to gold as it comes.
            if (_pc.NerveOn && _pc.HeavyCharging && _pc.Targeting != null && _pc.Targeting.Target is { } to && !to.IsDead)
            {
                float k = _pc.Nerve01;
                Aim(Feet, ReleaseCanvas.Feet(to.transform), A(Color.Lerp(Steel, Gold, k), 0.35f + 0.6f * k));
            }
        }

        /// <summary>Down the Line: the way a disc would go, gold once it goes through more than one.</summary>
        void Row()
        {
            var t = _pc.Targeting != null ? _pc.Targeting.Target : null;
            if (t == null || t.IsDead) return;
            Vector2 me = _pc.transform.position, to = (Vector2)t.transform.position - me;
            float reach = _pc.ThrowReach * R.LineReach;
            if (to.magnitude > _pc.ThrowReach * 1.15f) return;
            var dir = to.normalized;
            int n = 0;
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                if (e == null) continue;
                var d = (Vector2)e.transform.position - me;
                float along = Vector2.Dot(d, dir);
                if (along > 0f && along < reach && (d - dir * along).magnitude < R.LineHalf + 0.15f) n++;
            }
            var c = n >= 2 ? Gold : Steel;
            c.a = n >= 2 ? Mathf.Min(1f, 0.45f + 0.18f * n) : 0.28f;
            Aim(Feet, Feet + dir * reach, c);
        }

        void Aim(Vector2 a, Vector2 b, Color c)
        {
            if (_aim == null) _aim = New("aim");
            if (_dash == null)
            {
                var tex = new Texture2D(12, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                var px = new Color32[24];
                for (int i = 0; i < 24; i++) px[i] = i % 12 < 7 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                tex.SetPixels32(px); tex.Apply();
                _dash = Sprite.Create(tex, new Rect(0, 0, 12, 2), new Vector2(0f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
                _aim.drawMode = SpriteDrawMode.Tiled;
            }
            _aim.sprite = _dash;
            _aim.drawMode = SpriteDrawMode.Tiled;
            var by = b - a;
            _aim.enabled = true;
            _aim.color = c;
            _aim.size = new Vector2(by.magnitude, 2f * Px);
            _aim.transform.position = a;
            _aim.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(by.y, by.x) * Mathf.Rad2Deg);
        }

        /// <summary>Weak Side: a thick arc of light on the floor round the target, white while the player stands off it.</summary>
        void Side(Health hp)
        {
            if (_arc == null) _arc = New("weak-side");
            if (_arcPic == null)
            {
                const float r = 1.02f, thick = 0.16f;   // clear of the body's picture
                int n = Mathf.CeilToInt(r * Ppu) * 2 + 4;
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f - n / 2f) * Px, dy = (y + 0.5f - n / 2f) * Px, d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Abs(Mathf.Atan2(dy, dx)) * Mathf.Rad2Deg;
                    if (a > R.WeakHalf || d > r || d < r - thick) continue;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(d > r - 2f * Px || d < r - thick + 2f * Px || a > R.WeakHalf - 3f ? 255 : 150));
                }
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                tex.SetPixels32(px); tex.Apply();
                _arcPic = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), Ppu);
            }
            _arc.enabled = true;
            _arc.sprite = _arcPic;
            _arc.sortingOrder = SortingOrders.GroundFx + 1;
            var c = _pc.OnWeakSide ? Color.white : Gold;
            c.a = _pc.OnWeakSide ? 1f : 0.75f + 0.25f * Mathf.Sin(Time.time * 7f);
            _arc.color = c;
            _arc.transform.position = ReleaseCanvas.Feet(hp.transform);
            _arc.transform.rotation = Quaternion.Euler(0f, 0f, _pc.WeakAngle);
        }

        /// <summary>Counted Arrows: what is left, in pips over the head; all of them red when the bow is dry.</summary>
        void Quiver(int left, bool dry)
        {
            if (_pips == null) _pips = New("quiver");
            _pipPics ??= new Sprite[R.CountedArrows + 1];
            if (_pipPics[left] == null)
            {
                int w = R.CountedArrows * 6 + 1, h = 11;
                var px = new Color32[w * h];
                for (int i = 0; i < R.CountedArrows; i++)
                for (int y = 0; y < h; y++)
                for (int x = 0; x < 6; x++)
                {
                    bool edge = y == 0 || y == h - 1 || x == 0 || x == 5;
                    px[y * w + i * 6 + x] = edge ? new Color32(20, 14, 18, 220) : i < left ? new Color32(246, 196, 84, 255) : new Color32(70, 62, 78, 200);
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                tex.SetPixels32(px); tex.Apply();
                _pipPics[left] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), Ppu);
            }
            _pips.enabled = true;
            _pips.sprite = _pipPics[left];
            _pips.sortingOrder = SortingOrders.StatusOverlay + 40;
            _pips.color = dry ? new Color(1f, 0.4f, 0.35f) : Color.white;
            var at = Feet + Vector2.up * 1.32f;
            _pips.transform.position = new Vector3(Mathf.Round(at.x * Ppu) * Px, Mathf.Round(at.y * Ppu) * Px, 0f);
        }

        void OnDestroy()
        {
            if (_lane != null && _lane.sprite != null) Destroy(_lane.sprite);
            if (_tex != null) Destroy(_tex);
        }
    }
}
