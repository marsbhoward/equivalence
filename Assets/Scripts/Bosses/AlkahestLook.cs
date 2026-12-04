using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Lighting;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Alkahest;

namespace Convergence.Bosses
{
    /// <summary>
    /// Everything the Alkahest shows: its bodies (<see cref="AlkahestBodyView"/>), the light each gives in its
    /// element, the floor (<see cref="AlkahestFloor"/>) and the spikes in the air (<see cref="AlkahestSpikes"/>). On
    /// death it is handed to the floor's root and plays THE BURST (the user's pick): the skin cracks white, bursts,
    /// and what was inside spills over the floor and stays.
    /// </summary>
    public sealed class AlkahestLook : MonoBehaviour
    {
        [SerializeField] Alkahest _boss;
        readonly List<AlkahestBodyView> _views = new();
        readonly List<Glow> _glows = new();
        AlkahestFloor _floor;
        AlkahestSpikes _spikes;

        // the burst: a snapshot of each body as it died
        struct Dead { public Vector2 At; public float R, Reach; public Alkahest.Shape Shape; public ElementType El; public int Seed; }
        readonly List<Dead> _dead = new();
        bool _bursting; float _deathT;

        public static AlkahestLook Build(Alkahest boss, Transform room)
        {
            var go = new GameObject("alkahest.look");
            go.transform.SetParent(room, false);
            var l = go.AddComponent<AlkahestLook>();
            l._boss = boss;
            l._floor = AlkahestFloor.Build(go.transform, boss);
            l._spikes = AlkahestSpikes.Build(go.transform, boss);
            LightTheRoom(room);
            return l;
        }

        /// <summary>
        /// THE ARENA'S OWN LIGHT (the user's call): the biome's fixtures that throw light are hidden (sconces and their
        /// flames, windows and their patches and beams, the forest's canopy shafts - as Icarus does), every other light
        /// already in the room is put out (fireflies, crystals, a fire pit's glow), and the room is lit evenly at
        /// <see cref="Tuning.Alkahest.RoomDarkness"/>. For this floor only: the next floor's dressing sets its own.
        /// </summary>
        static void LightTheRoom(Transform room)
        {
            var scenery = GameObject.Find("Scenery");
            if (scenery != null)
                foreach (var t in scenery.GetComponentsInChildren<Transform>(true))
                    if (t.name is "sconce" or "flame" or "window" or "patch" or "beam" or "canopy.gap") t.gameObject.SetActive(false);
            foreach (var g in new List<Glow>(Glow.All))
                if (g != null && (room == null || !g.transform.IsChildOf(room))) g.enabled = false;
            LightField.SetPlace(T.RoomDarkness, LightField.Shade);
        }

        public void Cease() { if (this != null) Destroy(gameObject); }

        void OnDestroy() => AlkahestBodyView.Skins.Clear();

        // the skins it will need first, painted one a frame while it waits (a skin needed before then is painted on the spot)
        readonly Queue<AlkahestBodyView.SkinKey> _warm = new();
        bool _warmed;

        void Warm()
        {
            if (!_warmed)
            {
                _warmed = true;
                foreach (ElementType e in System.Enum.GetValues(typeof(ElementType)))
                {
                    _warm.Enqueue(AlkahestBodyView.SkinKey.Of(Alkahest.Shape.Blob, T.R, T.Reach, false, e));
                    _warm.Enqueue(AlkahestBodyView.SkinKey.Of(Alkahest.Shape.Sphere, T.R, T.Reach, false, e));
                    _warm.Enqueue(AlkahestBodyView.SkinKey.Of(Alkahest.Shape.Club, T.R, T.Reach, false, e));
                    _warm.Enqueue(AlkahestBodyView.SkinKey.Of(Alkahest.Shape.Club, T.R, T.Reach, true, e));
                }
            }
            while (_warm.Count > 0)
            {
                var k = _warm.Dequeue();
                if (AlkahestBodyView.Skins.Has(k)) continue;
                AlkahestBodyView.Skins.Get(k);
                break;
            }
        }

        void Need(int n)
        {
            while (_views.Count < n)
            {
                int i = _views.Count;
                _views.Add(AlkahestBodyView.Make(transform, "body" + i));
                var lg = new GameObject("light" + i);
                lg.transform.SetParent(transform, false);
                _glows.Add(Glow.Attach(lg, T.GlowRadius, Color.white, T.GlowIntensity, 0.05f));
            }
        }

        void LateUpdate()
        {
            if (_bursting) { StepBurst(); return; }
            if (_boss == null) return;
            Warm();
            var bodies = _boss.Bodies;
            Need(bodies.Count);
            float shrink = 1f - T.WearShrink * _boss.Wear;
            for (int i = 0; i < _views.Count; i++)
            {
                if (i >= bodies.Count) { _views[i].Hide(); _glows[i].Intensity = 0f; continue; }
                var b = bodies[i];
                var pose = PoseOf(b, _boss);
                float pop = 1f + 0.25f * Mathf.Sin(b.Morph * Mathf.PI);
                float sx = (1f + b.Sq) * pop, sy = (1f - b.Sq * 1.1f) / pop;
                if (b.Shape != Alkahest.Shape.Club) { sx *= shrink; sy *= shrink; }
                _views[i].Show(pose, b.At, b.Z, new Vector2(sx, sy));
                var g = _glows[i];
                g.transform.position = new Vector3(b.At.x, b.At.y + b.Z + b.R * 0.6f, 0f);
                g.Color = AlkahestPainter.Of(b.Show);
                g.Intensity = T.GlowIntensity * (b.St == Alkahest.St.Open ? 1f : 0.7f);
            }
        }

        static AlkahestPose PoseOf(Alkahest.Body b, Alkahest boss)
        {
            bool open = b.St == Alkahest.St.Open || b.St == Alkahest.St.Flourish;
            var pose = new AlkahestPose
            {
                Shape = b.Shape, R = b.R, Reach = b.Reach, Time = Time.time + b.Seed % 100, Seed = b.Seed,
                Show = b.Show, From = b.From, InsideK = open ? 1f : 0.85f, Fill = 1f, Ripple = -1f,
                Flash = Mathf.Clamp01(b.Flash / 0.12f) * 0.6f + Mathf.Clamp01(b.FlipFlash / 0.3f) * 0.5f,
            };
            if (b.St == Alkahest.St.Flourish && !b.Waiting)
            {
                // DRAIN AND FILL (the user's pick): the old element drains out of the bottom, the shown one rises
                float len = T.Flourish[boss.BandNow] + (b.Feint ? T.FeintFlip : 0f);
                pose.Fill = b.Feint && b.Show == b.El ? 1f : Mathf.Clamp01(b.T / (b.Feint ? T.FeintFlip : len));
            }
            if (b.Absorb > 0f)
            {
                pose.Ripple = 1f - b.Absorb / 0.45f;
                var d = b.AbsorbFrom - b.At; d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.down;
                pose.HitU = d.x * 0.95f; pose.HitV = 0.45f + d.y * 0.3f;
            }
            if (b.Shape == Alkahest.Shape.Club && b.Spiked && b.Locked) pose.SpikeGrow = Mathf.Clamp01(b.Morph * 1.2f);
            return pose;
        }

        // ------------------------------------------------------------------ moments the fight calls

        public void Landed(Alkahest.Body b) { if (_floor != null) _floor.Splash(b.At, b.Show); }
        public void Fed(Alkahest.Body b) { }
        public void Turned() { if (_floor != null) _floor.TurnPulse = 1f; }
        public void Divided(Alkahest.Body b) { Glow.Flash(b.At + Vector2.up, 4f, Color.white, 0.4f, 0.8f); }

        /// <summary>THE BURST: it is handed to the floor's root and outlives the boss.</summary>
        public void Burst(Alkahest boss)
        {
            _dead.Clear();
            foreach (var b in boss.Bodies) _dead.Add(new Dead { At = b.At, R = b.R, Reach = b.Reach, Shape = b.Z > 0.3f ? Alkahest.Shape.Sphere : Alkahest.Shape.Blob, El = b.El, Seed = b.Seed });
            for (int i = 0; i < _dead.Count; i++) { var d = _dead[i]; d.At.y = Mathf.Min(d.At.y, Arena.HalfExtents.y - 0.5f); _dead[i] = d; }
            _bursting = true; _deathT = 0f; _boss = null;
            if (GameBootstrap.FloorRoot != null) transform.SetParent(GameBootstrap.FloorRoot, true);
            if (_spikes != null) { Destroy(_spikes.gameObject); _spikes = null; }
            if (_floor != null) _floor.Dying(_dead.ConvertAll(d => (d.At, d.R, d.El)));
        }

        void StepBurst()
        {
            _deathT += Time.deltaTime;
            float crack = Mathf.Clamp01(_deathT / T.DeathCrack), q = Mathf.Clamp01((_deathT - T.DeathCrack) / 0.35f);
            for (int i = 0; i < _dead.Count && i < _views.Count; i++)
            {
                var d = _dead[i];
                if (q >= 1f) { _views[i].Hide(); _glows[i].Intensity = 0f; continue; }
                var pose = new AlkahestPose
                {
                    Shape = d.Shape, R = d.R, Reach = d.Reach, Time = Time.time, Seed = d.Seed, Show = d.El, From = d.El,
                    InsideK = 1f, Fill = 1f, Ripple = -1f, Crack = crack, Flash = q > 0f ? Mathf.Clamp01(1f - q * 3f) : 0f,
                };
                float shake = crack * 0.04f * Mathf.Sin(_deathT * 60f + i);
                float s = 1f - q;
                _views[i].Show(pose, d.At + new Vector2(shake, 0f), 0f, new Vector2(s * (1f + 0.5f * q), s * (1f - 0.4f * q)), force: q > 0f);
                _glows[i].Intensity = T.GlowIntensity * (1f - q);
                _glows[i].Color = AlkahestPainter.Of(d.El);
            }
            if (q > 0f && _floor != null) _floor.Spill(q);
        }
    }

    /// <summary>
    /// The Alkahest's floor at body density over the whole room, redrawn every frame: THE SQUARE (colour only, the
    /// user's pick - the quarter that can hurt it lit brighter), the puddles it leaves, the shadows of its bodies,
    /// the slam's disc in the one floor-tell language (two fills meeting two-thirds of the way as it lands; a
    /// wrong-quarter disc wider, the normal reach a faint ring inside it), and the square's turn warning - arrows
    /// sweeping round the middle. After death, only what it spilt.
    /// </summary>
    public sealed class AlkahestFloor : TexelPicture
    {
        static readonly Color32 Red = new(216, 69, 47, 255), Hot = new(255, 220, 180, 255), Black = new(0, 0, 0, 255), Bone = new(241, 230, 200, 255);
        const float B = TexelFx.Body;

        [SerializeField] Alkahest _boss;
        public float TurnPulse;
        readonly List<(Vector2 at, float r, ElementType el)> _spills = new();
        readonly List<(Vector2 at, ElementType el, float t)> _splashes = new();
        float _spill = -1f;

        public static AlkahestFloor Build(Transform look, Alkahest boss)
        {
            var go = new GameObject("alkahest.floor");
            go.transform.SetParent(look, false);
            go.transform.position = Vector3.zero;
            int hw = Mathf.CeilToInt(Arena.HalfExtents.x * B) + 4, hh = Mathf.CeilToInt(Arena.HalfExtents.y * B) + 4;
            var f = Attach<AlkahestFloor>(go.transform, "floor", Vector2.zero, hw, hh, hh, SortingOrders.GroundDanger, clip: true);
            f._boss = boss;
            return f;
        }

        public void Splash(Vector2 at, ElementType el) => _splashes.Add((at, el, 0f));
        public void Dying(List<(Vector2 at, float r, ElementType el)> bodies) { _spills.Clear(); _spills.AddRange(bodies); _boss = null; }
        public void Spill(float q) => _spill = q;

        static bool Pincer(float d, float p) => d <= 2f / 3f * p || d >= 1f - 1f / 3f * p;

        protected override bool Draw()
        {
            float dt = Time.deltaTime;
            TurnPulse = Mathf.Max(0f, TurnPulse - dt * 1.5f);
            for (int i = _splashes.Count - 1; i >= 0; i--) { var s = _splashes[i]; s.t += dt; if (s.t > 0.6f) _splashes.RemoveAt(i); else _splashes[i] = s; }

            if (_boss == null)
            {
                // what it spilt, and it stays
                if (_spill < 0f) return false;
                float k = Mathf.Clamp01(_spill);
                for (int i = 0; i < _spills.Count; i++)
                    Pool(_spills[i].at, _spills[i].r * (0.9f + 0.45f * k), _spills[i].el, 1f, 31 + i * 7, true);
                return true;
            }
            var b = _boss;
            Square(b);
            foreach (var p in b.Puddles)
            {
                float fade = Mathf.Clamp01((p.Life - p.T) / 1.2f) * Mathf.Clamp01(p.T / 0.15f);
                Pool(p.At, p.R, p.El, fade, p.Seed, false);
            }
            foreach (var s in _splashes) Ripple(s.at, s.el, s.t);
            foreach (var body in b.Bodies) Shadow(body);
            foreach (var t in b.Tells) Disc(t);
            if (b.Turning >= 0f) Arrows(b.Turning / T.TurnTell);
            return true;
        }

        // ---- the square ----

        void Square(Alkahest b)
        {
            var ext = Arena.HalfExtents;
            int hx = Mathf.RoundToInt(ext.x * B), hy = Mathf.RoundToInt(ext.y * B);
            ElementType? right = null;
            if (b.Bodies.Count == 1)
            {
                var first = b.Bodies[0];
                right = Alkahest.Opp(first.St == Alkahest.St.Open ? first.El : first.Show);
            }
            float pulse = 0.5f + 0.5f * Mathf.Sin(Age * 4f);
            for (int q = 0; q < 4; q++)
            {
                var el = b.Zones[q];
                var c = AlkahestPainter.Of(el);
                bool lit = right.HasValue && right.Value == el;
                int x0 = q == 0 || q == 3 ? -hx : 0, x1 = q == 0 || q == 3 ? 0 : hx;
                int y0 = q <= 1 ? 0 : -hy, y1 = q <= 1 ? hy : 0;
                float fill = (lit ? 0.16f + 0.05f * pulse : 0.09f) + TurnPulse * 0.1f;
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        int e = Mathf.Min(Mathf.Min(x - x0, x1 - 1 - x), Mathf.Min(y - y0, y1 - 1 - y));
                        float a = e < 3 ? (lit ? 0.55f : 0.3f) : e < 10 ? fill + 0.08f * (1f - e / 10f) : fill;
                        Over(x, y, c, a);
                    }
            }
        }

        // ---- the puddles ----

        void Pool(Vector2 at, float r, ElementType el, float alpha, int seed, bool stays)
        {
            if (alpha <= 0f) return;
            var c = AlkahestPainter.Of(el);
            var rim = (Color32)Color.Lerp(c, Color.white, 0.35f);
            float rx = r * B, ry = r / 1.3f * B;
            int cx = Mathf.RoundToInt(at.x * B), cy = Mathf.RoundToInt(at.y * B);
            for (int dy = -Mathf.CeilToInt(ry * 1.25f); dy <= ry * 1.25f; dy++)
                for (int dx = -Mathf.CeilToInt(rx * 1.25f); dx <= rx * 1.25f; dx++)
                {
                    float ang = Mathf.Atan2(dy / ry, dx / rx);
                    float n = 1f + 0.08f * Mathf.Sin(ang * 3f + seed) + 0.06f * Mathf.Sin(ang * 7f + seed * 2) + 0.04f * Mathf.Sin(ang * 11f + seed * 3);
                    float d = Mathf.Sqrt(dx * dx / (rx * rx) + dy * dy / (ry * ry)) / n;
                    if (d > 1f) continue;
                    bool edge = d > 0.86f;
                    Over(cx + dx, cy + dy, edge ? rim : c, alpha * (edge ? 0.75f : stays ? 0.5f : 0.42f));
                }
        }

        void Ripple(Vector2 at, ElementType el, float t)
        {
            var c = AlkahestPainter.Of(el);
            float r = (1.4f + t * 7f) * B, a = 0.6f * (1f - t / 0.6f);
            int cx = Mathf.RoundToInt(at.x * B), cy = Mathf.RoundToInt(at.y * B);
            for (float q = 0f; q < Mathf.PI * 2f; q += 1f / r)
                Over(cx + Mathf.RoundToInt(Mathf.Cos(q) * r), cy + Mathf.RoundToInt(Mathf.Sin(q) * r * 0.55f), c, a);
        }

        void Shadow(Alkahest.Body body)
        {
            float k = Mathf.Clamp(1f - body.Z / 5f, 0.4f, 1f);
            float half = body.Shape == Alkahest.Shape.Club ? body.Reach : body.R;
            float rx = half * B * (0.75f + 0.25f * k), ry = rx * 0.4f;
            // set a little below its base, so the clear bottom of the gel doesn't show it as a dark band
            int cx = Mathf.RoundToInt(body.At.x * B), cy = Mathf.RoundToInt(body.At.y * B - ry * 0.55f);
            for (int dy = -Mathf.CeilToInt(ry); dy <= ry; dy++)
            {
                int w = Mathf.RoundToInt(rx * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy / (ry * ry))));
                for (int dx = -w; dx < w; dx++) Over(cx + dx, cy + dy, Black, 0.35f * k);
            }
        }

        // ---- the slam's disc ----

        void Disc(Alkahest.Tell t)
        {
            float flash = Mathf.Clamp01(t.Flash / 0.22f);
            int cx = Mathf.RoundToInt(t.At.x * B), cy = Mathf.RoundToInt(t.At.y * B);
            float R = t.Radius * B;
            int e = Mathf.CeilToInt(R);
            for (int dy = -e; dy <= e; dy++)
                for (int dx = -e; dx <= e; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / R;
                    if (d > 1f) continue;
                    if (t.Done) Over(cx + dx, cy + dy, Hot, 0.5f * flash);
                    else if (Pincer(d, t.P)) Over(cx + dx, cy + dy, Red, 0.32f);
                }
            if (t.Done) return;
            for (float a = 0f, k = 0; a < Mathf.PI * 2f; a += 0.9f / R, k++)
                if (k % 3 != 0) Over(cx + Mathf.RoundToInt(Mathf.Cos(a) * R), cy + Mathf.RoundToInt(Mathf.Sin(a) * R), Red, 0.95f);
            if (t.Wide)
            {
                float r0 = t.Normal * B;
                for (float a = 0f, k = 0; a < Mathf.PI * 2f; a += 0.9f / r0, k++)
                    if (k % 4 == 0) Over(cx + Mathf.RoundToInt(Mathf.Cos(a) * r0), cy + Mathf.RoundToInt(Mathf.Sin(a) * r0), Red, 0.6f);
            }
        }

        // ---- the square about to turn: arrows round the middle, sweeping the way it will go ----

        void Arrows(float p)
        {
            float r = 2.9f * B, a = 0.5f + 0.4f * Mathf.Sin(p * 20f);
            for (int k = 0; k < 4; k++)
            {
                float a0 = k * Mathf.PI / 2f + p * Mathf.PI / 2f;
                for (int s = 0; s < 44; s++)
                {
                    float q = a0 + s * 0.015f;
                    Dot(Mathf.Cos(q) * r, Mathf.Sin(q) * r, a);
                }
                float h = a0 + 0.66f;
                for (int i = 0; i < 8; i++)
                {
                    Dot(Mathf.Cos(h) * (r - i) - Mathf.Sin(h) * i, Mathf.Sin(h) * (r - i) + Mathf.Cos(h) * i, a);
                    Dot(Mathf.Cos(h) * (r + i) - Mathf.Sin(h) * i, Mathf.Sin(h) * (r + i) + Mathf.Cos(h) * i, a);
                }
            }
        }

        void Dot(float x, float y, float a)
        {
            int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y);
            Over(ix, iy, Bone, a); Over(ix + 1, iy, Bone, a); Over(ix, iy + 1, Bone, a); Over(ix + 1, iy + 1, Bone, a);
        }
    }

    /// <summary>
    /// The spikes and the shards in the air, at body density over the room: a tapered shaft in its element, the
    /// tip bone-white, an outline, a small shadow on the floor under it. A spike about to SPLINTER cracks white and
    /// a faint dotted line points at the player (the user's notes). None can be parried, so each wears the violet
    /// mark (Combat.UnparryableMark).
    /// </summary>
    public sealed class AlkahestSpikes : TexelPicture
    {
        const float B = TexelFx.Body;
        static readonly Color32 Tip = new(243, 239, 230, 255), K = new(10, 9, 14, 255), Aim = new(243, 239, 230, 255);
        [SerializeField] Alkahest _boss;
        [System.NonSerialized] UnparryableMark.Layer _marks;
        readonly List<Vector2Int> _cells = new();
        readonly List<(int x, int y, Color32 c)> _pix = new();

        public static AlkahestSpikes Build(Transform look, Alkahest boss)
        {
            var go = new GameObject("alkahest.spikes");
            go.transform.SetParent(look, false);
            go.transform.position = Vector3.zero;
            int hw = Mathf.CeilToInt(Arena.HalfExtents.x * B) + 30, hh = Mathf.CeilToInt(Arena.HalfExtents.y * B) + 30;
            var s = Attach<AlkahestSpikes>(go.transform, "spikes", Vector2.zero, hw, hh, hh, TexelFx.Air);
            s._boss = boss;
            return s;
        }

        protected override bool Draw()
        {
            _marks ??= new UnparryableMark.Layer(transform);
            _marks.Begin();
            if (_boss == null || _boss.Spikes.Count == 0) { _marks.End(); return false; }
            var player = _boss.PlayerAt + Vector2.up * 0.4f;
            var corner0 = (Vector2)transform.position;
            foreach (var k in _boss.Spikes)
            {
                if (k.Hit) continue;
                var dir = k.V.sqrMagnitude > 1e-4f ? k.V.normalized : Vector2.right;
                var side = new Vector2(-dir.y, dir.x);
                float len = (k.Shard ? 0.6f : 1.25f) * B, half = (k.Shard ? 0.13f : 0.26f) * B;
                bool cracking = k.Splinters && k.T >= k.SplitAt - T.SplinterTell;
                var c = AlkahestPainter.Of(k.El);
                var dk = AlkahestPainter.DarkOf(k.El);
                var at = k.At + Vector2.up * 0.5f;
                int ox = Mathf.RoundToInt(at.x * B), oy = Mathf.RoundToInt(at.y * B);

                // its shadow on the floor
                int sx = Mathf.RoundToInt(k.At.x * B), sy = Mathf.RoundToInt(k.At.y * B);
                for (int i = -3; i <= 3; i++) Over(sx + i, sy, K, 0.25f);

                if (cracking)
                {
                    var to = (player - at) * B;
                    int n = Mathf.Max(1, Mathf.RoundToInt(to.magnitude / 3f));
                    for (int i = 0; i < n; i += 2) Over(ox + Mathf.RoundToInt(to.x * i / n), oy + Mathf.RoundToInt(to.y * i / n), Aim, 0.45f);
                }
                _pix.Clear();
                for (float along = 0f; along <= len; along += 0.7f)
                {
                    float w = half * (1f - along / len);   // the point leads
                    for (float across = -w; across <= w; across += 0.7f)
                    {
                        var p = dir * (along - len * 0.6f) + side * across;
                        int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
                        Color32 col = along > len - 4f ? Tip : across > 0f ? (Color32)Color.Lerp(c, Color.white, 0.3f) : (Color32)dk;
                        if (cracking && (Mathf.RoundToInt(along) % 4 == 1)) col = Tip;
                        _pix.Add((x, y, col));
                    }
                }
                _cells.Clear();
                foreach (var p in _pix) foreach (var nb in N4) Over(ox + p.x + nb.x, oy + p.y + nb.y, K, 0.8f);
                foreach (var p in _pix) { Put(ox + p.x, oy + p.y, p.c); _cells.Add(new Vector2Int(p.x, p.y)); }
                var corner = corner0 + new Vector2((Cx + ox) / Ppu, (Cy + oy) / Ppu);
                _marks.Mark(_cells, corner, Ppu, true, k.Seed, Sr.sortingLayerID, Sr.sortingOrder + 1);
            }
            _marks.End();
            return true;
        }

        static readonly Vector2Int[] N4 = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };
    }
}
