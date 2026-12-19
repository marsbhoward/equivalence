using System.Collections;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Meteor;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// THE SUN'S SPELL, THE METEOR (ALCHEMY.md; the crowd spell, every run's first). Aimed at the lock, else
    /// ahead; a floor tell, then the impact <see cref="A.Delay"/> later on everything within the radius. The
    /// element changes the fall and what it leaves (the animation sheet, approved 2026-12-16):
    ///   Fire  METEOR    molten rock falls trailing fire, a white flash; the crater burns.
    ///   Water DELUGE    a pool wells up, a column shoots up out of it and slams down; the pool soaks.
    ///   Earth MONOLITH  a pillar slams down, staggers all round it and stands as cover.
    ///   Air   DOWNBURST streaks rush in, a column of wind slams down; a funnel stays, drawing bodies.
    /// Distillations: I a wider radius, II more damage, III a second impact a second later.
    /// </summary>
    public partial class ReleaseArsenal
    {
        Vector2 _lastSpot;

        /// <summary>The cast's body motion (the animation sheet's picks; RIG.md element styles).</summary>
        static M MeteorMotion(ElementType e, WeaponClass w) => e switch
        {
            ElementType.Fire => Pick(w, M.Rise, M.DiscGyreLift, M.HighDraw),
            ElementType.Water => Pick(w, M.UndertowDraw, M.DiscGyreLift, M.LobDraw),
            ElementType.Earth => Pick(w, M.SunderSlam, M.DiscChop, M.KneelDraw),
            _ => Pick(w, M.CrescentRise, M.DiscPirouette, M.HighDraw),
        };

        IEnumerator CastMeteor()
        {
            // The press commits: the meter and the toll are paid now, before the swing - a meter that
            // drains (Fire's heat) must not slip under the cost mid-motion and drop a cast already begun.
            var spot = MeteorSpot();
            // Concentrate: a cast from a full meter reaches further (read before the spend empties it).
            float reach = Pc.Effects != null ? Mathf.Max(1f, Pc.Effects.ReleaseRadiusMul(_r.Fill01)) : 1f;
            PaySpell(A.Cost);
            Cooldown(A.Cooldown);
            _lastSpot = spot;
            _casting = true;
            try { yield return CastMotion(MeteorMotion(Element, Weapon), spot - Me, R.MotionWindowHeavy); }
            finally { _casting = false; }
            if (Pc == null || Pc.Health == null || Pc.Health.IsDead) yield break;
            StartCoroutine(MeteorFall(spot, reach, 1f));
            Pc.OnSpellCast(A.Cost);
        }

        /// <summary>Twin Spark, Wellspring: the Meteor once more on the same spot, at the repeat's strength
        /// (already inside the release scale), spending nothing.</summary>
        void RepeatMeteor() => StartCoroutine(MeteorFall(_lastSpot, 1f, 1f));

        float MeteorRadius(float reach)
            => A.Radius * Area * reach * (Lv >= 1 ? 1f + A.DistilRadius : 1f);

        IEnumerator MeteorFall(Vector2 spot, float reach, float share)
        {
            float r = MeteorRadius(reach);
            var at = Drawn(spot);
            var ramp = Ramp;
            var e = Element;

            // The tell: the floor marked at the full radius, closing in on the spot as the fall comes.
            TexelFx.FaintRing(at, ramp, r, r, A.Delay);
            TexelFx.Ring(at, ramp, r, 0.25f, A.Delay, 1.2f, dotted: true);
            switch (e)
            {
                case ElementType.Fire:
                    // The rock from the sky, trailing fire.
                    TexelFx.Mote(at + Vector2.up * 7f + Vector2.right * 1.5f, at, TexelFx.Fire, A.Delay, null, TexelFx.Air);
                    break;
                case ElementType.Water:
                    // The pool wells up first; the column rises out of it at the impact.
                    WaterPool(spot, r, A.Delay + A.PoolSeconds);
                    TexelFx.Splash(at, ramp, 0.6f);
                    break;
                case ElementType.Earth:
                    TexelFx.Puff(at, TexelFx.Stone, 8, r * 3f, A.Delay, TexelFx.Ground);
                    break;
                default:
                    // Streaks rush in to the spot.
                    TexelFx.Ring(at, ramp, r * 1.7f, 0.2f, A.Delay, 1.6f, dotted: true);
                    break;
            }
            yield return new WaitForSeconds(A.Delay);
            MeteorImpact(spot, r, share);

            if (Lv >= 3)
            {
                yield return new WaitForSeconds(A.SecondDelay);
                TexelFx.Ring(at, ramp, r * 0.6f, 0.2f, 0.25f, 1.2f, dotted: true);
                MeteorImpact(spot, r, share * A.SecondShare);
            }
        }

        void MeteorImpact(Vector2 spot, float r, float share)
        {
            if (Pc == null) return;
            var at = Drawn(spot);
            float units = A.Hit * share * (Lv >= 2 ? 1f + A.DistilDamage : 1f) * MeteorImpactScale;
            var caught = Bodies(spot, r);
            var leaves = MeteorLeaves(spot);
            Convergence.Art.Lighting.Glow.Flash(spot, r * 1.4f, ElementInfo.Tint(Element), Tuning.Lighting.ReleaseSeconds);
            CameraKick.Kick(Vector2.down, 0.08f);

            if (Element == ElementType.Fire && Syn("rw.comet-shower") && share >= 1f)
            {
                // COMET SHOWER (a rewrite): five smaller impacts round the spot over a second.
                StartCoroutine(CometShower(spot, r, units));
                MeteorRunes(spot, r, caught, units);
                return;
            }
            if (Element == ElementType.Water && Syn("rw.tidal-wave") && share >= 1f)
            {
                // TIDAL WAVE (a rewrite): a wave rolls across the spot along your facing instead of the column.
                var dir = (spot - Me).sqrMagnitude > 0.01f ? (spot - Me).normalized : Pc.Facing;
                var from = spot - dir * r;
                ArsenalFx.Line(ArsenalFx.Band.Wave, Drawn(from), dir, r * 2f, r * 0.5f, Tuning.ReleaseFx.Water, 0.3f, 0.6f);
                foreach (var h in InLine(from, spot + dir * r, r * 0.5f))
                {
                    SpellHit(h, units, dir, A.PushOut);
                    if (!h.IsDead) { Pc.Soak(h, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability); DragToward.Push(h, (Vector2)h.transform.position - dir, A.PushOut); }
                }
                MeteorRunes(spot, r, caught, units);
                return;
            }
            switch (Element)
            {
                case ElementType.Fire:
                    foreach (var h in caught)
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - spot, 2f);
                        if (!h.IsDead) Pc.Burn(h, A.BurnHitUnits * Unit * share, A.BurnSeconds);
                    }
                    EruptBlast.Play(at, r);
                    FirePool.Spawn(leaves, r * 0.8f, A.CraterHitUnitsPerSecond * Unit * share, A.CraterSeconds, gameObject,
                                   transform.parent, burnScale: Pc.Board != null ? Pc.Board.BurnPower : 1f);
                    FightMarks.Scorch(spot, r * 0.7f);
                    break;

                case ElementType.Water:
                    ArsenalFx.Pillar(at, Tuning.ReleaseFx.Water, 3.4f, 0.55f, TexelFx.Air, 0.5f);
                    foreach (var h in caught)
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - spot, A.PushOut);
                        if (!h.IsDead)
                        {
                            Pc.Soak(h, A.SoakSeconds, Tuning.Elements.Water.SoakVulnerability);
                            DragToward.Push(h, spot, A.PushOut);
                        }
                    }
                    TexelFx.Splash(at, Tuning.ReleaseFx.Water, 1.6f);
                    TexelFx.Ring(at, Tuning.ReleaseFx.Water, 0.3f, r * 1.2f, 0.4f, 1.6f);
                    break;

                case ElementType.Earth:
                    ArsenalFx.Slab(at, TexelFx.Stone, 3.2f, 0.75f, TexelFx.Air);
                    foreach (var h in caught)
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - spot, 2f);
                        if (!h.IsDead) Pc.Stagger(h, A.Stagger);
                    }
                    FaultSigil.Play(at, r);
                    TexelFx.Rubble(at, TexelFx.RubbleOf(), 0.5f, 14, r * 0.8f);
                    FightMarks.Crack(spot, r * 0.6f);
                    // It stands: cover that holds bodies and stops enemy shots (MudWall's rules).
                    // BASTION (a rewrite) stands twice as long.
                    if (share >= 1f) MudWall.Raise(leaves, Vector2.right, A.CoverHalfWidth, A.CoverSeconds * (Syn("rw.bastion") ? 2f : 1f), Drawn(leaves));
                    break;

                default:
                    foreach (var h in caught)
                    {
                        SpellHit(h, units, (Vector2)h.transform.position - spot, 2.5f);
                        // SKYWARD (a rewrite): thrown higher, they land staggered.
                        if (!h.IsDead) { Pc.Stagger(h, A.Stagger * (Syn("rw.skyward") ? 1.5f : 0.5f)); DragToward.Push(h, spot, 1.2f); }
                    }
                    if (share >= 1f && Syn("rw.eye")) { _eyeAt = leaves; _eyeR = r * A.FunnelShare; _eyeUntil = Time.time + A.FunnelSeconds; }
                    if (share >= 1f && Syn("rw.thunderhead")) StartCoroutine(Thunderhead(leaves, r * A.FunnelShare));
                    TexelFx.Dust(at, Tuning.ReleaseFx.Gust, r);
                    TexelFx.Ring(at, Tuning.ReleaseFx.Gust, 0.2f, r, 0.3f, 1.4f);
                    if (share >= 1f)
                        AirVortex.Spawn(leaves, r * A.FunnelShare, A.FunnelPull, A.FunnelHitUnitsPerSecond * Unit,
                                        A.FunnelHitUnitsPerSecond * Unit * 0.5f, A.FunnelSeconds, gameObject, transform.parent);
                    break;
            }
            if (share >= 1f) MeteorRunes(spot, r, caught, units);
        }

        IEnumerator CometShower(Vector2 spot, float r, float units)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = k * 2.4f;
                var p = spot + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * (0.2f + 0.15f * k);
                float rr = r * 0.5f;
                TexelFx.Mote(Drawn(p) + Vector2.up * 5f, Drawn(p), TexelFx.Fire, 0.15f, null, TexelFx.Air);
                yield return new WaitForSeconds(0.15f);
                foreach (var h in Bodies(p, rr))
                {
                    SpellHit(h, units * 0.35f, (Vector2)h.transform.position - p, 1f);
                    if (!h.IsDead) Pc.Burn(h, A.BurnHitUnits * Unit * 0.4f, A.BurnSeconds);
                }
                TexelFx.FlameRing(Drawn(p), TexelFx.Fire, rr);
                yield return new WaitForSeconds(0.05f);
            }
        }

        /// <summary>EYE (a rewrite): standing in your own funnel, shots can't touch you (read with Mist).</summary>
        Vector2 _eyeAt;
        float _eyeR, _eyeUntil;
        bool InEye => Time.time < _eyeUntil && (Me - _eyeAt).sqrMagnitude <= _eyeR * _eyeR;

        /// <summary>THUNDERHEAD (a rewrite): lightning strikes each body the funnel lifts.</summary>
        IEnumerator Thunderhead(Vector2 at, float r)
        {
            for (float t = 0f; t < A.FunnelSeconds; t += 0.5f)
            {
                foreach (var h in Bodies(at, r)) { SpellHit(h, 1f, Vector2.up, 0f); TexelFx.Bolts(h.transform.position + Vector3.up * 0.6f, Tuning.ReleaseFx.Gust, 2); }
                yield return new WaitForSeconds(0.5f);
            }
        }

        /// <summary>Water's pool: a puddle on the floor that soaks every body crossing it until it dries.</summary>
        void WaterPool(Vector2 spot, float r, float seconds)
        {
            var owner = new GameObject("deluge.pool");
            owner.transform.position = spot;
            GroundPatch.Spawn(owner, Drawn(spot), r * 0.85f, GroundPatch.Kind.Water, SortingOrders.GroundLasting);
            Destroy(owner, seconds);
            var pc = Pc;
            ArsenalField.Line(spot, spot, r * 0.85f, seconds, 0.5f, h =>
            {
                if (pc != null && h != null && !h.IsDead) pc.Soak(h, 1.5f, Tuning.Elements.Water.SoakVulnerability);
            });
        }
    }
}
