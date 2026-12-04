using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Audio;
using T = Convergence.Core.Tuning.Alkahest;

namespace Convergence.Bosses
{
    /// <summary>
    /// THE ALKAHEST (the user's "Jelly", 2026-11-30; fight mock 10 and look 3 approved 2026-12-03 - BOSSES.md
    /// "The Alkahest", the rounds in BOSSES-PLANNED.md). The universal solvent: a body of one element, its inside
    /// that element (rocks, half-full water, flame and smoke, gusts with leaves), in a clear gel skin. Every number
    /// is in <see cref="Tuning.Alkahest"/>.
    ///
    ///     THE SQUARE   the floor's quarters are the four elements, opposites corner to corner. It is hurt only by a
    ///                  blow from the quarter of its OPPOSITE; from any other a blow FEEDS it (heals). A melee blow
    ///                  counts where the player stands, a thrown one where it lands on the body (the user's pick)
    ///     THE CYCLE    as a window closes the square turns a quarter and it FLOURISHES its next element at once
    ///                  (the user's fix: it used to change on landing, which left the player guessing), gathers into
    ///                  a sphere and CHASES the player showing that element, locks as a bludgeon as wide as its reach
    ///                  (the red disc), and slams - one, two or three times by band - then lies OPEN for the window
    ///     WRONG        locked on a player in a wrong quarter, the slam is wider and harder (by band)
    ///     THE LADDER   band 1 spiked slams (a ring of 8); 2 two slams, puddles last longer as it wears; 3 the square
    ///                  turns once mid-window (1.5 s warning), the false flourish; 4 three slams, the spikes SPLINTER
    ///                  toward the player in turn, and at half health it SPLITS into two bodies of opposite elements
    ///     DEATH        the skin cracks white, bursts, and what was inside spills over the floor and stays
    ///
    /// The bodies are <see cref="AlkahestPart"/>s, each its own Health feeding this one (the bar). Driven from ONE
    /// coroutine that checks its token; the state is the mock's, frame by frame.
    /// </summary>
    public class Alkahest : Boss
    {
        public enum St { Flourish, Gather, Float, Drop, Splat, Open }
        public enum Shape { Blob, Sphere, Club }

        [Serializable] public class Body
        {
            public Vector2 At, Target;
            public float Z, T, Sq, R, Morph = 1f, Flash, Absorb, FlipFlash, WinStart, Dealt, Reach;
            public ElementType El, Show, From;
            public St St;
            public Shape Shape;
            public int SlamsLeft, Tell = -1, Seed;
            public bool Locked, Turned, Spiked, Feint, Wide, Waiting;
            public Vector2 AbsorbFrom;
        }

        [Serializable] public class Tell { public Vector2 At; public float Radius, Normal, P, Flash; public bool Done, Wide; }
        [Serializable] public class Spike { public Vector2 At, V; public float T, SplitAt; public ElementType El; public bool Hit, Splinters, Shard; public int Seed; }
        [Serializable] public class Puddle { public Vector2 At; public float R, T, Life, Tick; public ElementType El; public int Seed; }

        public override string DisplayName => "THE ALKAHEST";
        public override string PhaseLabel
        {
            get
            {
                if (_bodies.Count == 0) return "";
                var b = _bodies[0];
                if (_turning >= 0f) return "THE SQUARE TURNS";
                return b.St == St.Open ? $"FROM {Name(Opp(b.El))}" : $"{Name(b.Show)} · FROM {Name(Opp(b.Show))}";
            }
        }
        public override bool HoldsCamera => true;
        public override bool ReadsShut { get { foreach (var b in _bodies) if (b.St == St.Open) return false; return true; } }

        // what the pictures read
        public IReadOnlyList<Body> Bodies => _bodies;
        public IReadOnlyList<Tell> Tells => _tells;
        public IReadOnlyList<Spike> Spikes => _spikes;
        public IReadOnlyList<Puddle> Puddles => _puddles;
        public ElementType[] Zones => _zones;
        public float Turning => _turning;
        public float Wear => Health != null && Health.Max > 0f ? 1f - Health.Current / Health.Max : 0f;
        public bool Split => _split;
        public bool Dying => _dying;
        public int BandNow => B;
        public Vector2 PlayerAt => PlayerFeet;

        [SerializeField] List<Body> _bodies = new();
        [SerializeField] List<Tell> _tells = new();
        [SerializeField] List<Spike> _spikes = new();
        [SerializeField] List<Puddle> _puddles = new();
        /// <summary>The quarters NW, NE, SE, SW. Fire across from Water, Air across from Earth.</summary>
        [SerializeField] ElementType[] _zones = { ElementType.Fire, ElementType.Air, ElementType.Water, ElementType.Earth };
        [SerializeField] float _turning = -1f, _pause;
        [SerializeField] int _seed, _rolls;
        [SerializeField] bool _split, _dying, _started;
        [SerializeField] AlkahestPart[] _parts = new AlkahestPart[2];
        [SerializeField] Transform _room;
        [SerializeField] AlkahestLook _look;
        System.Random _rng;

        int B => Mathf.Clamp(Band, 0, T.TopBand);
        Health PlayerHp => Target != null ? Target.GetComponent<Health>() : null;
        Vector2 PlayerFeet => Target != null ? ReleaseCanvas.Feet(Target) : new Vector2(0f, -99f);

        float Roll() { _rng ??= new System.Random(unchecked(_seed * 7919 + _rolls * 31)); _rolls++; return (float)_rng.NextDouble(); }

        public static ElementType Opp(ElementType e) => e switch
        {
            ElementType.Fire => ElementType.Water, ElementType.Water => ElementType.Fire,
            ElementType.Air => ElementType.Earth, _ => ElementType.Air,
        };
        static string Name(ElementType e) => e.ToString().ToUpperInvariant();

        public static int QuarterOf(Vector2 p) => p.y >= 0f ? (p.x < 0f ? 0 : 1) : (p.x >= 0f ? 2 : 3);
        public ElementType ZoneAt(Vector2 p) => _zones[QuarterOf(p)];

        // ------------------------------------------------------------------ spawn

        public static Alkahest Spawn(Vector2 at, Transform target, Transform parent, int floor)
        {
            var b = CreateBody<Alkahest>("boss.alkahest", Vector2.zero, target, parent, floor, 0.5f, T.Hp);
            b._seed = NextSeed;
            if (b.BodyCollider != null) b.BodyCollider.enabled = false;   // struck through its bodies, never here
            b.Health.Immune = false;                                      // the bar: hits come through the parts

            var room = new GameObject("alkahest.room");
            room.transform.SetParent(parent, false);
            b._room = room.transform;

            var first = new Body { At = new Vector2(0f, 1.5f), El = ElementType.Earth, Show = ElementType.Earth, From = ElementType.Earth, Waiting = true, R = T.R, Reach = T.Reach, Seed = b._seed & 0xffff };
            b._bodies.Add(first);
            for (int i = 0; i < 2; i++)
            {
                b._parts[i] = AlkahestPart.Make(b, i, b.transform);
                b._parts[i].Body.enabled = i == 0;
            }
            b._look = AlkahestLook.Build(b, b._room);
            b.StartCoroutine(b.Fight());
            return b;
        }

        public override void Cease()
        {
            base.Cease();
            if (_look != null) _look.Cease();
            if (_room != null) Destroy(_room.gameObject);
            _room = null;
        }

        /// <summary>It bursts: the look is handed to the floor (it outlives this body, destroyed this frame).</summary>
        public override void DeathPicture()
        {
            _dying = true;
            if (_look != null) { _look.Burst(this); _look = null; }
        }

        void Update()
        {
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) _parts[i].Hook();
        }

        // ------------------------------------------------------------------ the fight

        IEnumerator Fight()
        {
            int token = ++Token;
            yield return null;
            while (true)
            {
                if (token != Token) yield break;
                Step(Mathf.Min(Time.deltaTime, 0.05f));
                yield return null;
            }
        }

        void Step(float dt)
        {
            if (!_started && _pause < T.StartPause) { _pause += dt; PlaceParts(); return; }
            if (!_started)
            {
                // read on the first frame, not at spawn: a fight resumed part-way has its bar restored AFTER Spawn
                _started = true;
                _bodies[0].Waiting = false;
                BeginFlourish(_bodies[0]);
                if (B >= T.SplitFromBand && Health.Current <= Health.Max * T.SplitAt) DoSplit(_bodies[0]);
            }
            var player = PlayerFeet;
            for (int i = 0; i < _bodies.Count; i++) StepBody(_bodies[i], i, dt, player);

            if (_turning >= 0f)
            {
                _turning += dt;
                if (_turning >= T.TurnTell) { _turning = -1f; TurnSquare(); }
            }
            StepSpikes(dt, player);
            StepPuddles(dt, player);
            for (int i = _tells.Count - 1; i >= 0; i--)
            {
                var t = _tells[i];
                if (!t.Done) continue;
                t.Flash -= dt;
                if (t.Flash <= 0f) { _tells.RemoveAt(i); foreach (var b in _bodies) if (b.Tell > i) b.Tell--; else if (b.Tell == i) b.Tell = -1; }
            }
            PlaceParts();
        }

        void PlaceParts()
        {
            float shrink = 1f - T.WearShrink * Wear;
            for (int i = 0; i < _parts.Length; i++)
            {
                var p = _parts[i];
                if (p == null) continue;
                bool live = i < _bodies.Count && !_dying;
                if (!live) { p.Body.enabled = false; continue; }
                var b = _bodies[i];
                p.transform.position = b.At;
                bool grounded = b.Z < 0.3f && b.St != St.Float && b.St != St.Drop;
                p.Body.enabled = grounded;
                p.Body.radius = b.R * 0.85f * shrink;
                p.Body.offset = new Vector2(0f, b.R * 0.35f * shrink);
            }
        }

        // ------------------------------------------------------------------ a body's cycle

        void StepBody(Body b, int index, float dt, Vector2 player)
        {
            b.Flash -= dt; b.Absorb -= dt; b.FlipFlash -= dt;
            b.Morph = Mathf.Min(1f, b.Morph + dt / 0.18f);
            switch (b.St)
            {
                case St.Flourish:
                {
                    b.T += dt; b.Z = 0f;
                    float len = T.Flourish[B] + (b.Feint ? T.FeintFlip : 0f);
                    b.Sq = Mathf.Sin(Mathf.Clamp01(b.T / len) * Mathf.PI) * 0.12f;
                    if (b.Feint && b.T >= T.FeintFlip && b.Show != b.El)
                    {
                        b.Show = b.El; b.FlipFlash = 0.3f;
                        Sfx.Play(Sound.AlkahestFlourish, b.At, 1.1f);
                    }
                    if (b.T >= len) { b.SlamsLeft = T.Slams[B]; b.St = St.Gather; b.T = 0f; }
                    break;
                }
                case St.Gather:
                {
                    b.T += dt;
                    float p = Mathf.Clamp01(b.T / T.Gather);
                    b.Sq = 0.3f * Mathf.Sin(p * Mathf.PI);
                    if (p > 0.5f) MorphTo(b, Shape.Sphere);
                    if (p >= 1f) { b.St = St.Float; b.T = 0f; b.Locked = false; }
                    break;
                }
                case St.Float:
                {
                    b.T += dt;
                    float len = T.Float[B];
                    b.Sq = 0f; b.Z = Mathf.Min(T.FloatHeight, b.Z + dt * 8f);
                    if (!b.Locked) b.Target = Arena.Clamp(player, 0.8f);
                    if (!b.Locked && b.T >= len - T.Lock) Lock(b, player);
                    var d = b.Target - b.At;
                    float step = (b.Locked ? T.LockedSpeed : T.FloatSpeed) * dt;
                    if (d.magnitude > 0.01f) b.At += d * Mathf.Min(1f, step / d.magnitude);
                    if (b.Tell >= 0 && b.Tell < _tells.Count) _tells[b.Tell].P = Mathf.Clamp01((b.T - (len - T.Lock)) / (T.Lock + T.Drop));
                    if (b.T >= len) { b.St = St.Drop; b.T = 0f; b.At = b.Target; }
                    break;
                }
                case St.Drop:
                {
                    b.T += dt;
                    float p = Mathf.Clamp01(b.T / T.Drop);
                    b.Z = T.FloatHeight * (1f - p * p);
                    if (b.Tell >= 0 && b.Tell < _tells.Count) _tells[b.Tell].P = Mathf.Clamp01((T.Lock + b.T) / (T.Lock + T.Drop));
                    if (p >= 1f) Land(b, player);
                    break;
                }
                case St.Splat:
                {
                    b.T += dt;
                    float p = b.T / T.Splat;
                    b.Sq = 0.45f * (1f - p * p * (3f - 2f * Mathf.Clamp01(p)));
                    if (b.T > 0.2f && b.SlamsLeft <= 1) MorphTo(b, Shape.Blob);
                    if (b.T >= T.Splat)
                    {
                        if (b.SlamsLeft > 1) { b.SlamsLeft--; b.St = St.Gather; b.T = 0f; b.Spiked = false; }
                        else OpenWindow(b);
                    }
                    break;
                }
                case St.Open:
                {
                    b.T += dt; b.Sq = 0f;
                    // band 3: the square turns once mid-window (the first body's window only)
                    if (B >= T.TurnMidFromBand && index == 0 && !b.Turned && b.T >= T.Window * T.TurnAt && _turning < 0f)
                    {
                        b.Turned = true; _turning = 0f;
                        Sfx.Play(Sound.Grind, Vector2.zero, 0.5f);
                    }
                    if (b.T >= T.Window || b.Dealt >= Health.Max * T.Cap - Snap) CloseWindow(b, index);
                    break;
                }
            }
        }

        void MorphTo(Body b, Shape s) { if (b.Shape != s) { b.Shape = s; b.Morph = 0f; } }

        /// <summary>As the window closes: the square turns a quarter (the first body's) and it takes its next element
        /// at once, so the chase that follows has an answer the player can see.</summary>
        void CloseWindow(Body b, int index)
        {
            Sfx.Play(Sound.Seal, b.At, 0.7f);
            if (index == 0) TurnSquare();
            BeginFlourish(b);
        }

        void BeginFlourish(Body b)
        {
            var pool = new List<ElementType>();
            foreach (ElementType e in Enum.GetValues(typeof(ElementType)))
            {
                // never the same twice running, never the other body's
                bool taken = e == b.El;
                foreach (var o in _bodies) if (o != b && o.El == e) taken = true;
                if (!taken) pool.Add(e);
            }
            if (pool.Count == 0) pool.Add(Opp(b.El));
            b.From = b.Show;
            b.El = pool[Mathf.Min(pool.Count - 1, (int)(Roll() * pool.Count))];
            b.Show = b.El; b.Feint = false;
            if (B >= T.FeintFromBand && Roll() < T.FeintChance)
            {
                // THE FALSE FLOURISH: it flares another element, then cracks white and shows its real one
                var fakes = new List<ElementType>();
                foreach (ElementType e in Enum.GetValues(typeof(ElementType))) if (e != b.El && e != b.From) fakes.Add(e);   // never the one it was: that reads as no change
                b.Show = fakes[Mathf.Min(fakes.Count - 1, (int)(Roll() * fakes.Count))];
                b.Feint = true;
            }
            b.St = St.Flourish; b.T = 0f; b.Spiked = false;
            MorphTo(b, Shape.Blob);
            Sfx.Play(Sound.AlkahestFlourish, b.At);
        }

        void OpenWindow(Body b)
        {
            b.St = St.Open; b.T = 0f; b.WinStart = Health.Current; b.Dealt = 0f; b.Turned = false;
            Sfx.Play(Sound.Vulnerable, b.At, 0.7f);
        }

        void Lock(Body b, Vector2 player)
        {
            b.Locked = true; b.Target = Arena.Clamp(player, 0.8f);
            bool wrong = ZoneAt(player) != Opp(b.El);
            b.Spiked = B >= 1 && Roll() < T.SpikeChance[B];
            b.Wide = wrong && B > 0;
            float scale = b.R / T.R;
            b.Reach = T.Reach * scale * (wrong ? T.WideMul[B] : 1f);
            _tells.Add(new Tell { At = b.Target, Radius = b.Reach, Normal = T.Reach * scale, Wide = b.Wide });
            b.Tell = _tells.Count - 1;
            MorphTo(b, Shape.Club);
            Sfx.Play(b.Spiked ? Sound.Spikes : Sound.Grind, b.Target, 0.6f);
        }

        void Land(Body b, Vector2 player)
        {
            b.Z = 0f; b.St = St.Splat; b.T = 0f;
            float reach = b.Reach;
            if (b.Tell >= 0 && b.Tell < _tells.Count) { _tells[b.Tell].Done = true; _tells[b.Tell].Flash = 0.22f; _tells[b.Tell].P = 1f; }
            b.Tell = -1;
            CameraKick.Kick(Vector2.down, 0.18f);
            Sfx.Play(Sound.AlkahestSlam, b.At);
            if (_look != null) _look.Landed(b);
            float mul = ZoneAt(player) == Opp(b.El) ? 1f : T.WrongMul[B];
            if (Vector2.Distance(player, b.At) < reach) HitPlayer(T.SlamFraction * mul, b.At, b.El);
            if (b.Spiked) Spray(b, reach);
            b.Spiked = false;
            float wear = Wear, life = T.PuddleLife * (B >= T.LongPuddlesFromBand ? 1f + wear : 1f);
            _puddles.Add(new Puddle { At = b.At, R = T.PuddleR * b.R / T.R, El = b.El, Life = life, Seed = b.Seed + _rolls });
        }

        // ------------------------------------------------------------------ the square

        void TurnSquare()
        {
            _zones = new[] { _zones[3], _zones[0], _zones[1], _zones[2] };
            Sfx.Play(Sound.Grind, Vector2.zero, 0.8f);
            if (_look != null) _look.Turned();
        }

        // ------------------------------------------------------------------ the spikes

        void Spray(Body b, float reach)
        {
            bool splinters = B >= T.SplinterFromBand;
            float off = Roll() * Mathf.PI * 2f;
            for (int k = 0; k < T.Spikes; k++)
            {
                float a = off + k * Mathf.PI * 2f / T.Spikes;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                _spikes.Add(new Spike
                {
                    At = b.At + new Vector2(dir.x * reach * 0.9f, dir.y * reach * 0.5f), V = dir * T.SpikeSpeed, El = b.El,
                    Splinters = splinters, SplitAt = T.SplinterAt + k * T.SplinterStep, Seed = b.Seed + k,
                });
            }
            Sfx.Play(Sound.Spikes, b.At);
        }

        void StepSpikes(float dt, Vector2 player)
        {
            var aim = player + Vector2.up * 0.4f;
            var ext = Arena.HalfExtents;
            int count = _spikes.Count;
            for (int i = 0; i < count; i++)
            {
                var k = _spikes[i];
                if (k.Hit) continue;
                k.T += dt; k.At += k.V * dt;
                float r = k.Shard ? T.ShardHit : T.SpikeHit;
                if (Vector2.Distance(aim, k.At) < r && HitPlayer(k.Shard ? T.ShardFraction : T.SpikeFraction, k.At - k.V, k.El)) { k.Hit = true; continue; }
                bool wall = Mathf.Abs(k.At.x) > ext.x || Mathf.Abs(k.At.y) > ext.y;
                if (k.Splinters && (k.T >= k.SplitAt || wall))
                {
                    // SPLINTERING: it bursts into shards aimed at the player as they stand now
                    k.Hit = true;
                    var to = aim - k.At;
                    float a0 = Mathf.Atan2(to.y, to.x);
                    for (int s = 0; s < T.Shards; s++)
                    {
                        float a = a0 + (s - (T.Shards - 1) / 2f) * T.ShardFan;
                        _spikes.Add(new Spike { At = k.At, V = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * T.ShardSpeed, El = k.El, Shard = true, Seed = k.Seed * 3 + s });
                    }
                    Sfx.Play(Sound.AlkahestSplinter, k.At, 0.6f);
                }
            }
            _spikes.RemoveAll(k => k.Hit || k.T > (k.Shard ? T.ShardLife : T.SpikeLife)
                                   || Mathf.Abs(k.At.x) > ext.x + 0.5f || Mathf.Abs(k.At.y) > ext.y + 0.5f);
        }

        // ------------------------------------------------------------------ the puddles

        void StepPuddles(float dt, Vector2 player)
        {
            for (int i = _puddles.Count - 1; i >= 0; i--)
            {
                var p = _puddles[i];
                p.T += dt;
                if (p.T >= p.Life) { _puddles.RemoveAt(i); continue; }
                var d = player - p.At;
                if (Mathf.Sqrt(d.x * d.x + d.y * 1.3f * d.y * 1.3f) < p.R)
                {
                    p.Tick += dt;
                    if (p.Tick >= T.PuddleTick) { p.Tick = 0f; Seep(T.PuddleFraction * T.PuddleTick, p.El); }
                }
                else p.Tick = Mathf.Min(p.Tick, T.PuddleTick * 0.5f);
            }
        }

        // ------------------------------------------------------------------ the split (band 4)

        void DoSplit(Body b)
        {
            if (_split) return;
            _split = true;
            var a = new Body { At = Arena.Clamp(b.At + Vector2.left * T.SplitApart, T.RSplit), El = b.El, Show = b.El, R = T.RSplit, Reach = T.Reach * T.RSplit / T.R, Seed = b.Seed };
            var c = new Body { At = Arena.Clamp(b.At + Vector2.right * T.SplitApart, T.RSplit), El = Opp(b.El), Show = Opp(b.El), R = T.RSplit, Reach = T.Reach * T.RSplit / T.R, Seed = b.Seed + 977 };
            if (b.Tell >= 0 && b.Tell < _tells.Count) { _tells[b.Tell].Done = true; _tells[b.Tell].Flash = 0.1f; }
            _bodies.Clear(); _bodies.Add(a); _bodies.Add(c);
            // the half that keeps its element keeps the window it was in, and its cap - a split never hands out a
            // fresh window mid-flurry; the other begins its own cycle (its own rhythm), flourishing at once
            a.St = b.St; a.T = b.T; a.WinStart = b.WinStart; a.Dealt = b.Dealt; a.Turned = b.Turned;
            if (a.St != St.Open) OpenWindow(a);
            BeginFlourish(c);
            CameraKick.Kick(Vector2.down, 0.25f);
            Sfx.Play(Sound.AlkahestSlam, b.At, 1.2f);
            Sfx.Play(Sound.Enrage, b.At);
            if (_look != null) _look.Divided(b);
        }

        // ------------------------------------------------------------------ what a strike does

        public bool BodyOpen(int index) => !_dying && index < _bodies.Count && _bodies[index].St == St.Open;

        /// <summary>How much more may land on this body now: its window's cap below the health the window began at.</summary>
        public float Room(int index)
        {
            if (index >= _bodies.Count) return 0f;
            return Mathf.Max(0f, Health.Current - Mathf.Max(0f, _bodies[index].WinStart - Health.Max * T.Cap));
        }

        const float Snap = 0.5f;

        /// <summary>Where a blow counts from: a swing where the player stands, a thrown blow where it lands on the
        /// body - on its rim, on the side it came from (the user's round-1 pick).</summary>
        Vector2 BlowFrom(Body b, DamageInfo info)
        {
            var feet = PlayerFeet;
            if (!info.Thrown) return feet;
            var dir = info.Knockback.sqrMagnitude > 1e-4f ? -info.Knockback.normalized : (feet - b.At);
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.down;
            return b.At + dir * b.R * 0.95f;
        }

        /// <summary>A strike reached a body. True blocks it (shut, capped, or FED); false lets it land, clamped to
        /// <see cref="Room"/>.</summary>
        public bool Struck(AlkahestPart part, DamageInfo info)
        {
            if (_dying) return true;
            int i = part.Index;
            if (i >= _bodies.Count) return true;
            var b = _bodies[i];
            if (b.St != St.Open) return true;
            b.Flash = 0.12f;
            if (info.Tick) return Room(i) <= Snap;      // a burn ticks only while open, and never feeds it
            var from = BlowFrom(b, info);
            if (ZoneAt(from) == Opp(b.El)) return Room(i) <= Snap;
            // the wrong quarter: the blow FEEDS it
            float heal = info.Amount * part.Health.Vulnerability * T.Heal;
            float to = Mathf.Min(Health.Max, Health.Current + heal);
            if (to > Health.Current) Health.Restore(to);
            b.Absorb = 0.45f; b.AbsorbFrom = from;
            Sfx.Play(Sound.AlkahestGulp, b.At);
            if (_look != null) _look.Fed(b);
            return true;
        }

        /// <summary>A body's blow landed: the bar takes it (the part already flashed, numbered and sounded it).</summary>
        public void Took(AlkahestPart part, float amount)
        {
            if (Health == null || Health.IsDead || amount <= 0f) return;
            int i = part.Index;
            if (i < _bodies.Count) _bodies[i].Dealt += amount;
            float left = Health.Current - amount;
            if (left <= Snap) { Health.Kill(); return; }
            Health.Restore(left);
            if (B >= T.SplitFromBand && !_split && left <= Health.Max * T.SplitAt && i < _bodies.Count) DoSplit(_bodies[i]);
        }

        // ------------------------------------------------------------------ the player

        /// <summary>A MECHANIC hit: a share of the player's own max health, mitigated by Take (Boss rule 3). False if it
        /// could not land (a dash's i-frames), so a spike can still catch them on a later frame.</summary>
        bool HitPlayer(float frac, Vector2 from, ElementType el)
        {
            var hp = PlayerHp;
            if (hp == null || hp.IsDead || hp.Immune) return false;
            var dir = PlayerFeet - from;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.down;
            hp.Take(new DamageInfo(hp.Max * frac, el, gameObject) { IgnoresHeat = true, Knockback = dir * T.Knockback });
            return true;
        }

        /// <summary>A puddle stood in: damage over time, no push.</summary>
        void Seep(float frac, ElementType el)
        {
            var hp = PlayerHp;
            if (hp == null || hp.IsDead || hp.Immune) return;
            hp.Take(new DamageInfo(hp.Max * frac, el, gameObject) { IgnoresHeat = true, Tick = true });
        }
    }

    /// <summary>
    /// A body of the Alkahest (two after the split). Its own Health (so a blow numbers, flashes and sounds where it
    /// lands) passes every landed blow to the Alkahest's bar and is filled again - the Colossus's parts, again.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class AlkahestPart : Boss
    {
        const float Deep = 1e5f;
        [SerializeField] Alkahest _owner;
        [SerializeField] int _index;
        public int Index => _index;
        public CircleCollider2D Body;
        public override string DisplayName => _owner != null ? _owner.DisplayName : "";
        public override string PhaseLabel => _owner != null ? _owner.PhaseLabel : "";

        public static AlkahestPart Make(Alkahest owner, int index, Transform parent)
        {
            var go = new GameObject("alkahest.body");
            go.transform.SetParent(parent, false);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0f;
            var p = go.AddComponent<AlkahestPart>();
            p._owner = owner; p._index = index;
            p.Body = go.AddComponent<CircleCollider2D>();
            var hp = go.GetComponent<Health>();
            hp.Configure(Deep);
            hp.Immovable = true; hp.Anchored = true;
            p.Health = hp;
            DamageNumbers.Attach(hp);
            Hitstop.Attach(hp);
            CombatSounds.AttachEnemy(hp);
            CameraKick.Attach(hp);
            FinisherHits.Attach(hp);
            hp.Damaged += p.Landed;
            p.Hook();
            return p;
        }

        /// <summary>The delegates: lost to a domain reload, so asked for again each frame.</summary>
        public void Hook()
        {
            if (Health == null) Health = GetComponent<Health>();
            if (Health == null || _owner == null) return;
            // shut, it still blocks (a blow on it is met, not passed through); open, it is struck
            Health.Immune = _owner.Dying || _index >= _owner.Bodies.Count;
            if (Health.BlocksHit == null) Health.BlocksHit = info => _owner == null || _owner.Struck(this, info);
            if (Health.ModifyIncoming == null) Health.ModifyIncoming = amount => _owner != null ? Mathf.Min(amount, _owner.Room(_index)) : amount;
        }

        void Landed(DamageInfo info)
        {
            if (Health == null) return;
            float taken = Deep - Health.Current;
            Health.Restore(Deep);
            if (_owner != null) _owner.Took(this, taken);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Health != null) Health.Damaged -= Landed;
        }
    }
}
