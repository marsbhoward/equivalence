using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Audio;
using T = Convergence.Core.Tuning.Darwin;

namespace Convergence.Bosses
{
    /// <summary>
    /// DARWIN (the user's planned mini-boss; fight mocks 1-3 and looks 1-4 signed off 2026-12-05 - BOSSES-PLANNED.md
    /// "Darwin", BOSSES.md "Darwin"). A warrior who failed to reach the Stone. Every number is in <see cref="Tuning.Darwin"/>.
    ///
    ///     THE PARTS     a sword-spear, a shield and a helmet, each with a bar, broken by WHERE you hit: the shield from in
    ///                   front, the spear while it is planted, the helmet from behind (always, openings included). Blows on
    ///                   a part chip its own bar (none from the shield, half from the spear, all from the helmet). The
    ///                   first break takes a fifth of its bar. A break is a MOMENT (it reels, the piece flies off) and the
    ///                   piece is GONE: it fights on with what it still holds
    ///     THE OPENING   everything it has: two swings (then the spear planted), a sweep, the bash, pommel into a quick,
    ///                   a double quick, the poke, an overhead that plants the spear, a short charge and a slow throw
    ///     HELMET GONE   the hunter: a ricochet throw, dashes, then it braces to catch the shield, open; a third finisher
    ///                   meets its spin
    ///     SHIELD GONE   reckless: faster, longer reach, strings of a rolled length one into the next until it is WINDED
    ///                   (open); half a blow reaches it mid-string; from range the javelin, open while it flies home
    ///     SPEAR GONE    the shield fighter: it herds you to an edge and charges to pin you there; quick ricochet throws
    ///                   (parry one back and it is knocked flat); the shove when crowded, the slam if you stay; a finisher
    ///                   breaks its guard; it reaches for you once a phase
    ///     BOTH WEAPONS  reckless with fists; ALL THREE: the last stand, open throughout, grabs sooner
    ///     IT ADAPTS     at each break, to what you did most since the last: from behind (it turns fast and spins), shots
    ///                   (it closes faster), parries (it feints more)
    ///
    /// Driven from ONE coroutine that checks its token; the state is the mock's, frame by frame.
    /// </summary>
    public class Darwin : Boss, IClashes
    {
        public enum Kit { Base, Hunter, Reckless, Fighter, Brawl, Last }
        public enum Part { Spear, Shield, Helm }
        public enum St
        {
            Waiting, Beat, Approach, Swing, Swung, Planted, Bash, ThrowTell, Move, MoveGap, GrabTell, Grabbed, Backspin,
            Flat, Herd, ChargeTell, Charge, Skid, GuardBreak, Slam, Shove, Chase, Fatigue, Pull, DashGap, DashTell, Dash,
            ToCatch, Catch, Reel,
        }
        public enum Mv { Quick, Quick2, Delayed, Feint, Pommel, Poke, Sweep, Overhead, Javelin, Jab, Hook, Haymaker }
        public enum Habit { None, Behind, Shots, Parry }

        /// <summary>A floor warning: a cone, a line or a disc, filling to the blow (<see cref="P"/>), then a flash.</summary>
        [Serializable] public class Tell
        {
            public int Kind;             // 0 cone, 1 line, 2 disc
            public Vector2 At;
            public float A, R, Half, P, Flash;
            public bool Done, Violet;
        }

        /// <summary>The shield in flight along its ricochet path, then home; parried, it flies back into him.</summary>
        [Serializable] public class Flying
        {
            public List<Vector2> Path = new();
            public int I = 1;
            public Vector2 At;
            public bool Back, Rebound, HitP;
            public float Speed, Spin;
        }

        /// <summary>A piece breaking off, for the look to throw across the floor.</summary>
        [Serializable] public class Broke { public Part Part; public Vector2 At; public int Face; public float T; }

        public override string DisplayName => "DARWIN";
        public override string PhaseLabel
        {
            get
            {
                string open = Open() >= 1f ? " · OPEN" : "";
                return _st switch
                {
                    St.Beat => (_lastBroke.HasValue ? _lastBroke.Value switch { Part.Spear => "SPEAR", Part.Shield => "SHIELD", _ => "HELMET" } : "") + " BROKEN",
                    St.Fatigue => "WINDED" + open,
                    St.Flat => "KNOCKED FLAT" + open,
                    St.Skid => "SKIDDING" + open,
                    St.GuardBreak => "GUARD BROKEN" + open,
                    St.Pull => "CALLING THE SPEAR" + open,
                    St.Catch => "CAUGHT IT" + open,
                    _ => _kit switch
                    {
                        Kit.Hunter => "HUNTING",
                        Kit.Reckless => "RECKLESS",
                        Kit.Fighter => "PRESSING",
                        Kit.Brawl => "BARE-HANDED",
                        Kit.Last => "LAST STAND",
                        _ => "ADVANCING",
                    },
                };
            }
        }
        public override bool HoldsCamera => true;
        public override int Parts => 3;
        public override string PartName(int i) => i == 0 ? "SPEAR" : i == 1 ? "SHIELD" : "HELMET";
        public override float PartFillAt(int i) => PartFill((Part)i);
        public override bool ReadsShut => Open() <= 0f;

        // ---- clashing: the last Tuning.Clash.WindowSeconds of a blow's tell ----
        public bool StrikeImminent => _imminent && Health != null && !Health.IsDead;
        public void Clashed() { _clashed = true; _imminent = false; }

        // ---- what the pictures read ----
        public St State => _st;
        public float StateT => _t;
        public Kit KitNow => _kit;
        public Mv MoveNow => _mv;
        public float MoveP => _st == St.Move && _tellT > 0f ? Mathf.Clamp01(_t / _tellT) : 0f;
        public Vector2 At => _at;
        public int Facing => _face;
        public bool Broken(Part p) => _broken[(int)p];
        public int BrokenMask => (_broken[0] ? 1 : 0) | (_broken[1] ? 2 : 0) | (_broken[2] ? 4 : 0);
        public float PartFill(Part p) => _broken[(int)p] ? 0f : Mathf.Clamp01(_partHp[(int)p] / Mathf.Max(1f, PartMax(p)));
        public bool Held => _held;
        public Flying Shield => _sh;
        public Vector2? SpearOut => _spearOut;
        public IReadOnlyList<Tell> Tells => _tells;
        public IReadOnlyList<Vector2> ThrowPath => _st == St.ThrowTell ? _path : null;
        public float ThrowP => _st == St.ThrowTell ? Mathf.Clamp01(_t / Mathf.Max(0.01f, _throwTell)) : 0f;
        public IReadOnlyList<Broke> Breaks => _breaks;
        public Habit Adapted => _adapt;
        public float OpenNow => Open();
        public float PartFlash => _partFlash;
        public bool Dying => _dying;
        public Vector2 PlayerAt => PlayerFeet;

        [SerializeField] St _st = St.Waiting;
        [SerializeField] Kit _kit = Kit.Base;
        [SerializeField] Mv _mv;
        [SerializeField] float _t, _pause, _tellT, _close, _closeF, _behindT, _stam, _throwCd, _shoveCd, _throwTell, _partFlash, _scale = 1f;
        [SerializeField] float _turnT, _pinAt = -1f, _throwStunAt = -1f;
        [SerializeField] Vector2 _at, _dirV;
        [SerializeField] int _face = -1, _seed, _rolls, _swings, _ci, _dashesLeft;
        [SerializeField] bool _held = true, _imminent, _clashed, _dying, _started, _phaseGrab, _carry, _hitP, _feint;
        [SerializeField] bool[] _broken = new bool[3];
        [SerializeField] float[] _partHp = new float[3];
        [SerializeField] int[] _habits = new int[4];
        [SerializeField] Habit _adapt;
        [SerializeField] List<Mv> _combo = new();
        [SerializeField] List<Tell> _tells = new();
        [SerializeField] List<Vector2> _path = new();
        [SerializeField] List<Broke> _breaks = new();
        [SerializeField] Flying _sh;
        [SerializeField] Tell _tell, _counter;
        [SerializeField] Part? _pending, _lastBroke;
        [SerializeField] Vector2? _spearOut;
        [SerializeField] Transform _room;
        [SerializeField] DarwinLook _look;
        System.Random _rng;

        int B => Mathf.Clamp(Band, 0, T.TopBand);
        Health PlayerHp => Target != null ? Target.GetComponent<Health>() : null;
        Convergence.Player.PlayerController Pc => Target != null ? Target.GetComponent<Convergence.Player.PlayerController>() : null;
        Vector2 PlayerFeet => Target != null ? ReleaseCanvas.Feet(Target) : new Vector2(0f, -99f);
        float Dist => Vector2.Distance(PlayerFeet, _at);
        bool Behind => (PlayerFeet.x - _at.x) * _face < -T.BehindX;
        bool AllBroken => _broken[0] && _broken[1] && _broken[2];
        bool Fists => _kit == Kit.Brawl || _kit == Kit.Last;
        float Speed => _adapt == Habit.Shots ? T.AdaptSpeed : 1f;
        float PartMax(Part p) => (Health != null ? Health.Max : T.Hp) * (p == Part.Spear ? T.SpearPart : p == Part.Shield ? T.ShieldPart : T.HelmPart);

        float Roll() { _rng ??= new System.Random(unchecked(_seed * 7919 + _rolls * 31)); _rolls++; return (float)_rng.NextDouble(); }

        // ------------------------------------------------------------------ spawn

        public static Darwin Spawn(Vector2 at, Transform target, Transform parent, int floor)
        {
            var start = new Vector2(0f, 2.5f);
            var b = CreateBody<Darwin>("boss.darwin", start, target, parent, floor, T.BodyR, T.Hp);
            b._seed = NextSeed;
            b._at = start;
            for (int i = 0; i < 3; i++) b._partHp[i] = b.PartMax((Part)i);
            b._stam = T.Stamina[b.B];
            if (b.BodyCollider != null) { b.BodyCollider.enabled = true; b.BodyCollider.offset = new Vector2(0f, 0.7f); }

            var room = new GameObject("darwin.room");
            room.transform.SetParent(parent, false);
            b._room = room.transform;
            b._look = DarwinLook.Build(b, b._room);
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

        public override void DeathPicture()
        {
            _dying = true;
            if (_look != null) { _look.Fall(); _look = null; }
        }

        /// <summary>The delegates: lost to a domain reload, so asked for again each frame. Hits are MET, never
        /// immune: where the blow lands decides what it does (<see cref="Route"/>).</summary>
        void Hook()
        {
            if (Health == null) return;
            Health.Immune = false;
            if (Health.BlocksHit == null) Health.BlocksHit = Route;
            if (Health.ScaleIncoming == null) Health.ScaleIncoming = _ => _scale;
        }

        void Update() => Hook();

        // ------------------------------------------------------------------ where a blow lands

        /// <summary>
        /// Health asks this first, then <see cref="Health.ScaleIncoming"/> (which reads <see cref="_scale"/>): true
        /// stops the blow (a clang - the shield, or plate with nothing to break), false lets it through at that scale.
        /// Behind it is ALWAYS the helmet while it has one; then an opening; then the front's part.
        /// </summary>
        bool Route(DamageInfo info)
        {
            _scale = 1f;
            if (_dying || _st == St.Beat || _st == St.Waiting) return true;
            float amount = info.Amount;
            if (!info.Tick)
            {
                if (Behind) _habits[(int)Habit.Behind]++;
                if (Dist > 3f) _habits[(int)Habit.Shots]++;
            }
            if (Behind && !_broken[(int)Part.Helm]) { HitPart(Part.Helm, amount); _scale = T.ChipHelm; return false; }
            float o = Open();
            if (o > 0f) { _scale = o; return false; }
            if (Behind) return true;
            if (_kit == Kit.Base && (_st == St.Planted) && !_broken[(int)Part.Spear]) { HitPart(Part.Spear, amount); _scale = T.ChipSpear; return false; }
            if ((_kit == Kit.Base || _kit == Kit.Hunter || _kit == Kit.Fighter) && _held && !_broken[(int)Part.Shield])
            {
                HitPart(Part.Shield, amount);
                // a finisher into its guard breaks it open (the shield fighter)
                if (_kit == Kit.Fighter && info.IsFinisher && _st == St.Herd && !_pending.HasValue) { Go(St.GuardBreak); Cap(); ClearTells(); }
                return true;
            }
            return true;
        }

        void HitPart(Part p, float amount)
        {
            int i = (int)p;
            if (_broken[i] || _pending.HasValue && _pending.Value == p) return;
            _partHp[i] -= amount;
            _partFlash = 0.15f;
            Sfx.Play(Sound.Chip, _at + Vector2.up * 0.8f, 0.6f);
            if (_partHp[i] <= 0f) { _partHp[i] = 0f; _pending = p; }
        }

        /// <summary>How much of a blow reaches its own bar: 0 shut, Reckless (it doesn't guard), 1 open.</summary>
        float Open()
        {
            if (_st == St.Beat || _st == St.Waiting || _dying) return 0f;
            if (_kit == Kit.Last) return 1f;
            if (_st == St.Flat) return 1f;
            switch (_kit)
            {
                case Kit.Hunter: return _st == St.Catch ? 1f : 0f;
                case Kit.Fighter: return _st == St.Skid || _st == St.GuardBreak ? 1f : 0f;
                case Kit.Reckless:
                case Kit.Brawl:
                    if (_st == St.Fatigue || _st == St.Pull) return 1f;
                    return _st == St.GrabTell || _st == St.Grabbed ? 0f : T.Reckless;
                default: return 0f;
            }
        }

        /// <summary>THE WINDOW CAP for this opening (Boss rule): set as an opening starts.</summary>
        void Cap()
        {
            float f = Health.Current - Health.Max * Tuning.Boss.WindowCap;
            Health.Floor = f > 0f ? f : 0f;
            Sfx.Play(Sound.Vulnerable, _at, 0.5f);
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
            _partFlash -= dt;
            var player = PlayerFeet;
            if (!_started)
            {
                _face = player.x >= _at.x ? 1 : -1;
                _pause += dt;
                if (_pause >= T.StartPause) { _started = true; NextCycle(); }
            }
            else
            {
                StepBody(dt, player);
                StepShield(dt, player);
                StepSpear(dt);
                if (_pending.HasValue) BreakPart(_pending.Value);
            }
            StepPlayerHolds();
            for (int i = _tells.Count - 1; i >= 0; i--) { var t = _tells[i]; if (!t.Done) continue; t.Flash -= dt; if (t.Flash <= 0f) _tells.RemoveAt(i); }
            for (int i = _breaks.Count - 1; i >= 0; i--) { _breaks[i].T += dt; if (_breaks[i].T > 2.4f) _breaks.RemoveAt(i); }
            // an opening whose cap is spent closes rather than stand open for nothing
            if (Health.Floor > 0f && (Open() <= 0f || WindowSpent))
            {
                Health.Floor = 0f;
                if (WindowSpent && Open() > 0f && _kit != Kit.Last) { Sfx.Play(Sound.Seal, _at, 0.7f); NextCycle(); }
            }
            transform.position = _at;
        }

        void Go(St s) { _st = s; _t = 0f; _imminent = false; }

        Kit KitFor()
        {
            bool none = !_broken[0] && !_broken[1] && !_broken[2];
            if (none) return Kit.Base;
            if (AllBroken) return Kit.Last;
            bool spear = !_broken[(int)Part.Spear], shield = !_broken[(int)Part.Shield];
            if (spear && shield) return Kit.Hunter;
            if (spear) return Kit.Reckless;
            if (shield) return Kit.Fighter;
            return Kit.Brawl;
        }

        void NextCycle()
        {
            _combo.Clear(); _counter = null; _swings = 0; _clashed = false;
            _kit = KitFor();
            switch (_kit)
            {
                case Kit.Base: Go(St.Approach); break;
                case Kit.Hunter: if (_held) StartThrow(); else Go(St.ToCatch); break;
                case Kit.Fighter: Go(St.Herd); break;
                default: Go(St.Chase); Cap(); break;   // reckless kits: each cycle to the winded rest is one capped window
            }
        }

        // ------------------------------------------------------------------ a break is a moment

        void BreakPart(Part p)
        {
            int i = (int)p;
            _pending = null;
            if (_broken[i]) return;
            bool first = !_broken[0] && !_broken[1] && !_broken[2];
            _broken[i] = true; _partHp[i] = 0f; _lastBroke = p;
            if (p == Part.Shield) { _held = false; _sh = null; }
            if (p == Part.Spear) _spearOut = null;
            if (first && Health != null && !Health.IsDead)
                Health.Take(new DamageInfo(Health.Max * T.FirstBreak, ElementType.Earth, gameObject) { IgnoresHeat = true, SuppressHitstop = true, Price = true });
            if (_carry) ReleaseCarry(false);
            ClearTells(); _combo.Clear();
            Go(St.Beat);
            _phaseGrab = false; _close = 0f; _closeF = 0f; _stam = T.Stamina[B]; Health.Floor = 0f;
            _breaks.Add(new Broke { Part = p, At = _at, Face = _face });
            CameraKick.Kick(Vector2.up, 0.35f);
            Sfx.Play(Sound.Rubble, _at, 1f);
            Sfx.Play(p == Part.Helm ? Sound.Clash : Sound.Slam, _at, 0.9f);
            // it adapts to what the player did most since the last break
            int top = 1;
            for (int h = 2; h < 4; h++) if (_habits[h] > _habits[top]) top = h;
            if (_habits[top] >= T.AdaptAt && (Habit)top != _adapt) _adapt = (Habit)top;
            Array.Clear(_habits, 0, _habits.Length);
            if (_look != null) _look.Broke(p);
        }

        // ------------------------------------------------------------------ the body

        void StepBody(float dt, Vector2 player)
        {
            _t += dt; _shoveCd -= dt; _throwCd -= dt;
            float d = Dist;
            int want = player.x >= _at.x ? 1 : -1;
            bool free = _st is St.Approach or St.Herd or St.Chase or St.ToCatch or St.Planted;
            if (want != _face && free) { _turnT += dt; if (_turnT >= (_adapt == Habit.Behind ? T.TurnAdapted : T.Turn)) { _face = want; _turnT = 0f; } } else _turnT = 0f;

            // adapted to a player who lives behind it: stay there and it spins
            if (_adapt == Habit.Behind && free && Behind && d < 2.6f)
            {
                _behindT += dt;
                if (_behindT >= T.BackspinAfter) { _behindT = 0f; Go(St.Backspin); _tell = AddTell(2, _at, 0f, T.BackspinR, 0f); return; }
            }
            else _behindT = Mathf.Max(0f, _behindT - dt);

            // the grab clock (the shield fighter reaches once a phase instead)
            if (_kit != Kit.Fighter)
            {
                float clock = _kit == Kit.Last ? T.LastClock : T.CloseFor[B];
                if (d < T.CloseR && _st != St.GrabTell) _close += dt; else _close = Mathf.Max(0f, _close - dt * 2f);
                if (_close >= clock && _st is St.Approach or St.Planted or St.Chase or St.ToCatch) { StartGrab(); return; }
            }

            switch (_st)
            {
                case St.Beat: if (_t >= T.Beat) NextCycle(); break;

                // ----- the opening
                case St.Approach:
                {
                    if (!_held) { if (d > 2.4f) WalkTo(player - new Vector2(want * 2f, 0f), T.Walk * Speed, dt); break; }
                    if (d > 2f) WalkTo(player - new Vector2(want * 1.4f, 0f), T.Walk * Speed, dt);
                    if (_t < 0.8f) break;
                    float r = Roll();
                    if (d < 2.6f)
                    {
                        if (r < 0.3f) { if (_adapt == Habit.Parry && Roll() < 0.5f) DoMoves(Mv.Feint, Mv.Quick); else StartSwing(); }
                        else if (r < 0.5f) DoMoves(Mv.Sweep);
                        else if (r < 0.66f) StartBash();
                        else if (r < 0.82f) DoMoves(Mv.Quick, Mv.Quick2);
                        else DoMoves(Mv.Pommel, Mv.Quick);
                    }
                    else if (d < 4.8f)
                    {
                        if (r < dt * 1.8f) { float q = Roll(); if (q < 0.4f) DoMoves(Mv.Poke); else if (q < 0.72f) DoMoves(Mv.Overhead); else StartCharge(); }
                    }
                    else if (d > 5.5f && _t > 1.4f) StartThrow();
                    if (_st == St.Approach && _t > 3.5f) StartBash();
                    break;
                }
                case St.Swing:
                    _tell.P = Mathf.Clamp01(_t / T.SwingTell);
                    _imminent = _t >= T.SwingTell - Tuning.Clash.WindowSeconds;
                    if (_clashed) { Reel(); break; }
                    if (_t >= T.SwingTell) { Resolve(_tell, T.SwingFraction, false); _swings++; Go(St.Swung); Sfx.Play(Sound.SwingHeavy, _at, 0.8f); }
                    break;
                case St.Swung:
                    if (_t >= T.SwingGap)
                    {
                        if (_swings < 2) { _face = want; StartSwing(); }
                        else { Go(St.Planted); Sfx.Play(Sound.Thud, _at, 0.5f); }
                    }
                    break;
                case St.Planted: if (_t >= T.Planted) NextCycle(); break;
                case St.Bash:
                    _tell.P = Mathf.Clamp01(_t / T.BashTell);
                    if (_t >= T.BashTell)
                    {
                        _at = Clamp(_at + Dir(_tell.A) * T.BashLunge);
                        Resolve(_tell, T.BashFraction, false);
                        Sfx.Play(Sound.Slam, _at, 0.7f);
                        NextCycle();
                    }
                    break;
                case St.ThrowTell:
                    if (_t >= _throwTell)
                    {
                        Launch();
                        if (_kit == Kit.Hunter) { _dashesLeft = T.Dashes[B]; Go(St.DashGap); _t = 0.1f; }
                        else if (_kit == Kit.Fighter) Go(St.Herd);
                        else Go(St.Approach);
                    }
                    break;

                // ----- moves: the opening's, the reckless strings, fists
                case St.Move: StepMove(dt, player); break;
                case St.MoveGap:
                {
                    var next = _ci + 1 < _combo.Count ? _combo[_ci + 1] : (Mv?)null;
                    float gap = next == Mv.Quick2 ? 0.04f : _kit == Kit.Base ? 0.16f : 0.12f;
                    if (_t >= gap) { _ci++; if (_ci < _combo.Count) StartMove(); else FinishCombo(); }
                    break;
                }

                // ----- the grab
                case St.GrabTell:
                    _tell.At = _at; _tell.P = Mathf.Clamp01(_t / T.GrabTell);
                    if (_t >= T.GrabTell) { _tell.Done = true; _tell.Flash = 0.22f; Grab(player); Go(St.Grabbed); }
                    break;
                case St.Grabbed: if (_t >= 0.5f) NextCycle(); break;
                case St.Backspin:
                    _tell.At = _at; _tell.P = Mathf.Clamp01(_t / T.BackspinTell);
                    if (_t >= T.BackspinTell) { Resolve(_tell, T.BackspinFraction, false); Sfx.Play(Sound.SwingHeavy, _at, 1f); NextCycle(); }
                    break;
                case St.Flat: if (_t >= T.Flat) NextCycle(); break;
                case St.Reel: if (_t >= 0.45f) NextCycle(); break;

                // ----- spear broken: the shield fighter, herding you to the edge
                case St.Herd: StepHerd(dt, player, d); break;
                case St.ChargeTell:
                    _tell.P = Mathf.Clamp01(_t / T.ChargeTell);
                    if (_t >= T.ChargeTell) { Go(St.Charge); _hitP = false; _carry = false; _dirV = Dir(_tell.A); Sfx.Play(Sound.Charge, _at, 0.9f); }
                    break;
                case St.Charge: StepCharge(dt, player); break;
                case St.Skid: if (_t >= T.Skid) { Go(St.Herd); } break;
                case St.GuardBreak: if (_t >= T.GuardBreak) { Go(St.Herd); } break;
                case St.Slam:
                    _tell.P = Mathf.Clamp01(_t / T.SlamTell);
                    if (_t >= T.SlamTell) { Resolve(_tell, T.SlamFraction, false, 2.2f); CameraKick.Kick(Vector2.down, 0.25f); Sfx.Play(Sound.Slam, _at, 1.1f); Go(St.Herd); _t = 0.4f; }
                    break;
                case St.Shove:
                    _tell.P = Mathf.Clamp01(_t / T.ShoveTell);
                    if (_t >= T.ShoveTell) DoShove(player);
                    break;

                // ----- shield broken: reckless (and bare-handed when both weapons are gone)
                case St.Chase:
                {
                    float reach = Fists ? 1.7f : 2.3f * T.ReckReach;
                    if (_kit == Kit.Reckless && _broken[(int)Part.Helm] && d > 4f && _t > 0.3f) { StartDash(); break; }   // the helmet gone too: it dashes in
                    if (_kit == Kit.Reckless && d > 4.5f && _t > 0.5f && Roll() < dt * (_adapt == Habit.Shots ? 1.2f : 0.5f)) { DoMoves(Mv.Javelin); break; }
                    WalkTo(player, (_kit == Kit.Last ? T.LastWalk : T.ReckWalk) * Speed, dt);
                    if (d < reach * 0.9f && _t > 0.25f) DoMoves(ReckString());
                    break;
                }
                case St.Fatigue: if (_t >= T.Fatigue) { Go(St.Chase); Cap(); } break;
                case St.Pull: if (_t >= T.JavelinReturn) { _spearOut = null; Go(St.Chase); Sfx.Play(Sound.Pull, _at, 0.6f); } break;

                // ----- helmet broken: the hunter (dashes also close the gap for the reckless kit)
                case St.DashGap:
                    if (_t >= 0.25f)
                    {
                        if (_dashesLeft > 0 && !(_sh != null && _sh.Back)) { _dashesLeft--; StartDash(); }
                        else if (_sh != null) Go(St.ToCatch);
                        else NextCycle();
                    }
                    break;
                case St.DashTell:
                    _tell.P = Mathf.Clamp01(_t / T.DashTell);
                    if (_t >= T.DashTell) { Go(St.Dash); _hitP = false; Sfx.Play(Sound.Charge, _at, 0.5f); }
                    break;
                case St.Dash:
                {
                    float k = Mathf.Min(1f, _t / T.DashTime);
                    _at = _tell.At + Dir(_tell.A) * _tell.R * k;
                    if (!_hitP && Vector2.Distance(player, _at) < T.BodyR + 0.45f)
                    {
                        _hitP = true;
                        if (TryParry()) { if (!_broken[(int)Part.Spear]) HitPart(Part.Spear, PartMax(Part.Spear) * T.ParrySpear); }
                        else HitPlayer(T.DashFraction, _at, true);
                    }
                    if (k >= 1f) { _tell.Done = true; _tell.Flash = 0.15f; if (_kit == Kit.Hunter) Go(St.DashGap); else { Go(St.Chase); _t = 0.3f; } }
                    break;
                }
                case St.ToCatch: if (_sh == null) NextCycle(); break;
                case St.Catch:
                {
                    float start = T.CatchWindow - T.CounterTell;
                    if (_t >= start && _counter == null) _counter = AddTell(2, _at, 0f, T.SpinR, 0f);
                    if (_counter != null) _counter.P = Mathf.Clamp01((_t - start) / T.CounterTell);
                    if (_t >= T.CatchWindow) { if (_counter != null) Resolve(_counter, T.SpinFraction, false, 1.6f); Sfx.Play(Sound.SwingHeavy, _at, 1f); NextCycle(); }
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ the moves

        static Tuning.Darwin.Move Of(Mv m) => m switch
        {
            Mv.Quick => T.Quick, Mv.Quick2 => T.Quick2, Mv.Delayed => T.Delayed, Mv.Feint => T.Feint, Mv.Pommel => T.Pommel,
            Mv.Poke => T.Poke, Mv.Sweep => T.Sweep, Mv.Overhead => T.Overhead, Mv.Javelin => T.Javelin,
            Mv.Jab => T.Jab, Mv.Hook => T.Hook, _ => T.Haymaker,
        };

        void DoMoves(params Mv[] list) { _combo.Clear(); _combo.AddRange(list); _ci = 0; StartMove(); }

        void StartMove()
        {
            var k = _combo[_ci];
            var m = Of(k);
            bool reck = _kit == Kit.Reckless, fist = Fists;
            float tellMul = reck || fist ? T.ReckTell : 1f, reachMul = reck ? T.ReckReach : 1f;
            _mv = k; Go(St.Move); _tellT = m.Tell * tellMul; _clashed = false;
            if (_kit != Kit.Base) _stam -= k == Mv.Quick2 ? T.MoveCost * 0.5f : T.MoveCost;
            // close in quickly to the move's reach (the javelin throws from where it stands; the second quick follows at once)
            var player = PlayerFeet;
            float reach = m.R * reachMul, want = reach * 0.6f, d = Dist;
            if (k != Mv.Javelin && k != Mv.Quick2 && d > want)
            {
                var dir = (player - _at).normalized;
                _at = Clamp(_at + dir * Mathf.Min(d - want, 3.5f));
            }
            _face = player.x >= _at.x ? 1 : -1;
            float a = Angle(player - _at);
            if (k == Mv.Javelin) _tell = AddTell(1, _at, a, ToEdge(_at, a) - 0.2f, m.Half);
            else if (m.Line) _tell = AddTell(1, _at, a, reach, m.Half);
            else _tell = AddTell(0, _at, k == Mv.Quick2 ? a + 0.35f * _face : a, reach, m.Half);
            Sfx.Play(k == Mv.Delayed || k == Mv.Overhead || k == Mv.Haymaker ? Sound.Charge : Sound.Swing, _at, 0.5f);
        }

        void StepMove(float dt, Vector2 player)
        {
            var m = Of(_mv);
            _tell.P = Mathf.Clamp01(_t / _tellT);
            _imminent = _mv != Mv.Feint && _mv != Mv.Javelin && _t >= _tellT - Tuning.Clash.WindowSeconds;
            if (_clashed) { Reel(); return; }
            if (_mv == Mv.Pommel && _t < 0.12f) { _at = Clamp(_at + Dir(_tell.A) * T.PommelStep * dt / 0.12f); _tell.At = _at; }
            if (_t < _tellT) return;
            if (_mv == Mv.Feint)
            {
                _tell.Done = true; _tell.Flash = 0f;
                _ci++; StartMove();   // a feint is always followed by its quick
                return;
            }
            if (_mv == Mv.Javelin)
            {
                Resolve(_tell, m.Fraction, true, 1.4f);
                _spearOut = _tell.At + Dir(_tell.A) * _tell.R;
                _combo.Clear();
                Go(St.Pull); Cap();
                Sfx.Play(Sound.Lob, _at, 0.8f);
                return;
            }
            Resolve(_tell, m.Fraction, m.Spear, _mv == Mv.Pommel || _mv == Mv.Jab ? 0.6f : 1.1f);
            Sfx.Play(Sound.SwingHeavy, _at, 0.7f);
            Go(St.MoveGap);
        }

        List<Mv> _built = new();
        Mv[] ReckString()
        {
            _built.Clear();
            int n = T.StringMin + (int)(Roll() * (T.StringMax - T.StringMin + 1));
            float feint = _adapt == Habit.Parry ? 3f : 1f;
            while (_built.Count < n)
            {
                Mv k;
                if (Fists) { float r = Roll() * 6f; k = r < 3f ? Mv.Jab : r < 5f ? Mv.Hook : Mv.Haymaker; }
                else
                {
                    float total = 3f + 1.5f + 1f + 2f + 1.5f + feint + 1.5f, r = Roll() * total;
                    k = (r -= 3f) < 0f ? Mv.Quick : (r -= 1.5f) < 0f ? Mv.Delayed : (r -= 1f) < 0f ? Mv.Pommel : (r -= 2f) < 0f ? Mv.Poke
                      : (r -= 1.5f) < 0f ? Mv.Quick2 : (r -= feint) < 0f ? Mv.Feint : Mv.Sweep;
                }
                if (_built.Count > 0 && _built[^1] == k) continue;
                if (k == Mv.Quick2) { _built.Add(Mv.Quick); _built.Add(Mv.Quick2); }          // the double quick
                else if (k == Mv.Feint) { _built.Add(Mv.Feint); _built.Add(Mv.Quick); }       // a feint, then its quick
                else _built.Add(k);
            }
            return _built.ToArray();
        }

        void FinishCombo()
        {
            var last = _combo.Count > 0 ? _combo[^1] : Mv.Quick;
            _combo.Clear();
            if (_kit == Kit.Base)
            {
                if (last == Mv.Overhead) { Go(St.Planted); _t = T.Planted - T.OverheadPlanted; Sfx.Play(Sound.Thud, _at, 0.6f); }
                else NextCycle();
                return;
            }
            if (_stam <= 0f) { Go(St.Fatigue); _stam = T.Stamina[B]; Cap(); Sfx.Play(Sound.Growl, _at, 0.4f); return; }
            Go(St.Chase);
        }

        void StartSwing()
        {
            Go(St.Swing);
            _tell = AddTell(0, _at, _face > 0 ? 0f : Mathf.PI, T.SwingR, T.SwingHalf);
            Sfx.Play(Sound.Swing, _at, 0.5f);
        }

        void StartBash()
        {
            Go(St.Bash);
            _tell = AddTell(1, _at, Angle(PlayerFeet - _at), T.BashLunge + 0.8f, 0.7f);
        }

        void Reel()
        {
            if (_tell != null) { _tell.Done = true; _tell.Flash = 0f; }
            _combo.Clear(); _clashed = false; _imminent = false;
            Go(St.Reel);
            Sfx.Play(Sound.Clash, _at, 0.9f);
        }

        // ------------------------------------------------------------------ the grab

        void StartGrab()
        {
            Go(St.GrabTell); _close = 0f;
            _tell = AddTell(2, _at, 0f, T.GrabR, 0f);
            _tell.Violet = true;   // the unparryable mark's violet
            Sfx.Play(Sound.Growl, _at, 0.9f);
        }

        void Grab(Vector2 player)
        {
            var hp = PlayerHp;
            var pc = Pc;
            if (Vector2.Distance(player, _at) >= T.GrabR || hp == null || hp.IsDead || hp.Immune || pc == null || pc.Dashing) { Sfx.Play(Sound.Swipe, _at, 0.5f); return; }
            HitPlayer(T.GrabFraction, _at, false);
            var dir = player - _at; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : new Vector2(_face, 0f);
            float room = ToEdgeFrom(player, Mathf.Atan2(dir.y, dir.x));
            float dist = Mathf.Min(T.ThrowDist, room);
            pc.Shove(dir, dist, T.ThrowSeconds);
            // the room's edge stops the throw: it staggers you there, and never throws you over
            if (room < T.ThrowDist) _throwStunAt = Time.time + T.ThrowSeconds;
            CameraKick.Kick(dir, 0.3f);
            Sfx.Play(Sound.Push, _at, 1f);
        }

        void StepPlayerHolds()
        {
            if (_throwStunAt > 0f && Time.time >= _throwStunAt) { _throwStunAt = -1f; var pc = Pc; if (pc != null) pc.Stun(T.ThrowStagger); Sfx.Play(Sound.Thud, PlayerFeet, 0.8f); }
            if (_pinAt > 0f && Time.time >= _pinAt) { _pinAt = -1f; var pc = Pc; if (pc != null) pc.Stun(T.Pin); }
        }

        // ------------------------------------------------------------------ the shield fighter

        void StepHerd(float dt, Vector2 player, float d)
        {
            if (!_phaseGrab && d < T.PhaseGrabR && _held) { _phaseGrab = true; StartGrab(); return; }   // once a phase: you come close, it reaches for you
            // crowded with the shield in hand: the shove and a step back
            if (_held && d < T.ShoveR && _shoveCd <= 0f) { Go(St.Shove); _tell = AddTell(1, _at, Angle(player - _at), T.ShoveR + 0.4f, 0.8f); return; }
            if (d < 2.2f) _closeF += dt; else _closeF = Mathf.Max(0f, _closeF - dt);
            if (_closeF >= T.SlamAfter && _held) { _closeF = 0f; Go(St.Slam); _tell = AddTell(2, _at, 0f, T.SlamR, 0f); Sfx.Play(Sound.Growl, _at, 0.6f); return; }
            // stand between the player and the room's middle, closing the gap as time goes
            var mid = new Vector2(0f, -0.2f);
            var u = mid - player; float ul = Mathf.Max(0.01f, u.magnitude);
            float gap = Mathf.Max(1.9f, T.HerdGap - _t * 0.25f);
            if (_held) WalkTo(player + u / ul * gap, T.HerdWalk * Speed, dt);
            else { var away = (_at - player); if (d < 4.5f) WalkTo(player + away.normalized * 4.5f, T.HerdWalk * Speed, dt); return; }
            var ext = Arena.HalfExtents;
            float edge = Mathf.Min(player.x + ext.x, ext.x - player.x, player.y + ext.y, ext.y - player.y);
            bool between = Vector2.Dot(player - _at, player - mid) > 0f;
            if (_t > 1f && edge < T.EdgeNear && between && d < 6.5f) { StartCharge(); return; }
            if (_t > T.Patience) { StartCharge(); return; }   // patience runs out
            if (_throwCd <= 0f && d > 4.5f && _t > 1.2f) { _throwCd = T.FighterThrowEvery / Speed; StartThrow(); }
        }

        void StartCharge()
        {
            float a = Angle(PlayerFeet - _at);
            float len = Mathf.Max(2f, ToEdge(_at, a) - 0.6f);
            if (_kit == Kit.Base) len = Mathf.Min(len, T.BaseChargeLen);
            _face = PlayerFeet.x >= _at.x ? 1 : -1;
            Go(St.ChargeTell);
            _tell = AddTell(1, _at, a, len, 0.8f);
        }

        void StepCharge(float dt, Vector2 player)
        {
            float k = Mathf.Min(1f, _t * T.ChargeSpeed / Mathf.Max(0.1f, _tell.R));
            _at = _tell.At + _dirV * _tell.R * k;
            if (!_carry && !_hitP && Vector2.Distance(player, _at) < T.BodyR + 0.55f)
            {
                _hitP = true;
                if (TryParry()) { _tell.Done = true; _tell.Flash = 0.15f; if (_kit == Kit.Base) NextCycle(); else { Go(St.Skid); Cap(); } return; }
                if (_kit == Kit.Base) HitPlayer(T.BaseChargeFraction, _at, true);   // the opening's charge only knocks you aside
                else
                {
                    // caught: carried to the edge and pinned there
                    var pc = Pc;
                    float left = _tell.R * (1f - k);
                    if (pc != null && !pc.Dashing && left > 0.2f) { _carry = true; pc.Shove(_dirV, left + 0.4f, Mathf.Max(0.05f, left / T.ChargeSpeed)); }
                }
            }
            if (k < 1f) return;
            _tell.Done = true; _tell.Flash = 0.15f;
            CameraKick.Kick(_dirV, 0.25f);
            if (_carry) { ReleaseCarry(true); Go(St.Herd); return; }
            if (_kit == Kit.Base) { NextCycle(); return; }
            Go(St.Skid); Cap();
            Sfx.Play(Sound.Thud, _at, 0.8f);
        }

        void ReleaseCarry(bool pinned)
        {
            _carry = false;
            if (!pinned) return;
            HitPlayer(T.ChargeFraction, _at - _dirV, false);
            _pinAt = Time.time + 0.02f;
            Sfx.Play(Sound.Slam, _at, 1f);
        }

        void DoShove(Vector2 player)
        {
            _tell.Done = true; _tell.Flash = 0.22f;
            var pc = Pc;
            if (InTell(_tell, player))
            {
                // hit or parried, you're pushed back; dodged, you aren't
                bool parried = TryParry();
                if (!parried) HitPlayer(T.ShoveFraction, _at, false);
                var dir = (player - _at).sqrMagnitude > 1e-4f ? (player - _at).normalized : new Vector2(_face, 0f);
                if (pc != null) pc.Shove(dir, T.ShovePush, 0.18f);
            }
            // it steps back all the same
            var back = (_at - player).sqrMagnitude > 1e-4f ? (_at - player).normalized : new Vector2(-_face, 0f);
            _at = Clamp(_at + back * T.ShoveBack);
            _shoveCd = T.ShoveEvery;
            Sfx.Play(Sound.Push, _at, 0.9f);
            Go(St.Herd); _t = 0.6f;
        }

        // ------------------------------------------------------------------ the shield in flight

        void StartThrow()
        {
            int bounces = _kit == Kit.Base ? T.BaseBounces : _kit == Kit.Fighter ? T.FighterBounces[B] : T.Bounces[B];
            _throwTell = _kit == Kit.Fighter ? T.FighterThrowTell : T.ThrowTell;
            var from = _at + new Vector2(_face * 0.6f, 0.2f);
            float aim = Angle(PlayerFeet - from);
            Plot(_path, from, aim, bounces);
            if (_kit == Kit.Fighter)
            {
                // the angle whose ricochets sweep the most of the room while its first leg still passes the player
                float best = -1f, bestA = aim;
                var tmp = new List<Vector2>();
                foreach (float off in new[] { 0f, 0.2f, -0.2f, 0.4f, -0.4f, 0.6f, -0.6f })
                {
                    float a = aim + off; var u = Dir(a); var r = PlayerFeet - from;
                    if (Mathf.Abs(r.x * u.y - r.y * u.x) > 1.3f) continue;
                    Plot(tmp, from, a, bounces);
                    float sc = 0f; for (int i = 1; i < tmp.Count; i++) sc += Mathf.Abs(tmp[i].x - tmp[i - 1].x);
                    if (sc > best) { best = sc; bestA = a; }
                }
                Plot(_path, from, bestA, bounces);
            }
            Go(St.ThrowTell);
            Sfx.Play(Sound.Charge, _at, 0.5f);
        }

        void Launch()
        {
            _held = false;
            _sh = new Flying { At = _path[0], Speed = _kit == Kit.Base ? T.BaseShieldSpeed : _kit == Kit.Fighter ? T.FighterShieldSpeed : T.ShieldSpeed };
            _sh.Path.AddRange(_path);
            Sfx.Play(Sound.Gust, _at, 0.9f);
        }

        void StepShield(float dt, Vector2 player)
        {
            if (_sh == null) return;
            _sh.Spin += dt * 20f;
            float move = _sh.Speed * (_sh.Rebound ? T.Rebound : 1f) * dt;
            int guard = 0;
            while (move > 0f && guard++ < 8)
            {
                var to = _sh.Back ? _at + new Vector2(_face * 0.6f, 0.3f) : _sh.Path[_sh.I];
                var dv = to - _sh.At; float d = dv.magnitude;
                if (d <= move)
                {
                    _sh.At = to; move -= d;
                    if (_sh.Back) { bool rb = _sh.Rebound; _sh = null; _held = true; if (rb) KnockedFlat(); else Caught(); return; }
                    _sh.I++; _sh.HitP = false;
                    Sfx.Play(Sound.Clash, _sh.At, 0.35f);
                    if (_sh.I >= _sh.Path.Count) _sh.Back = true;
                }
                else { _sh.At += dv / d * move; move = 0f; }
            }
            if (!_sh.Back && !_sh.HitP && Vector2.Distance(player, _sh.At) < T.ShieldR + 0.35f)
            {
                _sh.HitP = true;
                // parried, it flies straight back into him
                if (TryParry()) { _sh.Back = true; _sh.Rebound = true; Sfx.Play(Sound.Clash, _sh.At, 1.1f); }
                else HitPlayer(T.ShieldFraction, _sh.At, true);
            }
        }

        void KnockedFlat()
        {
            if (_st == St.Beat || _dying) return;
            ClearTells(); _combo.Clear();
            Go(St.Flat); Cap();
            CameraKick.Kick(Vector2.down, 0.3f);
            Sfx.Play(Sound.Slam, _at, 1.1f);
        }

        void Caught()
        {
            Sfx.Play(Sound.Clash, _at, 0.6f);
            if (_kit == Kit.Hunter && _st is St.ToCatch or St.Dash or St.DashTell or St.DashGap)
            {
                ClearTells(); _counter = null;
                Go(St.Catch); Cap();
            }
        }

        void StepSpear(float dt)
        {
            // the javelin flies home to his hand while he stands open
            if (_spearOut == null || _st != St.Pull) return;
            var s = _spearOut.Value;
            _spearOut = Vector2.Lerp(s, _at + Vector2.up * 0.8f, Mathf.Min(1f, dt * 3f));
        }

        void StartDash()
        {
            Go(St.DashTell);
            _face = PlayerFeet.x >= _at.x ? 1 : -1;
            float a = Angle(PlayerFeet - _at);
            _tell = AddTell(1, _at, a, Mathf.Max(1.5f, Mathf.Min(T.DashLen, ToEdge(_at, a) - 0.5f)), 0.55f);
        }

        // ------------------------------------------------------------------ the player

        bool TryParry()
        {
            var pc = Pc;
            if (pc == null || !pc.TryParry(_at, gameObject)) return false;
            _habits[(int)Habit.Parry]++;
            return true;
        }

        /// <summary>A blow lands where its tell says. Parried: a spear blow strains the spear (after the first break).</summary>
        void Resolve(Tell t, float frac, bool spear, float push = 1f)
        {
            t.Done = true; t.Flash = 0.22f; _imminent = false;
            if (frac <= 0f || !InTell(t, PlayerFeet)) return;
            if (TryParry())
            {
                if (spear && _kit != Kit.Base && !_broken[(int)Part.Spear]) HitPart(Part.Spear, PartMax(Part.Spear) * T.ParrySpear);
                return;
            }
            HitPlayer(frac, t.At, true, push);
        }

        /// <summary>A MECHANIC hit: a share of the player's own max health (Boss rule 3).</summary>
        bool HitPlayer(float frac, Vector2 from, bool push, float pushMul = 1f)
        {
            var hp = PlayerHp;
            if (hp == null || hp.IsDead || hp.Immune) return false;
            var dir = PlayerFeet - from;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.down;
            hp.Take(new DamageInfo(hp.Max * frac, ElementType.Earth, gameObject) { IgnoresHeat = true, Knockback = push ? dir * T.Knockback * pushMul : Vector2.zero });
            return true;
        }

        // ------------------------------------------------------------------ geometry

        Tell AddTell(int kind, Vector2 at, float a, float r, float half)
        {
            var t = new Tell { Kind = kind, At = at, A = a, R = r, Half = half };
            _tells.Add(t);
            return t;
        }

        void ClearTells() { _tells.RemoveAll(t => !t.Done); _tell = null; _counter = null; _imminent = false; }

        static bool InTell(Tell t, Vector2 p)
        {
            var d = p - t.At;
            switch (t.Kind)
            {
                case 0:
                {
                    float m = d.magnitude;
                    if (m > t.R) return false;
                    float da = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, t.A * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                    return da < t.Half || m < 0.5f;
                }
                case 1:
                {
                    var u = Dir(t.A);
                    float along = d.x * u.x + d.y * u.y, across = Mathf.Abs(d.x * u.y - d.y * u.x);
                    return along > -0.4f && along < t.R && across < t.Half;
                }
                default: return d.magnitude < t.R;
            }
        }

        static Vector2 Dir(float a) => new(Mathf.Cos(a), Mathf.Sin(a));
        static float Angle(Vector2 v) => v.sqrMagnitude > 1e-6f ? Mathf.Atan2(v.y, v.x) : 0f;

        static Vector2 Clamp(Vector2 p)
        {
            var e = Arena.HalfExtents;
            return new Vector2(Mathf.Clamp(p.x, -e.x + 0.5f, e.x - 0.5f), Mathf.Clamp(p.y, -e.y + 0.5f, e.y - 1.5f));
        }

        void WalkTo(Vector2 to, float speed, float dt)
        {
            var d = to - _at; float m = d.magnitude;
            if (m > 0.05f) _at += d * Mathf.Min(1f, speed * dt / m);
            _at = Clamp(_at);
        }

        /// <summary>How far from <paramref name="p"/> along <paramref name="a"/> to the room's edge (the north wall a little in).</summary>
        static float ToEdge(Vector2 p, float a)
        {
            var e = Arena.HalfExtents; var u = Dir(a);
            float tx = u.x > 0f ? (e.x - p.x) / u.x : u.x < 0f ? (-e.x - p.x) / u.x : 1e9f;
            float ty = u.y > 0f ? (e.y - 1.5f - p.y) / u.y : u.y < 0f ? (-e.y - p.y) / u.y : 1e9f;
            return Mathf.Max(0f, Mathf.Min(tx, ty));
        }

        static float ToEdgeFrom(Vector2 p, float a)
        {
            var e = Arena.HalfExtents; var u = Dir(a);
            float tx = u.x > 0f ? (e.x - 0.3f - p.x) / u.x : u.x < 0f ? (-e.x + 0.3f - p.x) / u.x : 1e9f;
            float ty = u.y > 0f ? (e.y - 0.6f - p.y) / u.y : u.y < 0f ? (-e.y + 0.3f - p.y) / u.y : 1e9f;
            return Mathf.Max(0f, Mathf.Min(tx, ty));
        }

        /// <summary>The shield's path: launched along <paramref name="a"/>, bouncing off the room's edges.</summary>
        static void Plot(List<Vector2> pts, Vector2 from, float a, int bounces)
        {
            pts.Clear(); pts.Add(from);
            var e = Arena.HalfExtents;
            float x0 = -e.x + 0.3f, x1 = e.x - 0.3f, y0 = -e.y + 0.3f, y1 = e.y - 1.2f;
            float x = from.x, y = from.y, vx = Mathf.Cos(a), vy = Mathf.Sin(a);
            for (int i = 0; i <= bounces; i++)
            {
                float tx = vx > 0f ? (x1 - x) / vx : vx < 0f ? (x0 - x) / vx : 1e9f, ty = vy > 0f ? (y1 - y) / vy : vy < 0f ? (y0 - y) / vy : 1e9f, t = Mathf.Max(0f, Mathf.Min(tx, ty));
                x += vx * t; y += vy * t; pts.Add(new Vector2(x, y));
                if (i == bounces) break;
                if (tx < ty) vx = -vx; else vy = -vy;
            }
        }
    }
}
