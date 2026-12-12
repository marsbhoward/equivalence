using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Audio;
using T = Convergence.Core.Tuning.Colossus;

namespace Convergence.Bosses
{
    /// <summary>
    /// THE COLOSSUS (the user's design, 2026-11-30; fight mock 5g and look 4 signed off 2026-12-02 -
    /// BOSSES.md "The Colossus"). A stone being so tall only its legs are seen. Every number is in
    /// <see cref="Tuning.Colossus"/>.
    ///
    ///     ASLEEP     the feet pass for mossy ruins and there is no bar. Come close or strike a foot and the
    ///                nearer one gives the first stomp: the moss shakes off, a ring of dust, the cracks light
    ///     STOMPS     the feet take turns (random from band 2): a lifted foot's shadow and a red disc are the
    ///                tell; it lands in a blast (or, every other stomp from band 1, a WAVE STEP - a ring to stand
    ///                in the opening of, or dash) and is OPEN a moment after - its cracks lit, the only time it
    ///                takes damage. Feet damage stops at each of <see cref="Tuning.Colossus.FistsAt"/>
    ///     FISTS      it falls to its knees (the body and face come down into view, over the legs) and the fists
    ///                slam down off the line of the legs, a beat apart. Three strikes open a fist: a RED SQUARE
    ///                heals it if struck, a YELLOW-GREEN CIRCLE takes the damage. From band 3 the fist hit most
    ///                CLENCHES when they rise - mended (it healed: POWER) or split (it was hurt: SPEED). Band 4 may
    ///                RE-CLENCH an open fist once a phase: it slams in place, closed, the palms perhaps swapped
    ///     LAST STAND under <see cref="Tuning.Colossus.LastStandAt"/> it never stands again: shorter fist windows,
    ///                and between them each arm SWATS - rigid, the whole body twisting and leaning into it - along
    ///                a near or far strip, then each fist PUNCHES the floor with the stomp's tells
    ///     DEATH      on its knees, palms up and empty, the eyes dark and the light draining; then it crumbles
    ///                into heaps that stay, the face plate propped among them (<see cref="ColossusDeath"/>)
    ///
    /// The four places it can be struck are <see cref="ColossusPart"/>s, each its own Health feeding this one
    /// (the bar). The player is always drawn in front of it (the user's call: nothing lies over the player).
    /// Driven from ONE coroutine that checks its token; the state is the mock's, frame by frame.
    /// </summary>
    public class Colossus : Boss
    {
        public enum Movement { Asleep, Stomping, Kneeling, Fists, Rising, LastStand, Felled }
        public enum FistSt { Waiting, Falling, Down, Reclench, Rising, Lift, Home, Sweep, Recover, Punch, Settle, Dead }
        public enum TellKind { Disc, Rect, Lane, Arc }
        public enum KneelSt { Up, Going, Down, Rising, Dying }

        [Serializable] public class Foot
        {
            public int Side; public Vector2 At;
            public bool Lifting, Wave, First;
            public float T, Dur, Z, Open, Flash;
            public float[] Gaps;
            public int Tell = -1;
            /// <summary>Blows its plate has taken this stomp phase; at <see cref="Tuning.Colossus.PlateHits"/> it
            /// is broken off and the foot takes full damage until the next kneel.</summary>
            public int Plate;
            public bool Bare => Plate >= Convergence.Core.Tuning.Colossus.PlateHits;
        }

        [Serializable] public struct Pose { public float A, R, Zh, Zs; }

        [Serializable] public class Fist
        {
            public int Side; public Vector2 Spot; public Vector2 At; public float Z;
            public FistSt St; public float Delay, T, Dur;
            public int Hits; public bool Open, Curled;
            public ColossusPainter.Mark Mark;
            public float Dealt, Healed, Flash, Absorb, DownT, OpenT;
            public int Tell = -1;
            // the last stand
            public Pose P, HomeP, EndP, Sw;     // Sw: R, Zs and the angles in A (from) / Zh (to)
            public bool HitP, Shook, Wave, Near;
            public float Smear;
            public Vector3 Sh;
            public float[] Gaps;
        }

        [Serializable] public class Tell
        {
            public TellKind Kind; public Vector2 At; public float W, D, Radius;
            public float[] Gaps;
            public float P, Flash; public bool Done;
            public int Owner;            // 0-1 a foot, 10-11 a fist, 20-21 a knee
            public float R, A0, A1; public int From;
        }

        [Serializable] public class Wave { public Vector2 At; public float R, Gap, Delay; public bool Hit; }

        public Movement Phase { get; private set; } = Movement.Asleep;
        public override string DisplayName => "THE COLOSSUS";
        public override string PhaseLabel => Phase switch
        {
            Movement.Kneeling => "KNEELING",
            Movement.Fists => "FISTS",
            Movement.Rising => "RISING",
            Movement.LastStand => "LAST STAND",
            Movement.Felled => "FELLED",
            _ => "STOMPING",
        };
        public override bool HoldsCamera => true;
        public override bool ShowsBar => !_dormant;
        public override bool ReadsShut
        {
            get
            {
                foreach (var f in _feet) if (f.Open > 0f && !f.Lifting) return false;
                foreach (var f in _fists) if (f.St == FistSt.Down && f.Open && f.Mark == ColossusPainter.Mark.Lime) return false;
                return true;
            }
        }

        // what the pictures read
        public IReadOnlyList<Foot> Feet => _feet;
        public IReadOnlyList<Fist> Fists => _fists;
        public IReadOnlyList<Tell> Tells => _tells;
        public IReadOnlyList<Wave> Waves => _waves;
        public bool Dormant => _dormant;
        public float KneelK => _kneel;
        public KneelSt Kneel => _kneelSt;
        public Vector2 Lean => _lean;
        public float Wear => Health != null && Health.Max > 0f ? 1f - Health.Current / Health.Max : 0f;
        public bool Power => _power;
        public bool Speed => _speed;
        public int ClenchSide => _clenchSide;
        public ColossusPainter.Clench ClenchKind => _clenchKind;
        public bool EyesBright { get { foreach (var f in _fists) if (f.St == FistSt.Down && f.Open) return true; return false; } }

        [SerializeField] List<Foot> _feet = new();
        [SerializeField] List<Fist> _fists = new();
        [SerializeField] List<Tell> _tells = new();
        [SerializeField] List<Wave> _waves = new();
        [SerializeField] int _seed, _rolls, _nextSide, _stompCount, _cycle, _reclenches, _clenchSide;
        [SerializeField] bool _dormant = true, _final, _pendingFists, _power, _speed, _dying;
        [SerializeField] ColossusPainter.Clench _clenchKind;
        [SerializeField] float _stompTimer = 1f, _kneel, _kneelT, _kneelFrom, _reclenchTimer, _phaseStartHp, _stop, _hum;
        [SerializeField] KneelSt _kneelSt;
        [SerializeField] bool[] _thresholdDone = new bool[3];
        [SerializeField] Vector2 _lean;
        // the last stand's sequence: two swats, then two punches
        [SerializeField] int _sweepI = -1, _punchI = -1;
        [SerializeField] int[] _sweepOrder = new int[2], _punchOrder = new int[2];
        [SerializeField] bool[] _sweepNear = new bool[2];
        [SerializeField] float _sweepGap, _punchGap;
        [SerializeField] ColossusPart[] _parts = new ColossusPart[4];
        [SerializeField] BoxCollider2D[] _kneeBodies = new BoxCollider2D[2];
        [SerializeField] Transform _room;
        [SerializeField] ColossusLook _look;
        System.Random _rng;

        int B => Mathf.Clamp(Band, 0, T.TopBand);
        Health PlayerHp => Target != null ? Target.GetComponent<Health>() : null;
        Vector2 PlayerFeet => Target != null ? ReleaseCanvas.Feet(Target) : new Vector2(0f, -99f);

        float Roll() { _rng ??= new System.Random(unchecked(_seed * 7919 + _rolls * 31)); _rolls++; return (float)_rng.NextDouble(); }
        bool Coin() => Roll() < 0.5f;

        float TellSeconds => T.StompTell[B] * (_speed ? T.SpeedTell : 1f);

        // ------------------------------------------------------------------ spawn

        public static Colossus Spawn(Vector2 at, Transform target, Transform parent, int floor)
        {
            var b = CreateBody<Colossus>("boss.colossus", Vector2.zero, target, parent, floor, 0.5f, T.Hp);
            b._seed = NextSeed;
            if (b.BodyCollider != null) b.BodyCollider.enabled = false;   // it is struck through its parts, never its middle
            b.Health.Immune = false;                                      // the bar's Health: hits come through the parts

            var room = new GameObject("colossus.room");
            room.transform.SetParent(parent, false);
            b._room = room.transform;

            b._feet.Clear();
            b._feet.Add(new Foot { Side = -1, At = T.FootL });
            b._feet.Add(new Foot { Side = 1, At = T.FootR });
            for (int i = 0; i < 2; i++)
            {
                var f = b._feet[i];
                b._parts[i] = ColossusPart.Make(b, i, b.transform, f.At + Vector2.up * 0.3f, new Vector2(T.FootW, T.FootD), new Vector2(0f, -0.3f));
                var knee = new GameObject("knee.body");
                knee.transform.SetParent(b.transform, false);
                b._kneeBodies[i] = knee.AddComponent<BoxCollider2D>();
                b._kneeBodies[i].enabled = false;
            }
            for (int i = 0; i < 2; i++)
            {
                var spot = ColossusPainter.FistAt(i == 0 ? -1 : 1);
                b._parts[2 + i] = ColossusPart.Make(b, 2 + i, b.transform, spot + Vector2.up * 0.4f, new Vector2(T.FistW, T.FistD), new Vector2(0f, -0.4f));
                b._parts[2 + i].Body.enabled = false;
            }
            // the block fallen between the feet: solid, never struck
            var block = new GameObject("colossus.toppled");
            block.transform.SetParent(b._room, false);
            var bc = block.AddComponent<BoxCollider2D>();
            bc.offset = T.Toppled.center; bc.size = T.Toppled.size;

            b._look = ColossusLook.Build(b, b._room);
            b._stop = b.Health.Current;     // nothing lands while it sleeps
            b.StartCoroutine(b.Fight());
            return b;
        }

        /// <summary>Read on waking, not at spawn: a fight resumed part-way has its bar restored AFTER Spawn. Every
        /// cut above the health it comes back at is spent.</summary>
        void ResumeAt()
        {
            float hp = Health.Current / Health.Max;
            for (int i = 0; i < T.FistsAt.Length; i++) if (hp <= T.FistsAt[i] + 1e-4f) _thresholdDone[i] = true;
            _phaseStartHp = Health.Current;
            _stop = NextStop();
            if (hp <= T.LastStandAt + 1e-4f) _pendingFinal = true;
        }

        public override void Cease()
        {
            base.Cease();
            if (_look != null) _look.Cease();
            if (_room != null) Destroy(_room.gameObject);
            _room = null;
        }

        /// <summary>It dies on its knees: the look is handed to the ruins (it outlives this body, which
        /// GameBootstrap destroys this frame).</summary>
        public override void DeathPicture()
        {
            if (_look != null) { _look.Felled(this); _look = null; }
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
            var player = PlayerFeet;
            foreach (var f in _feet) { f.Flash -= dt; f.Open = Mathf.Max(0f, f.Open - dt); }
            foreach (var f in _fists) { f.Flash -= dt; f.Absorb -= dt; }

            if (_dormant)
            {
                foreach (var f in _feet)
                    if (Vector2.Distance(player, f.At) < T.WakeRange) { WakeUp(_feet.IndexOf(f)); break; }
                Finish(dt);
                return;
            }

            // the feet
            foreach (var f in _feet)
            {
                if (!f.Lifting) continue;
                f.T += dt;
                float p = Mathf.Clamp01(f.T / f.Dur);
                if (f.Tell >= 0 && f.Tell < _tells.Count) _tells[f.Tell].P = p;
                f.Z = p < 0.75f ? T.StompLift * Mathf.Sin(p / 0.75f * Mathf.PI / 2f) : T.StompLift * Mathf.Pow(1f - (p - 0.75f) / 0.25f, 0.6f);
                if (f.First && Roll() < dt * 8f && _look != null) _look.ShedMoss(f, 0.4f);
                if (p >= 1f) Land(f);
            }

            StepWaves(dt, player);
            StepKneel(dt, player);
            StepFists(dt, player);

            if (_final && _sweepI < 0 && _punchI < 0 && _fists.Count == 2 && AllFists(FistSt.Down) && _fists[0].DownT > T.FinalDown && _fists[1].DownT > T.FinalDown)
                StartSweeps();
            if (_sweepI >= 0 || _punchI >= 0) StepSweeps(dt, player);
            else _lean *= Mathf.Pow(0.85f, dt * 60f);

            // band 4: the re-clench
            if (B >= T.TopBand && _reclenches < T.ReclenchMax && !_fists.Exists(f => f.St == FistSt.Reclench) && _sweepI < 0 && _punchI < 0)
            {
                var open = _fists.FindAll(f => f.St == FistSt.Down && f.Open && f.OpenT > T.ReclenchGrace && f.DownT < Down - 1.5f);
                if (open.Count > 0)
                {
                    _reclenchTimer -= dt;
                    if (_reclenchTimer <= 0f) { _reclenchTimer = T.ReclenchEvery; if (Roll() < T.ReclenchChance) Reclench(open); }
                }
            }
            if (_fists.Count == 2 && AllFists(FistSt.Rising) && _fists[0].Z >= 9f && _fists[1].Z >= 9f) EndFists();

            // the eyes hum while a palm is open
            if (EyesBright) { _hum -= dt; if (_hum <= 0f) { _hum = 2.2f; Sfx.Play(Sound.ColossusHum, new Vector2(0f, 3f)); } }
            else _hum = 0f;

            for (int i = 0; i < _tells.Count; i++) if (_tells[i].Done) _tells[i].Flash -= dt;
            Finish(dt);
        }

        float Down => _final ? T.FinalDown : T.FistDown;
        bool AllFists(FistSt st) { foreach (var f in _fists) if (f.St != st) return false; return _fists.Count > 0; }

        void Finish(float dt)
        {
            if (Phase == Movement.Stomping && !_dormant && !_dying)
            {
                _stompTimer -= dt;
                if (_stompTimer <= 0f && !_feet.Exists(f => f.Lifting) && _waves.Count == 0)
                {
                    if (_pendingFists) { _pendingFists = false; BeginFists(); }
                    else { StartStomp(); _stompTimer = T.StompInterval[B]; }
                }
            }
            // spent tells: kept while they flash, then dropped (indices are re-pointed)
            if (_tells.Exists(t => t.Done && t.Flash <= 0f)) PruneTells();
        }

        void PruneTells()
        {
            var keep = new List<Tell>();
            var map = new Dictionary<int, int>();
            for (int i = 0; i < _tells.Count; i++)
                if (!_tells[i].Done || _tells[i].Flash > 0f) { map[i] = keep.Count; keep.Add(_tells[i]); }
            _tells.Clear(); _tells.AddRange(keep);
            foreach (var f in _feet) f.Tell = f.Tell >= 0 && map.TryGetValue(f.Tell, out int n) ? n : -1;
            foreach (var f in _fists) f.Tell = f.Tell >= 0 && map.TryGetValue(f.Tell, out int n) ? n : -1;
        }

        int AddTell(Tell t) { _tells.Add(t); return _tells.Count - 1; }

        void SpendTell(int i, float flash = 0.22f)
        {
            if (i < 0 || i >= _tells.Count) return;
            _tells[i].Done = true; _tells[i].Flash = flash; _tells[i].P = 1f;
        }

        // ------------------------------------------------------------------ waking

        void WakeUp(int i)
        {
            if (!_dormant) return;
            _dormant = false;
            Phase = Movement.Stomping;
            var f = _feet[i];
            _nextSide = i == 0 ? 1 : 0;
            f.Lifting = true; f.T = 0f; f.Dur = T.WakeTell; f.Open = 0f; f.Wave = false; f.First = true;
            f.Tell = AddTell(new Tell { Kind = TellKind.Disc, At = f.At, Radius = T.BlastRadius, Owner = i });
            _stompTimer = T.WakeTell + T.StompInterval[B];
            Sfx.Play(Sound.ColossusKneel, f.At);
            if (_look != null) _look.Waking();
            ResumeAt();
        }

        [SerializeField] bool _pendingFinal;

        /// <summary>A foot struck while it sleeps wakes it.</summary>
        public void StruckAsleep(int foot) { if (_dormant) WakeUp(foot); }

        // ------------------------------------------------------------------ stomps

        void StartStomp()
        {
            if (_pendingFinal) { _pendingFinal = false; BeginFinal(); return; }
            int i;
            if (B >= T.RandomFootFromBand) i = Coin() ? 0 : 1;
            else { i = _nextSide; _nextSide = 1 - _nextSide; }
            var f = _feet[i];
            bool wave = B >= T.WaveFromBand && _stompCount % 2 == 1;
            _stompCount++;
            f.Lifting = true; f.T = 0f; f.Dur = TellSeconds; f.Open = 0f; f.Wave = wave;
            if (wave)
            {
                f.Gaps = Gaps();
                f.Tell = AddTell(new Tell { Kind = TellKind.Lane, At = f.At, Gaps = f.Gaps, Owner = i });
            }
            else f.Tell = AddTell(new Tell { Kind = TellKind.Disc, At = f.At, Radius = T.BlastRadius, Owner = i });
            Sfx.Play(Sound.Grind, f.At, 0.6f);
        }

        float[] Gaps()
        {
            float g0 = -Mathf.PI / 2f + (Roll() - 0.5f) * 2f;
            if (B < T.TopBand) return new[] { g0 };
            return new[] { g0, g0 + (Coin() ? 1f : -1f) * (0.9f + Roll() * 0.6f) };
        }

        void Land(Foot f)
        {
            f.Z = 0f; f.Lifting = false; f.Open = T.OpenSeconds;
            SpendTell(f.Tell);
            Sfx.Play(Sound.ColossusStomp, f.At);
            CameraKick.Kick(Vector2.down, f.First ? 0.3f : 0.16f);
            if (_look != null) _look.Landed(f);
            if (f.First)
            {
                f.First = false;
                if (_look != null) _look.Woke();
            }
            if (f.Wave) ReleaseWaves(f.At, f.Gaps);
            else if (Vector2.Distance(PlayerFeet, f.At) < T.BlastRadius) HitPlayer(T.StompFraction, f.At);
        }

        void ReleaseWaves(Vector2 at, float[] gaps)
        {
            for (int k = 0; k < gaps.Length; k++)
                _waves.Add(new Wave { At = at, R = 0.8f, Gap = gaps[k], Delay = k * T.WaveSecond });
        }

        void StepWaves(float dt, Vector2 player)
        {
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                var w = _waves[i];
                if (w.Delay > 0f) { w.Delay -= dt; continue; }
                w.R += T.WaveSpeed * dt;
                var off = player - w.At;
                float d = off.magnitude, a = Mathf.Atan2(off.y, off.x);
                if (!w.Hit && Mathf.Abs(d - w.R) < T.WaveThick && AngDiff(a, w.Gap) > T.WaveGap)
                    if (HitPlayer(T.WaveFraction, w.At)) w.Hit = true;
                if (w.R > 30f) _waves.RemoveAt(i);
            }
        }

        public static float AngDiffOf(float a, float b) => AngDiff(a, b);

        static float AngDiff(float a, float b)
        {
            float d = a - b;
            while (d > Mathf.PI) d -= 2f * Mathf.PI;
            while (d < -Mathf.PI) d += 2f * Mathf.PI;
            return Mathf.Abs(d);
        }

        // ------------------------------------------------------------------ the kneel and the fists

        void BeginFists()
        {
            Phase = Movement.Kneeling;
            _fists.Clear();
            _kneelSt = KneelSt.Going; _kneelT = 0f;
            _phaseStartHp = Health.Current;
            for (int i = 0; i < 2; i++)
            {
                var f = _feet[i];
                f.Lifting = false; f.Z = 0f; f.Open = 0f;
                if (f.Plate > 0 && _look != null) _look.Plated(f);
                f.Plate = 0;               // the plate grows back while it kneels
                AddTell(new Tell { Kind = TellKind.Rect, At = new Vector2(f.At.x, f.At.y - T.KneeReach), W = T.FootW * 0.9f, D = 1.6f, Owner = 20 + i });
            }
            Sfx.Play(Sound.ColossusKneel, new Vector2(0f, 3f));
            if (_look != null) _look.Kneeling();
        }

        void StepKneel(float dt, Vector2 player)
        {
            if (_kneelSt == KneelSt.Going)
            {
                _kneelT += dt;
                float p = Mathf.Clamp01(_kneelT / T.KneelDown);
                _kneel = p * p * (3f - 2f * p);
                foreach (var t in _tells) if (t.Owner >= 20 && !t.Done) t.P = p;
                if (p >= 1f)
                {
                    _kneelSt = KneelSt.Down; _kneel = 1f;
                    CameraKick.Kick(Vector2.down, 0.22f);
                    Sfx.Play(Sound.ColossusStomp, new Vector2(0f, 1.6f));
                    for (int i = 0; i < _tells.Count; i++)
                    {
                        var t = _tells[i];
                        if (t.Owner < 20 || t.Done) continue;
                        SpendTell(i);
                        if (_look != null) _look.Dust(t.At, 1.4f);
                        if (Mathf.Abs(player.x - t.At.x) < t.W / 2f && Mathf.Abs(player.y - t.At.y) < t.D / 2f) HitPlayer(T.StompFraction, t.At + Vector2.up * 2f);
                    }
                    DropFists();
                }
                KneeBodies();
            }
            else if (_kneelSt == KneelSt.Rising)
            {
                _kneelT += dt;
                float p = Mathf.Clamp01(_kneelT / T.KneelUp);
                _kneel = 1f - p * p * (3f - 2f * p);
                if (p >= 1f)
                {
                    _kneelSt = KneelSt.Up; _kneel = 0f;
                    Phase = Movement.Stomping; _stompTimer = 1.2f;
                    CheckCuts();      // palms that took it to (or past) a cut: down again - past the last, for good
                }
                KneeBodies();
            }
        }

        /// <summary>Kneeling, knee, shin and foot are one body from the knee's front back to the heel.</summary>
        void KneeBodies()
        {
            for (int i = 0; i < 2; i++)
            {
                var kb = _kneeBodies[i];
                if (kb == null) continue;
                var f = _feet[i];
                bool on = _kneel > 0.3f;
                kb.enabled = on;
                if (!on) continue;
                float front = f.At.y - T.KneeReach * _kneel - T.KneeFront, back = f.At.y + T.FootD / 2f;
                kb.offset = new Vector2(f.At.x, (front + back) / 2f);
                kb.size = new Vector2(T.FootW, back - front);
            }
        }

        void DropFists()
        {
            Phase = _final ? Movement.LastStand : Movement.Fists;
            int red = Coin() ? 0 : 1, first = Coin() ? 0 : 1;
            _fists.Clear();
            for (int i = 0; i < 2; i++)
            {
                var spot = ColossusPainter.FistAt(i == 0 ? -1 : 1);
                _fists.Add(new Fist
                {
                    Side = i == 0 ? -1 : 1, Spot = spot, At = spot, Z = T.FistDrop, St = FistSt.Waiting,
                    Delay = i == first ? 0f : _final ? T.FinalBeat : T.FistBeat,
                    Mark = i == red ? ColossusPainter.Mark.Red : ColossusPainter.Mark.Lime,
                });
            }
            _reclenches = 0; _reclenchTimer = T.ReclenchEvery;
            _phaseStartHp = Health.Current;
            _stop = PalmStop();
            if (_look != null) _look.FistsDown(this);
        }

        void StepFists(float dt, Vector2 player)
        {
            for (int i = 0; i < _fists.Count; i++)
            {
                var f = _fists[i];
                switch (f.St)
                {
                    case FistSt.Waiting:
                        f.Delay -= dt;
                        if (f.Delay <= 0f)
                        {
                            f.St = FistSt.Falling; f.T = 0f;
                            f.Tell = AddTell(new Tell { Kind = TellKind.Rect, At = f.At, W = T.FistW + 0.4f, D = T.FistD + 0.4f, Owner = 10 + i });
                        }
                        break;
                    case FistSt.Falling:
                    {
                        f.T += dt;
                        float p = Mathf.Clamp01(f.T / T.FistFall);
                        if (f.Tell >= 0 && f.Tell < _tells.Count) _tells[f.Tell].P = p;
                        f.Z = T.FistDrop * (1f - Mathf.Pow(p, 2.2f));
                        if (p >= 1f) FistLands(f, T.SlamFraction, 0.2f);
                        break;
                    }
                    case FistSt.Down:
                        f.DownT += dt;
                        if (f.Open) f.OpenT += dt;
                        if (!_final && f.DownT > T.FistDown) { f.St = FistSt.Rising; f.T = 0f; Part(f).Body.enabled = false; }
                        break;
                    case FistSt.Reclench:
                    {
                        f.T += dt;
                        if (f.T < 0f) break;                   // the second hand waits its beat, still open
                        if (!f.Curled)
                        {
                            f.Curled = true; f.Open = false; f.Hits = 0; f.OpenT = 0f; f.T = 0f;
                            f.Tell = AddTell(new Tell { Kind = TellKind.Rect, At = f.At, W = T.FistW + 0.4f, D = T.FistD + 0.4f, Owner = 10 + i });
                            Part(f).Body.enabled = false;
                            if (_look != null) _look.Closed(f);
                        }
                        float total = T.ReclenchRise + T.ReclenchSlam;
                        if (f.Tell >= 0 && f.Tell < _tells.Count) _tells[f.Tell].P = Mathf.Clamp01(f.T / total);
                        if (f.T < T.ReclenchRise) { float q = f.T / T.ReclenchRise; f.Z = T.ReclenchLift * q * q * (3f - 2f * q); }
                        else { float q = Mathf.Clamp01((f.T - T.ReclenchRise) / T.ReclenchSlam); f.Z = T.ReclenchLift * (1f - q * q); }
                        if (f.T >= total) { FistLands(f, T.SlamFraction, 0.2f); Sfx.Play(Sound.ColossusClench, f.At); }
                        break;
                    }
                    case FistSt.Rising:
                        f.T += dt;
                        f.Z = Mathf.Min(9f, f.T * 9f);
                        f.Open = false;
                        break;
                }
            }
        }

        void FistLands(Fist f, float frac, float kick)
        {
            f.Z = 0f; f.St = FistSt.Down;
            SpendTell(f.Tell); f.Tell = -1;
            CameraKick.Kick(Vector2.down, kick);
            Sfx.Play(Sound.ColossusStomp, f.At, 0.8f);
            var player = PlayerFeet;
            if (Mathf.Abs(player.x - f.At.x) < T.FistW / 2f + 0.2f && Mathf.Abs(player.y - f.At.y) < T.FistD / 2f + 0.2f)
                HitPlayer(frac, f.At + Vector2.up * 2f);
            Part(f).Body.enabled = true;
            if (_look != null) _look.Dust(f.At, 1.2f);
        }

        ColossusPart Part(Fist f) => _parts[2 + _fists.IndexOf(f)];

        /// <summary>BAND 4, THE RE-CLENCH: an opened fist balls up again and slams in place - three strikes again,
        /// and the palms swap hands half the time (hidden until it opens: the user's pick).</summary>
        void Reclench(List<Fist> open)
        {
            bool two = open.Count > 1 && Roll() < T.ReclenchBoth;
            var which = new List<Fist>();
            if (two) { which.AddRange(open); if (Coin()) which.Reverse(); }
            else which.Add(open[Mathf.Min(open.Count - 1, (int)(Roll() * open.Count))]);
            for (int i = 0; i < which.Count; i++) { which[i].St = FistSt.Reclench; which[i].T = -i * T.FistBeat; which[i].Curled = false; }
            _reclenches++;
            if (Roll() < T.ReclenchSwap)
                foreach (var f in _fists) f.Mark = f.Mark == ColossusPainter.Mark.Red ? ColossusPainter.Mark.Lime : ColossusPainter.Mark.Red;
        }

        void EndFists()
        {
            // band 3 on: the fist hit most clenches, and shows what it gained
            if (B >= T.ClenchFromBand)
            {
                Fist hit = null;
                foreach (var f in _fists) if (hit == null || f.Dealt + f.Healed > hit.Dealt + hit.Healed) hit = f;
                if (hit != null && hit.Dealt + hit.Healed > 0f)
                {
                    _clenchSide = hit.Side;
                    if (hit.Healed > hit.Dealt) { _power = true; _clenchKind = ColossusPainter.Clench.Mended; }
                    else { _speed = true; _clenchKind = ColossusPainter.Clench.Split; }
                    Sfx.Play(Sound.ColossusClench, hit.At, 0.7f);
                    if (_look != null) _look.Clenched(this);
                }
            }
            for (int i = 0; i < _tells.Count; i++) if (_tells[i].Owner >= 10 && _tells[i].Owner < 20) SpendTell(i, 0f);
            _fists.Clear();
            for (int i = 0; i < 2; i++) if (_parts[2 + i] != null) _parts[2 + i].Body.enabled = false;
            if (_final) { DropFists(); return; }      // the last stand: it stays down
            Phase = Movement.Rising;
            _kneelSt = KneelSt.Rising; _kneelT = 0f;
            Sfx.Play(Sound.ColossusKneel, new Vector2(0f, 3f), 0.8f);
        }

        // ------------------------------------------------------------------ the cuts

        /// <summary>Where feet damage stops now: the next cut below the health it stands at.</summary>
        float NextStop()
        {
            if (_final) return PalmStop();
            for (int i = 0; i < T.FistsAt.Length; i++)
                if (!_thresholdDone[i] && Health.Current > Health.Max * T.FistsAt[i] + Snap) return Health.Max * T.FistsAt[i];
            return Health.Current > Health.Max * T.LastStandAt + Snap ? Health.Max * T.LastStandAt : Health.Current;
        }

        /// <summary>Where a fist phase's palms stop: the phase's own cap below the health it began at.</summary>
        float PalmStop()
            => Mathf.Max(0f, _phaseStartHp - Health.Max * (_final ? T.LastStandCap : T.PalmCap));

        /// <summary>How much more may land now (a part's hit is clamped to it).</summary>
        public float Room => Mathf.Max(0f, Health.Current - _stop);

        /// <summary>A part's blow landed: the bar takes it (no second event - the part already flashed, numbered
        /// and sounded it), and the fight reads the cuts.</summary>
        public void Took(ColossusPart part, float amount, bool tick = false)
        {
            if (Health == null || Health.IsDead || amount <= 0f) return;
            if (part.Index < 2 && !tick) PlateHit(_feet[part.Index]);
            if (part.Index >= 2 && part.Index - 2 < _fists.Count) _fists[part.Index - 2].Dealt += amount;
            float left = Health.Current - amount;
            if (_stop > 0f && left - _stop < Snap) left = _stop;       // a hair above a cut is the cut
            if (left <= Snap) { Health.Kill(); return; }
            Health.Restore(left);
            CheckCuts();
        }

        /// <summary>How near a cut counts as on it (points of health).</summary>
        const float Snap = 0.5f;

        void CheckCuts()
        {
            float hp = Health.Current;
            if (Phase == Movement.Stomping)
            {
                for (int i = 0; i < T.FistsAt.Length; i++)
                    if (!_thresholdDone[i] && hp <= Health.Max * T.FistsAt[i] + Snap) { _thresholdDone[i] = true; _pendingFists = true; }
                if (!_final && hp <= Health.Max * T.LastStandAt + Snap) { _pendingFists = false; BeginFinal(); }
            }
            // a cut reached holds there until the kneel: one open window never carries on to the next cut
            _stop = Phase == Movement.Stomping ? (_pendingFists ? hp : NextStop()) : PalmStop();
        }

        // ------------------------------------------------------------------ what a part's strike does

        /// <summary>A foot's share of a blow: chip damage while its plate holds, all of it once it is broken.</summary>
        public float FootScale(int index) => index < 2 && index < _feet.Count && !_feet[index].Bare ? T.PlateChip : 1f;

        /// <summary>A blow landed on a foot: its plate cracks, crumbles, breaks off (the vein bared).</summary>
        void PlateHit(Foot f)
        {
            if (f.Bare) return;
            f.Plate++;
            if (f.Bare) { Sfx.Play(Sound.Vulnerable, f.At); Sfx.Play(Sound.Rubble, f.At, 0.7f); }
            else if (f.Plate == T.PlateCrack || f.Plate == T.PlateCrumble) Sfx.Play(Sound.Chip, f.At);
            if (_look != null) _look.PlateWorn(f);
        }

        public bool PartOpen(int index)
        {
            if (_dying) return false;
            if (index < 2) return !_dormant && _fists.Count == 0 && _kneel <= 0f && !_feet[index].Lifting && _feet[index].Open > 0f;
            int k = index - 2;
            return k < _fists.Count && _fists[k].St == FistSt.Down;
        }

        /// <summary>A strike reached a part. True blocks it (nothing lands - a clang, a count, a heal); false lets
        /// it land, clamped to <see cref="Room"/>.</summary>
        public bool Struck(ColossusPart part, DamageInfo info)
        {
            if (_dying) return true;
            int i = part.Index;
            if (i < 2)
            {
                var f = _feet[i];
                f.Flash = 0.1f;
                if (_dormant) { if (!info.Tick) WakeUp(i); return true; }
                if (!PartOpen(i) || Room <= Snap) return true;
                return false;
            }
            int k = i - 2;
            if (k >= _fists.Count) return true;
            var fist = _fists[k];
            if (fist.St != FistSt.Down) return true;
            fist.Flash = 0.12f;
            if (!fist.Open)
            {
                if (info.Tick) return true;
                fist.Hits++;
                Sfx.Play(Sound.Chip, fist.At + Vector2.up * 0.6f);
                if (fist.Hits >= T.HitsToOpen)
                {
                    fist.Open = true; fist.OpenT = 0f; fist.Flash = 0.3f;
                    Sfx.Play(Sound.Vulnerable, fist.At);
                    if (_look != null) _look.Opened(fist);
                }
                else if (_look != null) _look.Cracked(fist);
                return true;
            }
            if (fist.Mark == ColossusPainter.Mark.Red)
            {
                // the red square: the blow mends it instead, never above the health the phase began at
                float heal = info.Amount * part.Health.Vulnerability * T.RedHealShare;
                float to = Mathf.Min(_phaseStartHp, Health.Current + heal);
                if (to > Health.Current)
                {
                    fist.Healed += to - Health.Current;
                    Health.Restore(to);
                    _stop = PalmStop();
                }
                fist.Absorb = 0.35f;
                if (_look != null) _look.Absorbed(fist);
                return true;
            }
            return Room <= Snap;
        }

        // ------------------------------------------------------------------ the last stand

        void BeginFinal()
        {
            _final = true;
            _phaseStartHp = Health.Current;
            _stop = PalmStop();
            Phase = Movement.LastStand;
            Sfx.Play(Sound.Enrage, new Vector2(0f, 3f));
            if (_fists.Count == 0 && _kneelSt == KneelSt.Up)
            {
                foreach (var f in _feet) if (f.Lifting) { f.Z = 0f; f.Lifting = false; SpendTell(f.Tell, 0f); f.Tell = -1; }
                _waves.Clear();
                BeginFists();
                Phase = Movement.LastStand;
            }
        }

        void StartSweeps()
        {
            bool near = Coin();
            _sweepNear[0] = near;
            _sweepNear[1] = B >= T.TopBand && Roll() < T.SwatSameChance ? near : !near;
            int first = Coin() ? 0 : 1;
            _sweepOrder[0] = first; _sweepOrder[1] = 1 - first;
            _sweepI = 0; _sweepGap = 0f; _punchI = -1;
            for (int i = 0; i < _fists.Count; i++)
            {
                var f = _fists[i];
                f.St = FistSt.Lift; f.T = 0f; f.Open = false; f.Hits = 0;
                _parts[2 + i].Body.enabled = false;
                if (_look != null) _look.Closed(f);
            }
        }

        void StepSweeps(float dt, Vector2 player)
        {
            foreach (var f in _fists) if (f.St == FistSt.Lift) { f.T += dt; f.Z = Mathf.Min(T.Hover, f.T * 6f); }
            if (_sweepI >= 2) { StepPunches(dt, player); return; }
            var fi = _fists[_sweepOrder[_sweepI]];
            if (_sweepGap > 0f) { _sweepGap -= dt; _lean = LeanOf(); return; }
            if ((fi.St == FistSt.Lift || fi.St == FistSt.Home) && fi.Z >= T.Hover)
            {
                bool near = _sweepNear[_sweepI];
                float rad = Mathf.Deg2Rad, side = fi.Side;
                fi.St = FistSt.Sweep; fi.T = 0f; fi.HitP = false; fi.Smear = 0f; fi.Shook = false; fi.Near = near;
                fi.Sw = new Pose { R = near ? T.SwatNearR : T.SwatFarR, Zs = near ? T.SwatNearShoulder : T.SwatFarShoulder, A = side * T.SwatFromDeg * rad, Zh = -side * T.SwatToDeg * rad };
                fi.HomeP = HomePose(fi); fi.P = fi.HomeP;
                fi.Tell = AddTell(new Tell { Kind = TellKind.Arc, R = fi.Sw.R, A0 = fi.Sw.A, A1 = fi.Sw.Zh, From = fi.Side, Owner = 10 + _fists.IndexOf(fi) });
                if (_look != null) _look.Swatting(fi, true);
            }
            if (fi.St == FistSt.Sweep)
            {
                fi.T += dt;
                float tell = T.SwatTell[B] * (_speed ? T.SpeedTell : 1f), wind = 0.45f * tell;
                var sw = fi.Sw;
                if (fi.T < tell)
                {
                    // the wind-up: the whole body twists back toward its own side and rises, the hand lifted behind
                    if (fi.Tell >= 0 && fi.Tell < _tells.Count) _tells[fi.Tell].P = fi.T / tell;
                    float w = Mathf.Clamp01(fi.T / wind), e = w * w * (3f - 2f * w), pull = Mathf.Clamp01((fi.T - wind) / (tell - wind));
                    var W = new Pose { A = sw.A + fi.Side * 0.08f * pull, R = sw.R - 0.4f, Zh = 1.8f, Zs = sw.Zs + 1.2f + 0.3f * pull };
                    SetPose(fi, LerpPose(fi.HomeP, W, e));
                    _lean = LeanOf();
                    return;
                }
                if (fi.Tell >= 0 && fi.Tell < _tells.Count && !_tells[fi.Tell].Done) { SpendTell(fi.Tell, 0.18f); Sfx.Play(Sound.Swipe, fi.At, 1f); }
                // the swat: slow to start (all that weight), fast through the middle, the body lunging into it
                float q = Mathf.Clamp01((fi.T - tell) / T.SweepMove);
                float eq = q < 0.5f ? 4f * q * q * q : 1f - Mathf.Pow(-2f * q + 2f, 3f) / 2f;
                float dropIn = Mathf.Clamp01(q * 4f);
                SetPose(fi, new Pose { A = sw.A + (sw.Zh - sw.A) * eq, R = sw.R - 0.4f * (1f - dropIn), Zh = 1.8f - 1.5f * dropIn, Zs = sw.Zs + 1.2f * (1f - dropIn) - 0.9f * Mathf.Sin(Mathf.PI * eq) });
                fi.Smear = Mathf.Sin(Mathf.PI * q);
                if (q > 0.3f && q < 0.7f && !fi.Shook) { fi.Shook = true; CameraKick.Kick(new Vector2(-fi.Side, -0.4f).normalized, 0.14f); }
                if (!fi.HitP && fi.Z < 0.8f && Vector2.Distance(player, fi.At) < T.FistW / 2f + 0.2f)
                    if (HitPlayer(T.SwatFraction, fi.At - new Vector2(-fi.Side, 0f))) fi.HitP = true;
                if (fi.Z < 0.6f && Roll() < dt * 20f && _look != null) _look.Dust(fi.At, 0.5f);
                if (q >= 1f) { fi.St = FistSt.Recover; fi.T = 0f; fi.EndP = fi.P; fi.Smear = 0f; }
            }
            if (fi.St == FistSt.Recover)
            {
                // the body untwists and the arm comes back up over its own side
                fi.T += dt;
                float q = Mathf.Clamp01(fi.T / T.SweepRecover), e = q * q * (3f - 2f * q);
                var mid = LerpPose(fi.EndP, fi.HomeP, e);
                mid.Zh += 1.4f * Mathf.Sin(Mathf.PI * e);
                SetPose(fi, mid);
                if (q >= 1f)
                {
                    fi.St = FistSt.Home; fi.At = fi.Spot; fi.Z = T.Hover; fi.Tell = -1;
                    if (_look != null) _look.Swatting(fi, false);
                    _sweepI++; _sweepGap = T.SweepGap;
                }
            }
            _lean = LeanOf();
        }

        /// <summary>The pose of a swatting arm: the hand's angle round the pivot, its distance, its height, and the
        /// shoulder's height. The shoulder sits on the same line from the pivot, placed so the arm from shoulder to
        /// hand is ALWAYS SwatArm long: the reach comes from the body leaning, never from stretching.</summary>
        Pose HomePose(Fist f)
        {
            var c = T.SwatPivot;
            float dx = f.Spot.x - c.x, dy = c.y - f.Spot.y;
            return new Pose { A = Mathf.Atan2(dx, dy), R = Mathf.Sqrt(dx * dx + dy * dy), Zh = T.Hover, Zs = 7.6f };
        }

        static Pose LerpPose(Pose a, Pose b, float e)
            => new() { A = a.A + (b.A - a.A) * e, R = a.R + (b.R - a.R) * e, Zh = a.Zh + (b.Zh - a.Zh) * e, Zs = a.Zs + (b.Zs - a.Zs) * e };

        static void SetPose(Fist f, Pose p)
        {
            var c = T.SwatPivot;
            float dz = Mathf.Max(0f, p.Zs - p.Zh), horiz = Mathf.Sqrt(Mathf.Max(0f, T.SwatArm * T.SwatArm - dz * dz));
            float rs = p.R - horiz, sa = Mathf.Sin(p.A), ca = Mathf.Cos(p.A);
            f.P = p;
            f.At = new Vector2(c.x + p.R * sa, c.y - p.R * ca);
            f.Z = p.Zh;
            f.Sh = new Vector3(c.x + rs * sa, c.y - rs * ca, p.Zs);
        }

        /// <summary>The torso goes with it: twisting toward the swing and dropping as the shoulder lunges low.</summary>
        Vector2 LeanOf()
        {
            foreach (var f in _fists)
                if (f.St == FistSt.Sweep || f.St == FistSt.Recover)
                    return new Vector2(f.Sh.x * 0.55f, -Mathf.Max(0f, 7.6f - f.Sh.z) * 0.6f);
            return _lean * 0.85f;
        }

        /// <summary>GROUND PUNCHES (the user's note): in the last stand the fists take the stomps' place - each
        /// comes down on its own spot with the stomp's tells, landing closed with fresh marks.</summary>
        void StepPunches(float dt, Vector2 player)
        {
            if (_punchI < 0)
            {
                int red = Coin() ? 0 : 1, first = Coin() ? 0 : 1;
                for (int i = 0; i < _fists.Count; i++)
                {
                    var f = _fists[i];
                    f.Mark = i == red ? ColossusPainter.Mark.Red : ColossusPainter.Mark.Lime;
                    f.Dealt = f.Healed = 0f; f.DownT = f.OpenT = 0f; f.Open = false; f.Hits = 0;
                }
                _punchOrder[0] = first; _punchOrder[1] = 1 - first;
                _punchI = 0; _punchGap = 0f;
            }
            if (_punchI < 2)
            {
                var f = _fists[_punchOrder[_punchI]];
                if (_punchGap > 0f) { _punchGap -= dt; return; }
                if (f.St != FistSt.Punch)
                {
                    f.St = FistSt.Punch; f.T = 0f; f.Dur = TellSeconds;
                    f.Wave = B >= T.WaveFromBand && _cycle++ % 2 == 1;
                    if (f.Wave) { f.Gaps = Gaps(); f.Tell = AddTell(new Tell { Kind = TellKind.Lane, At = f.At, Gaps = f.Gaps, Owner = 10 + _fists.IndexOf(f) }); }
                    else f.Tell = AddTell(new Tell { Kind = TellKind.Disc, At = f.At, Radius = T.BlastRadius, Owner = 10 + _fists.IndexOf(f) });
                }
                f.T += dt;
                float p = Mathf.Clamp01(f.T / f.Dur);
                if (f.Tell >= 0 && f.Tell < _tells.Count) _tells[f.Tell].P = p;
                f.Z = p < 0.75f ? T.Hover + (T.PunchPeak - T.Hover) * Mathf.Sin(p / 0.75f * Mathf.PI / 2f) : T.PunchPeak * Mathf.Pow(1f - (p - 0.75f) / 0.25f, 0.6f);
                if (p >= 1f)
                {
                    f.Z = 0f; f.St = FistSt.Down; SpendTell(f.Tell); f.Tell = -1;
                    CameraKick.Kick(Vector2.down, 0.2f);
                    Sfx.Play(Sound.ColossusStomp, f.At);
                    if (_look != null) _look.Dust(f.At, 1.4f);
                    if (f.Wave) ReleaseWaves(f.At, f.Gaps);
                    else if (Vector2.Distance(player, f.At) < T.BlastRadius) HitPlayer(T.StompFraction, f.At);
                    _parts[2 + _fists.IndexOf(f)].Body.enabled = true;
                    if (_look != null) _look.Closed(f);
                    _punchI++; _punchGap = T.PunchGap;
                }
                return;
            }
            if (AllFists(FistSt.Down) && _waves.Count == 0)
            {
                foreach (var f in _fists) f.DownT = 0f;
                _sweepI = -1; _punchI = -1;
                _reclenches = 0; _reclenchTimer = T.ReclenchEvery;
                _phaseStartHp = Health.Current;
                _stop = PalmStop();
            }
        }

        // ------------------------------------------------------------------ the player

        /// <summary>A MECHANIC hit: a share of the player's own max health, mitigated by Take (Boss rule 3). False
        /// if it could not land (a dash's i-frames), so a ring can still catch them on a later frame.</summary>
        bool HitPlayer(float frac, Vector2 from)
        {
            var hp = PlayerHp;
            if (hp == null || hp.IsDead || hp.Immune) return false;
            var dir = PlayerFeet - from;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.down;
            hp.Take(new DamageInfo(hp.Max * frac * (_power ? T.PowerScale : 1f), ElementType.Earth, gameObject)
            {
                IgnoresHeat = true,
                Knockback = dir * T.Knockback,
            });
            return true;
        }

        // ------------------------------------------------------------------ death

        /// <summary>Called by the bar's Died (via GameBootstrap's DeathPicture) - see <see cref="ColossusLook.Felled"/>.</summary>
        public bool Dying => _dying;
    }

    /// <summary>
    /// A place the Colossus can be struck - a foot or a fist. Its own Health (so a blow numbers, flashes and
    /// sounds where it lands, and a swing aimed at it finds it) passes every landed blow to the Colossus's bar
    /// and is filled again; nothing it takes is counted twice. It IS a Boss, so everything that asks "is this a
    /// boss?" of what it hit (no displacing it, no pulling it) gets the right answer.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class ColossusPart : Boss
    {
        /// <summary>A part's own pool, filled again after every blow. Small enough that a float still holds a
        /// fraction of a point at it (at 1e7 it rounded every blow to whole points and a cut could be missed).</summary>
        const float Deep = 1e5f;
        [SerializeField] Colossus _owner;
        [SerializeField] int _index;
        public int Index => _index;
        public BoxCollider2D Body;
        public override string DisplayName => _owner != null ? _owner.DisplayName : "";
        public override string PhaseLabel => _owner != null ? _owner.PhaseLabel : "";

        public static ColossusPart Make(Colossus owner, int index, Transform parent, Vector2 at, Vector2 size, Vector2 offset)
        {
            var go = new GameObject(index < 2 ? "colossus.foot" : "colossus.fist");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var p = go.AddComponent<ColossusPart>();
            p._owner = owner; p._index = index;
            p.Body = go.AddComponent<BoxCollider2D>();
            p.Body.size = size; p.Body.offset = offset;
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
            Health.Immune = !_owner.PartOpen(_index) && !(_owner.Dormant && _index < 2) && !StandingFoot;
            if (Health.BlocksHit == null) Health.BlocksHit = info => _owner == null || _owner.Struck(this, info);
            if (Health.ModifyIncoming == null) Health.ModifyIncoming = amount => _owner != null ? Mathf.Min(amount * _owner.FootScale(_index), _owner.Room) : amount;
        }

        /// <summary>A foot outside its window still clangs (it is there to be struck, just not hurt).</summary>
        bool StandingFoot => _owner != null && _index < 2 && !_owner.Dormant && _owner.Fists.Count == 0 && _owner.KneelK <= 0f && !_owner.Dying;

        void Landed(DamageInfo info)
        {
            if (Health == null) return;
            float taken = Deep - Health.Current;
            Health.Restore(Deep);
            if (_owner != null) _owner.Took(this, taken, info.Tick);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Health != null) Health.Damaged -= Landed;
        }
    }
}
