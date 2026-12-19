using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using A = Convergence.Core.Tuning.Alchemy;

namespace Convergence.Player
{
    /// <summary>
    /// WHAT CARRYING A SPELL COSTS, AND WHAT DISTILLING GIVES FOR GOOD (ALCHEMY.md).
    ///
    /// BURDENS are EQUIP costs (the user, 2026-12-15): they hold the whole time the spell is carried, never
    /// triggered by casting - the planet's vice, about 30% of what the spell gives. Fixed: distilling never
    /// thins them (the user, 2026-12-17). Each is a plain stat change read where that stat is read.
    ///
    /// PERKS are the third distillations' permanent bonuses (the first two are stat units on the board,
    /// BoardState.AlchemyLevels). Kept whichever spell the run carries.
    /// </summary>
    public partial class ReleaseArsenal
    {
        bool Carrying(MetalKind m) => Tuning.Alchemy.On && Spell == m;
        int LevelOfMetal(MetalKind m) => Tuning.Alchemy.On && LevelOf != null ? LevelOf(m) : 0;
        bool Perk(MetalKind m) => LevelOfMetal(m) >= A.MaxLevel;

        /// <summary>Mars: weapon damage (basics and weapon arts; the Bolt's own is untouched).</summary>
        public float BurdenWeaponDamage => Carrying(MetalKind.Iron) ? 1f - A.Bolt.BurdenWeaponDamage : 1f;
        /// <summary>The Sun: meter gain.</summary>
        public float BurdenMeterGain => Carrying(MetalKind.Gold) ? 1f - A.Meteor.BurdenMeterGain : 1f;
        /// <summary>The Moon: damage taken.</summary>
        public float BurdenDamageTaken => Carrying(MetalKind.Silver) ? 1f + A.Push.BurdenDamageTaken : 1f;
        /// <summary>Mercury: movement speed.</summary>
        public float BurdenMoveSpeed => Carrying(MetalKind.Quicksilver) ? 1f - A.Dash.BurdenMoveSpeed : 1f;
        /// <summary>Venus: healing received.</summary>
        public float BurdenHealing => Carrying(MetalKind.Copper) ? 1f - A.Pull.BurdenHealing : 1f;
        /// <summary>Jupiter: max health.</summary>
        public float BurdenMaxHealth => Carrying(MetalKind.Tin) ? 1f - A.Aura.BurdenMaxHealth : 1f;
        /// <summary>Saturn: attack speed.</summary>
        public float BurdenAttackSpeed => Carrying(MetalKind.Lead) ? 1f - A.Curse.BurdenAttackSpeed : 1f;

        /// <summary>The burden of a metal in words, for the seal, the tab and the swap card.</summary>
        public static string BurdenText(MetalKind m) => m switch
        {
            MetalKind.Iron => $"{A.Bolt.BurdenWeaponDamage * 100f:0}% less weapon damage",
            MetalKind.Gold => $"{A.Meteor.BurdenMeterGain * 100f:0}% less meter gain",
            MetalKind.Silver => $"{A.Push.BurdenDamageTaken * 100f:0}% more damage taken",
            MetalKind.Quicksilver => $"{A.Dash.BurdenMoveSpeed * 100f:0}% less movement speed",
            MetalKind.Copper => $"{A.Pull.BurdenHealing * 100f:0}% less healing received",
            MetalKind.Tin => $"max health {A.Aura.BurdenMaxHealth * 100f:0}% lower",
            _ => $"{A.Curse.BurdenAttackSpeed * 100f:0}% less attack speed",
        };

        // ---- the third distillations' perks ----

        /// <summary>Gold III: elites take more from spells.</summary>
        float EliteSpellMul(Health h)
        {
            if (!Perk(MetalKind.Gold) || h == null) return 1f;
            var e = h.GetComponent<Enemies.EnemyController>();
            return e != null && e.Elite ? 1f + A.Bonus.GoldEliteSpellDamage : 1f;
        }

        /// <summary>Iron III: a kill refunds meter.</summary>
        void KillPerk()
        {
            if (Perk(MetalKind.Iron) && _r != null) _r.Refund(A.Bonus.IronKillRefund);
        }

        /// <summary>Silver III: a parry fills meter (PlayerController, beside the element's own parry hook).</summary>
        public void ParryPerk(ElementalResource r)
        {
            if (Perk(MetalKind.Silver) && r != null) r.Refund(A.Bonus.SilverParryFill);
            if (r != null) RuneParry(r);
        }

        /// <summary>Quicksilver III: the dash's cooldown (the chest's Dash ability) is shorter.</summary>
        public float DashCooldownMul => Perk(MetalKind.Quicksilver) ? 1f - A.Bonus.QuicksilverDashCooldown : 1f;

        /// <summary>Copper III: loose pickups are reached from further.</summary>
        public float PickupReachMul => Perk(MetalKind.Copper) ? A.Bonus.CopperPickupReach : 1f;

        /// <summary>Tin III: each floor starts with some meter (GameBootstrap.BeginLedgerFloor).</summary>
        public void FloorStartPerk(ElementalResource r)
        {
            RuneFloorStart();
            if (Perk(MetalKind.Tin) && r != null && r.Fill01 < A.Bonus.TinFloorStartMeter)
                r.Refund(A.Bonus.TinFloorStartMeter - r.Fill01);
        }

        /// <summary>Lead III: statuses on you run out sooner (their clock runs faster).</summary>
        public float StatusOnYouClock => Perk(MetalKind.Lead) ? 1f / (1f - A.Bonus.LeadStatusOnYou) : 1f;
    }
}
