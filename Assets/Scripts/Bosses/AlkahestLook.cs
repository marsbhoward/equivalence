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
        struct Dead { public Vector2 At; public float R, Reach, Thin; public Alkahest.Shape Shape; public ElementType El; public int Seed; }
        struct Shard { public SpriteRenderer Sr; public Vector2 At, V; public float Z, Vz, Spin, Rot; }
        readonly List<Shard> _shards = new();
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

        // the skins it will need, painted a few rows a frame while it waits (one needed before then is finished on the spot)
        readonly List<AlkahestBodyView.SkinKey> _warm = new();
        int _warmAt;

        void Warm()
        {
            if (_warm.Count == 0)
            {
                var shapes = new[] { Alkahest.Shape.Blob, Alkahest.Shape.Sphere, Alkahest.Shape.Club };
                foreach (var s in shapes)
                    foreach (ElementType e in System.Enum.GetValues(typeof(ElementType)))
                        _warm.Add(AlkahestBodyView.SkinKey.Of(s, T.R, T.Reach, false, e));
                if (_boss.BandNow >= 1)
                    foreach (ElementType e in System.Enum.GetValues(typeof(ElementType)))
                        _warm.Add(AlkahestBodyView.SkinKey.Of(Alkahest.Shape.Club, T.R, T.Reach, true, e));
                if (_boss.BandNow >= T.SplitFromBand)
                    foreach (var s in shapes)
                        foreach (ElementType e in System.Enum.GetValues(typeof(ElementType)))
                            _warm.Add(AlkahestBodyView.SkinKey.Of(s, T.RSplit, T.Reach, false, e));
            }
            // what the first body shows now, and next, goes first
            if (_boss.Bodies.Count > 0)
            {
                var b = _boss.Bodies[0];
                var now = AlkahestBodyView.SkinKey.Of(b.Shape, b.R, b.Reach, false, b.Show);
                if (!AlkahestBodyView.Skins.Ready(now)) { AlkahestBodyView.Skins.Warm(now, T.WarmMs); return; }
            }
            while (_warmAt < _warm.Count)
            {
                if (AlkahestBodyView.Skins.Warm(_warm[_warmAt], T.WarmMs)) { _warmAt++; continue; }
                return;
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

        /// <summary>
        /// The pose from the fight (redesign rounds 2-4): the matter WORKED as it attacks - building through the gather
        /// and the float, whole at the lock, held between the slams of a set - and let go at the last landing, where it
        /// falls into the state its opposite forces for the window. The flourish TRANSMUTES the old element into the new;
        /// a false flourish turns partway toward the false one and cracks white. Wrong-quarter blows FEED it from the
        /// side they came from; wear THINS the matter.
        /// </summary>
        static AlkahestPose PoseOf(Alkahest.Body b, Alkahest boss)
        {
            int B = boss.BandNow;
            var pose = new AlkahestPose
            {
                Shape = b.Shape, R = b.R, Reach = b.Reach, Time = Time.time + b.Seed % 100, Seed = b.Seed,
                Show = b.Show, From = b.From, HitX = -1f,
                Thin = Mathf.Clamp(1f - T.WearThin * boss.Wear, T.MinThin, 1f),
                Flash = Mathf.Clamp01(b.Flash / 0.12f) * 0.6f + Mathf.Clamp01(b.FlipFlash / 0.3f) * 0.5f,
            };
            bool midSet = b.SlamsLeft < T.Slams[B];
            switch (b.St)
            {
                case Alkahest.St.Gather:
                    pose.Atk = midSet ? 1f : T.AtkAtGather * Mathf.Clamp01(b.T / T.Gather);
                    break;
                case Alkahest.St.Float:
                {
                    float until = Mathf.Max(0.01f, T.Float[B] - T.Lock);
                    pose.Atk = midSet || b.Locked ? 1f : T.AtkAtGather + (1f - T.AtkAtGather) * Mathf.Clamp01(b.T / until);
                    break;
                }
                case Alkahest.St.Drop: pose.Atk = 1f; break;
                case Alkahest.St.Splat:
                    if (b.SlamsLeft > 1) pose.Atk = 1f;
                    else { float o = Mathf.Clamp01(b.T / T.OpenIn); pose.Open = o; pose.Atk = 1f - o; }
                    break;
                case Alkahest.St.Open: pose.Open = 1f; break;
                case Alkahest.St.Flourish:
                    if (b.Waiting) break;
                    pose.Trans = true;
                    if (b.Feint && b.Show != b.El)
                    {
                        float p = Mathf.Clamp01(b.T / T.FeintFlip);
                        pose.TransK = p * T.FeintTurn; pose.Crack = T.FeintCrack * Mathf.Clamp01((p - 0.6f) / 0.4f);
                    }
                    else if (b.Feint)
                    {
                        pose.TransK = Mathf.Clamp01((b.T - T.FeintFlip) / T.Flourish[B]);
                        pose.Crack = T.FeintCrack * Mathf.Clamp01(b.FlipFlash / 0.3f);
                    }
                    else pose.TransK = Mathf.Clamp01(b.T / T.Flourish[B]);
                    break;
            }
            if (b.Absorb > 0f)
            {
                pose.Feed = Mathf.Clamp01(b.Absorb / T.FeedShow);
                var d = b.AbsorbFrom - b.At;
                pose.HitX = d.sqrMagnitude > 1e-4f ? Mathf.Clamp(d.normalized.x * 1.4f, -1f, 1f) : -1f;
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
            float thin = Mathf.Clamp(1f - T.WearThin * boss.Wear, T.MinThin, 1f);
            foreach (var b in boss.Bodies) _dead.Add(new Dead { At = b.At, R = b.R, Reach = b.Reach, Thin = thin, Shape = b.Z > 0.3f ? Alkahest.Shape.Sphere : Alkahest.Shape.Blob, El = b.El, Seed = b.Seed });
            for (int i = 0; i < _dead.Count; i++) { var d = _dead[i]; d.At.y = Mathf.Min(d.At.y, Arena.HalfExtents.y - 0.5f); _dead[i] = d; }
            _bursting = true; _deathT = 0f; _boss = null;
            if (GameBootstrap.FloorRoot != null) transform.SetParent(GameBootstrap.FloorRoot, true);
            if (_spikes != null) { Destroy(_spikes.gameObject); _spikes = null; }
            if (_floor != null) _floor.Dying(_dead.ConvertAll(d => (d.At, d.R, d.El)));
        }

        /// <summary>
        /// THE DEATH (the user's picks): it DISSOLVES ITSELF - the matter fading into the gel, its colour bleeding through
        /// it until the body is clear - then the clear skin cracks white, bursts into curved shards with a splash, and the
        /// spill stays on the floor as a clear pool.
        /// </summary>
        void StepBurst()
        {
            _deathT += Time.deltaTime;
            float dis = Mathf.Clamp01(_deathT / T.DeathDissolve), ct = _deathT - T.DeathDissolve;
            float crack = Mathf.Clamp01(ct / T.DeathCrack), q = Mathf.Clamp01((ct - T.DeathCrack) / 0.35f);
            if (q > 0f && _shards.Count == 0) Shatter();
            for (int i = 0; i < _dead.Count && i < _views.Count; i++)
            {
                var d = _dead[i];
                if (q >= 1f) { _views[i].Hide(); _glows[i].Intensity = 0f; continue; }
                var pose = new AlkahestPose
                {
                    Shape = d.Shape, R = d.R, Reach = d.Reach, Time = Time.time, Seed = d.Seed, Show = d.El, From = d.El, HitX = -1f, Thin = d.Thin,
                    Dis = dis, Bleed = dis * (1f - Mathf.Max(0f, dis - 0.6f) * 1.5f), Crack = crack, Flash = q > 0f ? Mathf.Clamp01(1f - q * 3f) : 0f,
                };
                float shake = crack * 0.04f * Mathf.Sin(_deathT * 60f + i);
                float s = 1f - q;
                _views[i].Show(pose, d.At + new Vector2(shake, 0f), 0f, new Vector2(s * (1f + 0.5f * q), s * (1f - 0.4f * q)));
                _glows[i].Intensity = T.GlowIntensity * (1f - q) * (1f - 0.6f * dis);
                _glows[i].Color = AlkahestPainter.Of(d.El);
            }
            StepShards();
            if (q > 0f && _floor != null) _floor.Spill(q);
        }

        static readonly Dictionary<ElementType, Sprite> _sliver = new();

        static Sprite SliverOf(ElementType el)
        {
            if (_sliver.TryGetValue(el, out var sp) && sp != null) return sp;
            var cv = new AlkahestCanvas(); float len = 0.45f; int n = Mathf.CeilToInt(len * AlkahestPainter.U) * 2 + 8;
            cv.Size(n, n, n / 2, n / 2);
            AlkahestPainter.Sliver(cv, AlkahestPainter.U, len, el);
            var tex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(cv.Px); tex.Apply(false, true);
            sp = Sprite.Create(tex, new Rect(0, 0, cv.W, cv.H), new Vector2(0.5f, 0.5f), AlkahestPainter.U, 0, SpriteMeshType.FullRect);
            _sliver[el] = sp; return sp;
        }

        void Shatter()
        {
            for (int i = 0; i < _dead.Count; i++)
            {
                var d = _dead[i];
                for (int k = 0; k < T.BurstShards; k++)
                {
                    float a = Mathf.PI * (k + 0.5f) / T.BurstShards, h = Hash(k, d.Seed), sp = T.BurstSpeed * (0.7f + 0.6f * h);
                    var go = new GameObject("shard"); go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = SliverOf(d.El); sr.sortingOrder = SortingOrders.DepthBase - 1;
                    _shards.Add(new Shard
                    {
                        Sr = sr, At = d.At + new Vector2(Mathf.Cos(a) * d.R * 1.05f, 0f), Z = 0.3f + Mathf.Sin(a) * d.R * 1.1f,
                        V = new Vector2(Mathf.Cos(a) * sp, -0.4f * sp * Hash(k + 7, d.Seed)), Vz = Mathf.Sin(a) * sp * 0.8f + 1.5f,
                        Rot = a * Mathf.Rad2Deg - 90f, Spin = (h - 0.5f) * 720f,
                    });
                }
            }
        }

        void StepShards()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _shards.Count; i++)
            {
                var s = _shards[i]; if (s.Sr == null) continue;
                s.At += s.V * dt; s.Vz -= 14f * dt; s.Z = Mathf.Max(0f, s.Z + s.Vz * dt); s.Rot += s.Spin * dt;
                if (s.Z <= 0f) { s.V *= 0.5f; s.Spin *= 0.5f; }
                float life = _deathT - T.DeathDissolve - T.DeathCrack;
                s.Sr.transform.SetPositionAndRotation(new Vector3(s.At.x, s.At.y + s.Z, 0f), Quaternion.Euler(0f, 0f, s.Rot));
                s.Sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - (life - T.BurstLife * 0.6f) / (T.BurstLife * 0.4f)));
                if (life > T.BurstLife) { Destroy(s.Sr.gameObject); s.Sr = null; }
                _shards[i] = s;
            }
        }

        static float Hash(int k, int seed) { unchecked { uint h = (uint)(k * 374761393 + seed * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / 4294967296f; } }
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
            Spikes(b);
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
                    if (stays)
                    {
                        // the dissolved gel: clear, a faint tint, a dark lip and a glint
                        var clear = (Color32)Color.Lerp(new Color(0.925f, 0.91f, 0.957f), c, 0.12f);
                        bool lip = d > 0.93f, glint = dy > 0 && dy < ry * 0.35f && dx < 0 && dx > -rx * 0.55f && Mathf.Abs(dy - ry * 0.18f + dx * 0.05f) < 1f;
                        Over(cx + dx, cy + dy, lip ? (Color32)AlkahestPainter.DarkOf(el) : glint ? (Color32)Color.white : clear, alpha * (lip ? 0.7f : glint ? 0.6f : 0.3f));
                        continue;
                    }
                    Over(cx + dx, cy + dy, edge ? rim : c, alpha * (edge ? 0.75f : 0.42f));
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
            // the light its gel focuses on the floor, low right, in its element (the redraw)
            var lit = (Color32)Color.Lerp(AlkahestPainter.Of(body.Show), Color.white, 0.25f);
            float lx = (0.55f + 0.1f * (1f - k)) * half * B, lrx = 0.55f * half * B * (0.8f + 0.2f * k), lry = lrx * 0.24f;
            int lcx = Mathf.RoundToInt(body.At.x * B + lx), lcy = Mathf.RoundToInt(body.At.y * B - 0.3f * half * B * k);
            for (int dy = -Mathf.CeilToInt(lry); dy <= lry; dy++)
                for (int dx = -Mathf.CeilToInt(lrx); dx <= lrx; dx++)
                {
                    float qq = Mathf.Sqrt(dx * dx / (lrx * lrx) + dy * dy / (lry * lry)); if (qq > 1f) continue;
                    Over(lcx + dx, lcy + dy, lit, 0.32f * k * (1f - qq * qq));
                }
        }

        // ---- the spikes in the air: their shadows, and a splintering one's dotted line at the player ----

        void Spikes(Alkahest b)
        {
            var player = b.PlayerAt;
            foreach (var k in b.Spikes)
            {
                if (k.Hit) continue;
                int sx = Mathf.RoundToInt(k.At.x * B), sy = Mathf.RoundToInt(k.At.y * B);
                for (int i = -3; i <= 3; i++) Over(sx + i, sy, Black, 0.25f);
                if (!(k.Splinters && k.T >= k.SplitAt - T.SplinterTell)) continue;
                var to = (player - k.At) * B;
                int n = Mathf.Max(1, Mathf.RoundToInt(to.magnitude / 3f));
                for (int i = 0; i < n; i += 2) Over(sx + Mathf.RoundToInt(to.x * i / n), sy + Mathf.RoundToInt(to.y * i / n), Bone, 0.45f);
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
    /// The spikes and the shards in the air, at the body's density: SPIKES OF THE WORKED MATTER (the user's pick) -
    /// icicles, stone shards, dust-glass needles, molten glass with a flame on its tip - each a sprite painted once
    /// per element and kind (<see cref="AlkahestPainter.Cone"/>) and turned along its flight. One about to SPLINTER
    /// cracks white (its dotted line at the player is the floor's). None can be parried, so each wears the violet mark.
    /// </summary>
    public sealed class AlkahestSpikes : MonoBehaviour
    {
        [SerializeField] Alkahest _boss;
        readonly List<SpriteRenderer> _pool = new();
        static readonly Dictionary<int, Sprite> _sprites = new();

        public static AlkahestSpikes Build(Transform look, Alkahest boss)
        {
            var go = new GameObject("alkahest.spikes");
            go.transform.SetParent(look, false);
            var s = go.AddComponent<AlkahestSpikes>();
            s._boss = boss;
            return s;
        }

        /// <summary>A spike's picture, pointing along +x, its pivot where the old picture centred it (60% along).</summary>
        static Sprite SpriteOf(ElementType el, bool shard, bool crack)
        {
            int key = (int)el * 4 + (shard ? 2 : 0) + (crack ? 1 : 0);
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            float U = AlkahestPainter.U, len = shard ? 0.5f : 1.45f;
            int w = Mathf.CeilToInt((len + 0.5f) * U) + 8, h = Mathf.CeilToInt(0.9f * U) + 8;
            var cv = new AlkahestCanvas(); cv.Size(w, h, 4, h / 2);
            AlkahestPainter.Cone(cv, U, 0f, 0f, 1f, 0f, el, 7 + key, 0f, crack, shard);
            var tex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(cv.Px); tex.Apply(false, false);   // readable: the mark traces it
            float pl = (shard ? 0.5f : 1.28f) * 0.6f * U;
            sp = Sprite.Create(tex, new Rect(0, 0, cv.W, cv.H), new Vector2((cv.BaseX + pl) / cv.W, (cv.BaseY + 0.5f) / cv.H), U, 0, SpriteMeshType.FullRect);
            _sprites[key] = sp; return sp;
        }

        void LateUpdate()
        {
            int used = 0;
            if (_boss != null)
                foreach (var k in _boss.Spikes)
                {
                    if (k.Hit) continue;
                    if (used >= _pool.Count)
                    {
                        var go = new GameObject("spike"); go.transform.SetParent(transform, false);
                        var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = TexelFx.Air;
                        UnparryableMark.On(r, null);
                        _pool.Add(r);
                    }
                    var sr = _pool[used++];
                    bool cracking = k.Splinters && k.T >= k.SplitAt - T.SplinterTell;
                    sr.sprite = SpriteOf(k.El, k.Shard, cracking && !k.Shard);
                    var dir = k.V.sqrMagnitude > 1e-4f ? k.V.normalized : Vector2.right;
                    var at = k.At + Vector2.up * 0.5f;
                    sr.transform.SetPositionAndRotation(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg));
                    sr.enabled = true;
                }
            for (int i = used; i < _pool.Count; i++) _pool[i].enabled = false;
        }
    }
}
