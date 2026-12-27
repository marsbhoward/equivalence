using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Hazards;
using D = Convergence.Core.Tuning.CombatDepth;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// THE COMBAT DEPTH PROTOTYPE (COMBAT-DEPTH.md), behind <see cref="Tuning.CombatDepth.On"/>: the greatsword
    /// (2026-12-20), then the discs and the bow (2026-12-21, phase 4).
    ///
    ///   ATTACK, TAPPED   the light combo: the next art's own basics - first, second, the first again - swung on
    ///                    the release (a press held past HoldToHeavy is a heavy instead).
    ///   ATTACK, HELD     a heavy: charge to full (the same timer every time), release in the PERFECT window for
    ///                    more damage. The first heavy is the Drive (a poke); the second, or the heavy straight
    ///                    after a light combo, is the crash - its charge is the SPIN (round heavy7: step in, the
    ///                    blade dragged low through the turn, slung up the back and over), and the release is the
    ///                    crash alone. Heavies flinch an unarmoured enemy; the feet slow while one charges.
    ///   ART              the next art in the rotation, when the meter holds its price (its weight: 1 / 1.5 / 2).
    ///                    The whole meter is spent with it; past the price is OVERCHARGE, more damage.
    ///   THE METER        a light hit that lands 1/3, a heavy 3/4, a light combo then a heavy all landing +1/4; cap 2.
    ///                    Nothing a copy of a hit does (an echo, a figure, a repeat) feeds it.
    ///
    ///   DISCS            the one hybrid, split by BUTTON, never by distance: the lights THROW (the ranged pair, the
    ///                    dance), the heavies are MELEE (the melee pair, its first swing then its second, charged).
    ///                    A heavy's charge recalls the discs in flight; out of reach, the player closes the gap -
    ///                    a melee heavy that finds nobody lands nothing, so the string only counts in reach.
    ///   BOWS             pure range: the lights are the basics' shots (a roll or hop beat counts as landed); the
    ///                    heavy is the FULL DRAW, held at full until the release, the arrow a heavy's (flinches an
    ///                    unarmoured body, fills 3/4).
    ///
    /// Not yet: the meter's final look, Echo's rework, enemies' armour regrowth/retreat/cover fire, deals against
    /// the attack types, the Assay, the disc-only range swap deal (Conversio), new heavy motions for discs/bows.
    ///
    /// Plain value fields only - a domain reload leaves them as they were or at their defaults, never half-built.
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>The prototype is playing: switched on (every weapon class since 2026-12-21).</summary>
        public bool DepthActive => D.On;

        /// <summary>The art meter, 0 to <see cref="D.MeterCap"/> charges.</summary>
        public float ArtMeter { get; private set; }

        /// <summary>What the next art costs: its weight (the user's rule, weight = cost).</summary>
        public float NextArtCost => CostOf(ActiveMoveset);

        static float CostOf(Moveset ms) => DepthWeight(ms) switch
        {
            FinisherWeight.Heavy => D.CostHeavy,
            FinisherWeight.Medium => D.CostMedium,
            _ => D.CostLight,
        };

        /// <summary>An art's weight under the prototype: the audit's thirteen approved moves (COMBAT-DEPTH.md, the
        /// art audit) - the three defaults Light, the multi-target throws and shots Medium, Orrery Heavy - else its
        /// own. The price only: its timing bar, flinch and damage keep today's weight until the Assay pass.</summary>
        public static FinisherWeight DepthWeight(Moveset ms)
        {
            if (ms == null || ms.Finisher == null) return FinisherWeight.Light;
            return ms.Id switch
            {
                "default" or "disc_default" or "bow_default" => FinisherWeight.Light,   // Overhand, Cross Cut, Broadhead
                "bow_disengage" => FinisherWeight.Light,
                "impale" or "disc_ripple" or "disc_carom" or "disc_scatter" or "disc_sublimate" or "disc_gyre"
                    or "disc_mark" or "bow_harpoon" or "bow_split" => FinisherWeight.Medium,
                "disc_orrery" => FinisherWeight.Heavy,
                _ => ms.Finisher.Weight,
            };
        }

        /// <summary>
        /// The next weapon art is loaded - what the enemies, the glint, the aim and the wheel read. The chain's
        /// <see cref="FinisherNext"/> with the prototype off; the meter holding the art's price with it on.
        /// </summary>
        public bool ArtBanked => DepthActive ? _depthArtPending || _encore || ArtMeter >= NextArtCost - 0.001f : FinisherNext;

        /// <summary>0..1 through the heavy's charge, and whether it is in the perfect window - the ring reads them.</summary>
        public float HeavyCharge01 => _charging ? Mathf.Clamp01((Time.time - _chargeAt) / HeavyOpen) : 0f;
        public bool HeavyInWindow => _charging && Time.time - _chargeAt >= HeavyOpen
                                     && Time.time - _chargeAt <= HeavyOpen + D.PerfectWindow;
        public bool HeavyCharging => _charging;
        public float HeavyChargeElapsed => _charging ? Time.time - _chargeAt : 0f;

        // The art fired from the art button: FinisherNext reads true from the press until its chain advances.
        bool _depthArtPending;
        // The overcharge an art was fired with, as a damage factor - kept until the next art (its hits may land late).
        float _artOverMul = 1f;
        // The attack press being read: when it went down, and whether it is still undecided (tap or hold).
        float _pressAt;
        bool _pressLive;
        float _lightBuffer, _artBuffer;
        // The heavy charging: the second of a combo (or straight after a light combo), the greatsword's spin under
        // way, the spin's overhead hold reached, and the mix's bonus in play (a whole light combo just before it -
        // paid only if the heavy lands, with all three lights landed by then: a thrown light may still be flying).
        bool _charging, _chargeSecond, _chargeSpin, _spinHeld, _heavyMix;
        float _chargeAt;
        // 0: the next heavy is the first of a combo (the Drive); 1: the second (the spin crash).
        int _heavyIndex;
        // The light hit swinging (0, 1, 2 in its combo), its share of a charge (LightShare), and how much of the
        // combo's charge has landed so far - all of it (1) arms the mix's bonus.
        int _lightHit;
        float _lightShare = 1f / 3f;
        float _lightValueLanded;
        // The heavy resolving now: its hits flinch and fill the meter as a heavy's.
        bool _heavyResolving;
        // A charge was dropped with the button still down: it starts again when it can.
        bool _recharge;
        // The last heavy released perfect - both of a combo perfect is the hook for deals (later).
        bool _lastHeavyPerfect;

        static AttackStep _drive, _crash;

        static AttackStep DriveStep => _drive ??= new AttackStep
        {
            Name = "Drive", DamageMultiplier = D.DriveDamage, IntervalMultiplier = D.HeavyIntervalMul,
            Motion = AttackMotion.HeavyDrive,
        };

        static AttackStep CrashStep => _crash ??= new AttackStep
        {
            Name = "Crash", DamageMultiplier = D.CrashDamage, IntervalMultiplier = D.HeavyIntervalMul,
            Motion = AttackMotion.HeavyCrash,
        };

        /// <summary>The light combo's swing: its first basic, its second, its first again (COMBAT-DEPTH.md). The bow
        /// has one combo whatever its art: shot, moving shot, shot.</summary>
        AttackStep DepthLight(Moveset ms)
        {
            if (Weapon == Art.Gear.WeaponClass.Bow) return ComboIndex % 3 == 1 ? BowMiddle : BowShot;
            if (NeedleOn) return NeedleStep(ComboIndex % 3);
            if (StrokeOn) return StrokeStep;
            if (TurnsLights) return TurnStep(ComboIndex % 3);
            if (DancerOn) return DanceStep(ComboIndex % 3);
            var basics = ms.Basics;
            int i = ComboIndex % 3 == 1 ? 1 : 0;
            return basics[Mathf.Min(i, basics.Length - 1)];
        }

        /// <summary>
        /// The attack and art buttons while the prototype plays - in place of the chain's reading in Update.
        /// </summary>
        void UpdateDepth(bool attackTapped, bool attackHeld, bool artTapped)
        {
            _lightBuffer -= Time.deltaTime;
            _artBuffer -= Time.deltaTime;
            _enderPause -= Time.deltaTime;
            _enderOut -= Time.deltaTime;
            TickCadence();
            TickDance();
            TickReshapeFx();
            if (NeedleOn && _needleReach == null) _needleReach = NeedleReach.Attach(this);
            if (_swordOut) { TickSwordOut(attackTapped, attackHeld, artTapped); return; }   // Thrown Blade: the hand is empty
            if (_whirling) { TickWhirl(attackHeld); return; }
            if (Reshaped || DiscShaped || BowShaped) ReshapeGround.For(this);
            TickBowShapes(attackTapped);
            if (TickDiscShapes(attackTapped, attackHeld, artTapped)) return;
            if (TickLeapFree(attackTapped)) return;

            // ---- the art button ----
            if (_artHolding)
            {
                // Held to aim an aimable art: it fires on the release; another button cancels.
                _artHeldFor += Time.deltaTime;
                if (Core.Controls.ArtHoldCancelled || !ArtAimPossible) CancelArtHold();
                else if (!Core.Controls.ArtHeld)
                {
                    _artHolding = false;
                    if (_artAim.HasValue) Facing = _artAim.Value;
                    FireDepthArt();
                }
                Core.Controls.HoldingArt(ArtAimShown);
                return;
            }
            if (artTapped) _artBuffer = TapBufferSeconds;
            if (_artBuffer > 0f && _cooldown <= 0f && !_charging && ArtBanked)
            {
                _artBuffer = 0f;
                _pressLive = false;
                _lightBuffer = 0f;
                if (Core.Controls.ArtHeld && AimsArt(ActiveMoveset?.Finisher))
                {
                    _artHolding = true;
                    _artHeldFor = 0f;
                    _artAim = null;
                }
                else FireDepthArt();
                return;
            }

            // ---- a heavy charging ----
            if (_charging)
            {
                TickCharge(attackHeld);
                return;
            }

            if (StartLeadIn(attackHeld)) return;   // the heavy a landed combo is owed

            // ---- the attack button: a tap or a hold ----
            if (attackTapped) { _pressAt = Time.time; _pressLive = true; _recharge = false; }
            // A charge a parry, a dash or a stagger dropped, the button never let go: it starts over once that is done.
            // Without this the hold did nothing until it was pressed again.
            if (!attackHeld) _recharge = false;
            else if (_recharge && _cooldown <= 0f && _parryWindowRemaining <= 0f && !AttackLocked && !Dashing)
            {
                _recharge = false;
                BeginCharge();
                return;
            }
            if (_pressLive)
            {
                if (!attackHeld)
                {
                    // Let go in time: a light, swung now or the moment the gate opens (the buffer).
                    _pressLive = false;
                    _lightBuffer = TapBufferSeconds;
                }
                else if ((CadenceLinked || Time.time - _pressAt >= D.HoldToHeavy) && _cooldown <= 0f)
                {
                    // Held: a heavy - charging from here. Still held as the gate opens, it starts then.
                    _pressLive = false;
                    BeginCharge();
                    return;
                }
            }
            // A tap made once a combo's last hit is out is KEPT until the pause ends (the user, 2026-12-22): one tap in
            // rhythm starts the next string. Under a press not yet decided it waits - a hold takes its place.
            if (_lightBuffer > 0f && _enderOut <= 0f && _enderPause > 0f)
            {
                _lightBuffer = _enderPause + TapBufferSeconds;
                _lightKept = true;
            }
            if (_lightBuffer <= 0f) _lightKept = false;
            if (_lightBuffer > 0f && _cooldown <= 0f && _enderPause <= 0f && !(_lightKept && _pressLive))
            {
                _lightBuffer = 0f;
                _lightKept = false;
                if (DiscsBusy || BowEmpty) return;   // no disc in the hand to throw (Catch, Toss Up), no arrow left (Counted Arrows)
                FireSwing();
            }
        }

        /// <summary>The art button pressed with the price in the meter: the whole meter goes with the art.</summary>
        void FireDepthArt()
        {
            float cost = NextArtCost;
            // Encore: free, at its plain strength, and the meter stays for the next one.
            bool free = _encore;
            if (!free && ArtMeter < cost - 0.001f) return;
            _encore = false;
            _leadDue = 0f;
            EndCadence();
            DiscsToHand();   // an art wants both discs
            float over = free ? 0f : Mathf.Max(0f, ArtMeter - cost);
            // Echo's overcharge buys the shadow a bigger chain (PlayerController.Shadow), not a harder one.
            _echoOver = over;
            _artOverMul = ActiveMoveset != null && ActiveMoveset.Id == ShadowSignatureId
                ? 1f : 1f + over * D.OverchargeDamagePerCharge;
            if (!free) ArtMeter = 0f;
            _enderPause = 0f;
            _depthArtPending = true;
            FireSwing();
        }

        /// <summary>The swing about to start is a light (DoAttack): which hit of its combo it is, and its share.</summary>
        void DepthLightStarted(AttackStep step)
        {
            EndCadence();
            LightBegun();
            if (StrokeOn) ComboIndex = 2;   // the one stroke is the whole combo: weighed as its last hit, worth all its charge
            _lightHit = ComboIndex % 3;
            if (StrokeOn) { _lightValueLanded = 0f; _lightShare = StrokeFill; StrokeBegun(); return; }
            if (_lightHit == 0) _lightValueLanded = 0f;
            _lightShare = LightShare(step);
            BowLightBegun();
        }

        /// <summary>
        /// A light's share of a charge (the user, 2026-12-21: the bow's rolls and hops stay no hits, the shots in
        /// the string are worth more): its worth over the whole string's - the combo is the first basic, the
        /// second, the first again - so a light combo that all lands is always ONE charge. A roll or hop beat is
        /// worth nothing; a shot its <c>BasicsWorth</c>. Broadhead's shot, roll, shot: a half per shot. A sword's,
        /// a disc's or a three-shot string: a third a hit, as before.
        /// </summary>
        float LightShare(AttackStep step)
        {
            if (Weapon == Art.Gear.WeaponClass.Bow) return D.LightFill;   // three shots: a third each
            var b = ActiveMoveset?.Basics;
            if (b == null || b.Length == 0 || step == null) return D.LightFill;
            float total = 2f * LightWorth(b[0]) + LightWorth(b[Mathf.Min(1, b.Length - 1)]);
            return total > 0f ? LightWorth(step) / total : D.LightFill;
        }

        static float LightWorth(AttackStep s)
            => s == null || s.KneelRoll || s.RecoilHop ? 0f : Mathf.Max(1, s.BasicsWorth);

        /// <summary>A swing of the player's own landed (ResolveArc, once a swing, never a copy's): the meter.</summary>
        void DepthLanded(bool isFinisher)
        {
            if (isFinisher) return;
            if (_enderResolving) Combat.Hitstop.TriggerLightEnder();   // the last hit's freeze, on what it hit
            if (_heavyResolving) { PerfectHeavyLanded(); OpenCuts(); }
            if (!_heavyResolving && !_whirlTurn) LightLanded();
            if (TurnsLights && !_heavyResolving && !_whirlTurn && Fx("rs_swept_round")) StartCoroutine(SweepRound());
            if (TurnsLights && !_heavyResolving && !_whirlTurn && _enderResolving && NoRestNow) _enderPause = 0f;
            if (TurnsLights && !_heavyResolving && !_whirlTurn) return;   // Whirl: fed by each body (TurnFed)
            if (_whirlTurn) { OpenCuts(); return; }   // it spends the meter: it never fills it
            Feed(_heavyResolving, _lightShare);
        }

        /// <summary>
        /// A light disc or arrow, or the bow's heavy arrow, reached its first body (ThrownDisc/ThrownArrow carry
        /// <c>DepthFeed</c>, stamped only on the player's own lights and heavies - never a ricochet, an art's
        /// volley, a counter or a copy). A heavy arrow flinches an unarmoured body, as a heavy swing does.
        /// <paramref name="share"/>: the light's share of a charge, taken when it was thrown or loosed.
        /// </summary>
        public void DepthThrownLanded(Health target, bool heavy, float share)
        {
            if (!DepthActive) return;
            Feed(heavy, share);
            if (heavy) PerfectHeavyLanded();
            if (heavy && target != null && !target.IsDead)
                target.GetComponent<Enemies.EnemyController>()?.Flinch(Tuning.Finisher.FlinchSeconds, false);
        }

        void Feed(bool heavy, float share)
        {
            if (heavy)
            {
                // The mix: a heavy straight after a light combo whose whole charge landed.
                float fill = D.HeavyFill + (_heavyMix && _lightValueLanded >= 0.999f ? D.MixBonus : 0f);
                _heavyMix = false;
                ArtMeter = Mathf.Min(D.MeterCap, ArtMeter + fill);
                return;
            }
            ArtMeter = Mathf.Min(D.MeterCap, ArtMeter + share);
            _lightValueLanded += share;
        }

        /// <summary>The press became a hold: the heavy charges.</summary>
        void BeginCharge()
        {
            TurnToAssist();
            _enderPause = 0f;
            _lightBuffer = 0f;   // a tap kept through the pause: the heavy instead
            _lightKept = false;
            _quickCharge = _autoHeavy;
            if (!_autoHeavy && WhirlRolls)
            {
                _heavyRing ??= HeavyChargeRing.Attach(this);
                _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
                BeginWhirl();
                return;
            }
            _fullRun = RunsHeavies && Time.time - _tipAt <= Tuning.ReshapeFx.TipSeconds && Fx("rs_set_and_run");
            _charging = true;
            _chargeAt = Time.time - ReadyThrow();
            _spinHeld = false;
            // The second heavy: the second of a combo, or the heavy straight after a light combo (the user's
            // strings) - on the greatsword the spin crash. The mix's bonus waits on the heavy landing.
            bool afterCombo = ComboIndex > 0 && ComboIndex % 3 == 0;
            _chargeSecond = _heavyIndex == 1 || afterCombo;
            _chargeSpin = _chargeSecond && Weapon == Art.Gear.WeaponClass.Greatsword && !CadenceLinked && !ThrowsHeavies && !RunsHeavies && !LeapsHeavies;
            _heavyMix = afterCombo;
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
            _heavyRing ??= HeavyChargeRing.Attach(this);

            // The discs come home for the melee heavy (COMBAT-DEPTH.md: holding heavy recalls the discs in flight).
            if (Weapon == Art.Gear.WeaponClass.Disc)
            {
                ThrownDisc.RecallFor(gameObject);
                CallLodged();
                if (StepOn && _stepDisc != null) _stepDisc.Recall();   // In Step: held again, the one hanging comes home for the next
                if (SawOn && !OneHanded) { _charging = false; BeginSaw(); return; }
            }

            var rig = Rig;
            if (rig == null) return;
            rig.SetArtElement(null, Weapon);
            rig.SetSwingHop(0f);
            if (Weapon == Art.Gear.WeaponClass.Disc)
            {
                if (GrindOn && _grind == null || StepOn) { rig.HoldSwingStart(AttackMotion.Throw, false, D.MaxHoldSeconds + 1f); return; }
                // The melee pair's own swing, held at its wind-up through the charge.
                var b = DiscHeavyBasic(_chargeSecond);
                rig.HoldSwingStart(b.Motion, b.AltVariant, D.MaxHoldSeconds + 1f);
                return;
            }
            if (Weapon == Art.Gear.WeaponClass.Bow)
            {
                // The FULL DRAW: drawn over the charge, then held at full until the release looses it.
                Combat.HiveLoose.For(this).Draw(D.ChargeSeconds);
                rig.PlayAttack(AttackMotion.Draw, D.BowDrawWindow, false);
                rig.HoldDrawn(D.MaxHoldSeconds + 1f);
                return;
            }
            if (CadenceLinked) rig.HoldSwingStart(CadenceStep(CadenceBeat).Motion, false, D.MaxHoldSeconds + 1f);
            else if (ThrowsHeavies) rig.HoldSwingStart(AttackMotion.Cast, false, D.MaxHoldSeconds + 1f);
            else if (LeapsHeavies) rig.HoldSwingStart(AttackMotion.HeavyUpheave, false, D.MaxHoldSeconds + 1f);
            else if (_chargeSpin)
            {
                // The two-sided wind-up: out of a backhand ending the blade drops behind first.
                bool back = _lastSwingMotion.HasValue
                            && Art.Gear.PrimitiveCharacterRig.EndsBackhand(_lastSwingMotion.Value, _lastSwingAlt);
                rig.PlayAttack(back ? AttackMotion.HeavySpinRiseBack : AttackMotion.HeavySpinRise, D.SpinSwing * ChargePace, false);
                StepAlong(D.SpinStep);
            }
            else rig.HoldSwingStart(AttackMotion.HeavyDrive, false, D.MaxHoldSeconds + 1f);
        }

        /// <summary>The disc's heavy: the moveset's melee basic - its first for the first heavy, its second for
        /// the second (the melee pair, charged).</summary>
        AttackStep DiscHeavyBasic(bool second)
        {
            var basics = ActiveMoveset?.Basics;
            if (basics == null || basics.Length == 0) return DriveStep;
            return basics[Mathf.Min(second ? 1 : 0, basics.Length - 1)];
        }

        void TickCharge(bool held)
        {
            float t = Time.time - _chargeAt;
            ChargeProgress01 = Mathf.Clamp01(t / HeavyOpen);
            if (TickAutoHeavy(t, held)) return;
            if (CadenceLinked)
            {
                // A tap is a light: the chain let go, nothing owed. Held past the window, the beat is lost there and then.
                if (!held && t < D.HoldToHeavy)
                {
                    EndCadence();
                    CancelHeavyCharge();
                    _recharge = false;
                    _lightBuffer = TapBufferSeconds;
                    return;
                }
                if (held && t > HeavyOpen + D.PerfectWindow) { ReleaseHeavy(t); return; }
            }
            // The spin has carried the blade overhead: hold the crash's first frame until the release.
            if (_chargeSpin && !_spinHeld && t >= D.SpinSeconds * ChargePace)
            {
                _spinHeld = true;
                Rig?.HoldSwingStart(AttackMotion.HeavyCrash, false, D.MaxHoldSeconds + 1f);
            }
            if (WhirlReady && held && t > HeavyOpen + D.PerfectWindow) { BeginWhirl(); return; }   // held on: the whirl
            // The facing follows the target or the aim while it charges, as it does between swings.
            if (!held || t >= D.MaxHoldSeconds) ReleaseHeavy(t);
        }

        /// <summary>Something else took the body (the defensive ability, a stun): the charge is dropped.</summary>
        public void CancelHeavyCharge(bool guard = false)
        {
            EndCadence();
            _leadDue = 0f;
            _autoHeavy = false;
            if (!guard) EndSaw();   // the discs grind on through a dash
            if (!guard || !Fx("rs_free_wheel")) EndWhirl();   // Free Wheel: the dash or guard spins on
            if (!_charging) return;
            _charging = false;
            _recharge = true;   // the button still down starts it again (UpdateDepth)
            ChargeProgress01 = 0f;
            _heavyMix = false;
            if (Weapon == Art.Gear.WeaponClass.Bow)
            {
                // The drawn arrow goes back: the rig lets go of the full draw, the Hive's nocked arrow goes home.
                Rig?.LooseArrow();
                GetComponent<Combat.HiveLoose>()?.Release(null);
            }
        }

        void ReleaseHeavy(float t)
        {
            _charging = false;
            ChargeProgress01 = 0f;
            float open = HeavyOpen;
            JudgeHeavy(t, out bool perfect);   // the verdict: its sound, and what the ring shows
            int beat = CadenceLinked ? CadenceBeat : 0;
            float power = t >= open ? 1f : Mathf.Lerp(D.EarlyDamageFrom, 1f, t / open);
            float mul = power * (perfect ? D.PerfectMul : 1f) * (CadenceOn ? CadenceShare(beat) : 1f);
            // Both heavies of a combo perfect: the hook deals will hang utility on (COMBAT-DEPTH.md).
            if (perfect && _chargeSecond && _lastHeavyPerfect && !CadenceOn) Convergence.Art.Lighting.Glow.Flash(transform.position, D.BothPerfectFlashRadius, Color.white, D.BothPerfectFlashSeconds);
            _lastHeavyPerfect = perfect;

            if (Weapon == Art.Gear.WeaponClass.Bow) { if (ShapeDraw(t, ref mul)) LooseHeavyArrow(mul); return; }
            if (GrindOn && _grind == null) { ReleaseGrind(t, mul, perfect); return; }
            if (StepOn) { ReleaseStep(t, mul, perfect); return; }
            if (ThrowsHeavies) { ReleaseThrow(t, mul, perfect); return; }
            if (RunsHeavies) { ReleaseCharge(t, mul, perfect); return; }
            if (LeapsHeavies) { ReleaseLeap(LeapFarAt(t) + (perfect ? R.LeapPerfect : 0f), mul); return; }

            bool disc = Weapon == Art.Gear.WeaponClass.Disc;
            var step = disc ? DiscHeavyStep(_chargeSecond) : beat > 0 ? CadenceStep(beat) : _chargeSpin ? CrashStep : DriveStep;
            bool alt = disc && step.AltVariant;
            _depthHeavyWindow = true;   // a disc's melee cadence, not its throw's (IntervalFor)
            float window = IntervalFor(step);
            _depthHeavyWindow = false;
            _cooldown = AttackMotions.CooldownFor(window);
            _lockTimer = AttackMotions.SwingSeconds(window);
            _lockFreesAfterStrike = false;
            _settleIsFree = true;

            var rig = Rig;
            rig?.SetSwingHop(disc ? step.HopHeight : 0f);
            rig?.PlayAttack(step.Motion, window, alt);
            _lastSwingMotion = step.Motion;
            _lastSwingAlt = alt;
            SmearSwing(window, false);
            if (!(perfect && CadenceOn && WalkTheBeat(Rig != null ? Rig.StrikeDrawnSeconds(step.Motion, window) : 0f)))
                StepAlong(disc ? D.DiscHeavyStep : _chargeSpin ? D.CrashStep : D.DriveStep);

            _heavyIndex = _chargeSecond ? 0 : 1;
            ComboIndex = 0;   // a heavy closes the light combo; the next tap starts one
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
            _swingWhiffed = Effects != null && !Effects.OnSwing(false);
            if (CadenceOn) CadenceReleased(perfect, Rig != null ? Rig.StrikeDrawnSeconds(step.Motion, window) : 0f);
            StartCoroutine(HeavyStrike(step, window, mul, Facing));
        }

        /// <summary>The disc's heavy as a step: its melee basic, worth a heavy's damage and swung over a heavy's
        /// share of the melee cadence. A copy - the moveset's own step is never touched.</summary>
        AttackStep DiscHeavyStep(bool second)
        {
            var s = DiscHeavyBasic(second).Clone();
            s.Name = second ? "Heavy II" : "Heavy I";
            s.DamageMultiplier = second ? D.HeavySecondDamage : D.HeavyFirstDamage;
            s.IntervalMultiplier *= D.HeavyIntervalMul;
            s.ReleaseStep = null;
            return s;
        }

        /// <summary>The bow's heavy: the full draw loosed - one arrow at a heavy's damage (the perfect release's
        /// factor in it), off the string where the drawn arrow lay. Its landing feeds the meter as a heavy.
        /// Priced in the moveset's own SHOT, not in basics: a bow's shot is already worth more than one (Broadhead's
        /// two), so a heavy is 2.5 / 3 shots - the same ratio a heavy keeps to a light on the sword and discs.</summary>
        void LooseHeavyArrow(float mul)
        {
            var step = new AttackStep
            {
                Name = _chargeSecond ? "Full Draw II" : "Full Draw",
                DamageMultiplier = (_chargeSecond ? D.HeavySecondDamage : D.HeavyFirstDamage) * BowShotWorth() * mul,
                IntervalMultiplier = 1f, Motion = AttackMotion.Draw,
            };
            _cooldown = D.BowLooseRecovery;
            _heavyIndex = _chargeSecond ? 0 : 1;
            ComboIndex = 0;
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
            _swingWhiffed = Effects != null && !Effects.OnSwing(false);
            if (_swingWhiffed)
            {
                Rig?.LooseArrow();
                GetComponent<Combat.HiveLoose>()?.Release(null);
                return;
            }
            StartCoroutine(ReleaseArrow(step, false, 0f, depthFeed: 2));
        }

        /// <summary>What one of the moveset's shots is worth, in basics: its strongest shot (a roll or hop beat
        /// shoots nothing), at least one.</summary>
        float BowShotWorth()
        {
            if (DepthActive) return BowShot.DamageMultiplier;   // the bow's own combo's shot
            float best = 1f;
            var basics = ActiveMoveset?.Basics;
            if (basics == null) return best;
            foreach (var b in basics)
                if (b != null && !b.KneelRoll && !b.RecoilHop) best = Mathf.Max(best, b.DamageMultiplier);
            return best;
        }

        /// <summary>Set while a disc heavy's window is read, so IntervalFor takes the melee cadence.</summary>
        bool _depthHeavyWindow;

        /// <summary>The disc's cadence for the swing being timed: under the prototype the lights throw and the
        /// heavies swing whatever the distance; else the distance decides, as it always has.</summary>
        bool DiscThrowCadence => DepthActive && !FinisherNext ? !_depthHeavyWindow : ThrowsInsteadOfSwinging;

        /// <summary>A light disc throw (the prototype's): the basic throw, stamped to feed the meter when it lands.
        /// <paramref name="half"/>: one of the last throw's pair - half the damage and half the light's share each.</summary>
        ThrownDisc LightDiscThrow() => LightDiscThrow(false);

        ThrownDisc LightDiscThrow(bool half)
        {
            float k = half ? 0.5f : 1f;
            var d = BasicDiscThrow(k * (DiscEnderNow ? D.DiscEnderDamage : 1f) * DiscLightWorth());
            if (d != null && DepthActive)
            {
                d.DepthFeed = 1; d.DepthShare = _lightShare * k;
                (_thrown ??= new List<ThrownDisc>()).Add(d);
                ShapeDisc(d);
            }
            return d;
        }

        // ---- the disc light combo's last throw (the user's picks off mock disc1, 2026-12-21): today's speed, BOTH
        //      discs (the light's damage and share split between them), a finisher's freeze when the first lands (no
        //      camera kick), the throwing pose held. No slowing and no lodging. ----

        int _discEnderSerial, _discEnderFroze;

        /// <summary>The throw being dispatched is the prototype's third light, thrown with discs.</summary>
        bool DiscEnderNow => DepthActive && _lightHit == 2 && Weapon == Art.Gear.WeaponClass.Disc && !FinisherNext
                             && !DiscLightShaped && !OneHanded;

        /// <summary>The discs' last light is under way: the gate holds for <paramref name="late"/> more (the throw held at
        /// the top), and the next light for the pause after that. <paramref name="release"/>: until the discs leave.</summary>
        void PauseAfterDiscEnder(float late, float release)
        {
            _cooldown += late;
            _enderOut = release;
            _enderPause = _cooldown + D.EnderPause * AttackPace;
        }

        /// <summary>Both discs leave together, the main hand's first (the hands empty in that order).</summary>
        void ReleaseDiscPair()
        {
            int serial = ++_discEnderSerial;
            var a = LightDiscThrow(true);
            if (a != null) a.DepthEnder = serial;
            Rig?.ThrowFromOffhandNext();
            var b = LightDiscThrow(true);
            if (b != null) b.DepthEnder = serial;
        }

        /// <summary>One of the last throw's pair reached its first body: the freeze, once a throw.</summary>
        public void DepthEnderLanded(int serial)
        {
            if (!DepthActive || serial == _discEnderFroze) return;
            _discEnderFroze = serial;
            Combat.Hitstop.TriggerLightEnder();
        }

        /// <summary>The heavy lands as the rig draws its strike.</summary>
        IEnumerator HeavyStrike(AttackStep step, float window, float mul, Vector2 facing)
        {
            float wait = Rig != null ? Rig.StrikeDrawnSeconds(step.Motion, window) : 0f;
            if (wait > 0f) yield return new WaitForSeconds(wait);
            if (Health == null || Health.IsDead) yield break;
            _arcFacing = facing;
            if (step == CadenceStep(R.CadenceBeats - 1)) CadenceFinale(facing);
            _heavyResolving = true;
            try { ResolveArc(step, false, advanceCombo: false, damageScale: mul); }
            finally { _heavyResolving = false; _arcFacing = null; }
        }

        // ---- the sword's lights and heavies hit everything they cross (the user, 2026-12-22); discs and bows one body ----

        /// <summary>A greatsword's light or heavy (or the called shadow's), which goes on through every body it meets,
        /// each one losing the step's ChainFalloff.</summary>
        bool SwordCleaves(AttackStep step, bool isFinisher)
            => DepthActive && Weapon == Art.Gear.WeaponClass.Greatsword
               && (_shadowStriking || !isFinisher && !_echoing)
               && !step.AreaOfEffect && !step.PullsIn && !step.ReverseCones;

        /// <summary>A stab crosses only the line ahead of it; every other sword motion is a cut that sweeps the front.</summary>
        static bool Stabs(AttackMotion m) => m is AttackMotion.Thrust or AttackMotion.HeavyDrive or AttackMotion.UndertowThrust or AttackMotion.HeavyThrust;

        [System.NonSerialized] List<(Health hp, float dist, float hazardMul)> _sides;

        /// <summary>How far to each side of the facing a cut reaches now, degrees.</summary>
        float SweepHalf => Mathf.Clamp(D.SweepHalfAngle * Mods.StrikeWidthMul, 20f, 180f);

        /// <summary>
        /// What a body in a cut takes of its damage: the one aimed at all of it; any other by WHERE it stands (all of it
        /// dead ahead, D.SweepEdgeShare at the sweep's edge) and by how many were struck before it (D.SweepCrowdKeep
        /// each). Cleave eases both losses.
        /// </summary>
        float SweepShare(Vector2 to, int nth)
        {
            if (nth <= 0) return 1f;
            float off = Mathf.Clamp01(Vector2.Angle(ArcFacing, to) / SweepHalf);
            float share = CleaveFalloff(Mathf.Lerp(1f, D.SweepEdgeShare, off)) * Mathf.Pow(CleaveFalloff(D.SweepCrowdKeep), nth);
            return Mathf.Max(MinChainFraction, share);
        }

        /// <summary>
        /// Adds the rest of a cut's sweep to what GatherTargets found straight ahead: every body in reach within
        /// SweepHalf of the facing. The nearest one ahead stays first (the body aimed at takes the whole hit); the
        /// others go from the centre of the swing outward.
        /// </summary>
        void GatherSweep(float range)
        {
            _sides ??= new List<(Health hp, float dist, float hazardMul)>();
            _sides.Clear();
            var origin = ArcOrigin;
            var facing = ArcFacing;
            float half = SweepHalf;
            int count = Physics2D.OverlapCircle(origin, range, _overlapAll, _hitBuffer);
            for (int i = 0; i < count; i++)
            {
                var col = _hitBuffer[i];
                if (col == null || col.gameObject == gameObject) continue;
                var hp = col.GetComponent<Health>();
                if (hp == null || hp.IsDead) continue;
                var to = (Vector2)col.transform.position - origin;
                if (Vector2.Angle(facing, to) > half) continue;
                bool known = false;
                foreach (var o in _ordered) known |= o.hp == hp;
                foreach (var o in _sides) known |= o.hp == hp;
                if (known) continue;
                var sight = HazardQuery.Query(origin, col.transform.position, gameObject, col.gameObject);
                if (sight == SightResult.Blocked) continue;
                _sides.Add((hp, to.magnitude, HazardDamageMul(sight)));
            }
            // The nearest straight ahead is the one aimed at; with nobody ahead, the one nearest the centre is.
            for (int i = _ordered.Count - 1; i >= 1; i--) { _sides.Add(_ordered[i]); _ordered.RemoveAt(i); }
            _sides.Sort((a, b) =>
            {
                float x = Vector2.Angle(facing, (Vector2)a.hp.transform.position - origin);
                float y = Vector2.Angle(facing, (Vector2)b.hp.transform.position - origin);
                return Mathf.Abs(x - y) > 0.5f ? x.CompareTo(y) : a.dist.CompareTo(b.dist);
            });
            _ordered.AddRange(_sides);
            _sides.Clear();
        }

        /// <summary>The small real step a heavy takes (the user: "a bit", never dash-like) - kept to the floor.</summary>
        void StepAlong(float distance)
        {
            var dir = Facing.sqrMagnitude > 0.0001f ? Facing.normalized : Vector2.right;
            float d = LungeReach(dir, distance);
            if (d > 0.05f) Dash(dir, d / D.StepSeconds, D.StepSeconds);
        }

        HeavyChargeRing _heavyRing;

        // ---- the bow's light combo (Tuning.CombatDepth.BowMoveShotDistance / BowCantedRelease) ----

        static AttackStep _bowShot, _bowMiddle;
        static AttackStep BowShot => _bowShot ??= new AttackStep { Name = "Shot", Motion = AttackMotion.Draw };
        /// <summary>The middle shot: moving or canted, decided at the release of the press (MovingShot).</summary>
        static AttackStep BowMiddle => _bowMiddle ??= new AttackStep { Name = "Moving Shot", Motion = AttackMotion.SnapDraw };

        /// <summary>The serial of the bow's last shot drawing now (FireArrow), stamped on its arrow (ReleaseArrow).</summary>
        int _bowEnderArming;

        bool BowMiddleNow(AttackStep step) => DepthActive && step == BowMiddle;

        /// <summary>The middle shot's motions, by the stick against the target (the user's map, round bow4).</summary>
        enum BowMove { Canted, Roll, Slide, Spin, Hop, Flip }

        /// <summary>Counts the moving shots; a defensive dash bumps it too, so travel not yet started is dropped.</summary>
        int _moveShotSerial;

        /// <summary>The stick's eighth measured from the line to the target (the aim with none): toward the roll, the
        /// forward diagonals the slide, across it the spin, the backward diagonals the hop, away the backflip.</summary>
        BowMove BowMoveFor(Vector2 move)
        {
            if (move.sqrMagnitude <= 0.04f) return BowMove.Canted;
            var t = Targeting != null ? Targeting.Target : null;
            Vector2 line = t != null && !t.IsDead ? (Vector2)t.transform.position - (Vector2)transform.position : Facing;
            if (line.sqrMagnitude < 1e-6f) line = Facing;
            float off = Vector2.Angle(line, move);
            return off < 22.5f ? BowMove.Roll : off < 67.5f ? BowMove.Slide : off < 112.5f ? BowMove.Spin
                 : off < 157.5f ? BowMove.Hop : BowMove.Flip;
        }

        /// <summary>The middle shot: the motion the stick asks for, ending in an arrow at full damage; with no stick a
        /// canted shot loosed a little early. Every one is over within the plain shot's time.</summary>
        void MovingShot(AttackStep step, float swingWindow)
        {
            var move = Core.Controls.Move;
            StartCoroutine(MovingShotRun(step, swingWindow, BowMoveFor(move), move.normalized, _swingWhiffed, _lightShare));
        }

        IEnumerator MovingShotRun(AttackStep step, float swingWindow, BowMove kind, Vector2 dir, bool whiffed, float share)
        {
            int serial = ++_moveShotSerial;
            float anim = AttackMotions.SwingSeconds(swingWindow);
            float distance = kind == BowMove.Hop ? Tuning.Bow.RecoilDistance : D.BowMoveShotDistance;
            // Only away from the target can the travel itself carry it out of range.
            float reach = kind == BowMove.Hop || kind == BowMove.Flip || kind == BowMove.Spin ? distance : 0f;

            // The body along the stick, with none of the dash's own lean, the legs kept on the target.
            void Go(float seconds)
            {
                // A defensive dash owns the body, whether it cut in or was already running: the shot goes on from it.
                if (serial != _moveShotSerial || Dashing || seconds <= 0.02f) return;
                Dash(dir, distance / seconds, seconds);
                Rig?.SetDashBodyShare(0f);
                Rig?.HoldLegsToAim(swingWindow);
            }
            void Play(AttackMotion motion, float seconds, float hop = 0f)
            {
                Rig?.SetSwingHop(hop);
                Rig?.PlayAttack(motion, seconds, false);
            }
            IEnumerator Loose(float after)
            {
                if (whiffed) yield break;
                Combat.HiveLoose.For(this).Draw(Mathf.Max(0.05f, after));
                yield return ReleaseArrow(step, false, after, depthFeed: 1, depthShare: share, onTheMove: true, reachBonus: reach);
            }

            switch (kind)
            {
                case BowMove.Roll:
                case BowMove.Hop:
                {
                    // The move first, then the draw from where it ends: the knee, or the weight on the back foot.
                    bool roll = kind == BowMove.Roll;
                    float span = Mathf.Min(roll ? D.BowRollSeconds : Tuning.Bow.RecoilSeconds, anim * D.BowMoveMaxShare);
                    float from = roll ? span * D.BowRollGoFrom : 0f;
                    Rig?.HoldLegsToAim(swingWindow);
                    Play(roll ? AttackMotion.BowRoll : AttackMotion.BowRecoilHop, span / AttackMotions.FillFraction,
                         roll ? 0f : Tuning.Bow.RecoilHopHeight);
                    if (from > 0f) yield return new WaitForSeconds(from);
                    Go(roll ? span * (D.BowRollGoTo - D.BowRollGoFrom) : span);
                    yield return new WaitForSeconds(span - from);
                    Play(roll ? AttackMotion.KneelDraw : AttackMotion.RecoilDraw, (anim - span) / AttackMotions.FillFraction);
                    yield return Loose(anim - span);
                    break;
                }
                case BowMove.Flip:
                {
                    // Disengage's backflip at a light's size, loosed from the top. The raw window, as the art's.
                    float takeoff = anim * Tuning.Disengage.TakeoffAt;
                    Rig?.HoldLegsToAim(swingWindow);
                    Play(AttackMotion.FlipDraw, swingWindow, D.BowFlipHop);
                    if (takeoff > 0f) yield return new WaitForSeconds(takeoff);
                    Go(anim * (Tuning.Disengage.LandAt - Tuning.Disengage.TakeoffAt));
                    yield return Loose(anim * Tuning.Disengage.LooseAt - takeoff);
                    break;
                }
                case BowMove.Spin:
                    Play(AttackMotion.SpinDraw, anim);
                    Go(anim * D.BowSpinGoTo);
                    yield return Loose(anim);
                    break;
                case BowMove.Slide:
                    Play(AttackMotion.SnapDraw, anim);
                    Go(anim * Tuning.Bow.SnapRelease);
                    yield return Loose(anim * Tuning.Bow.SnapRelease);
                    break;
                default:
                    Play(AttackMotion.CantedDraw, anim);
                    yield return Loose(anim * D.BowCantedRelease);
                    break;
            }
        }

        /// <summary>FireArrow's light about to draw: the combo's last shot holds its pose and is armed to freeze.</summary>
        void ArmBowEnder()
        {
            _bowEnderArming = 0;
            if (!DepthActive || _lightHit != 2) return;
            _bowEnderArming = ++_discEnderSerial;   // one serial for every last throw or shot (DepthEnderLanded)
            Rig?.WeighSwing(0f, 1f, 1f, Tuning.Smear.HeldFinishSeconds);
        }

        // ---- the light combo's last hit (Tuning.CombatDepth.Ender*; the user's picks off mocks ender1 + ender2) ----

        /// <summary>Counts down to the next LIGHT after a combo's last hit (Tuning.CombatDepth.EnderPause), beside the
        /// ordinary gate: the art button and a heavy ask only the gate, a dash clears it.</summary>
        [System.NonSerialized] float _enderPause;
        /// <summary>Counts down to that last hit going out: a tap from then on is kept (_lightKept).</summary>
        [System.NonSerialized] float _enderOut;
        /// <summary>The buffered light is a tap kept through that pause.</summary>
        [System.NonSerialized] bool _lightKept;

        int _enderSerial;
        bool _enderPending, _enderResolving;

        /// <summary>The swing being dispatched is the light combo's third hit, swung with a greatsword (discs and
        /// the bow: their own round). Only the ordinary swing path asks - a basic with a path of its own keeps it.</summary>
        bool EnderNow(bool isFinisher)
            => DepthActive && !isFinisher && _lightHit == 2 && Weapon == Art.Gear.WeaponClass.Greatsword
               && !Mods.RootedWhileSwinging;

        void StartEnder(AttackStep step, float basicWindow, bool alt)
        {
            float window = basicWindow * D.EnderSwingMul;
            if (StrokeOn) alt = false;
            float cock = Rig != null ? Rig.StrikeStartSeconds(step.Motion, window) : 0f;
            float strike = Rig != null ? Rig.StrikeDrawnSeconds(step.Motion, window) : 0f;
            float slow = (strike - cock) / D.EnderStrikeRate;
            float gather = StrokeOn ? (StraightNow ? 0.02f : R.StrokeGather * AttackPace) : D.EnderGather;
            float cutAt = cock + gather;
            float contact = cutAt + D.EnderContactShare * slow;

            _visual?.PlayAttack(step.Motion, window);
            Rig?.SetSwingHop(step.HopHeight);
            Rig?.PlayAttack(step.Motion, window, alt);
            Rig?.WeighSwing(gather, D.EnderGatherRate, D.EnderStrikeRate, Tuning.Smear.HeldFinishSeconds);
            // The smear over the whole drawn swing (its strike stretched, the gather), its arc from the cut.
            float drawn = AttackMotions.SwingSeconds(window) + (slow - (strike - cock)) + gather;
            Combat.SwingSmear.Play(Rig, transform, drawn, false, Igniting, cutAfter: cutAt);
            Echoes?.Trail(step.Motion, window, alt);

            // Committed until the blow lands (no walking or turning; a dash abandons it - CancelEnder). After the
            // contact the follow-through is the player's: the gate opens with the hit, so the art button, a heavy or a
            // dash (once the freeze ends) cuts it short. The next LIGHT waits the pause out.
            _lockTimer = contact;
            _cooldown = contact;
            _enderOut = contact;
            _enderPause = contact + (StrokeOn ? R.StrokePause : D.EnderPause) * AttackPace;   // then a breath before the next string
            _lockFreesAfterStrike = false;
            _settleIsFree = false;
            StartCoroutine(EnderStrike(step, cutAt, contact, ++_enderSerial));
        }

        IEnumerator EnderStrike(AttackStep step, float cutAt, float contact, int serial)
        {
            _enderPending = true;
            var facing = Facing.sqrMagnitude > 0.0001f ? Facing.normalized : Vector2.right;
            if (cutAt > 0f) yield return new WaitForSeconds(cutAt);
            if (serial != _enderSerial || !_enderPending) yield break;

            // The step: from the cut to the contact, so the feet are planted as the blow lands.
            float rest = contact - cutAt;
            float d = LungeReach(facing, D.EnderStep);
            if (d > 0.05f && rest > 0f) { _lunging = true; Dash(facing, d / rest, rest); }
            if (rest > 0f) yield return new WaitForSeconds(rest);
            _lunging = false;
            if (serial != _enderSerial || !_enderPending) yield break;
            _enderPending = false;
            if (Health == null || Health.IsDead) yield break;

            _arcFacing = facing;
            _enderResolving = true;
            try { ResolveArc(step, false, advanceCombo: false, damageScale: D.EnderDamage); }
            finally { _enderResolving = false; _arcFacing = null; }
            if (StrokeOn && Fx("rs_long_wave")) StartCoroutine(SendWave(facing));
            if (TurnsLights && Fx("rs_loose_edge")) StartCoroutine(ThrowEdge());
        }

        /// <summary>A dash before the last hit lands abandons it: the swing goes unstruck and the feet are free.</summary>
        void CancelEnder()
        {
            _guardedAt = Time.time;
            Guarded();
            if (_enderPause > 0f) { _lightBuffer = 0f; _lightKept = false; }   // the dash instead of a tap it kept
            _enderPause = 0f;   // a dash skips the pause too
            if (!_enderPending) return;
            _enderPending = false;
            _enderSerial++;
            _lunging = false;
            _lockTimer = 0f;
            _cooldown = 0f;
        }

        // The last swing's motion and side, for the spin's wind-up (set by DoAttack and the heavy's release).
        AttackMotion? _lastSwingMotion;
        bool _lastSwingAlt;

        /// <summary>The heavy's damage in ResolveArc: a heavy's hits flinch an unarmoured enemy (the user's rule).</summary>
        void DepthFlinch(Health hp)
        {
            if (!_heavyResolving || hp == null || hp.IsDead) return;
            hp.GetComponent<Enemies.EnemyController>()?.Flinch(Tuning.Finisher.FlinchSeconds, false);
        }
    }
}
