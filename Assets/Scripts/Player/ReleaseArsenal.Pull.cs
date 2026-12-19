using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Pull;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// VENUS' SPELL, THE PULL (ALCHEMY.md; gathers a pack for everything after). Three strikes chained,
    /// each within <see cref="A.ChainSeconds"/>, each reaching further along the aim (a 60-degree cone) and
    /// hitting harder, dragging what it catches to a point in front of you. A third of a bar a strike; the
    /// cooldown starts when the chain ends.
    ///   Fire  FIRESTORM  rings of flame start at the cone's edge and close in on you, carrying bodies.
    ///   Water WHIRLPOOL  a whirlpool opens in front of you and pulls bodies in round it, soaking them.
    ///   Earth MAGNET     a stone drops; a crisp ring sweeps in to it and bodies slam into it and each other.
    ///   Air   TWISTER    the wind reversed: streaks rush in toward you, carrying bodies.
    /// Distillations: I reach, II damage, III the third holds what it gathers for a second.
    /// </summary>
    public partial class ReleaseArsenal
    {
        static M PullMotion(ElementType e, WeaponClass w, int link) => (e, link) switch
        {
            (ElementType.Fire, 0) => Pick(w, M.Sweep, M.DiscTetherCast, M.RecoilDraw),
            (ElementType.Fire, 1) => Pick(w, M.ReturnSweep, M.DiscTetherCast, M.RecoilDraw),
            (ElementType.Fire, _) => Pick(w, M.Wind, M.DiscOrbitCast, M.TwinDraw),
            (ElementType.Water, 0 or 1) => Pick(w, M.Wind, M.DiscTetherCast, M.RecoilDraw),
            (ElementType.Water, _) => Pick(w, M.Spin, M.DiscCarousel, M.TwinDraw),
            (ElementType.Earth, 0 or 1) => Pick(w, M.Plant, M.DiscChop, M.KneelDraw),
            (ElementType.Earth, _) => Pick(w, M.Slam, M.DiscChop, M.KneelDraw),
            (_, 0) => Pick(w, M.Sweep, M.DiscTetherCast, M.RecoilDraw),
            (_, 1) => Pick(w, M.ReturnSweep, M.DiscTetherCast, M.RecoilDraw),
            _ => Pick(w, M.Spin, M.DiscCarousel, M.RecoilDraw),
        };

        IEnumerator CastPull(int link)
        {
            PaySpell(A.Cost);
            ChainOn(link, A.ChainSeconds, A.Cooldown);
            if (link < 2) _spellReadyAt = Mathf.Max(_spellReadyAt, Time.time + 0.35f);
            var aim = SpellAim();
            _casting = true;
            try { yield return CastMotion(PullMotion(Element, Weapon, link), aim, link >= 2 ? R.MotionWindowHeavy : R.MotionWindow); }
            finally { _casting = false; }
            if (Pc == null || Pc.Health == null || Pc.Health.IsDead) yield break;
            aim = SpellAim();
            Pc.OnSpellCast(A.Cost);
            yield return PullStrike(aim, link);
        }

        IEnumerator PullStrike(Vector2 aim, int link)
        {
            if (Element == ElementType.Water && link == 0 && Syn("rw.tide-hook"))
            {
                // TIDE HOOK (a rewrite): the first strike is a hook that reels the first body in from far.
                var t = FirstAlong(aim, 8f * Area, 0.6f);
                if (t != null)
                {
                    TexelFx.Mote(Feet + Vector2.up * 0.4f, Drawn(t.transform.position), Tuning.ReleaseFx.Water, 0.15f, null, TexelFx.Air);
                    yield return new WaitForSeconds(0.15f);
                    SpellHit(t, A.Hit[0] * 1.5f, Me - (Vector2)t.transform.position, 0f);
                    if (!t.IsDead) { DragToward.Pull(t, Me + aim * A.GatherAhead, Vector2.Distance(t.transform.position, Me)); Pc.Soak(t, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability); }
                }
                yield break;
            }
            if (Element == ElementType.Air && Syn("rw.grapple"))
            {
                // GRAPPLE (a rewrite): the wind pulls YOU to the target instead of it to you.
                var t = FirstAlong(aim, A.Reach[link] * Area * 1.3f, 0.8f);
                if (t != null)
                {
                    var d = (Vector2)t.transform.position - Me;
                    float go = Mathf.Max(0f, d.magnitude - 0.9f);
                    if (go > 0.1f) { Step(d.normalized, go, 0.18f); yield return new WaitForSeconds(0.18f); }
                    if (!t.IsDead) SpellHit(t, A.Hit[link], d, 1f);
                }
                yield break;
            }
            float reach = A.Reach[link] * Area * (Lv >= 1 ? 1f + A.DistilReach : 1f);
            float units = A.Hit[link] * (Lv >= 2 ? 1f + A.DistilDamage : 1f);
            Vector2 gather = PullGather(aim, reach);
            var caught = InCone(Me, aim, reach, A.ConeDegrees * 0.5f);
            var at = Drawn(gather);

            switch (Element)
            {
                case ElementType.Fire:
                    TexelFx.Ring(Feet, TexelFx.Fire, reach, 0.4f, 0.3f, 1.6f);
                    TexelFx.Arc(Feet, TexelFx.Fire, aim, reach, TexelFx.Ground, A.ConeDegrees * 0.5f * Mathf.Deg2Rad);
                    break;
                case ElementType.Water:
                    var spots = new List<Vector2>();
                    foreach (var h in caught) spots.Add(Drawn(h.transform.position));
                    WaterWhirl.Play(at, Mathf.Max(1.2f, reach * 0.45f), spots);
                    break;
                case ElementType.Earth:
                    ArsenalFx.Slab(at, TexelFx.Stone, 1.2f, 0.35f, TexelFx.Air, 0.5f);
                    TexelFx.Ring(at, TexelFx.Stone, reach, 0.4f, 0.3f, 2f);
                    break;
                default:
                    TexelFx.Ring(Feet, Tuning.ReleaseFx.Gust, reach, 0.4f, 0.28f, 1.4f, dotted: true);
                    VortexWind.Play(at, Mathf.Max(1f, reach * 0.4f), 0.5f, -1f);
                    break;
            }
            yield return new WaitForSeconds(0.12f);

            foreach (var h in caught)
            {
                if (h == null || h.IsDead) continue;
                float dist = Vector2.Distance(h.transform.position, gather);
                SpellHit(h, units, gather - (Vector2)h.transform.position, 0f);
                if (h.IsDead) continue;
                DragToward.Pull(h, gather, dist);
                switch (Element)
                {
                    case ElementType.Fire: Pc.Burn(h, A.BurnHitUnits * Unit, A.BurnSeconds); break;
                    case ElementType.Water: Pc.Soak(h, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability); break;
                    case ElementType.Earth: Pc.Stagger(h, R.ComboStagger); break;
                }
                if (link >= 2 && Lv >= 3) StatusEffects.Get(h.gameObject).ApplySlow(A.HoldSeconds, 0.05f);
            }
            PullRunes(gather, reach, caught, link);
            // Magnet: bodies slammed together strike each other.
            if (Element == ElementType.Earth && caught.Count >= 2)
            {
                yield return new WaitForSeconds(0.2f);
                foreach (var h in caught) if (h != null && !h.IsDead) SpellHit(h, units * A.SlamShare, Vector2.up, 0f);
                TexelFx.Rubble(at, TexelFx.RubbleOf(), 0.3f, 8, 0.8f);
            }
        }

    }
}
