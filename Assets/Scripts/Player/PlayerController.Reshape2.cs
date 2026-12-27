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
    /// The second five RESHAPES (EXCHANGE-DEPTH.md 12), rough, on the greatsword. What they show on the floor is
    /// <see cref="ReshapeGround"/>.
    ///   ONE STROKE    one slow big cut in place of the three: a whole combo's meter from one opening, then a long wait.
    ///   WHIRL         every light a full turn; each body struck sends its own share into the meter.
    ///   DANCER        each light runs through a body to its far side; a new body each time keeps the dance going.
    ///   CHARGE        a heavy runs down a line, and hits harder the further it has run.
    ///   LEAP          a heavy leaps onto a body; a kill lets the next go at once, none leaves you stuck a beat.
    /// </summary>
    public partial class PlayerController
    {
        bool StrokeOn => Reshaped && R.Light == LightReshape.OneStroke;
        bool TurnsLights => Reshaped && R.Light == LightReshape.Whirl;
        public bool DancerOn => Reshaped && R.Light == LightReshape.Dancer;
        public bool RunsHeavies => Reshaped && R.Heavy == HeavyReshape.Charge;
        public bool LeapsHeavies => Reshaped && R.Heavy == HeavyReshape.Leap;

        // ------------------------------------------------------------------ One Stroke

        [System.NonSerialized] public ReshapeGround _reshapeGround;

        static AttackStep _stroke;
        /// <summary>Swung as the light combo's last hit (StartEnder), whose own factor is taken out of the price.</summary>
        static AttackStep StrokeStep => _stroke ??= new AttackStep
        { Name = "One Stroke", Motion = AttackMotion.HeavyCleave, DamageMultiplier = R.StrokeDamage / D.EnderDamage, IntervalMultiplier = R.StrokeInterval };

        // ------------------------------------------------------------------ Whirl

        static AttackStep[] _turns;
        static AttackStep TurnStep(int hit)
        {
            _turns ??= new[] { Turn("Turn I", AttackMotion.CycloneSpin), Turn("Turn II", AttackMotion.HeavyWhirl), Turn("Turn III", AttackMotion.CycloneSpin, false) };
            return _turns[Mathf.Clamp(hit, 0, 2)];
        }
        static AttackStep Turn(string name, AttackMotion m, bool drawn = true)
            => new() { Name = name, Motion = m, DamageMultiplier = 1f, IntervalMultiplier = 1.1f, AreaOfEffect = true, CleavesAll = true, RangeBonus = R.TurnReach,
                    StrikesOnDraw = drawn };   // the last is swung as the light combo's weighted hit, which waits for its own strike

        /// <summary>One body struck by a turn: its share of the meter, seen going into the player.</summary>
        void TurnFed(Health hp)
        {
            Feed(false, R.TurnFill);
            TexelFx.Mote(hp.transform.position, (Vector2)transform.position + Vector2.up * 0.2f, TexelFx.Gold, 0.28f, null, SortingOrders.GroundFx + 2);
        }

        // ------------------------------------------------------------------ Dancer

        static AttackStep[] _passes;
        static AttackStep DanceStep(int hit)
        {
            _passes ??= new[] { Pass("Pass I", AttackMotion.CrescentCut), Pass("Pass II", AttackMotion.CycloneCut), Pass("Pass III", AttackMotion.CrescentCut) };
            return _passes[Mathf.Clamp(hit, 0, 2)];
        }
        static AttackStep Pass(string name, AttackMotion m)
            => new() { Name = name, Motion = m, DamageMultiplier = 1f, IntervalMultiplier = 1f, StrikeWidth = R.DanceWidth, CleavesAll = true };

        HashSet<Health> _danced;
        bool _dancing, _danceNew;
        int _dancePass, _danceSerial;
        float _danceAt = -9f;

        bool DanceLive => _danced != null && Time.time - _danceAt < ComboResetSeconds;
        /// <summary>This body is part of the dance under way (ReshapeGround marks the others).</summary>
        public bool AlreadyDanced(Health hp) => DanceLive && _danced.Contains(hp);

        /// <summary>The body the next pass goes through: the locked one; else the nearest not yet danced, on the stick's side
        /// when it is held; else the nearest there is.</summary>
        public Health DancePartner()
        {
            if (Targeting != null && Targeting.HeldLock) return InReach(Targeting.Locked, R.DanceReachNow) ? Targeting.Locked : null;
            var stick = Controls.Move;
            Health best = null;
            float bestAt = float.MaxValue;
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (!InReach(hp, R.DanceReachNow)) continue;
                Vector2 to = hp.transform.position - transform.position;
                float at = to.magnitude + (AlreadyDanced(hp) ? 10f : 0f);
                if (stick.sqrMagnitude > 0.09f && Vector2.Dot(stick.normalized, to.normalized) < 0.3f) at += 5f;
                if (at < bestAt) { bestAt = at; best = hp; }
            }
            return best;
        }

        bool InReach(Health hp, float reach)
            => hp != null && !hp.IsDead && Vector2.Distance(hp.transform.position, transform.position) <= reach;

        void StartPass(AttackStep step, float swingWindow, bool alt)
        {
            TickDance();   // the last one's parting cut, before it is forgotten
            _danceOver = false;
            if (!DanceLive || _dancePass == 0) { (_danced ??= new HashSet<Health>()).Clear(); _dancePass = 0; }
            var partner = DancePartner();
            if (partner != null)
            {
                Vector2 to = partner.transform.position - transform.position;
                if (to.sqrMagnitude > 0.01f) Facing = to.normalized;
            }
            var dir = Facing.sqrMagnitude > 0.0001f ? Facing.normalized : Vector2.right;
            float body = partner != null ? Vector2.Distance(partner.transform.position, transform.position) : 0f;
            float far = LungeReach(dir, partner != null ? body + R.DancePast : R.DanceIdle, stopAtTarget: false);
            float run = R.DanceSeconds * AttackPace, lead = Rig != null ? Rig.StrikeStartSeconds(step.Motion, swingWindow) : 0f;
            float meet = lead + run * (far > 0.05f ? Mathf.Clamp01(body / far) : 0f);

            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(step.Motion, swingWindow, alt);
            SmearSwing(swingWindow, false);
            _cooldown = Mathf.Max(lead + run + R.DanceRest * AttackPace, 0.2f);
            _lockTimer = lead + run;
            _lockFreesAfterStrike = false;
            _settleIsFree = true;
            _dancePass++;
            _danceAt = Time.time;
            _danceNew = false;
            // Past the third pass (or on it) the dance is over unless this one meets somebody new (Danced).
            _enderOut = lead + run;
            _enderPause = _dancePass >= 3 ? lead + run + R.DancePause * AttackPace : 0f;
            StartCoroutine(PassThrough(step, dir, far, lead, run, meet, ++_danceSerial));
        }

        IEnumerator PassThrough(AttackStep step, Vector2 dir, float far, float lead, float run, float meet, int serial)
        {
            Vector2 from = transform.position;
            LeaveShape();
            if (lead > 0f) yield return new WaitForSeconds(lead);
            if (serial != _danceSerial || Dashing || Health == null || Health.IsDead) yield break;
            if (far > 0.05f)
            {
                Dash(dir, far / run, run);
                if (R.Has(ReshapeStep.Untouched)) StartCoroutine(SlipFor(run + 0.05f));
                TexelFx.Cut(from + dir * (far * 0.5f), TexelFx.Steel, dir, far * 0.5f);
            }
            if (meet > lead) yield return new WaitForSeconds(meet - lead);
            if (serial != _danceSerial || Health == null || Health.IsDead) yield break;
            // One cut laid along the whole pass, and a blade's length of it past where the feet end when there is nobody.
            var path = step.Clone();
            float plain = Art.Gear.StatPercents.Apply(BaseRange, Stats.Range) + (Resource?.AttackRangeNow ?? 0f);
            path.RangeBonus = Mathf.Max(0f, (far + 0.35f) / Mathf.Max(0.01f, Mods.RangeMul) - plain);
            _arcOrigin = from;
            _arcFacing = dir;
            _dancing = true;
            try { ResolveArc(path, false, advanceCombo: false); }
            finally { _dancing = false; _arcOrigin = null; _arcFacing = null; }
            if (_danceNew) { _enderPause = 0f; yield break; }
            if (_dancePass >= 3) { _dancePass = 0; _danceOver = true; }   // over: the next light starts another
        }

        float DanceShare(Health hp)
            => _danced != null && _danced.Contains(hp) ? R.DanceAgain : 1f + R.DanceStep * Mathf.Min(_danced?.Count ?? 0, R.DanceMostNow);

        void Danced(Health hp)
        {
            if (!(_danced ??= new HashSet<Health>()).Add(hp)) return;
            if (!_danceNew) Audio.Sfx.Play(Audio.Sound.Good, -1, hp.transform.position, 0.5f, note: 1f + 0.12f * Mathf.Min(_danced.Count - 1, R.DanceMost));
            _danceNew = true;
            ThreadOn(hp, _danced.Count == 1);
            TexelFx.Star(hp.transform.position, TexelFx.Gold, 5, 0.12f);
        }

        // ------------------------------------------------------------------ Charge

        /// <summary>How far a run let go now would go down the facing (what ReshapeGround draws).</summary>
        public float ChargeReachNow => LungeReach(Facing.normalized, ChargeFarAt(HeavyChargeElapsed) + (HeavyInWindow ? R.ChargePerfect : 0f), stopAtTarget: false);
        float ChargeFarAt(float t) => Mathf.Lerp(R.ChargeNear, R.ChargeFarNow, Mathf.Clamp01(t / HeavyOpen));

        void ReleaseCharge(float t, float mul, bool perfect)
        {
            var step = DriveStep;
            var dir = Facing.sqrMagnitude > 0.0001f ? Facing.normalized : Vector2.right;
            float far = LungeReach(dir, ChargeFarAt(t) + (perfect ? R.ChargePerfect : 0f), stopAtTarget: false);
            float window = IntervalFor(step), run = Mathf.Max(0.06f, far / R.ChargeSpeed);
            float lead = 0f;
            var rig = Rig;
            if (rig != null)
            {
                rig.SetSwingHop(0f);
                rig.PlayAttack(step.Motion, window, false);
                rig.WeighSwing(0f, 1f, 1f, run + R.ChargeRest * 0.5f);   // the point held out for the whole run
                lead = rig.StrikeStartSeconds(step.Motion, window);
            }
            _lastSwingMotion = step.Motion;
            _lastSwingAlt = false;
            SmearSwing(window, false);
            _cooldown = lead + run + R.ChargeRest * AttackPace;
            _lockTimer = lead + run + 0.05f;
            _lockFreesAfterStrike = false;
            _settleIsFree = true;
            bool second = _chargeSecond;
            _heavyIndex = second ? 0 : 1;
            ComboIndex = 0;
            _comboTimer = _cooldown + ComboResetSeconds * Mods.ComboTimeMul;
            bool whiffed = Effects != null && !Effects.OnSwing(false);
            StartCoroutine(RunThrough(dir, far, lead, run, whiffed ? 0f : (second ? D.CrashDamage : D.DriveDamage) * mul));
        }

        IEnumerator RunThrough(Vector2 dir, float far, float lead, float run, float share)
        {
            if (lead > 0f) yield return new WaitForSeconds(lead);
            if (Health == null || Health.IsDead) yield break;
            Vector2 from = transform.position;
            var met = new HashSet<Health>();
            bool fed = false;
            float bank = RunBank, most = _fullRun || bank <= 0f ? 1f : R.SecondWindMost;
            _fullRun = false;
            bool turns = Fx("rs_turnabout"), scores = Fx("rs_scored_ground");
            float scored = 0f;
            _runBank = 0f;
            _lunging = true;   // committed: nothing stops it early
            if (far > 0.05f) Dash(dir, far / run, run);
            Audio.Sfx.Play(Audio.Sound.Dodge, transform.position, 0.8f);
            float at = 0f, puff = 0f;
            while (true)
            {
                Vector2 me = transform.position;
                float ran = Mathf.Clamp(Vector2.Dot(me - from, dir), 0f, far);
                if (share > 0f) Clash.CutShotsInSwing(me, dir, R.ChargePoint, R.ChargeHalf, false);
                foreach (var e in new List<Enemies.EnemyController>(Enemies.EnemyRegistry.All))
                {
                    var hp = e != null ? e.GetComponent<Health>() : null;
                    if (hp == null || hp.IsDead || met.Contains(hp)) continue;
                    Vector2 to = (Vector2)hp.transform.position - me;
                    float along = Vector2.Dot(to, dir), across = Mathf.Abs(dir.x * to.y - dir.y * to.x);
                    if (along < -0.45f || along > R.ChargePoint || across > R.ChargeHalf) continue;
                    if (Hazards.HazardQuery.Query(me, hp.transform.position, gameObject, hp.gameObject) == Hazards.SightResult.Blocked) continue;
                    met.Add(hp);
                    float k = Mathf.Min((ran + bank) / R.ChargeFarNow, most);
                    bool hit = HeavyTouch(hp, me, share * Mathf.LerpUnclamped(R.ChargeShort, R.ChargeLongNow, k), dir, met.Count - 1, !fed, keep: 1f);   // nothing lost body by body: the last is met hardest
                    fed |= hit;
                    if (hit) TexelFx.Cut(hp.transform.position, k > 0.6f ? TexelFx.Gold : TexelFx.Steel, dir, 0.5f + 0.7f * k);
                    if (hit) CarryAlong(hp, dir, far - ran);
                }
                if (scores && ran >= scored) { scored = ran + F.GroundEvery; ResidueField.Spawn(Vector2.Lerp(me, ReleaseCanvas.Feet(transform), 0.5f), F.GroundRadius, Resource?.Element ?? ElementType.Fire, F.GroundSeconds, this).BurnMul = F.GroundBurn; }
                if (turns && Controls.AttackTapped)
                {
                    // Turnabout: once, a run of its own from here (a turn beside a body must not hit it twice in full); everyone
                    // may be met again.
                    turns = false;
                    _pressLive = false;
                    _lightBuffer = 0f;
                    bank = 0f;
                    most = 1f;
                    from = me;
                    dir = TurnTo(dir);
                    Facing = dir;
                    far = LungeReach(dir, R.ChargeFarNow, stopAtTarget: false);
                    run = Mathf.Max(0.06f, far / R.ChargeSpeed);
                    at = puff = scored = 0f;
                    met.Clear();
                    float whole = IntervalFor(DriveStep);
                    Rig?.PlayAttack(DriveStep.Motion, whole, false);
                    Rig?.WeighSwing(0f, 1f, 1f, run + R.ChargeRest * 0.5f);
                    _cooldown = run + R.ChargeRest * AttackPace;
                    _lockTimer = run + 0.05f;
                    if (far > 0.05f) Dash(dir, far / run, run);
                    TexelFx.Star(ReleaseCanvas.Feet(transform), TexelFx.Gold, 5, 0.14f);
                    Audio.Sfx.Play(Audio.Sound.Dodge, transform.position, 0.8f);
                    yield return null;
                    continue;
                }
                if (at >= run + (turns ? F.TurnGrace : 0f)) break;
                if (at < run && at >= puff) { puff += 0.06f; TexelFx.Puff(ReleaseCanvas.Feet(transform), TexelFx.Stone, 4, 3f, 0.3f, TexelFx.Ground); }
                at += Time.deltaTime;
                yield return null;
            }
            _lunging = false;
            BankRun(bank + Mathf.Clamp(Vector2.Dot((Vector2)transform.position - from, dir), 0f, far));
            if (!fed && share > 0f) Resource?.OnAttackMissed();
            else if (fed) OnWeaponUsed?.Invoke();
        }

        // ------------------------------------------------------------------ Leap

        static AttackStep _leapStep;
        static AttackStep LeapStep => _leapStep ??= new AttackStep
        {
            Name = "Leap", Motion = AttackMotion.SunderSlam, DamageMultiplier = R.LeapDamage, IntervalMultiplier = D.HeavyIntervalMul,
            AreaOfEffect = true, CleavesAll = true, RangeBonus = R.LeapReach,
        };

        bool _leapLanding, _leapKilled, _leapFlying;
        float _leapFreeUntil, _leapTapAt = -9f, _leapJudgedAt = -9f;
        int _leapKills;

        /// <summary>A kill has the next leap ready: a press goes at once. And what is left of that, 1 to 0.</summary>
        public bool LeapFree => LeapsHeavies && !_leapFlying && Time.time < _leapFreeUntil;
        public float LeapFree01 => LeapFree ? (_leapFreeUntil - Time.time) / R.LeapFreeSeconds : 0f;
        public bool LeapFlying => _leapFlying;

        float LeapFarAt(float t) => Mathf.Lerp(R.LeapNear, R.LeapFar, Mathf.Clamp01(t / HeavyOpen));
        /// <summary>How far a leap let go now would go.</summary>
        public float LeapFarNow => LeapFree ? R.LeapFar : LeapFarAt(HeavyChargeElapsed) + (HeavyInWindow ? R.LeapPerfect : 0f);
        public float LeapRadius => (Art.Gear.StatPercents.Apply(BaseRange, Stats.Range) + R.LeapReach + (Resource?.AttackRangeNow ?? 0f)) * Mods.RangeMul * AoeScale;

        /// <summary>A leap at full power would surely kill this body: its lowest roll, no crit, against health and armour.</summary>
        public bool LeapWouldKill(Health hp)
        {
            if (hp == null || hp.IsDead) return false;
            var armour = hp.GetComponent<EnemyArmor>();
            float need = hp.Current + (armour != null ? armour.Current : 0f);
            if (UnderLowMark(hp, need) || AllCut(hp)) return true;
            return LeapAppetite * (BaseDamage + Mods.BonusDamage) * (1f - Tuning.Attack.DamageSpread) * WeaponDamageMul * R.LeapDamage >= need;
        }

        /// <summary>Where a leap of <paramref name="far"/> comes down: on the body aimed at, or (a free one) the nearest it
        /// would kill, the stick's side first; with nobody, that far down the facing.</summary>
        public Vector2 LeapTo(float far)
        {
            Vector2 me = transform.position;
            Health on = null;
            if (LeapFree && !(Targeting != null && Targeting.HeldLock))
            {
                var stick = Controls.Move;
                float best = float.MaxValue;
                foreach (var e in Enemies.EnemyRegistry.All)
                {
                    var hp = e != null ? e.GetComponent<Health>() : null;
                    if (!InReach(hp, far + LeapRadius * 0.6f)) continue;
                    Vector2 to = (Vector2)hp.transform.position - me;
                    float at = to.magnitude + (LeapWouldKill(hp) ? 0f : 10f);
                    if (stick.sqrMagnitude > 0.09f && Vector2.Dot(stick.normalized, to.normalized) < 0.3f) at += 5f;
                    if (at < best) { best = at; on = hp; }
                }
            }
            else if (Targeting != null) on = Targeting.Target;
            Vector2 by;
            if (on != null && !on.IsDead)
            {
                Vector2 to = (Vector2)on.transform.position - me;
                // Down just short of it, so the blade is what lands on it.
                by = to.normalized * Mathf.Min(far, Mathf.Max(0f, to.magnitude - 0.45f));
            }
            else by = (Facing.sqrMagnitude > 0.0001f ? Facing.normalized : Vector2.right) * far;
            var end = LeapStop(me, by);
            return Arena.OnFloor(end, 0.2f) ? end : me + by.normalized * LungeReach(by.normalized, by.magnitude, stopAtTarget: false);
        }

        /// <summary>The window a kill opened: a press leaps at once, one a moment early is kept. True: the press was taken.</summary>
        bool TickLeapFree(bool attackTapped)
        {
            if (!LeapsHeavies) return false;
            if (attackTapped) _leapTapAt = Time.time;
            if (_leapFlying) { _pressLive = false; _lightBuffer = 0f; return true; }
            if (!LeapFree || _cooldown > 0f || Time.time - _leapTapAt > 0.2f) return false;
            _leapTapAt = -9f;
            _pressLive = false;
            _lightBuffer = 0f;
            ReleaseLeap(R.LeapFar, 1f);
            return true;
        }

        void ReleaseLeap(float far, float mul)
        {
            Vector2 me = transform.position, end = LeapTo(far);
            _leapFreeUntil = 0f;
            _leapFlying = true;
            _leapKilled = false;
            if ((end - me).sqrMagnitude > 0.01f) Facing = (end - me).normalized;
            _heavyIndex = _chargeSecond ? 0 : 1;
            ComboIndex = 0;
            _lockTimer = R.LeapAir + 0.02f;
            _cooldown = R.LeapAir + 0.05f;
            _comboTimer = R.LeapAir + ComboResetSeconds * Mods.ComboTimeMul;
            _lockFreesAfterStrike = false;
            _settleIsFree = false;
            bool whiffed = Effects != null && !Effects.OnSwing(false);
            StartCoroutine(LeapOnto(end, whiffed, mul));
        }

        IEnumerator LeapOnto(Vector2 end, bool whiffed, float mul)
        {
            var step = LeapStep;
            float slam = IntervalFor(step), down = Rig != null ? Mathf.Min(Rig.StrikeDrawnSeconds(step.Motion, slam), R.LeapAir * 0.6f) : 0f;
            _artActing = true;   // no defensive in the air
            Airborne = true;
            if (Health) Health.Immune = true;
            IgnoreTierBarriers(true);
            _leapCarry = (end - (Vector2)transform.position) / R.LeapAir;
            TexelFx.Puff(ReleaseCanvas.Feet(transform), TexelFx.Stone, 8, 5f, 0.35f, TexelFx.Ground);
            Audio.Sfx.Play(Audio.Sound.Dodge, transform.position, 0.7f);
            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(AttackMotion.StarLeap, R.LeapAir, false);
            bool swung = false;
            for (float at = 0f; at < R.LeapAir; at += Time.deltaTime)
            {
                float u = at / R.LeapAir;
                Rig?.SetAirborne(R.LeapPeak * 4f * u * (1f - u));
                if (!swung && at >= R.LeapAir - down)
                {
                    swung = true;
                    Rig?.PlayAttack(step.Motion, slam, false);
                    SmearSwing(slam, false);
                }
                yield return null;
            }
            Rig?.SetAirborne(0f);
            _artActing = false;
            Airborne = false;
            _leapCarry = Vector2.zero;
            _leapFlying = false;
            if (Health) Health.Immune = false;
            IgnoreTierBarriers(false);
            SettleOverChasm();
            if (Health == null || Health.IsDead) yield break;

            _lastSwingMotion = step.Motion;
            _lastSwingAlt = false;
            Audio.Sfx.Play(Audio.Sound.Slam, transform.position, 0.7f);
            GroundCracks.Spawn(Arena.NearestFloor((Vector2)transform.position + Facing.normalized * 0.4f, 0.3f));
            // Stuck, until the landing (or a cut it opens) kills: LeapKill takes it off.
            _lockTimer = _cooldown = R.LeapStuck;
            _leapJudgedAt = Time.time;
            _swingWhiffed = whiffed;
            _heavyResolving = true;
            _leapLanding = true;
            try { ResolveArc(step, false, advanceCombo: false, damageScale: mul * LeapAppetite); }
            finally { _heavyResolving = false; _leapLanding = false; }
            _leapKilled |= CrackFloor(transform.position);
            if (_leapKilled) LeapKill();
            else { _leapKills = 0; SpringBack(); }
        }

        /// <summary>The leap killed: free at once, and the next goes on a press.</summary>
        void LeapKill()
        {
            if (!LeapsHeavies || _leapFlying || Time.time - _leapJudgedAt > R.LeapStuck) return;
            if (LeapFree && !_leapLanding && _leapFreeUntil - Time.time > R.LeapFreeSeconds - 0.02f) return;
            _leapFreeUntil = Time.time + R.LeapFreeSeconds;
            _lockTimer = 0f;
            _cooldown = 0.04f;
            _leapKills++;
            Audio.Sfx.Play(Audio.Sound.Perfect, -1, transform.position, 0.7f, note: 1f + 0.12f * Mathf.Min(_leapKills - 1, 6));
        }
    }
}
