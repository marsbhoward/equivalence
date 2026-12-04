using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Audio;
using Convergence.Hazards;
using T = Convergence.Core.Tuning.Manticore;

namespace Convergence.Bosses
{
    /// <summary>
    /// THE MANTICORE (the user's "Charger", 2026-11-30; fight mocks 1-3 and looks 1-2 signed off 2026-12-04 -
    /// BOSSES.md "The Manticore", the rounds in BOSSES-PLANNED.md). A winged lion, ash and black, ram's horns, a scar
    /// across one eye, a scorpion's tail. Every number is in <see cref="Tuning.Manticore"/>.
    ///
    ///     THE CYCLE    it stalks to a spot facing the player, POWERS UP - its eyes brighten in uneven steps and it
    ///                  goes on the brightest - and CHARGES in a straight line at where the player stood, on past it
    ///     COLUMNS      four. A charge into one dazes it and cracks the column; the second (third, enraged) knocks it
    ///                  OPEN for the window, the only time it can be hurt - a blow while shut clangs. A column takes
    ///                  three charges, breaks, and stands again. Each standing column turns lines on the floor, the
    ///                  spire's (1 at band 1, 2 at 2-3, 4 at 4)
    ///     AFTER        every charge's end: it STAMPS a ring round itself, then its tail SWEEPS the cone behind it
    ///     VENOM        every other cycle the tail spits globs that land as pools; a second in one adds a stack (cap
    ///                  5) that slows and poisons, worn off after leaving
    ///     THE ROARS    at two-thirds and a third; from the first its wings beat every third cycle, carrying the player
    ///                  toward the nearest pool unless they stand still (BRACE); at a third it is enraged
    ///     THE LADDER   band 1 faster; 2 more globs, longer pools; 3 a false step in the eyes; 4 a charge that meets
    ///                  nothing turns and goes again
    ///
    /// Driven from ONE coroutine that checks its token; the state is the mock's, frame by frame.
    /// </summary>
    public class Manticore : Boss
    {
        public enum St { Waiting, Stalk, Wings, Power, Charge, Dazed, Stagger, Open, Stamp, Sweep, Roar }

        [Serializable] public class Glob { public Vector2 From, To; public float T; public bool Landed; }
        [Serializable] public class Pool { public Vector2 At; public float T, Life; public int Seed; }

        public override string DisplayName => "THE MANTICORE";
        public override string PhaseLabel => _st switch
        {
            St.Open => "OPEN",
            St.Power or St.Charge => "CHARGING",
            St.Dazed => $"DAZED · {_hits} / {Needed}",
            St.Roar => _enraged ? "ENRAGED" : "ROARING",
            St.Wings => "WINGS",
            _ => _hits > 0 ? $"STALKING · {_hits} / {Needed}" : "STALKING",
        };
        public override bool HoldsCamera => true;
        public override bool ReadsShut => _st != St.Open;

        // what the pictures read
        public St State => _st;
        public float StateT => _t;
        public Vector2 At => _at;
        public int Facing => _face;
        public float Eye => _eye;
        public bool Feinting => _dimmed;
        public Vector2 ChargeDir => _dir;
        public IReadOnlyList<Glob> Globs => _globs;
        public IReadOnlyList<Pool> Pools => _pools;
        public int Stacks => _stacks;
        public Vector2 PlayerAt => PlayerFeet;
        public float StampP => _st == St.Stamp ? Mathf.Clamp01(_t / T.StampTell) : -1f;
        public float SweepP => _st == St.Sweep ? Mathf.Clamp01(_t / T.SweepTell) : -1f;
        public float SweepAngle => _sweepA;
        public float Flash => _flash;
        public float StampFlash => _stampFlash;
        public float SweepFlash => _sweepFlash;
        public Vector2 TellAt => _tellAt;
        public bool Enrage => _enraged;
        public int BandNow => B;
        public int Lines => T.Lines[B];
        public bool Dying => _dying;

        public bool ColumnStanding(int i) => _cols != null && i >= 0 && i < _cols.Length && _cols[i] != null && !_cols[i].Broken;
        public Vector2 ColumnAt(int i) => new(T.ColumnX[i], T.ColumnY[i]);
        public float LineAngle(int column, int line) => (_spin[column] + 360f * line / Mathf.Max(1, Lines)) * Mathf.Deg2Rad;
        public static float ColumnR => Column.RadiusFor(ColumnSize.Medium);

        [SerializeField] St _st = St.Waiting;
        [SerializeField] float _t, _pause, _eye, _flash, _stampFlash, _sweepFlash, _sweepA, _run, _runTo, _winStart, _feintAt;
        [SerializeField] Vector2 _at, _spot, _dir, _tellAt;
        [SerializeField] int _face = 1, _cycle, _hits, _roared, _seed, _rolls, _stepI, _n, _feint = -1, _stacks;
        [SerializeField] float[] _steps = new float[8];
        [SerializeField] bool _enraged, _wingsNext, _hitPlayer, _again, _dimmed, _dying, _started;
        [SerializeField] List<Glob> _globs = new();
        [SerializeField] List<Pool> _pools = new();
        [SerializeField] Column[] _cols = new Column[4];
        [SerializeField] int[] _colCharges = new int[4];
        [SerializeField] float[] _rebuild = new float[4], _spin = new float[4], _cool = new float[16];
        [SerializeField] float _inPool, _outPool, _poison;
        [SerializeField] Transform _room;
        [SerializeField] ManticoreLook _look;
        System.Random _rng;

        int B => Mathf.Clamp(Band, 0, T.TopBand);
        int Needed => _enraged ? T.HitsEnraged : T.HitsToOpen;
        Health PlayerHp => Target != null ? Target.GetComponent<Health>() : null;
        Vector2 PlayerFeet => Target != null ? ReleaseCanvas.Feet(Target) : new Vector2(0f, -99f);

        float Roll() { _rng ??= new System.Random(unchecked(_seed * 7919 + _rolls * 31)); _rolls++; return (float)_rng.NextDouble(); }
        float Range(float a, float b) => a + (b - a) * Roll();

        // ------------------------------------------------------------------ spawn

        public static Manticore Spawn(Vector2 at, Transform target, Transform parent, int floor)
        {
            var start = new Vector2(0f, 3f);
            var b = CreateBody<Manticore>("boss.manticore", start, target, parent, floor, T.BodyR, T.Hp);
            b._seed = NextSeed;
            b._at = start;
            b.Health.Immune = false;                 // shut, a blow is MET (it clangs): BlocksHit, not immunity
            if (b.BodyCollider != null) { b.BodyCollider.enabled = true; b.BodyCollider.offset = new Vector2(0f, 0.55f); }

            var room = new GameObject("manticore.room");
            room.transform.SetParent(parent, false);
            b._room = room.transform;
            for (int i = 0; i < 4; i++) { b.Raise(i); b._spin[i] = i * 40f; }
            b._look = ManticoreLook.Build(b, b._room);
            b.Hook();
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

        /// <summary>It falls: the look is handed to the floor (it outlives this body, destroyed this frame).</summary>
        public override void DeathPicture()
        {
            _dying = true;
            if (_look != null) { _look.Fall(this); _look = null; }
            // the columns stay standing where it fell, until the floor is cleared
            if (GameBootstrap.FloorRoot != null)
                for (int i = 0; i < _cols.Length; i++) if (_cols[i] != null && !_cols[i].Broken) _cols[i].transform.SetParent(GameBootstrap.FloorRoot, true);
        }

        /// <summary>The delegates: lost to a domain reload, so asked for again each frame.</summary>
        void Hook()
        {
            if (Health == null) return;
            Health.Immune = false;
            if (Health.BlocksHit == null) Health.BlocksHit = _ => _st != St.Open || _dying;
        }

        void Update() => Hook();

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
            _flash -= dt; _stampFlash -= dt; _sweepFlash -= dt;
            StepColumns(dt);
            var player = PlayerFeet;
            if (!_started)
            {
                _face = player.x >= _at.x ? 1 : -1;
                _pause += dt;
                if (_pause >= T.StartPause) { _started = true; NextCycle(player); }
            }
            else StepBody(dt, player);
            StepGlobs(dt);
            StepPools(dt, player);
            StepLines(dt, player);
            transform.position = _at;
        }

        void StepBody(float dt, Vector2 player)
        {
            _t += dt;
            // the roars, at two-thirds and a third - never mid-charge or mid-window
            for (int i = 0; i < 2; i++)
                if (_roared == i && Health.Current <= Health.Max * T.RoarAt[i] && _st != St.Open && _st != St.Charge) { DoRoar(i); return; }

            switch (_st)
            {
                case St.Stalk:
                {
                    var d = _spot - _at;
                    if (d.magnitude > 0.1f) _at += d * Mathf.Min(1f, T.StalkSpeed * dt / d.magnitude);
                    _face = player.x >= _at.x ? 1 : -1;
                    if (_t >= T.Stalk)
                    {
                        if (_wingsNext) { _wingsNext = false; Go(St.Wings); Sfx.Play(Sound.Gust, _at, 0.8f); }
                        else PowerUp(false);
                    }
                    break;
                }
                case St.Wings:
                {
                    _face = player.x >= _at.x ? 1 : -1;
                    if (_t - dt < T.WingFlourish && _t >= T.WingFlourish) Beat(player);
                    if (_t >= T.WingFlourish + T.WingTime + 0.2f) PowerUp(false);
                    break;
                }
                case St.Power:
                {
                    _face = player.x >= _at.x ? 1 : -1;
                    int was = _stepI;
                    while (_stepI < _n && _t >= _steps[_stepI]) _stepI++;
                    if (_stepI > was) Sfx.Play(Sound.ManticoreEye, Mathf.Clamp(3 - (_n - _stepI), 0, 3), _at);   // the last step is always the highest note
                    _dimmed = _feint > 0 && _t >= _feintAt && _t < _steps[_feint];
                    _eye = (_stepI - (_dimmed ? 1 : 0)) / (float)Mathf.Max(1, _n);
                    if (_stepI >= _n && _t >= _steps[_n - 1] + T.GoAfter) Release(player);
                    break;
                }
                case St.Charge: StepCharge(dt, player); break;
                case St.Dazed: if (_t >= T.Daze) Stamp(); break;
                case St.Stagger: if (_t >= T.Stagger) Stamp(); break;
                case St.Open:
                    if (_t >= T.Open || WindowSpent) { Health.Floor = 0f; Sfx.Play(Sound.Seal, _at, 0.7f); Stamp(); }
                    break;
                case St.Stamp:
                    if (_t >= T.StampTell)
                    {
                        _stampFlash = 0.22f;
                        CameraKick.Kick(Vector2.down, 0.2f);
                        Sfx.Play(Sound.Slam, _at, 0.9f);
                        if (Vector2.Distance(player, _at) < T.StampR) HitPlayer(T.StampFraction, _at, ElementType.Earth);
                        // then the tail sweeps the cone behind it
                        _sweepA = _face > 0 ? Mathf.PI : 0f;
                        Go(St.Sweep);
                    }
                    break;
                case St.Sweep:
                    if (_t >= T.SweepTell)
                    {
                        _sweepFlash = 0.22f;
                        Sfx.Play(Sound.Swipe, _at, 0.9f);
                        var d = player - _at;
                        float da = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, _sweepA * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        if (d.magnitude < T.SweepR && da < T.SweepHalf) HitPlayer(T.SweepFraction, _at, ElementType.Earth);
                        NextCycle(player);
                    }
                    break;
                case St.Roar:
                    if (_t >= T.Roar) NextCycle(player);
                    break;
            }
        }

        void Go(St s) { _st = s; _t = 0f; }

        void NextCycle(Vector2 player)
        {
            _cycle++; Go(St.Stalk); _hitPlayer = false; _again = false; _eye = 0f; _dimmed = false;
            // a spot to charge from: off the player, on its own side of the room
            float a = Mathf.Atan2(_at.y - player.y, _at.x - player.x) + (Roll() - 0.5f) * 0.9f;
            var ext = Arena.HalfExtents;
            _spot = new Vector2(Mathf.Clamp(player.x + Mathf.Cos(a) * T.StalkSpot, -ext.x + 1.5f, ext.x - 1.5f),
                                Mathf.Clamp(player.y + Mathf.Sin(a) * T.StalkSpot, -ext.y + 1.2f, ext.y - 2.6f));
            if (_cycle % 2 == 0) Spit(player);
            if (_roared > 0 && _cycle % T.WingsEvery == 0) _wingsNext = true;
        }

        void PowerUp(bool again)
        {
            _n = again ? 1 : T.StepsMin[B] + Mathf.Min(T.StepsMax[B] - T.StepsMin[B], (int)(Roll() * (T.StepsMax[B] - T.StepsMin[B] + 1)));
            _n = Mathf.Clamp(_n, 1, _steps.Length);
            float at = 0f;
            for (int i = 0; i < _n; i++) { at += again ? T.DoubleWind : Range(T.StepGapMin, T.StepGapMax); _steps[i] = at; }
            _stepI = 0; _eye = 0f; _feint = -1; _dimmed = false;
            // THE FALSE STEP: once, the eyes fall back a step before going on (a step more to wait for)
            if (!again && B >= T.FeintFromBand && _n >= 2 && Roll() < T.FeintChance)
            {
                _feint = 1 + Mathf.Min(_n - 2, (int)(Roll() * (_n - 1)));
                float extra = Range(T.StepGapMin, T.StepGapMax);
                for (int i = _feint; i < _n; i++) _steps[i] += extra * 2f;
                _feintAt = _steps[_feint - 1] + extra;
            }
            Go(St.Power);
            Sfx.Play(Sound.Growl, _at, 0.7f);
        }

        void Release(Vector2 player)
        {
            var d = player - _at;
            if (d.sqrMagnitude < 0.01f) d = new Vector2(_face, 0f);
            _dir = d.normalized;
            _run = 0f; _runTo = d.magnitude + T.Overshoot; _hitPlayer = false;
            _face = _dir.x >= 0f ? 1 : -1;
            _eye = 1f; _dimmed = false;
            Go(St.Charge);
            CameraKick.Kick(_dir, 0.1f);
            Sfx.Play(Sound.Charge, _at);
        }

        void StepCharge(float dt, Vector2 player)
        {
            float v = T.Speed[B], step = v * dt;
            var next = _at + _dir * step;
            // through the player: once a charge, knocked aside
            if (!_hitPlayer)
            {
                var off = player - next;
                if (new Vector2(off.x, off.y * 1.2f).magnitude < T.BodyR + T.HitR && HitPlayer(T.ChargeFraction, _at - _dir, ElementType.Earth))
                    _hitPlayer = true;
            }
            for (int i = 0; i < 4; i++)
                if (ColumnStanding(i) && Vector2.Distance(next, ColumnAt(i)) < ColumnR + T.BodyR) { EndCharge(i); return; }
            var ext = Arena.HalfExtents;
            if (Mathf.Abs(next.x) > ext.x - 1.1f || next.y > ext.y - 1.4f || next.y < -ext.y + 0.8f)
            {
                _at = new Vector2(Mathf.Clamp(next.x, -ext.x + 1.1f, ext.x - 1.1f), Mathf.Clamp(next.y, -ext.y + 0.8f, ext.y - 1.4f));
                EndCharge(-2); return;
            }
            _at = next; _run += step;
            if (_run >= _runTo) EndCharge(-1);
        }

        /// <summary>A charge ends: <paramref name="column"/> the column it met, -1 nothing (a skid), -2 the room's edge.</summary>
        void EndCharge(int column)
        {
            if (column >= 0)
            {
                CrackColumn(column);
                CameraKick.Kick(_dir, 0.35f);
                Sfx.Play(Sound.Slam, _at, 1.1f);
                _hits++;
                if (_hits >= Needed)
                {
                    _hits = 0; Go(St.Open);
                    OpenWindow();
                    if (BodyCollider != null) { BodyCollider.enabled = true; }
                    Health.Immune = false;
                }
                else { Go(St.Dazed); Sfx.Play(Sound.Thud, _at, 0.6f); }
            }
            else if (column == -2) { Go(St.Stagger); CameraKick.Kick(_dir, 0.2f); Sfx.Play(Sound.Thud, _at); }
            else if (B >= T.DoubleFromBand && !_again)
            {
                // THE SECOND CHARGE: nothing met, so it wheels round and goes again at once
                _again = true; PowerUp(true);
            }
            else { Go(St.Stagger); _t = -T.Skid + T.Stagger; }
            if (_look != null) _look.Ended(column);
        }

        void Stamp() { _tellAt = _at; Go(St.Stamp); Sfx.Play(Sound.Growl, _at, 0.5f); }

        void DoRoar(int i)
        {
            _roared = i + 1; Go(St.Roar); _eye = 0.6f;
            if (i == 1 && !_enraged) { _enraged = true; Enraged = true; Sfx.Play(Sound.Enrage, _at); }
            Sfx.Play(Sound.Roar, _at, 1.1f);
            CameraKick.Kick(Vector2.up, 0.3f);
            _wingsNext = true;
        }

        // ------------------------------------------------------------------ the wings (from the first roar)

        void Beat(Vector2 player)
        {
            Sfx.Play(Sound.Gust, _at, 1.1f);
            CameraKick.Kick(Vector2.down, 0.15f);
            if (Target == null) return;
            var pc = Target.GetComponent<Convergence.Player.PlayerController>();
            if (pc == null) return;
            // BRACE (the user's pick): standing still holds; moving or dashing, the beat carries you
            if (Controls.Move.sqrMagnitude < 0.01f && !pc.Dashing) { if (_look != null) _look.Braced(); return; }
            Vector2 to = _at;
            float best = float.MaxValue;
            foreach (var p in _pools) { float d = (p.At - player).sqrMagnitude; if (d < best) { best = d; to = p.At; } }
            var dir = to - player;
            float dist = Mathf.Min(T.WingPull, dir.magnitude);
            if (dist > 0.05f) pc.Shove(dir.normalized, dist, T.WingTime);
        }

        // ------------------------------------------------------------------ the columns

        void Raise(int i)
        {
            var c = Column.Spawn(ColumnAt(i), ColumnSize.Medium, cracked: true, _room, hp: 1e6f);
            var hp = c.GetComponent<Health>();
            if (hp != null) hp.Immune = true;       // only its charges mark them
            _cols[i] = c; _colCharges[i] = 0; _rebuild[i] = 0f;
        }

        void CrackColumn(int i)
        {
            var c = _cols[i];
            if (c == null) return;
            _colCharges[i]++;
            if (_colCharges[i] >= T.ColumnCharges) { c.Break(); _rebuild[i] = T.Rebuild; }
            else
            {
                TexelFx.Rubble(c.transform.position, TexelFx.RubbleOf(true), c.DrawnHeight * 0.6f, 6, 0.8f);
                Sfx.Play(Sound.Chip, c.transform.position, 1.2f);
            }
        }

        void StepColumns(float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_cols[i] != null && !_cols[i].Broken)
                {
                    _cols[i].Shake(_colCharges[i] > 0 && _t < 0.25f && (_st == St.Dazed || _st == St.Open) ? (Mathf.Sin(Time.time * 70f) > 0f ? 1 : -1) : 0);
                    continue;
                }
                if (_dying) continue;
                _rebuild[i] -= dt;
                if (_rebuild[i] <= 0f && Vector2.Distance(PlayerFeet, ColumnAt(i)) > ColumnR + 0.6f && Vector2.Distance(_at, ColumnAt(i)) > ColumnR + T.BodyR)
                {
                    Raise(i);
                    TexelFx.Rubble(ColumnAt(i), TexelFx.RubbleOf(true), 0.4f, 8, 0.9f);
                    Sfx.Play(Sound.Grind, ColumnAt(i), 0.7f);
                }
            }
        }

        // ------------------------------------------------------------------ the lines (the spire's)

        void StepLines(float dt, Vector2 player)
        {
            int n = Lines;
            for (int i = 0; i < 4; i++)
            {
                _spin[i] += (i % 2 == 0 ? 1f : -1f) * T.LineSpin * dt;
                if (n == 0 || !ColumnStanding(i) || _dying) continue;
                var c = ColumnAt(i);
                var r = player - c;
                for (int k = 0; k < n; k++)
                {
                    int ci = i * 4 + k;
                    _cool[ci] = Mathf.Max(0f, _cool[ci] - dt);
                    float a = LineAngle(i, k), ux = Mathf.Cos(a), uy = Mathf.Sin(a);
                    float along = r.x * ux + r.y * uy, across = Mathf.Abs(r.x * uy - r.y * ux);
                    if (_cool[ci] <= 0f && along > ColumnR && along < T.LineReach && across < T.LineHalfWidth + 0.2f
                        && HitPlayer(T.LineFraction, c, ElementType.Fire, false))
                        _cool[ci] = T.LineCool;
                }
            }
        }

        // ------------------------------------------------------------------ the venom

        void Spit(Vector2 player)
        {
            int n = T.Globs[B];
            var ext = Arena.HalfExtents;
            var mouth = _at + new Vector2(-_face * 1.2f, 1.9f);
            for (int i = 0; i < n; i++)
            {
                float a = Roll() * Mathf.PI * 2f, d = i == 0 ? 0.3f : Range(1f, 3.2f);
                var to = new Vector2(Mathf.Clamp(player.x + Mathf.Cos(a) * d, -ext.x + 1f, ext.x - 1f),
                                     Mathf.Clamp(player.y + Mathf.Sin(a) * d, -ext.y + 0.6f, ext.y - 1.2f));
                _globs.Add(new Glob { From = mouth, To = to, T = -i * T.GlobStagger });
            }
            Sfx.Play(Sound.Spit, _at);
        }

        void StepGlobs(float dt)
        {
            for (int i = _globs.Count - 1; i >= 0; i--)
            {
                var g = _globs[i];
                g.T += dt;
                if (g.T < T.GlobFlight) continue;
                float life = T.PoolLife * (B >= T.LongPoolsFromBand ? T.LongPoolMul : 1f);
                _pools.Add(new Pool { At = g.To, Life = life, Seed = _seed + _rolls + i * 13 });
                Sfx.Play(Sound.Bubbling, g.To, 0.5f);
                _globs.RemoveAt(i);
            }
        }

        void StepPools(float dt, Vector2 player)
        {
            bool inPool = false;
            for (int i = _pools.Count - 1; i >= 0; i--)
            {
                var p = _pools[i];
                p.T += dt;
                if (p.T >= p.Life) { _pools.RemoveAt(i); continue; }
                var d = player - p.At;
                if (new Vector2(d.x, d.y * 1.3f).magnitude < T.PoolR) inPool = true;
            }
            var hp = PlayerHp;
            if (inPool && hp != null && !hp.IsDead)
            {
                _outPool = 0f; _inPool += dt;
                if (_stacks == 0 || _inPool >= T.StackEvery) { _inPool = 0f; if (_stacks < T.VenomCap) { _stacks++; Sfx.Play(Sound.Hiss, player, 0.4f); } }
            }
            else { _inPool = 0f; _outPool += dt; if (_outPool >= T.WearOff) _stacks = 0; }
            if (_stacks > 0 && Target != null)
            {
                StatusEffects.Get(Target.gameObject).ApplySlow(0.2f, 1f - T.SlowPer * _stacks);
                _poison += dt;
                if (_poison >= 0.5f)
                {
                    _poison -= 0.5f;
                    if (hp != null && !hp.IsDead && !hp.Immune)
                        hp.Take(new DamageInfo(hp.Max * T.PoisonFraction * 0.5f * _stacks, ElementType.Water, gameObject) { IgnoresHeat = true, Tick = true });
                }
            }
        }

        // ------------------------------------------------------------------ the player

        /// <summary>A MECHANIC hit: a share of the player's own max health (Boss rule 3). False if it could not land
        /// (a dash's i-frames), so a later frame may still catch them.</summary>
        bool HitPlayer(float frac, Vector2 from, ElementType el, bool push = true)
        {
            var hp = PlayerHp;
            if (hp == null || hp.IsDead || hp.Immune) return false;
            var dir = PlayerFeet - from;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.down;
            hp.Take(new DamageInfo(hp.Max * frac, el, gameObject) { IgnoresHeat = true, Knockback = push ? dir * T.Knockback : Vector2.zero });
            return true;
        }
    }
}
