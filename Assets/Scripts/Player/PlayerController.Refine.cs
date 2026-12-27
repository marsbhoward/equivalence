using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// REFINE (EXCHANGE-DEPTH.md 13): what each step does, on the hooks the reshapes left (PlayerController.Reshape, .Reshape2,
    /// .Cadence). Numbers in Tuning.Refine.cs. Those with no code here are only a number there: Long Point, Long Step, Deeper,
    /// Open Road, Crescendo; Passed On is in Combat.CutMarks, Restless's clock in Combat.LodgedBlade, and Second Chance and
    /// Round Again in CadenceReleased.
    /// </summary>
    public partial class PlayerController
    {
        // ---- Whirl ----

        /// <summary>Brimming and Thick of It: what a turn hits for, before its share.</summary>
        float TurnPower()
        {
            float k = 1f;
            if (R.Has(ReshapeStep.Brimming) && ArtMeter >= Tuning.CombatDepth.MeterCap - 0.001f) k *= R.BrimmingMul;
            if (R.Has(ReshapeStep.ThickOfIt)) k *= 1f + R.ThickPerBody * Mathf.Clamp(_ordered.Count - 1, 0, R.ThickMost);
            return k;
        }

        bool NoRestNow => R.Has(ReshapeStep.NoRest) && _ordered.Count >= R.NoRestBodies;

        // ---- Needle ----

        Health _sameSpot;
        int _sameSpotHits;

        float SameSpot(Health hp)
            => R.Has(ReshapeStep.SameSpot) && hp == _sameSpot ? 1f + R.SameSpotStep * Mathf.Min(_sameSpotHits, R.SameSpotMost) : 1f;

        void NeedleRefined(Health hp, float dist, float range)
        {
            bool tip = AtTip(dist, range);
            if (R.Has(ReshapeStep.SameSpot))
            {
                if (!tip) _sameSpot = null;
                else if (hp == _sameSpot)
                {
                    _sameSpotHits++;
                    Audio.Sfx.Play(Audio.Sound.Good, -1, hp.transform.position, 0.6f, note: 1f + 0.12f * Mathf.Min(_sameSpotHits, R.SameSpotMost));
                }
                else { _sameSpot = hp; _sameSpotHits = 1; }
            }
            if (!tip && R.Has(ReshapeStep.ArmsLength) && !hp.IsDead)
                DragToward.Push(hp, transform.position, range * R.ArmsLengthTo - dist);
        }

        // ---- Dancer ----

        bool _danceOver;

        /// <summary>Untouched: nothing lands while a pass is under way.</summary>
        IEnumerator SlipFor(float seconds)
        {
            if (Health) Health.Immune = true;
            yield return new WaitForSeconds(seconds);
            if (Health && _defenseActiveTimer <= 0f && !Airborne) Health.Immune = false;
        }

        /// <summary>Parting Cut: the dance is over (its last pass met nobody new, or it lapsed) and everyone in it is cut again.</summary>
        void TickDance()
        {
            if (_danced == null || _danced.Count == 0 || !_danceOver && DanceLive) return;
            _danceOver = false;
            if (DancerOn && R.Has(ReshapeStep.PartingCut) && _danced.Count > 1) StartCoroutine(Part(new List<Health>(_danced)));
            _danced.Clear();
            _dancePass = 0;
        }

        IEnumerator Part(List<Health> all)
        {
            float worth = R.PartingPerBody * all.Count;
            bool first = true;
            int i = 0;
            foreach (var hp in all)
            {
                i++;
                if (hp == null || hp.IsDead) continue;
                ReshapeCut(hp, worth, first);
                float a = i * 2.4f;
                TexelFx.Cut(hp.transform.position, TexelFx.Gold, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 0.7f);
                if (first) Audio.Sfx.Play(Audio.Sound.Crit, hp.transform.position, 0.7f);
                first = false;
                yield return new WaitForSeconds(0.05f);
            }
        }

        /// <summary>A blow a step adds that is no swing: so many basics, never the meter's or a proc's worth.</summary>
        void ReshapeCut(Health hp, float basics, bool first)
        {
            float dmg = ScaleThrownHit(hp, BasicDamageNow * basics, false, false, 0.5f, first);
            var info = new DamageInfo(dmg, Resource?.Element ?? ElementType.Fire, gameObject);
            hp.Take(info);
            NotifyThrownHit(hp, info, 0.5f, first, basicsWorth: 0);
        }

        // ---- Marks ----

        float RipeMul(int cuts) => R.Has(ReshapeStep.Ripe) && cuts >= R.MarksCapNow ? R.RipeMul : 1f;

        // ---- One Stroke ----

        float _strokeAt = -99f, _strokePatience = 1f, _guardedAt = -9f;
        float StrokeFill => R.Has(ReshapeStep.FullMeasure) ? R.FullMeasure : 1f;
        bool StraightNow => R.Has(ReshapeStep.StraightIn) && Time.time - _guardedAt <= R.StraightInSeconds;

        /// <summary>Patience: 0 to 1, how much of waiting's pay the next stroke has (ReshapeGround shows it).</summary>
        public float Patience01 => StrokeOn && R.Has(ReshapeStep.Patience) ? Mathf.InverseLerp(R.PatienceFrom, R.PatienceTo, Time.time - _strokeAt) : 0f;

        void StrokeBegun()
        {
            _strokePatience = Mathf.Lerp(1f, R.PatienceMul, Patience01);
            _strokeAt = Time.time;
        }

        // ---- Thrown Blade ----

        float _quickUntil;

        /// <summary>Restless: the standing sword cuts one body.</summary>
        void RestlessCut(Health hp, bool first)
        {
            if (hp == null || hp.IsDead) return;
            ReshapeCut(hp, R.RestlessDamage, first);
        }

        /// <summary>Quick Hands: seconds of charge the next throw already has (all of it, straight into its window).</summary>
        float ReadyThrow()
        {
            if (!ThrowsHeavies || Time.time >= _quickUntil) return 0f;
            _quickUntil = 0f;
            return HeavyOpen;
        }

        // ---- Charge ----

        float _runBank, _runBankUntil;
        /// <summary>Second Wind: the ground the last run covered, still counted by one started soon after it.</summary>
        public float RunBank => _fullRun ? R.ChargeFarNow : R.Has(ReshapeStep.SecondWind) && Time.time < _runBankUntil ? _runBank : 0f;

        void BankRun(float ran)
        {
            _runBank = Mathf.Min(ran, R.ChargeFarNow * R.SecondWindMost);
            _runBankUntil = Time.time + R.SecondWindSeconds;
        }

        /// <summary>Carry: a body struck rides the point to the end of the run.</summary>
        void CarryAlong(Health hp, Vector2 dir, float left)
        {
            if (!R.Has(ReshapeStep.Carry) || left <= 0.1f || hp.IsDead) return;
            DragToward.Push(hp, (Vector2)hp.transform.position - dir, left, left / R.ChargeSpeed);
        }

        // ---- Leap ----

        float LeapAppetite => R.Has(ReshapeStep.Appetite) ? 1f + R.AppetiteStep * Mathf.Min(_leapKills, R.AppetiteMost) : 1f;

        bool UnderLowMark(Health hp, float need)
            => R.Has(ReshapeStep.LowMark) && need <= hp.Max * R.LowMarkShare && hp.GetComponent<Bosses.Boss>() == null;

        /// <summary>Low Mark: a landing on a body under it is the end of it.</summary>
        float LowMarkBlow(Health hp, float dmg)
        {
            var armour = hp.GetComponent<EnemyArmor>();
            float need = hp.Current + (armour != null ? armour.Current : 0f);
            return UnderLowMark(hp, need) ? Mathf.Max(dmg, need * 2f) : dmg;
        }

        /// <summary>Spring Back: a landing that killed nobody throws the player off it.</summary>
        void SpringBack()
        {
            if (!R.Has(ReshapeStep.SpringBack)) return;
            var back = Facing.sqrMagnitude > 0.0001f ? -Facing.normalized : Vector2.left;
            float far = LungeReach(back, R.SpringBackFar, stopAtTarget: false);
            if (far > 0.05f) Dash(back, far / R.SpringBackSeconds, R.SpringBackSeconds);
            _lockTimer = _cooldown = R.SpringBackSeconds;
            TexelFx.Puff(ReleaseCanvas.Feet(transform), TexelFx.Stone, 6, 4f, 0.3f, TexelFx.Ground);
        }

        // ---- Whirlwind ----

        float WhirlGathered => R.Has(ReshapeStep.Gathering) ? 1f + R.GatheringStep * Mathf.Clamp(_whirlTurns - 1, 0, R.GatheringMost) : 1f;

        /// <summary>The Eye: each turn draws in whoever stands just past it.</summary>
        void WhirlDraws()
        {
            if (!R.Has(ReshapeStep.TheEye)) return;
            float reach = LeapRadius - R.LeapReach + R.WhirlReach + R.EyeReach;
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (InReach(hp, reach)) DragToward.Pull(hp, transform.position, R.EyePull);
            }
        }

        /// <summary>Fed: each body the turn struck gives a little of the meter back.</summary>
        void WhirlFed()
        {
            if (!R.Has(ReshapeStep.Fed) || _swingWhiffed || _ordered.Count == 0) return;
            ArtMeter = Mathf.Min(Tuning.CombatDepth.MeterCap, ArtMeter + Mathf.Min(R.FedMost, R.FedPerBody * _ordered.Count));
            foreach (var (hp, _, _) in _ordered)
                if (hp != null) TexelFx.Mote(hp.transform.position, (Vector2)transform.position + Vector2.up * 0.2f, TexelFx.Gold, 0.24f, null, SortingOrders.GroundFx + 2);
        }
    }
}
