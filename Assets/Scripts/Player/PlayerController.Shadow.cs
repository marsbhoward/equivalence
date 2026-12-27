using System.Collections;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;

namespace Convergence.Player
{
    /// <summary>
    /// ECHO UNDER THE COMBAT DEPTH PROTOTYPE (COMBAT-DEPTH.md, "Echo under the new rules"; built 2026-12-22): firing
    /// it calls the shadow out to fight a chain of its own while the player is free - Echo's light combo; with half a
    /// charge over, the heavy combo; on a full meter, the light combo and the heavy after it. Nothing repeats the
    /// player's swings any more (ActiveEchoFraction is 0 while the prototype is on).
    ///
    /// A COPY OF A HIT NEVER FEEDS WHAT PAYS FOR IT (the user's rule): every blow goes through
    /// <see cref="ShadowBlow"/> - no art meter, no mix, no perfect heavy, no perfect streak - and each is priced as the
    /// player's own light or heavy, so the three chains come out at a Light, a Medium and a Heavy art's worth.
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>Charge spent past Echo's price (FireDepthArt): what the shadow does is read off it.</summary>
        float _echoOver;

        /// <summary>A blow of the shadow's is resolving: it proves nothing about the player's own art or its streak.</summary>
        [System.NonSerialized] bool _shadowStriking;

        /// <summary>Echo's art is the one about to go, under the prototype.</summary>
        bool CallsShadow(bool isFinisher)
            => DepthActive && isFinisher && ActiveMoveset != null && ActiveMoveset.Id == ShadowSignatureId;

        /// <summary>The art itself: the turn that throws the shadow off, no hit of its own, the feet free.</summary>
        void CallShadow(AttackStep step, float swingWindow, bool alt)
        {
            _visual?.PlayAttack(step.Motion, swingWindow);
            Rig?.SetSwingHop(0f);
            Rig?.PlayAttack(step.Motion, swingWindow, alt);
            _lockTimer = Mods.RootedWhileSwinging ? AttackMotions.SwingSeconds(swingWindow) : 0f;
            _settleIsFree = !Mods.RootedWhileSwinging;
            SettleStrike();   // no bar: closes the art's own state
            if (Echoes != null) StartCoroutine(ShadowChain(ActiveMoveset, _echoOver, _swingWhiffed));
            _echoOver = 0f;
        }

        static AttackStep _shadowDrive, _shadowCrash;
        // Medium: a heavy flinches an unarmoured body and is refused by armour, as the player's own is.
        static AttackStep ShadowDrive => _shadowDrive ??= ShadowCopy(DriveStep, FinisherWeight.Medium);
        static AttackStep ShadowCrash => _shadowCrash ??= ShadowCopy(CrashStep, FinisherWeight.Medium);

        static AttackStep ShadowCopy(AttackStep from, FinisherWeight weight)
        {
            var s = from.Clone();
            s.Weight = weight;
            s.SuppressHitstop = true;   // the player is fighting on: another body's blow never freezes them
            return s;
        }

        IEnumerator ShadowChain(Moveset ms, float over, bool whiffed)
        {
            var figure = Echoes.Call();
            // Aim's answer: the way it faces and where it stands for this beat.
            Vector2 dir = Vector2.right, stand;
            Vector2 at = (Vector2)transform.position + ShadowSide() * D.ShadowBeside;
            stand = at;
            Health target = Targeting != null ? Targeting.Target : null;
            bool full = over >= D.ShadowFullOver - 0.001f, heavies = !full && over >= D.ShadowHeavyOver - 0.001f;

            if (!heavies)
                for (int i = 0; i < 3; i++)
                {
                    if (Health == null || Health.IsDead) yield break;
                    var basics = ms.Basics;
                    var own = basics[Mathf.Min(i == 1 ? 1 : 0, basics.Length - 1)];
                    var s = ShadowCopy(own, FinisherWeight.Light);
                    if (i == 2) s.DamageMultiplier *= D.EnderDamage;
                    float window = IntervalFor(own) * (i == 2 ? D.EnderSwingMul : 1f);
                    yield return Blow(s, window, own.AltVariant ^ (i == 1));
                }
            else
            {
                yield return Ready(AttackMotion.HeavyDrive, D.ShadowReady);
                yield return Blow(ShadowDrive, IntervalFor(ShadowDrive), false);
            }
            if ((heavies || full) && Health != null && !Health.IsDead)
            {
                Aim();
                figure.Fight(at, dir, AttackMotion.HeavySpinRise, D.SpinSwing, false, Tuning.Shadow.EchoFadeSeconds);
                yield return Glide(D.SpinSeconds);
                yield return Blow(ShadowCrash, IntervalFor(ShadowCrash), false);
            }

            // Where it stands for the next beat: a step toward its target - the player's when it was called, then the
            // nearest - never further than ShadowStep a beat.
            void Aim()
            {
                if (target == null || target.IsDead) target = NearestTo(at, D.ShadowReach);
                dir = Facing.sqrMagnitude > 1e-4f ? Facing.normalized : Vector2.right;
                stand = at;
                if (target == null) return;
                var d = (Vector2)target.transform.position - at;
                if (d.sqrMagnitude > 1e-4f) dir = d.normalized;
                stand = Vector2.MoveTowards(at, (Vector2)target.transform.position - dir * D.ShadowStandOff, D.ShadowStep);
            }

            // It slides there in the first part of the beat, then stands.
            IEnumerator Glide(float seconds)
            {
                Vector2 from = at, to = stand;
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    at = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, Mathf.Min(seconds, D.ShadowStepSeconds))));
                    if (figure != null) figure.transform.position = at;
                    yield return null;
                }
                at = to;
                if (figure != null) figure.transform.position = at;
            }

            IEnumerator Ready(AttackMotion motion, float seconds)
            {
                Aim();
                figure.Ready(at, dir, motion, seconds, Tuning.Shadow.EchoFadeSeconds);
                yield return Glide(seconds);
            }

            IEnumerator Blow(AttackStep s, float window, bool alt)
            {
                Aim();
                var facing = dir;
                figure.Fight(at, facing, s.Motion, window, alt, Tuning.Shadow.EchoFadeSeconds);
                float strike = Rig != null ? Rig.StrikeDrawnSeconds(s.Motion, window) : 0f;
                yield return Glide(strike);
                if (Health == null || Health.IsDead) yield break;
                TexelFx.Arc(at, ShadowRamp, facing, D.ShadowArc, ReleaseCanvas.UnderBody(figure.transform));
                ShadowBlow(s, at, facing, whiffed);
                float rest = AttackMotions.SwingSeconds(window) - strike;
                if (rest > 0f) yield return new WaitForSeconds(rest);
            }
        }

        /// <summary>Which side of the player it steps out on: the one nearer the camera, so it fights in front of the
        /// body it is on and not behind it.</summary>
        Vector2 ShadowSide()
        {
            var f = Facing.sqrMagnitude > 1e-4f ? Facing.normalized : Vector2.right;
            var side = new Vector2(-f.y, f.x);
            return side.y > 0f ? -side : side;
        }

        static Health NearestTo(Vector2 from, float reach)
        {
            Enemies.EnemyRegistry.Prune();
            Health best = null;
            float bd = reach;
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                var hp = e != null ? e.GetComponent<Health>() : null;
                if (hp == null || hp.IsDead) continue;
                float d = Vector2.Distance(e.transform.position, from);
                if (d < bd) { bd = d; best = hp; }
            }
            return best;
        }

        /// <summary>One blow of the shadow's: a weapon art's hit from where it stands, at a plain 1x - whatever the
        /// player is timing, missing or overcharging meanwhile is the player's.</summary>
        void ShadowBlow(AttackStep s, Vector2 at, Vector2 facing, bool whiffed)
        {
            float strike = _strikeMul, over = _artOverMul;
            bool whiff = _swingWhiffed;
            _strikeMul = 1f;
            _artOverMul = 1f;
            _swingWhiffed = whiffed;
            _shadowStriking = true;
            try { ResolveEcho(s, at, facing, 1f); }
            finally
            {
                _strikeMul = strike;
                _artOverMul = over;
                _swingWhiffed = whiff;
                _shadowStriking = false;
            }
        }
    }
}
