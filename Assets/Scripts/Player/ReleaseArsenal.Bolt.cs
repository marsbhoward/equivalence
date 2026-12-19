using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Bolt;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// MARS' SPELL, THE BOLT (ALCHEMY.md; single target, the one cast most). Up to three casts chained,
    /// each within <see cref="A.ChainSeconds"/> of the last; the third is empowered, costs half a bar, and
    /// is also the follow-up to a weapon art (a press right after one lands fires it at once). The
    /// cooldown starts when the chain ends.
    ///   Fire  FIREBALL     snaps out and bursts on impact, setting what it hits alight.
    ///   Water TIDE LANCE   two flowing ribbons that pierce a line and soak, then a slow frost orb spraying shards.
    ///   Earth BOULDER      rolled along the ground through bodies, knocking them aside; the third is bigger.
    ///   Air   WIND BLADES  fast homing crescents: two a cast, five on the third.
    /// Distillations: I damage, II range and speed, III the third splits into three.
    /// </summary>
    public partial class ReleaseArsenal
    {
        static M BoltMotion(ElementType e, WeaponClass w, int link) => (e, link >= 2) switch
        {
            (ElementType.Fire, false) => Pick(w, M.Jab, M.DiscPunch, M.SnapDraw),
            (ElementType.Fire, true) => Pick(w, M.Thrust, M.DiscFanThrow, M.HighDraw),
            (ElementType.Water, false) => Pick(w, M.Sweep, M.DiscTetherCast, M.CantedDraw),
            (ElementType.Water, true) => Pick(w, M.Thrust, M.DiscOrbitCast, M.LobDraw),
            (ElementType.Earth, false) => Pick(w, M.Plant, M.DiscChop, M.KneelDraw),
            (ElementType.Earth, true) => Pick(w, M.SunderSlam, M.DiscCleaverChop, M.KneelDraw),
            (_, false) => Pick(w, M.CrescentCut, M.DiscWindmill, M.TwinDraw),
            _ => Pick(w, M.CycloneCut, M.DiscCarousel, M.CantedDraw),
        };

        float BoltRange => A.Range * (Lv >= 2 ? 1f + A.DistilRange : 1f);
        float BoltSpeed => A.Speed * (Lv >= 2 ? 1f + A.DistilRange : 1f);

        IEnumerator CastBolt(int link)
        {
            bool third = link >= 2;
            PaySpell(third ? A.ThirdCost : A.Cost);
            ChainOn(link, A.ChainSeconds, A.Cooldown);
            // The gap between casts while the chain runs; a chain's third leaves the cooldown in charge.
            if (!third) _spellReadyAt = Mathf.Max(_spellReadyAt, Time.time + A.Between);
            _artLandedAt = float.NegativeInfinity;   // the follow-up is used
            var aim = SpellAim();
            _casting = true;
            try { yield return CastMotion(BoltMotion(Element, Weapon, link), aim, third ? R.MotionWindowHeavy : R.MotionWindowQuick); }
            finally { _casting = false; }
            if (Pc == null || Pc.Health == null || Pc.Health.IsDead) yield break;
            aim = SpellAim();
            float units = (third ? A.ThirdHit : A.Hit) * (Lv >= 1 ? 1f + A.DistilDamage : 1f);
            if (third && Lv >= 3)
            {
                for (int k = -1; k <= 1; k++) StartCoroutine(BoltFly(Rotate(aim, k * 20f), units, true));
            }
            else StartCoroutine(BoltFly(aim, units, third));
            Pc.OnSpellCast(third ? A.ThirdCost : A.Cost);
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>The first body along the line within reach, or null.</summary>
        Health FirstAlong(Vector2 dir, float reach, float half)
        {
            Health best = null;
            float bd = float.MaxValue;
            foreach (var h in InLine(Me, Me + dir * reach, half))
            {
                float d = Vector2.Dot((Vector2)h.transform.position - Me, dir);
                if (d > 0f && d < bd) { bd = d; best = h; }
            }
            return best;
        }

        IEnumerator BoltFly(Vector2 aim, float units, bool third)
        {
            float reach = BoltRange;
            var from = Me + Vector2.up * 0.35f;
            if (Element == ElementType.Fire && Syn("rw.ember-fan"))
            {
                // EMBER FAN (a rewrite): a short, wide spray of flame instead of the fireball.
                float len = 3.5f * Area;
                ArsenalFx.Fan(Feet, TexelFx.Fire, aim, len, 0.7f, 0.35f);
                yield return new WaitForSeconds(0.06f);
                foreach (var h in InCone(Me, aim, len, 40f))
                {
                    SpellHit(h, units, aim, 0.8f);
                    if (!h.IsDead) Pc.Burn(h, A.BurnHitUnits * Unit, A.BurnSeconds);
                    BoltRunes(h, units, third, h.transform.position);
                }
                yield break;
            }
            switch (Element)
            {
                case ElementType.Fire:
                {
                    var t = FirstAlong(aim, reach, 0.5f);
                    Vector2 to = t != null ? (Vector2)t.transform.position : Me + aim * reach;
                    float life = Mathf.Max(0.05f, Vector2.Distance(Me, to) / BoltSpeed);
                    TexelFx.Mote(from, Drawn(to) + Vector2.up * 0.35f, TexelFx.Fire, life, null, TexelFx.Air);
                    yield return new WaitForSeconds(life);
                    float r = A.FireBurst * Area * (third ? 1.4f : 1f);
                    foreach (var h in Bodies(to, r))
                    {
                        bool main = h == t;
                        SpellHit(h, units * (main ? 1f : 0.5f), (Vector2)h.transform.position - to, 1f);
                        if (!h.IsDead) Pc.Burn(h, A.BurnHitUnits * Unit * (main ? 1f : 0.5f), A.BurnSeconds);
                        if (main) BoltRunes(h, units, third, to);
                    }
                    // Pierce: it passes on through the next bodies on the line.
                    if (t != null && BoltPierce > 1)
                    {
                        int more = BoltPierce - 1;
                        foreach (var h in InLine(to, Me + aim * reach, 0.5f))
                        {
                            if (h == t || more <= 0 || Vector2.Dot((Vector2)h.transform.position - to, aim) <= 0f) continue;
                            SpellHit(h, units, aim, 1f);
                            BoltRunes(h, units, third, h.transform.position);
                            more--;
                        }
                    }
                    TexelFx.FlameRing(Drawn(to), TexelFx.Fire, r);
                    TexelFx.Puff(Drawn(to), TexelFx.Fire, 10, 6f, 0.4f);
                    break;
                }
                case ElementType.Water when !third:
                {
                    // The ribbon: everything on the line, at once, and a soak.
                    ArsenalFx.Line(ArsenalFx.Band.Wave, Feet, aim, reach, A.RibbonHalfWidth * Area, Tuning.ReleaseFx.Water, 0.12f, 0.35f);
                    yield return new WaitForSeconds(0.08f);
                    foreach (var h in InLine(Me, Me + aim * reach, A.RibbonHalfWidth * Area))
                    {
                        SpellHit(h, units, aim, 0.8f);
                        if (!h.IsDead) Pc.Soak(h, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability);
                        BoltRunes(h, units, false, h.transform.position);
                    }
                    break;
                }
                case ElementType.Water:
                {
                    // The frost orb: slow along the aim; each body it reaches takes the cast, the shards a share.
                    var hit = new HashSet<Health>();
                    Vector2 at = Me;
                    float gone = 0f, step = A.OrbSpeed * Time.fixedDeltaTime * 2f;
                    while (gone < reach)
                    {
                        at += aim * step;
                        gone += step;
                        TexelFx.Glint(Drawn(at) + Vector2.up * 0.35f, Tuning.ReleaseFx.Water, 4, 0.08f);
                        foreach (var h in Bodies(at, 0.6f * Area))
                        {
                            if (!hit.Add(h)) continue;
                            SpellHit(h, units, aim, 1f);
                            if (!h.IsDead) Pc.Soak(h, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability);
                            BoltRunes(h, units, true, h.transform.position);
                            foreach (var n in Bodies(h.transform.position, A.ShardRadius * Area))
                                if (!hit.Contains(n)) SpellHit(n, units * A.ShardShare, (Vector2)n.transform.position - (Vector2)h.transform.position, 0.6f);
                            TexelFx.Spray(Drawn(h.transform.position), Tuning.ReleaseFx.Water, A.ShardRadius * Area);
                        }
                        yield return new WaitForSeconds(Time.fixedDeltaTime * 2f);
                    }
                    break;
                }
                case ElementType.Earth:
                {
                    // Rolled along the floor, through bodies: each is knocked aside and staggered once.
                    float half = (third ? A.BigBoulderHalfWidth : A.BoulderHalfWidth) * Area;
                    float life = reach / A.RollSpeed;
                    var side = new Vector2(-aim.y, aim.x);
                    TexelFx.Mote(Feet + Vector2.up * half * 0.6f, Feet + aim * reach + Vector2.up * half * 0.6f, TexelFx.Stone, life, null, TexelFx.Air);
                    ArsenalFx.Line(ArsenalFx.Band.Crack, Feet, aim, reach, half * 0.6f, TexelFx.Stone, life, life + 0.4f);
                    var hit = new HashSet<Health>();
                    float t0 = Time.time;
                    while (Time.time - t0 < life)
                    {
                        float along = (Time.time - t0) * A.RollSpeed;
                        var at = Me + aim * along;
                        foreach (var h in Bodies(at, half + 0.3f))
                        {
                            if (!hit.Add(h)) continue;
                            float s = Vector2.Dot((Vector2)h.transform.position - at, side) >= 0f ? 1f : -1f;
                            SpellHit(h, units, side * s + aim * 0.5f, A.BoulderKnock);
                            if (!h.IsDead) Pc.Stagger(h, A.Stagger);
                            BoltRunes(h, units, third, h.transform.position);
                        }
                        yield return null;
                    }
                    TexelFx.Rubble(Feet + aim * reach, TexelFx.RubbleOf(), 0.3f, third ? 10 : 6, half * 2f);
                    break;
                }
                default:
                {
                    // Homing crescents, each to the nearest bodies in reach (back to the first when there are fewer).
                    int n = third ? A.ThirdBlades : A.Blades;
                    var targets = new List<Health>();
                    var skip = new List<Health>();
                    for (int k = 0; k < n; k++)
                    {
                        var t = Nearest(Me + aim * 1.5f, reach, skip);
                        if (t == null) break;
                        targets.Add(t);
                        skip.Add(t);
                    }
                    for (int k = 0; k < n; k++)
                    {
                        var t = targets.Count > 0 ? targets[k % targets.Count] : null;
                        Vector2 to = t != null ? (Vector2)t.transform.position : Me + Rotate(aim, (k - (n - 1) * 0.5f) * 12f) * reach;
                        float life = Mathf.Max(0.05f, Vector2.Distance(Me, to) / (BoltSpeed * 1.4f));
                        var target = t;
                        TexelFx.Mote(from + Rotate(aim, 90f) * (k - (n - 1) * 0.5f) * 0.15f, Drawn(to) + Vector2.up * 0.35f,
                                     Tuning.ReleaseFx.Gust, life, () =>
                                     {
                                         if (target != null && !target.IsDead) { SpellHit(target, units * A.BladeShare / n, aim, 1.2f); BoltRunes(target, units * A.BladeShare / n, third, target.transform.position); }
                                     }, TexelFx.Air);
                        yield return new WaitForSeconds(0.04f);
                    }
                    break;
                }
            }
        }
    }
}
