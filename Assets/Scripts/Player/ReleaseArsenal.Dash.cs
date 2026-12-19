using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Dash;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// MERCURY'S SPELL, THE DASH (ALCHEMY.md; repositioning - a dash, not a leap, "for future damage
    /// possibilities"). Where the stick points, else away from the nearest enemy; through bodies, each
    /// passed taking <see cref="A.Hit"/> hit units. No parry, ever (a property of the dash).
    ///   Fire  FLAME DASH       a pounce with a flame trail and heat round you; bodies passed catch.
    ///   Water RIMEGLIDE        a glide on frost that carries past the end; bodies passed are slowed.
    ///   Earth SHOULDER CHARGE  shorter and heavier: the first body met is slammed back with a stagger.
    ///   Air   ZEPHYR           longer, with a crackling streak along the path.
    /// Distillations: I distance, II a second dash within a second at no cost, III immune during the dash.
    /// </summary>
    public partial class ReleaseArsenal
    {
        float _secondDashUntil;

        static M DashMotion(ElementType e, WeaponClass w) => e switch
        {
            ElementType.Fire => Pick(w, M.Lunge, M.DiscCharge, M.BowRecoilHop),
            ElementType.Water => Pick(w, M.UndertowThrust, M.DiscSkip, M.BowKneelRoll),
            ElementType.Earth => Pick(w, M.Lunge, M.DiscCharge, M.BowRecoilHop),
            _ => Pick(w, M.Lunge, M.DiscCrowHop, M.BowRecoilHop),
        };

        /// <summary>Where the dash goes: the stick, else away from the nearest enemy; a bow never closes in.</summary>
        Vector2 DashDir()
        {
            bool held = (Controls.Aim.HasValue && Controls.Aim.Value.sqrMagnitude > 0.01f) || Controls.Move.sqrMagnitude > 0.01f;
            if (!held)
            {
                var near = Nearest(Me, 8f);
                if (near != null)
                {
                    var away = Me - (Vector2)near.transform.position;
                    if (away.sqrMagnitude > 1e-4f) return away.normalized;
                }
            }
            return MoveDir();
        }

        IEnumerator CastDash()
        {
            // The second distillation: a second dash within the window costs nothing.
            bool free = FreeDash;
            if (!free) PaySpell(A.Cost);
            _secondDashUntil = !free && Lv >= 2 ? Time.time + A.SecondWindow : 0f;
            // Held until the dash ends; then the cooldown (or, at level II, the window for the free one).
            Cooldown(99f);

            var dir = DashDir();
            float dist = (Element == ElementType.Air ? A.AirDistance : A.Distance)
                         * (Element == ElementType.Earth ? A.EarthDistanceScale : 1f)
                         * (Lv >= 1 ? 1f + A.DistilDistance : 1f);
            float seconds = A.Seconds * dist / A.Distance;
            Vector2 start = Me, side = new(-dir.y, dir.x);
            var passed = new List<Health>();
            Health first = null;

            _casting = true;
            bool immune = Lv >= 3 && Pc.Health != null && !Pc.Health.Immune;
            if (immune) Pc.Health.Immune = true;
            try
            {
                Pc.PlayReleaseMotion(DashMotion(Element, Weapon), R.MotionWindowQuick, Bow ? MoveFace(dir) : dir);
                Step(dir, dist, seconds);
                for (float t = 0f; t <= seconds; t += Time.deltaTime)
                {
                    foreach (var h in Bodies(Me, A.PassHalfWidth))
                    {
                        if (passed.Contains(h)) continue;
                        passed.Add(h);
                        first ??= h;
                    }
                    switch (Element)
                    {
                        case ElementType.Fire: TexelFx.Puff(Feet, TexelFx.Fire, 4, 4f, 0.4f, TexelFx.Ground); break;
                        case ElementType.Earth: TexelFx.Puff(Feet, TexelFx.Stone, 3, 3f, 0.3f, TexelFx.Ground); break;
                    }
                    yield return null;
                }
                // Rimeglide carries on past the end, slowing.
                if (Element == ElementType.Water) { Step(dir, 0.8f, 0.14f); yield return new WaitForSeconds(0.14f); }
            }
            finally
            {
                _casting = false;
                if (immune && Pc != null && Pc.Health != null) Pc.Health.Immune = false;
            }
            if (Pc == null) yield break;

            Vector2 end = Me;
            float len = Vector2.Distance(start, end);
            switch (Element)
            {
                case ElementType.Fire:
                    TexelFx.FlameRing(Feet, TexelFx.Fire, 0.9f);
                    foreach (var h in passed)
                    {
                        SpellHit(h, A.Hit, dir, 0.5f);
                        if (!h.IsDead) Pc.Burn(h, A.BurnHitUnits * Unit, A.BurnSeconds);
                    }
                    break;
                case ElementType.Water:
                    ArsenalFx.Line(ArsenalFx.Band.Wet, Drawn(start), dir, len, 0.4f, Tuning.ReleaseFx.Water, 0f, 1.5f);
                    foreach (var h in passed)
                    {
                        SpellHit(h, A.Hit, dir, 0.4f);
                        if (!h.IsDead) StatusEffects.Get(h.gameObject).ApplySlow(A.RimeSeconds, A.RimeSlow);
                    }
                    break;
                case ElementType.Earth:
                    foreach (var h in passed)
                    {
                        bool slam = h == first;
                        SpellHit(h, A.Hit * (slam ? 1.5f : 1f), slam ? dir : side * Mathf.Sign(Vector2.Dot((Vector2)h.transform.position - end, side) + 1e-4f), slam ? A.SlamKnock : 1f);
                        if (!h.IsDead) Pc.Stagger(h, slam ? A.SlamStagger : R.ComboStagger);
                    }
                    if (first != null) TexelFx.Rubble(Drawn(first.transform.position), TexelFx.RubbleOf(), 0.3f, 8, 0.8f);
                    break;
                default:
                    ArsenalFx.Line(ArsenalFx.Band.Cord, Drawn(start), dir, len, 0.12f, Tuning.ReleaseFx.Gust, 0f, 0.4f);
                    foreach (var h in passed) SpellHit(h, A.Hit, dir, 1f);
                    break;
            }
            DashRunes(start, end, dir, passed);
            Pc.OnSpellCast(free ? 0f : A.Cost);
            // Triple (a rune): two more dashes chain free, each within a second of the last.
            if (Rune("qs.triple") && _tripleLeft > 0) { _tripleUntil = Time.time + A.SecondWindow; _secondDashUntil = Mathf.Max(_secondDashUntil, _tripleUntil); }
            if (_secondDashUntil > Time.time) { Cooldown(0f); StartCoroutine(DashWindow(_secondDashUntil)); }
            else { _tripleLeft = 0; Cooldown(A.Cooldown); }
        }

        /// <summary>A second dash is free now (the second distillation's window).</summary>
        bool FreeDash => (Lv >= 2 || (_tripleLeft > 0 && Time.time <= _tripleUntil)) && Time.time <= _secondDashUntil;
        float _tripleUntil;

        /// <summary>The free second dash's window running out unused starts the cooldown.</summary>
        IEnumerator DashWindow(float until)
        {
            while (Time.time < until) yield return null;
            if (Mathf.Approximately(_secondDashUntil, until)) { _secondDashUntil = 0f; _tripleLeft = 0; Cooldown(A.Cooldown - A.SecondWindow); }
        }
    }
}
