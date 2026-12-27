using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;
using F = Convergence.Core.Tuning.ReshapeFx;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// THE EFFECTS on reshaped attacks (EXCHANGE-DEPTH.md 16; ExchangeCatalog.Reshaped has their words, Tuning.ReshapeFx their
    /// numbers): what each does, on the hooks the reshapes and Refine left. Held as entries of the run's ledger, so a run saves
    /// them; what is under way here (a brand, a crack, a free art) is not saved. The few with no code here: Free Wheel is in
    /// CancelHeavyCharge, Rolling Turn in BeginCharge, Full Count in OpenCuts, ReshapeStruck and LeapWouldKill.
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>This effect is held, on a sword with the reshapes on. Whether its own reshape is held is the caller's to know.</summary>
        bool Fx(string id) => Reshaped && (F.DevHeld.Contains(id) || (Exchange.RunModifiers.Live?.StacksOf(id) ?? 0) > 0);

        Color32[] ElementRamp => TexelFx.RampOf(ElementInfo.Tint(Resource?.Element ?? ElementType.Fire));

        static List<Health> EnemiesNear(Vector2 at, float reach, Health not = null)
        {
            var list = new List<Health>();
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (hp != null && hp != not && !hp.IsDead && Vector2.Distance(hp.transform.position, at) <= reach) list.Add(hp);
            }
            return list;
        }

        /// <summary>A new floor: nothing drawn on the last one is still there.</summary>
        public void ForgetReshapeGround()
        {
            _cracks?.Clear();
            _threaded?.Clear();
            _branded = null;
            _leadDue = 0f;
            DiscsToHand();
            ForgetBowShapes();
        }

        void TickReshapeFx()
        {
            if (!Reshaped) return;
            if (MarksOn && Fx("rs_slow_bleed") && Time.time >= _bleedAt) { _bleedAt = Time.time + F.BleedEvery; BleedCuts(); }
            _cracks?.RemoveAll(c => Time.time > c.Until);
        }

        // ------------------------------------------------------------------ what both attacks do to a body

        /// <summary>What the effects make of a light's damage on this body, over its reshape's own share.</summary>
        float EffectShare(Health hp)
        {
            float k = _lightGift;
            if (hp == _branded && Time.time < _brandUntil) k *= 1f + F.BrandLights;
            if (NeedleOn && Fx("rs_threaded")) k *= 1f + F.ThreadedPerBody * Mathf.Clamp(_ordered.Count - 1, 0, F.ThreadedMost);
            return k;
        }

        /// <summary>A heavy of any shape met this body (ResolveArc, HeavyTouch): <paramref name="along"/> is the way the blow went.</summary>
        void HeavyMet(Health hp, Vector2 along)
        {
            if (hp == null) return;
            if (_brandDue && !hp.IsDead)
            {
                _brandDue = false;
                if (Fx("rs_branded"))
                {
                    _branded = hp;
                    _brandUntil = Time.time + F.BrandSeconds;
                    TexelFx.Glint(hp.transform.position, TexelFx.Danger, 6, 0.2f);
                }
            }
            if (hp.IsDead && Fx("rs_thrown_body") && hp.GetComponent<Bosses.Boss>() == null) ThrowBody(hp, along);
        }

        // ------------------------------------------------------------------ any lights

        float _lightGift = 1f;
        bool _backReady;

        /// <summary>The dash or guard was used: Straight Back's light is owed, and Spent Breath may pay again.</summary>
        void Guarded() { _backReady = true; _breathSpent = false; }

        /// <summary>A light begins (DepthLightStarted): whether it is the one after a dash or guard.</summary>
        void LightBegun()
        {
            _lightGift = _backReady && Time.time - _guardedAt <= F.BackSeconds && Fx("rs_straight_back") ? F.BackMul : 1f;
            _backReady = false;
            _leadDue = 0f;
            if (_lightGift > 1f) TexelFx.Star((Vector2)transform.position + Facing.normalized * 0.4f, TexelFx.Gold, 6, 0.16f);
        }

        /// <summary>A light landed (DepthLanded, once a swing). The last of a combo: Last Word, Lead-In, Downbeat. A dance has no
        /// last while each pass meets somebody new.</summary>
        void LightLanded()
        {
            if (_lightHit != 2 || _dancing && _danceNew) return;
            if (Fx("rs_last_word"))
            {
                Resource?.Refund(F.LastMeter);
                TexelFx.Mote(transform.position + Vector3.up * 0.9f, (Vector2)transform.position + Vector2.up * 0.2f, ElementRamp, 0.25f, null, SortingOrders.GroundFx + 2);
            }
            if (StrokeOn && CadenceOn && Fx("rs_downbeat"))
            {
                CadenceBeat = 1;
                _cadenceForgiven = false;
                _cadenceLinkFrom = Time.time;
                _cadenceLinkUntil = Time.time + R.CadenceLinkSeconds + F.BeatExtra;
                _heavyRing ??= HeavyChargeRing.Attach(this);
                Audio.Sfx.Play(Audio.Sound.Perfect, -1, transform.position, 0.6f, note: R.CadenceNotes[0]);
            }
            else if (Fx("rs_lead_in")) _leadDue = Time.time + F.LeadSeconds;
        }

        // LEAD-IN: the heavy that follows a landed combo by itself.
        float _leadDue, _autoHeld;
        bool _quickCharge, _autoHeavy, _autoRelease;

        /// <summary>How long a quick charge takes against its own, 1 when it is an ordinary one.</summary>
        float ChargePace => _quickCharge ? F.LeadCharge : 1f;

        /// <summary>The heavy owed starts as soon as the hands are free. True: it has.</summary>
        bool StartLeadIn(bool held)
        {
            if (_leadDue <= 0f) return false;
            if (Time.time > _leadDue || CadenceLinked) { _leadDue = 0f; return false; }
            if (_cooldown > 0f || Dashing && !DancerOn) return false;
            _leadDue = 0f;
            // Rolling Turn: the button already down asks for the whirlwind, which BeginCharge gives at once.
            _autoHeavy = !(held && WhirlRolls);
            _autoHeld = 0f;
            _pressLive = false;
            BeginCharge();
            return true;
        }

        /// <summary>Its charge: let go for the player as it fills. Attack held on takes it over. True: nothing more to read.</summary>
        bool TickAutoHeavy(float t, bool held)
        {
            if (!_autoHeavy) return false;
            _autoHeld = held ? _autoHeld + Time.deltaTime : 0f;
            if (_autoHeld >= D.HoldToHeavy) { _autoHeavy = false; return false; }   // theirs now, on the same quick charge
            if (t < HeavyOpen || held) return true;
            _autoHeavy = false;
            _autoRelease = true;
            try { ReleaseHeavy(HeavyOpen); }
            finally { _autoRelease = false; }
            return true;
        }

        // ------------------------------------------------------------------ any heavies

        Health _branded;
        float _brandUntil;
        bool _brandDue, _breathSpent;
        /// <summary>Who wears the brand now, if anybody (ReshapeGround draws it).</summary>
        public Health Branded => _branded != null && !_branded.IsDead && Time.time < _brandUntil ? _branded : null;

        /// <summary>Spent Breath: a perfect heavy landed (once a release).</summary>
        void CatchBreath()
        {
            if (_breathSpent || _defenseCooldown <= 0f || !Fx("rs_spent_breath")) return;
            _breathSpent = true;
            _defenseCooldown *= F.BreathLeft;
            TexelFx.Ring(ReleaseCanvas.Feet(transform), TexelFx.Charge, 0.7f, 0.3f, 0.25f);
        }

        /// <summary>Thrown Body: the dead one's picture goes on along the blow and hurts everyone it meets.</summary>
        void ThrowBody(Health dead, Vector2 along)
        {
            var dir = along.sqrMagnitude > 0.0001f ? along.normalized : Facing.normalized;
            Combat.FlungBody.Launch(dead.transform, dir, F.BodyFar, F.BodySpeed, F.BodyRadius, hp =>
            {
                ReshapeCut(hp, F.BodyDamage, true);
                TexelFx.Star(hp.transform.position, TexelFx.Bone, 6, 0.14f);
                Audio.Sfx.Play(Audio.Sound.Thud, hp.transform.position, 0.8f);
            });
        }

        // ------------------------------------------------------------------ Needle

        float _tipAt = -9f;
        bool _fullRun;

        /// <summary>A tip hit landed: Held Off, and Set and Run's moment.</summary>
        void TipLanded(Health hp)
        {
            _tipAt = Time.time;
            if (hp.IsDead || !Fx("rs_held_off")) return;
            float g = ControlBudget.Grant(hp, F.HoldSeconds);
            if (g <= 0f) return;
            StatusEffects.Get(hp.gameObject).ApplyPetrify(g);
            TexelFx.Ring(ReleaseCanvas.Feet(hp.transform), TexelFx.Steel, 0.6f, 0.25f, 0.25f);
        }

        // ------------------------------------------------------------------ Dancer

        List<Health> _threaded;
        float _threadUntil;
        int _threadSerial;
        /// <summary>Those tied together by the last dance, in the order they were passed through; empty when the thread is gone.</summary>
        public List<Health> Threaded
        {
            get
            {
                _threaded ??= new List<Health>();
                if (Time.time > _threadUntil) _threaded.Clear();
                _threaded.RemoveAll(h => h == null || h.IsDead);
                return _threaded;
            }
        }

        /// <summary>A dance passed through somebody new.</summary>
        void ThreadOn(Health hp, bool first)
        {
            if (!Fx("rs_red_thread")) return;
            if (first) { Threaded.Clear(); _threadSerial++; }
            if (hp.IsDead) return;
            Threaded.Add(hp);
            _threadUntil = Time.time + F.ThreadSeconds;
            foreach (var h in _threaded) LinkedBodies.Link(h, -_threadSerial, F.ThreadSeconds, F.ThreadShare, gameObject, "rs_red_thread");
        }

        /// <summary>Empty Shape: the outline a pass leaves, and those near it who hold their blows.</summary>
        void LeaveShape()
        {
            if (!Fx("rs_empty_shape")) return;
            RigGhost.Drop(transform, new Color(1f, 0.82f, 0.38f, 0.85f), F.ShapeSeconds);
            foreach (var hp in EnemiesNear(transform.position, F.ShapeReach))
            {
                float g = ControlBudget.Grant(hp, F.ShapeSeconds);
                if (g > 0f) hp.GetComponent<Enemies.EnemyController>()?.DenyTurns(g);
            }
        }

        // ------------------------------------------------------------------ Marks

        float _bleedAt;

        void BleedCuts()
        {
            foreach (var m in new List<CutMarks>(CutMarks.All))
            {
                if (m.Count == 0 || m.Body == null || m.Body.IsDead) continue;
                float dmg = BasicDamageNow * F.BleedPerCut * F.BleedEvery * m.Count;
                m.Body.Take(new DamageInfo(dmg, Resource?.Element ?? ElementType.Fire, gameObject) { Tick = true, Entry = "rs_slow_bleed" });
            }
        }

        /// <summary>Spatter: a body opened with enough cuts bursts over everyone near it.</summary>
        void Spatter(Health from, Vector2 at, int cuts)
        {
            if (cuts < F.SpatterFrom || !Fx("rs_spatter")) return;
            TexelFx.Spray(at, LedgerFx.Blood, F.SpatterReach);
            foreach (var hp in EnemiesNear(at, F.SpatterReach, from))
            {
                ReshapeCut(hp, F.SpatterPerCut * cuts, false);
                if (hp.IsDead) LeapKill();
            }
        }

        // ------------------------------------------------------------------ One Stroke

        /// <summary>Hit and Gone: the stroke is out and the next is still waited for.</summary>
        bool RunsClear => StrokeOn && _enderPause > 0f && !_enderPending && !_charging && Fx("rs_hit_and_gone");

        /// <summary>Long Wave: what the stroke sends on. Those the blade itself struck are not struck again.</summary>
        IEnumerator SendWave(Vector2 dir)
        {
            var met = new HashSet<Health>();
            foreach (var (hp, _, _) in _ordered) if (hp != null) met.Add(hp);
            Vector2 at = (Vector2)transform.position + dir * 0.5f, start = at;
            float worth = F.WaveDamage * _strokePatience * _lightGift;
            // As far as the floor goes: a wall ends it.
            float far = 0f;
            for (float d = 0.2f; d <= F.WaveFar; d += 0.2f)
            {
                if (Hazards.HazardQuery.CheckCrossing(start + dir * (d - 0.2f), start + dir * d) == Hazards.SightResult.Blocked) break;
                if (Vector2.Distance(Arena.ShotClamp(start + dir * d, 0.2f), start + dir * d) > 0.001f) break;
                far = d;
            }
            if (far < 0.4f) yield break;
            ArsenalFx.Crescent(start + Vector2.up * 0.15f, dir, far, F.WaveHalf, ElementRamp, far / F.WaveSpeed, heavy: true);
            Audio.Sfx.Play(Audio.Sound.Dodge, start, 0.7f);
            float gone = 0f;
            bool first = true;
            while (gone < far)
            {
                yield return null;
                float step = Mathf.Min(far - gone, F.WaveSpeed * Time.deltaTime);
                var next = at + dir * step;
                Clash.CutShots(at, next, F.WaveHalf);
                foreach (var hp in EnemiesNear((at + next) * 0.5f, step * 0.5f + F.WaveHalf + 0.3f))
                {
                    Vector2 to = (Vector2)hp.transform.position - at;
                    float along = Vector2.Dot(to, dir);
                    if (along < -0.3f || along > step + 0.3f || Mathf.Abs(dir.x * to.y - dir.y * to.x) > F.WaveHalf || !met.Add(hp)) continue;
                    ReshapeCut(hp, worth, first);
                    TexelFx.Cut(hp.transform.position, ElementRamp, new Vector2(-dir.y, dir.x), 0.6f);
                    first = false;
                }
                at = next;
                gone += step;
            }
        }

        // ------------------------------------------------------------------ Whirl

        /// <summary>How far a turn's blade reaches now (ResolveArc's own range for it).</summary>
        float TurnRange => (Art.Gear.StatPercents.Apply(BaseRange, Stats.Range) + R.TurnReach + (Resource?.AttackRangeNow ?? 0f)) * Mods.RangeMul * AoeScale;

        /// <summary>Loose Edge: the third turn's ring, from the blade's reach outward. Those the blade struck are not struck again;
        /// each it meets feeds the meter as a body the turn struck does. A wall stops it for whoever stands behind.</summary>
        IEnumerator ThrowEdge()
        {
            var met = new HashSet<Health>();
            foreach (var (hp, _, _) in _ordered) if (hp != null) met.Add(hp);
            Vector2 at = transform.position;
            float from = TurnRange * 0.7f, far = Mathf.Max(F.EdgeFar * AoeScale, from + 1f), worth = F.EdgeDamage * _lightGift;
            ArsenalFx.Edge(at, from, far, ElementRamp, (far - from) / F.EdgeSpeed);
            Audio.Sfx.Play(Audio.Sound.Dodge, at, 0.7f);
            bool first = true;
            for (float r = from; r < far;)
            {
                yield return null;
                float next = Mathf.Min(far, r + F.EdgeSpeed * Time.deltaTime);
                Clash.CutShotsInRing(at, r, next);
                foreach (var hp in EnemiesNear(at, next + 0.3f))
                {
                    Vector2 to = (Vector2)hp.transform.position - at;
                    if (to.magnitude < r - 0.3f || Hazards.HazardQuery.CheckCrossing(at, hp.transform.position) == Hazards.SightResult.Blocked || !met.Add(hp)) continue;
                    ReshapeCut(hp, worth, first);
                    TurnFed(hp);
                    TexelFx.Cut(hp.transform.position, ElementRamp, new Vector2(-to.y, to.x).normalized, 0.6f);
                    first = false;
                }
                r = next;
            }
        }

        class Swept { public Health Hp; public Rigidbody2D Body; public float Angle, Far, Radius, Goes, Gone; public bool Met; }

        static float HalfWidth(Health hp)
        {
            var c = hp.GetComponent<Collider2D>();
            return c != null ? Mathf.Max(c.bounds.extents.x, c.bounds.extents.y) : 0.4f;
        }

        /// <summary>Swept Round: a turn's blade comes to rest at the front, and those it struck go round with it, up to a quarter of
        /// the way and never past the front, so they pile up on whoever stands there. Those who meet are both hurt, each once a turn, if one had some way to come.
        /// An elite, or one the turn missed, is not moved but can be run into. A wall stops a body; a pit takes it, as with any shove.</summary>
        IEnumerator SweepRound()
        {
            Vector2 at = transform.position, front = ArcFacing;
            int way = SwingSmear.TurnOf(transform);
            if (way == 0) way = front.x < 0f ? 1 : -1;
            float ahead = Mathf.Atan2(front.y, front.x) * Mathf.Rad2Deg;
            var going = new List<Swept>();
            foreach (var (hp, _, _) in _ordered)
            {
                if (hp == null || hp.IsDead || hp.Anchored) continue;
                var body = hp.GetComponent<Rigidbody2D>();
                Vector2 to = (Vector2)hp.transform.position - at;
                if (body == null || to.sqrMagnitude < 0.01f) continue;
                float angle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg, left = Mathf.Repeat(way * (ahead - angle), 360f);
                if (left < F.SweepFront || left > 360f - F.SweepFront) continue;   // there already: what the others run into
                going.Add(new Swept { Hp = hp, Body = body, Angle = angle, Far = to.magnitude, Radius = HalfWidth(hp), Goes = way * Mathf.Min(F.SweepDegrees, left) });
                hp.MarkShoved();
                TexelFx.Puff(ReleaseCanvas.Feet(hp.transform), TexelFx.Stone, 4, 2.5f, 0.25f, TexelFx.Ground);
            }
            if (going.Count == 0) yield break;
            var hurt = new HashSet<Health>();
            bool first = true;
            void Hurt(Health hp)
            {
                if (!hurt.Add(hp)) return;
                ReshapeCut(hp, F.SweepDamage, first);
                first = false;
            }
            const int Pieces = 5;   // of a step, so that bodies stop where they touch and none is shunted on out of reach
            var still = new HashSet<Rigidbody2D>();
            for (float t = 0f; t < F.SweepSeconds + 0.1f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                foreach (var b in still) if (b != null) b.linearVelocity = Vector2.zero;
                foreach (var s in going)
                {
                    if (s.Met || s.Hp == null || s.Hp.IsDead) continue;
                    Vector2 p = s.Body.position, was = p;
                    for (int i = 1; i <= Pieces && !s.Met; i++)
                    {
                        float u = Mathf.Clamp01((t + Time.fixedDeltaTime * i / Pieces) / F.SweepSeconds), k = 1f - (1f - u) * (1f - u);
                        float a = (s.Angle + s.Goes * k) * Mathf.Deg2Rad, far = Mathf.Lerp(s.Far, F.SweepRing, F.SweepEase * k);
                        Vector2 next = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, step = next - p;
                        if (step.sqrMagnitude < 1e-6f) break;
                        if (Solid(next + step.normalized * s.Radius)) { s.Met = true; break; }
                        foreach (var other in EnemiesNear(next, s.Radius + 1.6f, s.Hp))
                        {
                            Vector2 to = (Vector2)other.transform.position - next;
                            // One ahead of it on the way round, near enough to touch.
                            if (to.magnitude > s.Radius + HalfWidth(other) + 0.03f || Vector2.Dot(to, step) <= 0f) continue;
                            s.Met = true;
                            still.Add(other.GetComponent<Rigidbody2D>());
                            if (s.Gone < F.SweepLeast) break;   // side by side already: no blow in that
                            Vector2 mid = next + to * 0.5f;
                            TexelFx.Star(mid + Vector2.up * 0.3f, TexelFx.Steel, 7, 0.16f);
                            TexelFx.Puff(mid, TexelFx.Stone, 6, 3f, 0.25f, TexelFx.Ground);
                            Audio.Sfx.Play(Audio.Sound.Thud, mid, 0.8f);
                            Hurt(s.Hp);
                            Hurt(other);
                            break;
                        }
                        if (s.Met) break;
                        s.Gone += step.magnitude;
                        p = next;
                    }
                    if (s.Met) still.Add(s.Body);
                    if ((p - was).sqrMagnitude < 1e-6f) continue;
                    s.Body.MovePosition(p);
                    s.Hp.MarkShoved();
                }
            }
        }

        // ------------------------------------------------------------------ Charge

        /// <summary>Where Turnabout turns to: the stick, else whoever is aimed at, else straight back.</summary>
        Vector2 TurnTo(Vector2 was)
        {
            var stick = Controls.Move;
            if (stick.sqrMagnitude > 0.09f) return stick.normalized;
            var on = Targeting != null ? Targeting.Target : null;
            Vector2 to = on != null && !on.IsDead ? (Vector2)on.transform.position - (Vector2)transform.position : -was;
            return to.sqrMagnitude > 0.04f ? to.normalized : -was;
        }

        // ------------------------------------------------------------------ Leap

        [System.Serializable] public struct Crack { public Vector2 At; public float Until; }
        List<Crack> _cracks;
        /// <summary>Twice Struck: the floor's cracks (ReshapeGround rings them).</summary>
        public List<Crack> Cracks => _cracks ??= new List<Crack>();

        /// <summary>A leap came down here: a crack near it bursts; with none it leaves one. True: the burst killed somebody.</summary>
        bool CrackFloor(Vector2 at)
        {
            if (!Fx("rs_twice_struck")) return false;
            int i = Cracks.FindIndex(c => Time.time <= c.Until && Vector2.Distance(c.At, at) <= F.CrackNear);
            if (i < 0) { _cracks.Add(new Crack { At = at, Until = Time.time + F.CrackSeconds }); return false; }
            var burst = _cracks[i].At;
            _cracks.RemoveAt(i);
            TexelFx.Shock(burst, TexelFx.Gold, TexelFx.Stone, F.CrackReach);
            ArsenalFx.SpikeRing(burst, F.CrackReach * 0.6f, 9, TexelFx.Stone, SortingOrders.GroundFx);
            Audio.Sfx.Play(Audio.Sound.Slam, burst, 1f);
            bool killed = false, first = true;
            foreach (var hp in EnemiesNear(burst, F.CrackReach))
            {
                ReshapeCut(hp, F.CrackDamage, first);
                killed |= hp.IsDead;
                first = false;
            }
            return killed;
        }

        // ------------------------------------------------------------------ Whirlwind

        /// <summary>Rolling Turn: a whirlwind straight out of the third turn.</summary>
        bool WhirlRolls => TurnsLights && WhirlReady && ComboIndex > 0 && ComboIndex % 3 == 0 && Fx("rs_rolling_turn");

        /// <summary>Let Fly: the spin was let go with meter left, and everyone round is flung the way the player aims.</summary>
        void LetFly()
        {
            if (!Fx("rs_let_fly") || _whirlTurns == 0) return;
            var stick = Controls.Move;
            var dir = stick.sqrMagnitude > 0.09f ? stick.normalized : Facing.normalized;
            float reach = LeapRadius - R.LeapReach + R.WhirlReach + 0.3f;
            bool first = true;
            foreach (var hp in EnemiesNear(transform.position, reach))
            {
                ReshapeCut(hp, F.FlyDamage, first);
                first = false;
                if (hp.IsDead) { HeavyMet(hp, dir); continue; }
                if (hp.Anchored) continue;   // an elite takes the blow where it stands
                DragToward.Push(hp, (Vector2)hp.transform.position - dir, F.FlyFar, F.FlySeconds);
                StartCoroutine(Flying(hp, dir));
            }
            if (first) return;
            TexelFx.Arc(transform.position, TexelFx.Steel, dir, 1.3f, ReleaseCanvas.UnderBody(transform));
            Audio.Sfx.Play(Audio.Sound.Slam, transform.position, 0.6f);
        }

        IEnumerator Flying(Health hp, Vector2 dir)
        {
            float until = Time.time + F.FlySeconds;
            while (Time.time < until)
            {
                yield return new WaitForFixedUpdate();
                if (hp == null || hp.IsDead) yield break;
                Vector2 p = hp.transform.position;
                foreach (var other in EnemiesNear(p, 0.6f, hp))
                {
                    // One ahead of it, not one flying beside it.
                    if (Vector2.Dot(((Vector2)other.transform.position - p).normalized, dir) < 0.5f) continue;
                    ReshapeCut(hp, F.FlyBody, false);
                    ReshapeCut(other, F.FlyBody, false);
                    TexelFx.Star(p + dir * 0.3f, TexelFx.Steel, 5, 0.12f);
                    yield break;
                }
                if (Solid(p + dir * 0.45f))
                {
                    ReshapeCut(hp, F.FlyWall, false);
                    TexelFx.Shock(p + dir * 0.4f, TexelFx.Steel, TexelFx.Stone, 0.7f);
                    Audio.Sfx.Play(Audio.Sound.Slam, p, 0.8f);
                    if (hp.IsDead) HeavyMet(hp, -dir);
                    yield break;
                }
            }
        }

        /// <summary>Something that stands still is here: a room's wall, a column. An open edge holds bodies too, but is no wall.</summary>
        static bool Solid(Vector2 at)
        {
            if (Arena.PastOpenEdge(at, -0.3f)) return false;
            foreach (var c in Physics2D.OverlapCircleAll(at, 0.22f))
                if (!c.isTrigger && c.GetComponentInParent<Health>() == null) return true;
            return false;
        }

        // ------------------------------------------------------------------ Cadence

        bool _encore;
        /// <summary>Encore: the next art costs nothing (the ring at the feet).</summary>
        public bool EncoreReady => _encore && DepthActive;

        /// <summary>Walking Beat: across to whoever is aimed at, there as the blow lands. False: nobody to go to.</summary>
        bool WalkTheBeat(float contact)
        {
            var on = Targeting != null ? Targeting.Target : null;
            if (on == null || on.IsDead || !Fx("rs_walking_beat")) return false;
            Vector2 to = on.transform.position - transform.position;
            if (to.sqrMagnitude > 0.01f) Facing = to.normalized;
            float far = LungeReach(Facing.normalized, F.WalkFar);
            if (far <= D.CrashStep) return false;
            float run = Mathf.Clamp(contact, 0.08f, 0.22f);
            TexelFx.Puff(ReleaseCanvas.Feet(transform), TexelFx.Stone, 6, 4f, 0.3f, TexelFx.Ground);
            Dash(Facing, far / run, run);
            return true;
        }

        // ------------------------------------------------------------------ Dancer + Thrown Blade

        float _swordPressAt, _swordPassFor;
        bool _swordPress;
        bool DancesToSword => DancerOn && ThrowsHeavies && Fx("rs_round_the_blade");

        /// <summary>The sword is out and lights go to it: a tap passes through it, attack held (or the art button) calls it home.</summary>
        void TickSwordDance(bool tapped, bool held, bool artTapped)
        {
            if (tapped) { _swordPress = true; _swordPressAt = Time.time; }
            if (artTapped || _swordPress && held && Time.time - _swordPressAt >= D.HoldToHeavy)
            {
                _swordPress = false;
                _swordPassFor = 0f;
                _sword.Recall();
                return;
            }
            if (_swordPress && !held) { _swordPress = false; _swordPassFor = Time.time + 0.35f; }
            if (Time.time > _swordPassFor || _cooldown > 0f || _sword.State != LodgedBlade.Leg.Stuck) return;
            _swordPassFor = 0f;
            Vector2 to = _sword.Foot - (Vector2)transform.position;
            var dir = to.sqrMagnitude > 0.01f ? to.normalized : Facing.normalized;
            float far = LungeReach(dir, to.magnitude + R.DancePast, stopAtTarget: false);
            // A pit or a wall between: the feet can't get there, so the sword comes instead.
            if (to.magnitude > F.BladeFar || far < to.magnitude) { _sword.Recall(); return; }
            StartCoroutine(PassTheSword(dir, far, to.magnitude, _sword));
        }

        IEnumerator PassTheSword(Vector2 dir, float far, float at, LodgedBlade sword)
        {
            float run = Mathf.Max(R.DanceSeconds, far / 24f) * AttackPace, meet = run * Mathf.Clamp01(at / far);
            Vector2 from = transform.position, foot = sword.Foot;
            sword.PassUntil = Time.time + run + 0.08f;
            Facing = dir;
            var step = DanceStep(++_dancePass % 3);
            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(step.Motion, 0.35f, false);
            _cooldown = run + R.DanceRest * AttackPace;
            _lockTimer = run;
            _lockFreesAfterStrike = false;
            Dash(dir, far / run, run);
            if (R.Has(ReshapeStep.Untouched)) StartCoroutine(SlipFor(run + 0.05f));
            LeaveShape();
            TexelFx.Cut(from + dir * (far * 0.5f), TexelFx.Steel, dir, far * 0.5f);
            yield return new WaitForSeconds(meet);
            if (Health == null || Health.IsDead) yield break;
            var round = sword != null ? EnemiesNear(foot, F.BladeRound) : new List<Health>();
            bool first = true;
            foreach (var hp in round)
            {
                ReshapeCut(hp, F.BladeDamage * _lightGift, first);
                TexelFx.Cut(hp.transform.position, TexelFx.Gold, ((Vector2)hp.transform.position - foot).normalized, 0.6f);
                first = false;
            }
            foreach (var hp in EnemiesNear(from + dir * (far * 0.5f), far * 0.5f + 0.6f))
            {
                Vector2 to = (Vector2)hp.transform.position - from;
                if (round.Contains(hp) || Mathf.Abs(dir.x * to.y - dir.y * to.x) > 0.6f) continue;
                ReshapeCut(hp, F.BladePass, first);
                first = false;
            }
            TexelFx.Ring(foot, first ? TexelFx.Steel : TexelFx.Gold, 0.35f, F.BladeRound, 0.28f, 1.6f);
            if (first) yield break;
            Audio.Sfx.Play(Audio.Sound.Crit, foot, 0.7f);
            Feed(false, D.LightFill);
        }
    }
}
