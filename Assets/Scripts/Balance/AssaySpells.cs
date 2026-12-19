using System.Text;
using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Core;
using S = Convergence.Core.Tuning.Alchemy;

namespace Convergence.Balance
{
    /// <summary>
    /// ALCHEMY'S SPELLS PRICED (ALCHEMY.md, Phase 3): what a FULL BAR spent on each spell adds, on a fresh
    /// character, in seconds of its own damage - on ONE target, and on the PACK (the target and
    /// <see cref="Assume.CrowdPack"/> round it). Read with <c>Assay.Spells()</c>.
    ///
    /// The scale is the arsenal's own (Assay.Arsenal): a hit unit is worth what the Combo's are on one target
    /// and the Blast's on the pack, per element and weapon, so the spells and the releases they replace are
    /// read in the same seconds. Each spell's hit units a bar come from its Tuning numbers (a chain's three
    /// casts, two Pushes at full charge, a Curse's share of the damage it amplifies, an Aura's buff over the
    /// bar its drain spends).
    ///
    /// The rules it checks: the single-target spells (the Bolt; the Aura where it is damage - Fire's and
    /// Air's) lead the Meteor on one target by <see cref="Targets.RoleMargin"/>, and the Meteor and the Push
    /// lead them on the pack by as much; and each damage burden is about 30% of its spell's worth (the
    /// user's sizing rule, 2026-12-15). Not counted: statuses' follow-ups, pulls and throws, the Monolith's
    /// cover, the funnel, the Dash's movement, survival (the Push's ring, Font, Stoneskin).
    /// </summary>
    public static partial class Assay
    {
        /// <summary>Bodies a spell's shape catches of the pack (target included), by eye from the shapes:
        /// a ring round you or a spot catches it all; a line or a cone some.</summary>
        static float Caught(MetalKind m, ElementType e) => m switch
        {
            MetalKind.Gold or MetalKind.Silver => 1f + Assume.CrowdPack,
            MetalKind.Copper => 4f,
            MetalKind.Iron => e == ElementType.Air ? 1f : 2.5f,
            MetalKind.Quicksilver => 2f,
            MetalKind.Lead => 4f,
            _ => 1f,
        };

        /// <summary>A spell's hit units for one full bar, on one target (fresh, no distillation).</summary>
        static float SpellUnitsOne(MetalKind m, ElementType e, float ownDpsUnits)
        {
            float scale = Tuning.Releases.ComboScale(e);
            switch (m)
            {
                case MetalKind.Gold: return S.Meteor.Hit / S.Meteor.Cost * scale;
                case MetalKind.Iron:
                    float chain = (2f * S.Bolt.Hit + S.Bolt.ThirdHit) * (e == ElementType.Air ? S.Bolt.BladeShare : 1f);
                    return chain / (2f * S.Bolt.Cost + S.Bolt.ThirdCost) * scale;
                case MetalKind.Silver: return S.Push.HitMax / S.Push.Cost * scale;
                case MetalKind.Quicksilver: return S.Dash.Hit / S.Dash.Cost * scale;
                case MetalKind.Copper: return (S.Pull.Hit[0] + S.Pull.Hit[1] + S.Pull.Hit[2]) / (3f * S.Pull.Cost) * scale;
                case MetalKind.Lead:
                    // The cursed take DamageTaken more of the player's own damage for the curse's time.
                    return S.Curse.DamageTaken * ownDpsUnits * S.Curse.Seconds / S.Curse.Cost;
                default:
                    // The aura's buff for the seconds a bar of drain lasts (Fire's and Air's are damage).
                    if (e != ElementType.Fire && e != ElementType.Air) return 0f;
                    float pts = e == ElementType.Air ? S.Aura.BreezeAttackSpeedPoints : S.Aura.AttackSpeedPoints;
                    return pts / 100f * ownDpsUnits / S.Aura.DrainPerSecond;
            }
        }

        public static string Spells()
        {
            var sb = new StringBuilder("A FULL BAR of each spell, fresh character, seconds of its own damage: one target / the pack "
                                       + $"(target + {Assume.CrowdPack:0}); the scale is the arsenal's (Combo on one, Blast on the pack)\n");
            bool stOk = true, packOk = true;
            foreach (var w in new[] { WeaponClass.Greatsword, WeaponClass.Disc, WeaponClass.Bow })
            foreach (var e in new[] { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air })
            {
                if (e == ElementType.Fire)
                    sb.Append($"{w,-10}  meteor       bolt         push         dash         pull         aura         curse\n");
                var combo = KindSeconds(e, ReleaseKind.Combo, w);
                var blast = KindSeconds(e, ReleaseKind.Blast, w);
                float comboUnits = (Tuning.Releases.Strike1HitUnits + Tuning.Releases.Strike2HitUnits + Tuning.Releases.Strike3HitUnits)
                                   * Tuning.Releases.ComboScale(e);
                var bs = Shape(e, ReleaseKind.Blast, w);
                float perOne = combo.one / Mathf.Max(1e-3f, comboUnits);
                float perPack = blast.pack / Mathf.Max(1e-3f, bs.Pack);
                // The player's own damage in hit units a second: a second of it is a second.
                float ownUnits = 1f / Mathf.Max(1e-4f, perOne);

                sb.Append($"  {e,-7}");
                float meteorOne = 0f, meteorPack = 0f, pushPack = 0f, boltOne = 0f, boltPack = 0f, auraOne = 0f, auraPack = 0f;
                foreach (var m in new[] { MetalKind.Gold, MetalKind.Iron, MetalKind.Silver, MetalKind.Quicksilver, MetalKind.Copper, MetalKind.Tin, MetalKind.Lead })
                {
                    float u = SpellUnitsOne(m, e, ownUnits);
                    float one = u * perOne, pack = u * Caught(m, e) * perPack;
                    if (m == MetalKind.Lead) pack = one * Caught(m, e) * 0.5f;   // the pack's damage is spread
                    if (m == MetalKind.Tin) pack = one;
                    sb.Append($"  {one,4:0.0} / {pack,4:0.0}");
                    switch (m)
                    {
                        case MetalKind.Gold: meteorOne = one; meteorPack = pack; break;
                        case MetalKind.Iron: boltOne = one; boltPack = pack; break;
                        case MetalKind.Silver: pushPack = pack; break;
                        case MetalKind.Tin: auraOne = one; auraPack = pack; break;
                    }
                }
                bool st = boltOne >= Targets.RoleMargin * meteorOne
                          && (auraOne <= 0f || auraOne >= Targets.RoleMargin * meteorOne);
                bool pk = Mathf.Min(meteorPack, pushPack) >= Targets.RoleMargin * Mathf.Max(boltPack, auraPack);
                stOk &= st;
                packOk &= pk;
                sb.Append(st ? "" : "  <- single target not ahead").Append(pk ? "" : "  <- crowd not ahead").Append('\n');
            }
            sb.Append($"single-target spells ahead on one (x{Targets.RoleMargin}): {(stOk ? "OK" : "NO")}; ")
              .Append($"Meteor and Push ahead on the pack: {(packOk ? "OK" : "NO")}\n");

            // The damage burdens against the spell's worth, per the fight-time a bar takes (Assume.ReleaseEvery).
            float every = Assume.ReleaseEvery;
            sb.Append($"\nburdens as a share of worth (a bar every {every:0} s; the rule is about 30%), greatsword Fire:\n");
            var c = KindSeconds(ElementType.Fire, ReleaseKind.Combo);
            float units = (Tuning.Releases.Strike1HitUnits + Tuning.Releases.Strike2HitUnits + Tuning.Releases.Strike3HitUnits);
            float per = c.one / units, own = 1f / per;
            float boltWorth = SpellUnitsOne(MetalKind.Iron, ElementType.Fire, own) * per;
            float curseWorth = SpellUnitsOne(MetalKind.Lead, ElementType.Fire, own) * per;
            sb.Append($"  Bolt: {S.Bolt.BurdenWeaponDamage * every:0.0} s of weapon damage lost against {boltWorth:0.0} s = {S.Bolt.BurdenWeaponDamage * every / Mathf.Max(0.01f, boltWorth):P0}\n");
            sb.Append($"  Curse: {S.Curse.BurdenAttackSpeed * every:0.0} s lost to attack speed against {curseWorth:0.0} s = {S.Curse.BurdenAttackSpeed * every / Mathf.Max(0.01f, curseWorth):P0}\n");
            sb.Append($"  Meteor: {S.Meteor.BurdenMeterGain:P0} of its own casts, by construction\n");
            sb.Append("  the Push, Dash, Pull and Aura burdens are survival and movement, priced as stats.\n");
            return sb.ToString();
        }
    }
}
