using System.Collections;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// THE RESHAPES, a rough first cut on the greatsword (EXCHANGE-DEPTH.md 12; Cadence has its own partial). Each changes
    /// what the player looks for, so each is a rule here and a picture elsewhere:
    ///   MARKS         lights barely hurt and leave cuts (Combat.CutMarks); a heavy that lands opens every cut in the room.
    ///   NEEDLE        lights are long thrusts, and only the tip hits hard (NeedleReach shows where it falls).
    ///   THROWN BLADE  heavies throw the sword and it stays where it lands (Combat.LodgedBlade): walk to it, or call it home.
    ///   WHIRLWIND     a heavy held on past full spins while the art meter lasts (HeavyChargeRing shows what is left).
    /// One Stroke, Whirl, Dancer, Charge and Leap are in PlayerController.Reshape2.cs.
    /// </summary>
    public partial class PlayerController
    {
        bool Reshaped => DepthActive && Weapon == Art.Gear.WeaponClass.Greatsword;
        bool MarksOn => Reshaped && R.Light == LightReshape.Marks;
        public bool NeedleOn => Reshaped && R.Light == LightReshape.Needle;
        bool ThrowsHeavies => Reshaped && R.Heavy == HeavyReshape.ThrownBlade;
        bool WhirlsHeavies => Reshaped && R.Heavy == HeavyReshape.Whirlwind;

        float BasicDamageNow => (BaseDamage + Mods.BonusDamage) * DamageRoll() * WeaponDamageMul;

        // ------------------------------------------------------------------ the lights

        static AttackStep[] _needle;
        static AttackStep NeedleStep(int hit)
        {
            _needle ??= new[] { Stab("Needle I", AttackMotion.UndertowThrust), Stab("Needle II", AttackMotion.Thrust), Stab("Needle III", AttackMotion.HeavyThrust) };
            var s = _needle[Mathf.Clamp(hit, 0, 2)];
            s.RangeBonus = R.NeedleReachNow;
            return s;
        }
        static AttackStep Stab(string name, AttackMotion m)
            => new() { Name = name, Motion = m, DamageMultiplier = 1f, IntervalMultiplier = 1f, RangeBonus = R.NeedleReach, StrikeWidth = R.NeedleWidth };

        /// <summary>How far a needle reaches now (what its arc on the ground is drawn for).</summary>
        public float NeedleRange => (Art.Gear.StatPercents.Apply(BaseRange, Stats.Range) + R.NeedleReachNow + (Resource?.AttackRangeNow ?? 0f)) * Mods.RangeMul;

        NeedleReach _needleReach;

        /// <summary>A light of the player's own hand: not a heavy, a copy, a counter or a turn of the whirl.</summary>
        bool PlainLight(AttackStep step, bool isFinisher)
            => Reshaped && !isFinisher && !_heavyResolving && !_whirlTurn && !_echoing && !_arcRepeat && !_shadowStriking && !step.ParryCounter;

        static bool AtTip(float dist, float range) => dist >= range * R.NeedleTipFrom;

        /// <summary>What the light's reshape makes of its damage on this body (ResolveArc).</summary>
        float ReshapeShare(AttackStep step, bool isFinisher, Health hp, float dist, float range)
        {
            return PlainLight(step, isFinisher) ? EffectShare(hp) * LightShape(hp, dist, range) : 1f;
        }

        float LightShape(Health hp, float dist, float range)
        {
            if (MarksOn) return R.MarksLightShare;
            if (NeedleOn) return AtTip(dist, range) ? R.NeedleTip * SameSpot(hp) : R.NeedleNear;
            if (TurnsLights) return R.TurnShare * TurnPower();
            if (StrokeOn) return _strokePatience;
            if (_dancing) return DanceShare(hp);
            return 1f;
        }

        /// <summary>A needle goes out further than the blade is drawn: a streak along the thrust to where its tip lands.</summary>
        void ReshapeSwung(AttackStep step, bool isFinisher, float range)
        {
            if (!NeedleOn || !PlainLight(step, isFinisher)) return;
            float wait = _enderResolving || Rig == null ? 0f : Rig.StrikeDrawnSeconds(step.Motion, IntervalFor(step));
            StartCoroutine(Streak(wait, ArcOrigin, ArcFacing, range));
        }

        IEnumerator Streak(float wait, Vector2 from, Vector2 along, float range)
        {
            if (wait > 0f) yield return new WaitForSeconds(wait);
            float near = range * 0.42f;
            TexelFx.Cut(from + along * ((near + range) * 0.5f), TexelFx.Steel, along, (range - near) * 0.5f);
        }

        /// <summary>...and what it leaves there.</summary>
        void ReshapeStruck(AttackStep step, bool isFinisher, Health hp, float dist, float range)
        {
            if (_leapLanding && hp != null && (hp.IsDead || AllCut(hp))) _leapKilled = true;
            if (hp != null && (_heavyResolving || _whirlTurn)) HeavyMet(hp, (Vector2)hp.transform.position - (Vector2)transform.position);
            if (!PlainLight(step, isFinisher) || hp == null) return;
            if (TurnsLights) TurnFed(hp);
            else if (_dancing) Danced(hp);
            if (NeedleOn) NeedleRefined(hp, dist, range);
            if (NeedleOn && AtTip(dist, range)) TipLanded(hp);
            if (MarksOn) CutMarks.Add(hp, _enderResolving ? R.MarksPerEnder : R.MarksPerLight);
            else if (NeedleOn && AtTip(dist, range))
            {
                TexelFx.Star(hp.transform.position, TexelFx.Gold, 6, 0.14f);
                TexelFx.Cut((Vector2)hp.transform.position + ArcFacing * 0.25f, TexelFx.Gold, ArcFacing, 0.7f);
                Audio.Sfx.Play(Audio.Sound.Good, hp.transform.position, 0.6f);
            }
        }

        bool FullCount => MarksOn && LeapsHeavies && Fx("rs_full_count");
        bool AllCut(Health hp) => FullCount && CutMarks.On(hp) >= R.MarksCapNow;

        /// <summary>A heavy landed: every cut in the room opens, nearest first, a beat apart.</summary>
        void OpenCuts()
        {
            if (!MarksOn) return;
            var all = new System.Collections.Generic.List<CutMarks>(CutMarks.All);
            all.RemoveAll(m => m.Count == 0 || m.Body == null || m.Body.IsDead);
            // Full Count: a leap opens only those it lands on, and the rest wait for the next.
            if (_leapLanding && FullCount) all.RemoveAll(m => !_ordered.Exists(o => o.hp == m.Body));
            if (all.Count == 0) return;
            Vector2 me = transform.position;
            all.Sort((a, b) => ((Vector2)a.transform.position - me).sqrMagnitude.CompareTo(((Vector2)b.transform.position - me).sqrMagnitude));
            float mul = LastHeavyVerdict == HeavyVerdict.Perfect ? D.PerfectMul : 1f;
            StartCoroutine(OpenEach(all, mul));
        }

        IEnumerator OpenEach(System.Collections.Generic.List<CutMarks> all, float mul)
        {
            bool first = true;
            foreach (var m in all)
            {
                yield return new WaitForSeconds(R.MarksOpenGap);
                if (m == null || m.Body == null || m.Body.IsDead) continue;
                var hp = m.Body;
                Vector2 where = hp.transform.position;
                int n = m.Open();
                float dmg = ScaleThrownHit(hp, BasicDamageNow * R.MarksCutDamage * n * mul * RipeMul(n), false, false, 0.5f, first);
                var info = new DamageInfo(dmg, Resource?.Element ?? ElementType.Fire, gameObject);
                hp.Take(info);
                NotifyThrownHit(hp, info, 0.5f, first, basicsWorth: 0);
                if (hp.IsDead) LeapKill();   // Leap: a kill is a kill, whatever finished it
                Audio.Sfx.Play(Audio.Sound.Crit, where, 0.7f);
                Spatter(hp, where, n);
                first = false;
            }
        }

        // ------------------------------------------------------------------ Thrown Blade

        LodgedBlade _sword;
        bool _swordOut;
        float _swordOutAt;
        /// <summary>The sword is out of the hand: in the air, or standing where it landed.</summary>
        public bool SwordOut => _swordOut;

        static AttackStep _fetch;
        static AttackStep FetchStep => _fetch ??= new AttackStep
        { Name = "Drawn Out", Motion = AttackMotion.HeavyUpheave, DamageMultiplier = R.FetchDamage, IntervalMultiplier = D.HeavyIntervalMul };

        void ReleaseThrow(float t, float mul, bool perfect)
        {
            float far = Mathf.Lerp(R.ThrowNear, R.ThrowFar, Mathf.Clamp01(t / HeavyOpen)) + (perfect ? R.ThrowPerfect : 0f);
            float window = R.ThrowWindow * AttackPace, contact = 0f;
            var rig = Rig;
            if (rig != null)
            {
                rig.SetSwingHop(0f);
                rig.PlayAttack(AttackMotion.Cast, window, false);
                contact = rig.StrikeDrawnSeconds(AttackMotion.Cast, window);
            }
            _lastSwingMotion = AttackMotion.Cast;
            _lastSwingAlt = false;
            _cooldown = contact + 0.1f;
            _lockTimer = contact;
            _lockFreesAfterStrike = false;
            _settleIsFree = true;
            bool second = _chargeSecond;
            _heavyIndex = second ? 0 : 1;
            ComboIndex = 0;
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
            bool whiffed = Effects != null && !Effects.OnSwing(false);
            _swordOut = true;
            _swordOutAt = Time.time + contact;
            float share = (second ? D.CrashDamage : D.DriveDamage) * mul;
            StartCoroutine(ThrowSword(contact, far, whiffed ? 0f : share, Facing.normalized));
        }

        IEnumerator ThrowSword(float wait, float far, float share, Vector2 dir)
        {
            if (wait > 0f) yield return new WaitForSeconds(wait);
            if (Health == null || Health.IsDead || !_swordOut) { _swordOut = false; yield break; }
            Sprite sprite = null; Color tint = Color.white; Vector2 size = Vector2.one;
            Rig?.TryGetWeaponVisual(out sprite, out tint, out size);
            Rig?.SetWeaponVisible(false);
            bool fed = false;
            _sword = LodgedBlade.Launch(transform, dir, far, sprite, tint, size,
                (hp, leg, nth, line) =>
                {
                    if (leg == LodgedBlade.Leg.Stuck) { RestlessCut(hp, nth == 0); return; }
                    bool home = leg == LodgedBlade.Leg.Home;
                    // The throw is the heavy: it fills the meter, opens Marks' cuts, and a perfect one freezes on its first body.
                    fed |= HeavyTouch(hp, _sword != null ? (Vector2)_sword.transform.position : (Vector2)hp.transform.position,
                                      share * (home ? R.Has(ReshapeStep.HardHome) ? R.HardHomeShare : R.RecallShare : 1f), line, nth, !home && !fed) && !home;
                    if (home && Fx("rs_drag_home")) DragToward.Pull(hp, transform.position, Tuning.ReshapeFx.DragFar);
                },
                walked =>
                {
                    SwordBack();
                    if (walked) DrawOut();
                });
        }

        /// <summary>
        /// A heavy that is not a swing (a thrown sword, a run) met one body: its damage, its flinch, and with
        /// <paramref name="feeds"/> what a landed heavy does once. False: the blows cancelled, or there was nothing in it.
        /// </summary>
        bool HeavyTouch(Health hp, Vector2 from, float share, Vector2 along, int nth, bool feeds, float keep = R.ThrowKeep)
        {
            if (share <= 0f || Clash.AtBody(hp, from, false)) return false;
            float dmg = BasicDamageNow * share * Mathf.Max(MinChainFraction, Mathf.Pow(CleaveFalloff(keep), nth));
            dmg *= RollCritFor(false, hp, out bool crit);
            dmg = ScaleThrownHit(hp, dmg, false, crit, 0.5f, nth == 0);
            var info = new DamageInfo(dmg, Resource?.Element ?? ElementType.Fire, gameObject) { Crit = crit, Knockback = along * 2f };
            hp.Take(info);
            Resource?.OnHitLanded(hp, info);
            NotifyThrownHit(hp, info, 0.5f, nth == 0);
            if (!hp.IsDead) hp.GetComponent<Enemies.EnemyController>()?.Flinch(Tuning.Finisher.FlinchSeconds, false);
            HeavyMet(hp, along);
            if (feeds)
            {
                Feed(true, 0f);
                PerfectHeavyLanded();
                OpenCuts();
            }
            return true;
        }

        void SwordBack()
        {
            _swordOut = false;
            if (_sword != null) _sword = null;
            Rig?.SetWeaponVisible(true);
        }

        /// <summary>Walked to: pulled from the ground with a rising cut round the front.</summary>
        void DrawOut()
        {
            if (Health == null || Health.IsDead) return;
            if (R.Has(ReshapeStep.QuickHands)) _quickUntil = Time.time + R.QuickHandsSeconds;
            var step = FetchStep;
            float window = IntervalFor(step) * 0.8f;
            _cooldown = AttackMotions.CooldownFor(window) * 0.7f;
            _lockTimer = 0f;
            _swingWhiffed = false;
            TurnToAssist();
            Rig?.PlayAttack(step.Motion, window, false);
            _lastSwingMotion = step.Motion;
            SmearSwing(window, false);
            StartCoroutine(HeavyStrike(step, window, 1f, Facing));
        }

        /// <summary>The sword is out: the attack or art button calls it home, and nothing else swings.</summary>
        void TickSwordOut(bool attackTapped, bool attackHeld, bool artTapped)
        {
            if (_sword == null)
            {
                // Lost with its floor, never thrown, or a reload: back in the hand.
                if (Time.time > _swordOutAt + 0.25f) SwordBack();
                return;
            }
            Controls.OfferRecall();
            _pressLive = false;
            _lightBuffer = 0f;
            if (DancesToSword) TickSwordDance(attackTapped, attackHeld, artTapped);
            else if (attackTapped || artTapped) _sword.Recall();
        }

        /// <summary>In the hand at once: a parry's counter needs it, and it never stays behind on a floor (GameBootstrap.NextFloor).</summary>
        public void SwordToHand()
        {
            if (!_swordOut) return;
            if (_sword == null) return;   // still leaving the hand: TickSwordOut sees to it
            Destroy(_sword.gameObject);
            SwordBack();
        }

        // ------------------------------------------------------------------ Whirlwind

        bool _whirling, _whirlTurn;
        float _whirlNext;
        int _whirlTurns;
        public bool Whirling => _whirling;
        public bool WhirlReady => WhirlsHeavies && ArtMeter >= R.WhirlLeast;

        static AttackStep _whirl;
        static AttackStep WhirlStep => _whirl ??= new AttackStep
        {
            Name = "Whirl", Motion = AttackMotion.EvenTurn, DamageMultiplier = R.WhirlDamage, IntervalMultiplier = 1f,
            AreaOfEffect = true, CleavesAll = true, RangeBonus = R.WhirlReach, Knockback = 0f,
        };

        void BeginWhirl()
        {
            _charging = false;
            ChargeProgress01 = 0f;
            _heavyMix = false;
            _whirling = true;
            _whirlNext = Time.time;
            _whirlTurns = 0;
            _heavyIndex = 0;
            ComboIndex = 0;
        }

        void TickWhirl(bool held)
        {
            ArtMeter = Mathf.Max(0f, ArtMeter - R.WhirlDrain * Time.deltaTime);
            if (!held || ArtMeter <= 0f)
            {
                if (ArtMeter > 0f) LetFly();
                EndWhirl();
                return;
            }
            if (Time.time < _whirlNext) return;
            float owed = R.WhirlTurn * AttackPace, turn = Mathf.Max(R.WhirlTurnLeast, owed);
            _whirlNext = Time.time + turn;
            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(AttackMotion.EvenTurn, turn / AttackMotions.FillFraction, false);
            Combat.SwingSmear.Play(Rig, transform, turn + 0.05f, false, Igniting, cutAfter: 0f, goesOn: _whirlTurns++ > 0);
            StartCoroutine(WhirlHit(turn * 0.45f, turn / owed));
        }

        IEnumerator WhirlHit(float wait, float mul)
        {
            yield return new WaitForSeconds(wait);
            if (!_whirling || Health == null || Health.IsDead) yield break;
            _whirlTurn = true;
            _swingWhiffed = false;
            WhirlDraws();
            try { ResolveArc(WhirlStep, false, advanceCombo: false, damageScale: mul * WhirlGathered); }
            finally { _whirlTurn = false; }
            WhirlFed();
        }

        void EndWhirl()
        {
            if (!_whirling) return;
            _whirling = false;
            _cooldown = Mathf.Max(_cooldown, R.WhirlAfter);
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
        }
    }
}
