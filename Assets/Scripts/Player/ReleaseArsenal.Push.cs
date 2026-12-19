using System.Collections;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Push;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// THE MOON'S SPELL, THE PUSH (ALCHEMY.md; makes space, throws bodies into pits). Held to charge over
    /// <see cref="A.ChargeSeconds"/>, let go to release; held past full it fires itself; a quick tap gives
    /// the smallest ring. The ring's radius, throw and damage grow with the charge. You move at half speed
    /// while charging (Air's isn't slowed).
    ///   Fire  HEATWAVE     up to three impact waves (one a third of the charge); the closer a body stands,
    ///                      the more waves it rides.
    ///   Water GEYSER RING  columns burst up in a ring, soak what they catch and drop bodies outward.
    ///   Earth QUAKE        a root and a stamp: the ground heaves out in a ring and staggers; standing still,
    ///                      the charge fills faster.
    ///   Air   BLOWBACK     the widest throw; charging doesn't slow you.
    /// Distillations: I charges faster, II a bigger radius and throw, III the ring breaks enemy shots.
    /// </summary>
    public partial class ReleaseArsenal
    {
        float _lastCharge = 1f;

        static M PushMotion(ElementType e, WeaponClass w) => e switch
        {
            ElementType.Fire => Pick(w, M.Slam, M.DiscScatterBurst, M.SnapDraw),
            ElementType.Water => Pick(w, M.Rise, M.DiscGyreLift, M.TwinDraw),
            ElementType.Earth => Pick(w, M.SunderSlam, M.DiscChop, M.KneelDraw),
            _ => Pick(w, M.Spin, M.DiscCarousel, M.CantedDraw),
        };

        /// <summary>The button for a charge: a press starts it, letting go fires it.</summary>
        void ReadCharge(ElementalResource r)
        {
            if (!_charging)
            {
                if (Controls.ReleaseTapped) Cast(r);
                return;
            }
            if (!Controls.ReleaseHeld) FireCharge();
        }

        void BeginCharge()
        {
            PaySpell(A.Cost);
            Cooldown(99f);   // held until the ring goes
            _charging = true;
            _charge01 = 0f;
            TexelFx.Ring(Feet, Ramp, 1.4f, 0.4f, 0.4f, 1.2f, dotted: true);
        }

        void TickCharge()
        {
            float rate = 1f / A.ChargeSeconds * (Lv >= 1 ? 1f + A.DistilCharge : 1f);
            if (Element == ElementType.Earth && Pc != null && !Pc.IsMoving) rate *= 1f + A.StillChargeBonus;
            float before = _charge01;
            _charge01 = Mathf.Min(1f, _charge01 + rate * Time.deltaTime);
            // The charge gathers in the element round the feet; each third marked.
            if (Mathf.FloorToInt(before * 3f) != Mathf.FloorToInt(_charge01 * 3f))
                TexelFx.Ring(Feet, Ramp, 0.3f + _charge01, 0.2f, 0.25f, 1.2f);
            if (_charge01 >= 1f) FireCharge();
        }

        void FireCharge()
        {
            if (!_charging) return;
            _charging = false;
            _lastCharge = _charge01;
            StartCoroutine(PushRelease(_charge01));
        }

        IEnumerator PushRelease(float charge)
        {
            _casting = true;
            try { yield return CastMotion(PushMotion(Element, Weapon), Pc.Facing, R.MotionWindowHeavy); }
            finally { _casting = false; }
            if (Pc == null || Pc.Health == null || Pc.Health.IsDead) { Cooldown(A.Cooldown); yield break; }
            Cooldown(A.Cooldown);
            Pc.OnSpellCast(A.Cost);
            RepelOnRelease();
            yield return PushRing(charge);
        }

        IEnumerator PushRing(float charge)
        {
            if (Pc == null) yield break;
            float grow = Lv >= 2 ? 1f + A.DistilRadius : 1f;
            float r = Mathf.Lerp(A.RadiusMin, A.RadiusMax, charge) * Area * grow;
            float thrown = Mathf.Lerp(A.ThrowMin, A.ThrowMax, charge) * grow * (Element == ElementType.Air ? A.AirThrowScale : 1f);
            float units = Mathf.Lerp(A.HitMin, A.HitMax, charge);
            Vector2 c = Me;
            var at = Feet;
            if (Lv >= 3) BreakShots(c, r);
            PushRunes(c, r, charge, Bodies(c, r));

            switch (Element)
            {
                case ElementType.Fire:
                {
                    int waves = Mathf.Clamp(Mathf.CeilToInt(charge * A.Waves - 0.001f), 1, A.Waves);
                    for (int k = 1; k <= waves; k++)
                    {
                        float rk = r * (0.5f + 0.5f * k / waves);
                        TexelFx.FlameRing(at, TexelFx.Fire, rk);
                        TexelFx.Ring(at, TexelFx.Fire, rk * 0.3f, rk, 0.3f, 1.6f);
                        foreach (var h in Bodies(c, rk))
                        {
                            SpellHit(h, units / waves, (Vector2)h.transform.position - c, 1f);
                            if (!h.IsDead) { DragToward.Push(h, c, thrown / waves); Pc.Burn(h, R.ComboBurnHitUnits * Unit / waves, R.ComboBurnSeconds); }
                        }
                        if (k < waves) yield return new WaitForSeconds(A.WaveGap);
                    }
                    break;
                }
                case ElementType.Water:
                {
                    int n = 10;
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * Mathf.PI * 2f / n;
                        var p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.85f;
                        ArsenalFx.Pillar(p, Tuning.ReleaseFx.Water, 1.6f, 0.22f, TexelFx.Air, 0.45f);
                    }
                    TexelFx.Ring(at, Tuning.ReleaseFx.Water, 0.3f, r, 0.35f, 1.6f);
                    foreach (var h in Bodies(c, r))
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - c, 1f);
                        if (!h.IsDead) { DragToward.Push(h, c, thrown); Pc.Soak(h, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability); }
                    }
                    break;
                }
                case ElementType.Earth:
                {
                    TexelFx.Shock(at, TexelFx.Stone, TexelFx.RubbleOf(), r, 0.45f);
                    FaultSigil.Play(at, r);
                    FightMarks.Crack(c, r * 0.4f);
                    foreach (var h in Bodies(c, r))
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - c, 1f);
                        if (!h.IsDead) { DragToward.Push(h, c, thrown); Pc.Stagger(h, A.Stagger); }
                    }
                    break;
                }
                default:
                {
                    TexelFx.Ring(at, Tuning.ReleaseFx.Gust, 0.3f, r, 0.35f, 1.8f);
                    TexelFx.Dust(at, Tuning.ReleaseFx.Gust, r);
                    foreach (var h in Bodies(c, r))
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - c, 1.5f);
                        if (!h.IsDead) DragToward.Push(h, c, thrown);
                    }
                    break;
                }
            }
        }

        /// <summary>The third distillation: every hostile shot within the ring is broken.</summary>
        static void BreakShots(Vector2 c, float r)
        {
            var live = EnemyProjectile.Live;
            if (live == null) return;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                if (p == null || !p.Hostile) continue;
                if ((p.Position - c).sqrMagnitude <= r * r) { TexelFx.Star(p.Position, TexelFx.Stone, 3, 0.12f); p.Cut(); }
            }
        }
    }
}
