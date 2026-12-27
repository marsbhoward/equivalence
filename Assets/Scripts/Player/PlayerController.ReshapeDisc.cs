using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// THE DISCS' RESHAPES (EXCHANGE-DEPTH.md 19), rough. Their numbers: Tuning.ReshapeDiscBow. What they show on the floor: ReshapeGround.
    ///   CATCH          one disc; press as it comes home and it goes again, harder. Off the moment: a hard catch, and a brace.
    ///   LODGED         discs stay where they stop (Combat.PlacedDisc); holding a heavy calls them all home through everyone.
    ///   DOWN THE LINE  a disc goes through everyone in its path, harder with each.
    ///   TOSS UP        a hit bounces the disc up (Combat.TossedDisc); stand where it falls and it goes again, harder.
    ///   GRINDSTONE     a heavy leaves a disc spinning on the floor until it is walked over.
    ///   SAW            held, both discs grind where they were set, harder every beat, while the player walks.
    ///   IN STEP        a heavy hangs a disc in the air, which copies the player's steps at twice the distance.
    /// </summary>
    public partial class PlayerController
    {
        bool DiscShaped => DepthActive && Weapon == Art.Gear.WeaponClass.Disc;
        public bool CatchOn => DiscShaped && R.Light == LightReshape.Catch;
        bool LodgedOn => DiscShaped && R.Light == LightReshape.Lodged;
        public bool LineOn => DiscShaped && R.Light == LightReshape.DownTheLine;
        bool TossOn => DiscShaped && R.Light == LightReshape.TossUp;
        bool GrindOn => DiscShaped && R.Heavy == HeavyReshape.Grindstone;
        bool SawOn => DiscShaped && R.Heavy == HeavyReshape.Saw;
        bool StepOn => DiscShaped && R.Heavy == HeavyReshape.InStep;

        /// <summary>A reshaped light is one disc a throw, at one pace: the string's last throw is no different.</summary>
        bool DiscLightShaped => CatchOn || LodgedOn || LineOn || TossOn;
        /// <summary>A heavy has left a disc out: one hand throws.</summary>
        bool OneHanded => (_grind != null && _grind.State != PlacedDisc.Leg.Home) || (_stepDisc != null && _stepDisc.State != PlacedDisc.Leg.Home);

        /// <summary>A placed or called disc's cut: what a thrown hit is, with a crit of its own. False: nothing landed.</summary>
        bool ShapedHit(Health hp, Vector2 from, float basics, Vector2 along, bool first, bool clash, bool flinch)
        {
            if (hp == null || hp.IsDead || basics <= 0f || Health == null || Health.IsDead) return false;
            if (clash && Clash.AtBody(hp, from, false)) return false;
            float dmg = BasicDamageNow * basics * (DamageDealtMultiplier?.Invoke() ?? 1f);
            dmg *= RollCritFor(false, hp, out bool crit);
            dmg = ScaleThrownHit(hp, dmg, false, crit, 0.5f, first);
            var info = new DamageInfo(dmg, Resource?.Element ?? ElementType.Fire, gameObject) { Thrown = true, Crit = crit };
            var where = hp.transform.position;
            hp.Take(info);
            Resource?.OnHitLanded(hp, info);
            NotifyThrownHit(hp, info, 0.5f, first, basicsWorth: first ? 1 : 0);
            if (flinch && !hp.IsDead) hp.GetComponent<Enemies.EnemyController>()?.Flinch(Tuning.Finisher.FlinchSeconds, false);
            TexelFx.Hit(where, info.Element, along);
            return true;
        }

        // ------------------------------------------------------------------ the lights: what a throw is

        /// <summary>What a reshaped light's throw is worth against a plain one.</summary>
        float DiscLightWorth()
        {
            if (CatchOn) return 1f + R.CatchStep * Mathf.Min(_rally, R.CatchMost);
            if (LodgedOn) return R.LodgedLightShare;
            if (TossOn) return 1f + R.TossStep * Mathf.Min(_tossPower, R.TossMost);
            return 1f;
        }

        /// <summary>The pace of the light about to be thrown or loosed, against a plain one's (FireSwing).</summary>
        float LightPace()
        {
            if (!DepthActive || FinisherNext) return 1f;
            float pace = OneHanded ? R.OneHandPace : 1f;
            if (CatchOn && _rally > 0) pace *= R.CatchPace;
            return pace * BowPace();
        }

        void ShapeDisc(ThrownDisc d)
        {
            if (!DiscLightShaped) return;
            var target = Targeting != null ? Targeting.Target : null;
            bool near = target != null && !target.IsDead && Vector2.Distance(target.transform.position, transform.position) <= ThrowReach;
            if (LineOn)
            {
                var dir = near ? ((Vector2)target.transform.position - (Vector2)transform.position).normalized : Facing.normalized;
                d.Line(dir, ThrowReach * R.LineReach, n => Mathf.Min(R.LineMost, R.LineFirst + R.LineStep * n));
                return;
            }
            d.OneBody();
            if (near) d.Aim(target);
            if (CatchOn)
            {
                _catchDisc = d;
                _catchMissed = false;
                d.Turned = x =>
                {
                    float home = Mathf.Max(R.CatchHomeLeast, R.CatchHome - R.CatchHomeStep * _rally);
                    float far = Mathf.Max(0.2f, Vector2.Distance(x.transform.position, transform.position) - 0.35f);
                    x.ReturnSpeed = far / home;
                    _catchHome = home;
                };
                d.Landed = () => { if (_catchDisc == d) CatchLanded(); };
            }
            else if (LodgedOn) d.AtEnd = Lodge;
            else if (TossOn)
            {
                int power = _tossPower;
                d.AtEnd = (x, body) => Toss(x, body, power);
                _tossPower = 0;
            }
        }

        /// <summary>A light may not go yet: the only disc is out (Catch), or both are (Toss Up).</summary>
        bool DiscsBusy => CatchOn ? _catchDisc != null || Time.time < _braceUntil : TossOn && DiscsOut >= (OneHanded ? 1 : 2);

        /// <summary>Discs of the player's own out of the hands now, thrown or falling.</summary>
        int DiscsOut
        {
            get
            {
                int n = TossedDisc.All.Count;
                _thrown ??= new List<ThrownDisc>();
                _thrown.RemoveAll(d => d == null);
                foreach (var d in _thrown) if (!d.Returning) n++;
                return n;
            }
        }
        [System.NonSerialized] List<ThrownDisc> _thrown;

        // ------------------------------------------------------------------ Catch

        ThrownDisc _catchDisc;
        int _rally;
        bool _catchMissed, _catchPress;
        float _catchHome, _catchLandedAt = -9f, _braceUntil;
        public int Rally => _rally;
        public bool Bracing => Time.time < _braceUntil;
        /// <summary>The disc on its way to the hand: 1 as it turns, 0 as it arrives. -1: none.</summary>
        public float CatchIn01 => CatchOn && _catchDisc != null && _catchDisc.Returning ? Mathf.Clamp01(_catchDisc.HomeIn / Mathf.Max(0.05f, _catchHome)) : -1f;
        public bool CatchReady => CatchIn01 >= 0f && _catchDisc.HomeIn <= R.CatchBefore && !_catchMissed;

        /// <summary>The attack button against the disc coming home. A press in its moment catches at once; one before it is only
        /// a miss if it was a tap (a hold is a heavy, which calls the disc in).</summary>
        bool TickCatch(bool tapped, bool held)
        {
            if (!CatchOn) { _rally = 0; return false; }
            if (tapped && _catchDisc != null)
            {
                if (CatchReady) { Catch(); return true; }
                _catchPress = _catchDisc.Returning;
            }
            else if (tapped && Time.time < _catchLandedAt + R.CatchAfter && !_catchMissed) { Catch(); return true; }
            if (_catchPress && !held)
            {
                _catchPress = false;
                if (Time.time - _pressAt < D.HoldToHeavy && _catchDisc != null) _catchMissed = true;
            }
            if (_catchDisc == null && _rally > 0 && Time.time > _catchLandedAt + R.CatchAfter && _cooldown <= 0f) _rally = 0;
            return false;
        }

        void Catch()
        {
            if (_catchDisc != null) _catchDisc.Caught();
            _catchDisc = null;
            _catchLandedAt = -9f;
            _rally++;
            _pressLive = false;
            _lightBuffer = 0f;
            _cooldown = 0f;
            _enderPause = 0f;
            float note = R.CadenceNotes[Mathf.Min(_rally - 1, R.CadenceNotes.Length - 1)];
            Audio.Sfx.Play(Audio.Sound.Perfect, -1, transform.position, 0.6f, note: note);
            TexelFx.Star((Vector2)transform.position + Vector2.up * 0.3f, TexelFx.Gold, 5, 0.12f);
            FireSwing();
        }

        void CatchLanded()
        {
            _catchDisc = null;
            _catchLandedAt = Time.time;
            if (!_catchMissed) return;
            // Off its moment: it drives into the hands, and the feet have to hold.
            _rally = 0;
            _catchLandedAt = -9f;
            _braceUntil = Time.time + R.BraceSeconds;
            _cooldown = Mathf.Max(_cooldown, R.BraceSeconds);
            _pressLive = false;
            _lightBuffer = 0f;
            var back = -Facing.normalized;
            float far = LungeReach(back, R.BraceBack, stopAtTarget: false);
            if (far > 0.05f && !Dashing) Dash(back, far / 0.12f, 0.12f);
            Rig?.HoldSwingStart(AttackMotion.Throw, false, R.BraceSeconds * 0.8f);
            TexelFx.Dust(ReleaseCanvas.Feet(transform), TexelFx.Stone, 0.35f);
            Audio.Sfx.Play(Audio.Sound.Blocked, transform.position, 0.6f);
        }

        // ------------------------------------------------------------------ Lodged

        bool Lodge(ThrownDisc x, Health body)
        {
            int out_ = 0;
            PlacedDisc oldest = null;
            foreach (var p in PlacedDisc.All)
                if (p.name == "lodged" && p.State == PlacedDisc.Leg.Stay) { out_++; if (oldest == null || p.StayedAt < oldest.StayedAt) oldest = p; }
            if (out_ >= R.LodgedMost) oldest.Recall();
            Vector2 at = x.transform.position;
            if (body == null && Arena.DeepInChasm(at)) return false;   // nothing to stand in: it comes back
            var d = PlacedDisc.Lodge(gameObject, x.Picture, at, body, x.Travel);
            d.name = "lodged";
            d.HomeSpeed = R.LodgedHomeSpeed;
            d.Met = (p, hp, n) => ShapedHit(hp, p.At, R.LodgedHomeShare, (Vector2)transform.position - p.At, n == 0, true, false);
            if (body == null) { d.OnGround(); TexelFx.Dust(at, TexelFx.Stone, 0.25f); }
            return true;
        }

        /// <summary>A heavy held: every lodged disc home at once, through whoever is between.</summary>
        void CallLodged()
        {
            bool any = false;
            foreach (var p in PlacedDisc.All.ToArray())
                if (p.name == "lodged" && p.State == PlacedDisc.Leg.Stay) { p.Recall(); any = true; }
            if (any) Audio.Sfx.Play(Audio.Sound.Pull, transform.position, 0.7f);
        }

        // ------------------------------------------------------------------ Toss Up

        int _tossPower, _tossSeed;

        bool Toss(ThrownDisc x, Health body, int power)
        {
            if (body == null) return false;
            Vector2 me = transform.position, at = x.transform.position;
            // Somewhere near the player, by the throw's number: never twice the same way running.
            _tossSeed++;
            Vector2 spot = me;
            for (int i = 0; i < 10; i++)
            {
                float a = (_tossSeed * 0.618034f + i * 0.137f) * Mathf.PI * 2f, r = Mathf.Lerp(R.TossMin, R.TossMax, Mathf.Repeat(_tossSeed * 0.414214f + i * 0.31f, 1f));
                var p = me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!Arena.OnFloor(p, 0.35f) || Hazards.HazardQuery.CheckCrossing(me, p) == Hazards.SightResult.Blocked) continue;
                spot = p;
                break;
            }
            TossedDisc.Up(gameObject, Rig, x.Picture, at, spot, power + 1, TossDown);
            return true;
        }

        bool TossDown(TossedDisc t)
        {
            if (Health == null || Health.IsDead || !TossOn || Vector2.Distance(transform.position, t.Spot) > R.TossNear) return false;
            TurnToAssist();
            var target = Targeting != null ? Targeting.Target : null;
            float note = R.CadenceNotes[Mathf.Min(t.Power - 1, R.CadenceNotes.Length - 1)];
            Audio.Sfx.Play(Audio.Sound.Perfect, -1, transform.position, 0.6f, note: note);
            TexelFx.Star((Vector2)transform.position + Vector2.up * 0.3f, TexelFx.Gold, 5, 0.12f);
            if (target == null || target.IsDead || Vector2.Distance(target.transform.position, transform.position) > ThrowReach) return true;   // in the hand, nobody to send it at
            t.Gone();   // the hand has it before it leaves again
            _tossPower = t.Power;
            var basics = ActiveMoveset?.Basics;
            if (!_charging && !_sawing && basics != null && basics.Length > 0)
                Rig?.PlayAttack(basics[0].ThrowMotion, BaseAttackInterval * 0.6f, false);
            _lightHit = 0;
            _lightShare = D.LightFill;
            LightDiscThrow();
            return true;
        }

        // ------------------------------------------------------------------ Grindstone

        PlacedDisc _grind;
        float _grindNext, _grindMul;
        bool _grindFed;

        /// <summary>Where a placed heavy goes: the target when the charge reaches it, else as far as it does.</summary>
        Vector2 PlaceAt(float near, float far, float t, bool perfect)
        {
            float reach = Mathf.Lerp(near, far, Mathf.Clamp01(t / HeavyOpen)) + (perfect ? 0.4f : 0f);
            Vector2 me = transform.position;
            var target = Targeting != null ? Targeting.Target : null;
            if (target != null && !target.IsDead && Vector2.Distance(target.transform.position, me) <= reach) return target.transform.position;
            return Arena.Clamp(me + Facing.normalized * reach, 0.5f);
        }

        /// <summary>The heavy as a throw: its motion and its gates; <paramref name="go"/> as the disc leaves.</summary>
        void ReleasePlaced(System.Action go)
        {
            float window = R.ThrowWindow * AttackPace, contact = 0f;
            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(AttackMotion.Throw, window, false);
            if (Rig != null) contact = Rig.StrikeDrawnSeconds(AttackMotion.Throw, window);
            _lastSwingMotion = AttackMotion.Throw;
            _lastSwingAlt = false;
            _cooldown = contact + 0.12f;
            _lockTimer = contact;
            _lockFreesAfterStrike = false;
            _settleIsFree = true;
            HeavySpent();
            bool whiffed = Effects != null && !Effects.OnSwing(false);
            if (!whiffed) StartCoroutine(After(contact, go));
        }

        /// <summary>A heavy has gone: the string's place moves on, as any heavy's does.</summary>
        void HeavySpent()
        {
            _heavyIndex = _chargeSecond ? 0 : 1;
            ComboIndex = 0;
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
        }

        IEnumerator After(float wait, System.Action go)
        {
            if (wait > 0f) yield return new WaitForSeconds(wait);
            if (Health == null || Health.IsDead) yield break;
            go();
        }

        /// <summary>What a heavy that is not one blow does once, on its first body.</summary>
        void PlacedHeavyLanded()
        {
            Feed(true, 0f);
            PerfectHeavyLanded();
        }

        void ReleaseGrind(float t, float mul, bool perfect)
        {
            float worth = mul * (_chargeSecond ? D.HeavySecondDamage : D.HeavyFirstDamage) / D.HeavyFirstDamage;
            ReleasePlaced(() =>
            {
                if (_grind != null) _grind.Recall();
                var to = PlaceAt(R.GrindNear, R.GrindFar, t, perfect);
                _grindMul = worth;
                _grindFed = false;
                _grindNext = 0f;
                _grind = PlacedDisc.Throw(gameObject, Rig, to, 1.35f);
                _grind.Stays = Grind;
            });
        }

        void Grind(PlacedDisc d)
        {
            if (d.State != PlacedDisc.Leg.Stay) return;
            if (_grindNext <= 0f)
            {
                // Down. Over a drop there is nothing to lie on.
                if (Arena.DeepInChasm(d.At)) { d.Recall(); return; }
                _grindNext = Time.time;
                d.OnGround();
                TexelFx.Dust(d.At, TexelFx.Stone, 0.5f);
                Audio.Sfx.Play(Audio.Sound.Grind, d.At, 0.6f);
            }
            if (Time.time > d.StayedAt + 0.45f && Vector2.Distance(transform.position, d.At) <= R.GrindFetch)
            {
                d.Gone();
                _grind = null;
                Audio.Sfx.Play(Audio.Sound.Pickup, transform.position, 0.6f);
                return;
            }
            if (Time.time < _grindNext) return;
            _grindNext = Time.time + R.GrindEvery;
            int n = 0;
            foreach (var hp in PlacedDisc.Bodies(d.At, R.GrindRadius))
                if (ShapedHit(hp, d.At, R.GrindDamage * _grindMul, (Vector2)hp.transform.position - d.At, n++ == 0, false, false) && !_grindFed)
                { _grindFed = true; PlacedHeavyLanded(); }
            if (n > 0) TexelFx.Chips(d.At, TexelFx.Steel, Random01(d.At) * Vector2.right + Vector2.up, 1.6f, 4);
        }

        /// <summary>A number off the clock and a place, for looks: never the floor's own rolls.</summary>
        static float Random01(Vector2 at) => Mathf.Repeat(Mathf.Sin(at.x * 12.9898f + at.y * 78.233f + Time.time * 37.7f) * 43758.55f, 1f);

        /// <summary>The disc on the floor and its radius, for the ring that shows both.</summary>
        public PlacedDisc GrindDisc => _grind != null && _grind.State == PlacedDisc.Leg.Stay ? _grind : null;

        // ------------------------------------------------------------------ Saw

        bool _sawing;
        PlacedDisc _sawA, _sawB;
        Vector2 _sawAt;
        float _sawFrom, _sawNext;
        int _sawBeat, _sawLanded;
        public bool Sawing => _sawing;
        public Vector2 SawAt => _sawAt;
        public float SawHeat01 => Mathf.Clamp01(_sawBeat * R.SawStep / (R.SawMost - R.SawFirst));

        void BeginSaw()
        {
            _sawing = true;
            _sawFrom = Time.time;
            _sawBeat = _sawLanded = 0;
            Vector2 me = transform.position;
            var target = Targeting != null ? Targeting.Target : null;
            _sawAt = target != null && !target.IsDead && Vector2.Distance(target.transform.position, me) <= R.SawReach
                ? (Vector2)target.transform.position : Arena.Clamp(me + Facing.normalized * R.SawAhead, 0.4f);
            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(AttackMotion.DiscGyreLift, 0.5f, false);
            var up = Vector2.up * 0.2f;
            _sawA = PlacedDisc.Throw(gameObject, Rig, _sawAt + up, 1.15f);
            _sawB = PlacedDisc.Throw(gameObject, Rig, _sawAt - up * 0.4f, 1.15f);
            _sawA.Stays = _sawB.Stays = _ => { };
            _sawB.Spin = -1f;
            _sawNext = Time.time + Vector2.Distance(me, _sawAt) / R.PlaceSpeed;
            Audio.Sfx.Play(Audio.Sound.Grind, _sawAt, 0.7f);
        }

        void TickSaw(bool held)
        {
            _comboTimer = ComboResetSeconds * Mods.ComboTimeMul;
            if (!held || _sawA == null || _sawB == null || Time.time > _sawFrom + R.SawLongest) { EndSaw(); return; }
            _sawA.Spin = 1.1f + SawHeat01 * 1.4f;
            _sawB.Spin = -_sawA.Spin;
            if (Time.time < _sawNext) return;
            _sawNext = Time.time + R.SawEvery * AttackPace;
            var on = PlacedDisc.Bodies(_sawAt, R.SawRadius);
            if (on.Count == 0) { _sawBeat = 0; return; }   // stepped off: it starts over
            on.Sort((a, b) => Vector2.Distance(a.transform.position, _sawAt).CompareTo(Vector2.Distance(b.transform.position, _sawAt)));
            float worth = Mathf.Min(R.SawMost, R.SawFirst + R.SawStep * _sawBeat);
            bool any = false;
            for (int i = 0; i < on.Count; i++)
            {
                var hp = on[i];
                any |= ShapedHit(hp, _sawAt, worth * (i == 0 ? 1f : R.SawOthers), (Vector2)hp.transform.position - _sawAt, i == 0, false, _sawLanded == 0);
                if (!hp.IsDead && !hp.Anchored) StatusEffects.Get(hp.gameObject).ApplySlow(R.SawEvery + 0.15f, R.SawSlow);
            }
            if (!any) return;
            _sawBeat++;
            if (++_sawLanded == R.SawFeeds) PlacedHeavyLanded();
            Audio.Sfx.Play(Audio.Sound.Grind, -1, _sawAt, 0.35f + 0.3f * SawHeat01, note: 1f + 0.5f * SawHeat01);
        }

        void EndSaw()
        {
            if (!_sawing) return;
            _sawing = false;
            _sawA?.Recall();
            _sawB?.Recall();
            _sawA = _sawB = null;
            _recharge = false;
            _cooldown = Mathf.Max(_cooldown, R.SawAfter);
            HeavySpent();
        }

        // ------------------------------------------------------------------ In Step

        PlacedDisc _stepDisc;
        Vector2 _stepWas, _stepDiscWas;
        float _stepMul;
        bool _stepFed;
        [System.NonSerialized] Dictionary<Health, float> _stepHit;
        public PlacedDisc StepDisc => _stepDisc != null && _stepDisc.State == PlacedDisc.Leg.Stay ? _stepDisc : null;

        void ReleaseStep(float t, float mul, bool perfect)
        {
            float worth = mul * (_chargeSecond ? D.HeavySecondDamage : D.HeavyFirstDamage) / D.HeavyFirstDamage;
            ReleasePlaced(() =>
            {
                _stepMul = worth;
                _stepFed = false;
                _stepHit = new Dictionary<Health, float>();
                _stepDisc = PlacedDisc.Throw(gameObject, Rig, PlaceAt(R.StepNear, R.StepFar, t, perfect), 1.3f);
                _stepDisc.Stays = InStep;
                _stepWas = transform.position;
                _stepDiscWas = _stepDisc.At;
            });
        }

        void InStep(PlacedDisc d)
        {
            Vector2 me = transform.position;
            var by = me - _stepWas;
            _stepWas = me;
            if (d.State == PlacedDisc.Leg.Stay)
            {
                if (by.magnitude < 1.5f) d.Carry(by * R.StepTimes);   // further in a frame is a fall or a door, not a step
                if (Time.time > d.StayedAt + R.StepSeconds) { d.Recall(); return; }
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var moved = d.At - _stepDiscWas;
            _stepDiscWas = d.At;
            if (moved.magnitude / dt < R.StepMoving) return;
            int n = 0;
            foreach (var hp in PlacedDisc.Bodies(d.At, R.StepRadius))
            {
                _stepHit ??= new Dictionary<Health, float>();
                if (_stepHit.TryGetValue(hp, out float last) && Time.time < last + R.StepAgain) continue;
                _stepHit[hp] = Time.time;
                if (!ShapedHit(hp, d.At, R.StepDamage * _stepMul, moved, n++ == 0, true, true) || _stepFed) continue;
                _stepFed = true;
                PlacedHeavyLanded();
            }
        }

        // ------------------------------------------------------------------ all of them

        /// <summary>The discs' reshapes, each frame, ahead of the buttons. True: they have taken this frame's.</summary>
        bool TickDiscShapes(bool attackTapped, bool attackHeld, bool artTapped)
        {
            if (!DiscShaped) return false;
            if (_sawing)
            {
                if (artTapped) EndSaw();
                else { TickSaw(attackHeld); if (_sawing) return true; }
            }
            return TickCatch(attackTapped, attackHeld);
        }

        /// <summary>Every disc that is out is in the hands: a weapon art, a parry's counter, a new floor.</summary>
        public void DiscsToHand()
        {
            _sawing = false;
            foreach (var p in PlacedDisc.All.ToArray()) p.Gone();
            foreach (var t in TossedDisc.All.ToArray()) t.Gone();
            _grind = _stepDisc = _sawA = _sawB = null;
            _rally = _tossPower = 0;
        }
    }
}
