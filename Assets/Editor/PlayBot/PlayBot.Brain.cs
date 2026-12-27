using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Enemies;
using Convergence.Player;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.EditorTools
{
    /// <summary>The bot's hands: whom to hit, where to stand for this build, and which button next.</summary>
    public static partial class PlayBot
    {
        /// <summary>How well somebody plays. The human numbers are guesses at a decent player a few runs in, not measured from one.</summary>
        class Profile
        {
            public string Name;
            /// <summary>Seconds before a tell is acted on, and its spread; how often one is noticed at all.</summary>
            public float React, ReactSd, Sees = 1f;
            /// <summary>Of the shapes on the floor, how many are walked out of when the guard is ready (the rest are guarded).</summary>
            public float Walks;
            /// <summary>Of blows a dash could have beaten, how many it beats; that against it while a heavy charges.</summary>
            public float Dodge = 1f, DodgeCharging = 1f;
            /// <summary>Of shots seen in time, how many are side-stepped.</summary>
            public float SideSteps = 1f;
            /// <summary>Spread of the guard's press and of a heavy's release, seconds; the wait between taps past the earliest.</summary>
            public float GuardSd, ReleaseSd, TapLate, TapSd;
            /// <summary>Extra time left when stepping out; how far off a distance is judged; steady with one target.</summary>
            public float Margin, Judge; public bool Sticks;

            public static readonly Profile Correct = new() { Name = "correct", React = 0.03f, Walks = 0f, Margin = 0.35f, TapLate = 0.02f };
            public static readonly Profile Human = new()
            {
                Name = "human", React = 0.28f, ReactSd = 0.06f, Sees = 0.8f, Walks = 0.6f, Dodge = 0.6f, DodgeCharging = 0.7f, SideSteps = 0.6f,
                GuardSd = 0.08f, ReleaseSd = 0.065f, TapLate = 0.09f, TapSd = 0.04f, Margin = 0.45f, Judge = 0.2f, Sticks = true,
            };
        }

        static Health _target;
        static char _act;              // the button down: ' ' none, 'L', 'H', 'A', 'R' recall
        static float _actAt, _nextAt, _releaseErr, _judge, _backUntil, _stuckAt, _aloneAt, _sawOut;
        static bool _charged, _fetch;
        static int _step;
        static Vector2 _stuckPos, _shake;
        static float _shakeUntil;

        static void ResetBrain()
        {
            _seen.Clear();
            _target = null;
            _act = ' ';
            _actAt = _nextAt = _backUntil = _dashFor = _graceUntil = _shakeUntil = 0f;
            _step = 0;
            _sawOut = -1f;
            _nearest = 99f; _direct = 0f; _nearestTo = null;
            _stuckAt = Time.time;
            _verdictAtWas = _p.HeavyVerdictAt;
            _hp.BlocksHit = null;
        }

        static float Reach => _p.NeedleOn ? _p.NeedleRange : _p.DancerOn ? R.DanceReachNow : _p.AcquireReach;
        static float ArtReach => Mathf.Max(1.6f, _p.AcquireReach) + 0.2f;
        static float Cooldown => Get<float>(_p, "_cooldown");

        static IEnumerable<Health> Foes()
        {
            var b = TheBoss;
            if (b != null && b.Health != null && !b.Health.IsDead) yield return b.Health;
            foreach (var e in EnemyRegistry.All)
            {
                var h = e != null ? e.GetComponent<Health>() : null;
                if (h != null && !h.IsDead && !e.FellIn) yield return h;
            }
        }

        static void Pick(Vector2 me)
        {
            bool live = _target != null && !_target.IsDead && !_target.Immune;
            float D(Health h) => Vector2.Distance(h.transform.position, me);
            if (_now.Who.Sticks && live && D(_target) < 5f) return;
            Health best = null; float at = float.MaxValue;
            foreach (var h in Foes())
            {
                float s = D(h) + (h.Immune ? 6f : 0f) + (h == _target ? -0.6f : 0f);
                if (!_now.Who.Sticks)
                {
                    s += 1.2f * h.Current / Mathf.Max(1f, h.Max);
                    if (_p.LeapsHeavies && D(h) < R.LeapFar && _p.LeapWouldKill(h)) s -= 3f;
                }
                if (s < at) { at = s; best = h; }
            }
            _target = best;
        }

        static int Near(Vector2 me, float r) => Foes().Count(h => Vector2.Distance(h.transform.position, me) <= r);

        static void Lock(Health h, bool heavy)
        {
            // Dancer's lights choose the next body themselves, so nothing is locked for them; its heavies aim as anyone's do.
            if (_p.DancerOn && !heavy) h = null;
            if (_p.Targeting.Locked != h) typeof(PlayerTargeting).GetProperty("Locked").GetSetMethod(true).Invoke(_p.Targeting, new object[] { h });
        }

        static void Think()
        {
            float now = Time.time;
            Vector2 me = _p.transform.position, move = Vector2.zero;
            Pick(me);
            Controls.DevGuard = false;

            // ---- a dash already owed (the blow has been judged) ----
            if (_dashFor > 0f)
            {
                _dashFor -= Dt;
                Controls.DevGuard = true;
                Controls.DevMove = _dashWay;
                if (_act == 'L' || _act == 'A') Up();
                return;
            }

            var way = Escape(out bool guard);
            if (guard)
            {
                Controls.DevGuard = true;
                _parried++;
                way = null;
            }

            float dist = _target != null ? Vector2.Distance(_target.transform.position, me) : 99f;
            Vector2 to = _target != null ? ((Vector2)_target.transform.position - me).normalized : Vector2.zero;
            char want = Next(dist, me);
            Lock(_target, _act == 'H' || want != 'L');

            // ---- where to stand ----
            float near = 0.45f, far = Reach * 0.85f;
            if (_p.NeedleOn) { near = Reach * R.NeedleTipFrom + 0.12f; far = Reach * 0.95f; }
            if (_p.DancerOn) { near = 0f; far = Reach * 0.9f; }
            if (want == 'H') HeavyBand(ref near, ref far);
            // An art is a blow up close, however far off this build's lights are thrown from.
            if (want == 'A') { near = 0.45f; far = ArtReach - 0.25f; }
            near += _judge; far += _judge;
            if (_target != null)
            {
                if (dist > far) move = Toward(me, _target.transform.position);
                else if (dist < near && (_p.NeedleOn || (_p.RunsHeavies && want == 'H')) && now < _backUntil) move = BestWay(me, -to, 1.5f);
            }
            if (_fetch && Sword is { } sword) move = Toward(me, sword);
            if (_p.Whirling && _target != null) move = Toward(me, _target.transform.position);
            if (way.HasValue) move = way.Value;
            move = Unstick(me, move);
            Controls.DevMove = move;

            // ---- the buttons ----
            Hands(want, dist, near, far, way.HasValue, me);
            if (Tracing) Trace.Append($"{now - _from:0.00} {want}/{_act} d{dist:0.0} me{me:0.0} at{(_target != null ? (Vector2)_target.transform.position : Vector2.zero):0.0}{(_target != null && _target.Immune ? "IMM" : "")} [{near:0.0} {far:0.0}] mv{move:0.0} cd{Cooldown:0.00} m{_p.ArtMeter:0.0} c{_p.ComboIndex} {(way.HasValue ? "ESC" : "")}{(guard ? "GUARD" : "")}{(_p.HeavyCharging ? $" ch{_p.HeavyChargeElapsed:0.00}/{_p.HeavyOpen:0.00}" : "")}{(_p.SwordOut ? " OUT" : "")}\n");
        }

        static Vector2? Sword
        {
            get { var s = Get<LodgedBlade>(_p, "_sword"); return s != null ? s.Foot : null; }
        }

        /// <summary>The attack wanted next: an art when it is paid for, else the pattern's next letter.</summary>
        static char Next(float dist, Vector2 me)
        {
            if (_p.CadenceOn && _p.CadenceBeat > 0) return 'H';
            bool whirls = _p.Heavy() == HeavyReshape.Whirlwind;
            if (_p.ArtBanked && !_p.SwordOut && !(whirls && Near(me, 2.4f) >= 2)) return 'A';
            string p = _now.Pattern;
            if (_p.LeapsHeavies && !_now.Who.Sticks && _target != null && dist < R.LeapFar && _p.LeapWouldKill(_target)) return 'H';
            char c = p[_step % p.Length];
            // One stroke is a whole light combo: the pattern's run of lights is one of it.
            if (c == 'L' && R.Light == LightReshape.OneStroke && _step % p.Length > 0 && p[_step % p.Length - 1] == 'L')
            {
                while (p[_step % p.Length] == 'L' && _step % p.Length != 0) _step++;
                c = p[_step % p.Length];
            }
            return c;
        }

        static HeavyReshape Heavy(this PlayerController _) => R.Heavy;

        static void HeavyBand(ref float near, ref float far)
        {
            switch (R.Heavy)
            {
                case HeavyReshape.Charge: near = 2.8f; far = 4.6f; break;
                case HeavyReshape.Leap: near = 0f; far = R.LeapFar; break;
                case HeavyReshape.ThrownBlade: near = 0f; far = 4.2f; break;
                case HeavyReshape.Whirlwind: near = 0f; far = 1.6f; break;
                default: near = 0.45f; far = Mathf.Max(1f, _p.AcquireReach * 0.95f); break;
            }
        }

        static void Down(char what)
        {
            _act = what;
            _actAt = Time.time;
            _charged = false;
            Controls.DevAttack = what is 'L' or 'H' or 'R';
            Controls.DevArt = what == 'A';
            var who = _now.Who;
            _releaseErr = who.ReleaseSd * Gauss();
            _judge = who.Judge * Mathf.Clamp(Gauss(), -1.5f, 1.5f) * 0.5f;
        }

        static void Up()
        {
            Controls.DevAttack = Controls.DevArt = false;
            char was = _act;
            _act = ' ';
            _nextAt = Time.time + Mathf.Max(0f, _now.Who.TapLate + _now.Who.TapSd * Gauss());
            if (was is 'L' or 'H') _step++;
            if (was == 'L') { _lights++; _last = 'L'; }
        }

        static void Hands(char want, float dist, float near, float far, bool fleeing, Vector2 me)
        {
            float now = Time.time;
            switch (_act)
            {
                case 'L': case 'A': case 'R':
                    if (now - _actAt >= 0.045f) Up();
                    return;
                case 'H':
                    if (_p.Whirling)
                    {
                        _charged = true;
                        if (Near(me, 2.2f) > 0) _aloneAt = now;
                        if (now - _aloneAt > 0.7f || fleeing) Up();   // nobody left, or something is about to land
                        return;
                    }
                    if (_p.HeavyCharging)
                    {
                        _charged = true;
                        // Held on into the spin with two or more to spin through; one body is better paid with an art.
                        if (R.Heavy == HeavyReshape.Whirlwind && _p.WhirlReady && _p.ArtMeter > 0.5f && Near(me, 2.4f) >= 2) { _aloneAt = now; return; }
                        if (_p.HeavyChargeElapsed + Dt >= _p.HeavyOpen + Tuning.CombatDepth.PerfectWindow * 0.45f + _releaseErr) Up();   // read next frame
                    }
                    else if (_charged || now - _actAt > 2.5f) Up();   // let go by itself, or dropped by a dash
                    return;
            }

            if (_p.SwordOut) { SwordAway(me, now); return; }
            _sawOut = -1f;
            _fetch = false;
            // Why the hands are empty, for a fight that stalls: nobody to hit, getting out of a blow's way, the last swing, or the distance.
            _wait[_target == null ? 0 : fleeing ? 1 : Cooldown > 0.08f ? 2 : 3] += Dt;
            if (fleeing || now < _nextAt || _target == null) return;

            // A kill has the next leap ready: anyone in reach, at once.
            if (_p.LeapFree && dist < R.LeapFar + 0.6f) { Down('R'); return; }

            if (want == 'L')
            {
                // The earliest a tap counts: once the last swing's gate and the string's pause are nearly up.
                if (dist > far + 0.12f || Cooldown > 0.08f || Get<float>(_p, "_enderPause") > 0.05f) return;
                if (dist < near && _p.NeedleOn && now >= _backUntil && _backUntil < now - 1.5f) { _backUntil = now + 0.45f; return; }
                if (now < _backUntil && dist < near) return;
                Down('L');
            }
            else if (want == 'H')
            {
                if (_p.RunsHeavies && dist < near && _backUntil < now - 2.5f) { _backUntil = now + 0.8f; return; }
                if (now < _backUntil && dist < near) return;
                // Charging walks slowly, so it starts a little outside.
                if (dist > far + 0.35f || Cooldown > 0.05f) return;
                Down('H');
            }
            else if (dist < ArtReach && Cooldown <= 0.05f) Down('A');
        }

        /// <summary>The sword is in the ground: walked to when it is near, else called home.</summary>
        static void SwordAway(Vector2 me, float now)
        {
            if (_sawOut < 0f) { _sawOut = now; _fetch = Roll() < (_now.Who.Sticks ? 0.5f : 1f); }
            if (now - _sawOut < 0.45f || Sword is not { } at) return;
            if (Vector2.Distance(at, me) > 3.2f || now - _sawOut > 1.6f) _fetch = false;
            if (!_fetch && now >= _nextAt) Down('R');
        }

        // ------------------------------------------------------------------ getting there

        static float _nearest, _nearestAt, _direct;
        static Health _nearestTo;

        static Vector2 Toward(Vector2 me, Vector2 at)
        {
            // The enemies' own route map runs from the player: followed back from the target, the last leg in plain sight of the
            // player is the corner to head for.
            // No nearer after a few seconds of that: straight at it, whatever lies between.
            float now = Time.time, d = Vector2.Distance(me, at);
            if (d < _nearest - 0.3f || _nearestTo != _target) { _nearest = d; _nearestTo = _target; _nearestAt = now; }
            if (now - _nearestAt > 4f) { _direct = now + 2.5f; _nearest = d; _nearestAt = now; }
            if (now < _direct) return (at - me).normalized;
            if (!NavField.ClearLine(me, at))
            {
                Vector2 q = at;
                bool seen = false;
                for (int i = 0; i < 160 && !seen; i++) { q += NavField.RouteDirection(q, me) * 0.25f; seen = NavField.ClearLine(me, q); }
                if (seen) at = q;
            }
            Vector2 to = at - me;
            return BestWay(me, to, Mathf.Min(0.8f, to.magnitude));
        }

        /// <summary>Pressed against something for half a second: a step to the side.</summary>
        static Vector2 Unstick(Vector2 me, Vector2 move)
        {
            float now = Time.time;
            if (now < _shakeUntil) return _shake;
            if (move == Vector2.zero || _act != ' ' || (me - _stuckPos).sqrMagnitude > 0.09f) { _stuckAt = now; _stuckPos = me; return move; }
            if (now - _stuckAt < 0.5f) return move;
            _shake = new Vector2(-move.y, move.x) * (Roll() < 0.5f ? 1f : -1f);
            _shakeUntil = now + 0.4f;
            _stuckAt = now;
            return _shake;
        }
    }
}
