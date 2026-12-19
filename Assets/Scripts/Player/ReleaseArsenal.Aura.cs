using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Aura;
using C = Convergence.Core.Tuning.Alchemy.Curse;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// JUPITER'S SPELL, THE AURA (ALCHEMY.md; single target, sustained). A press switches it on, the next
    /// off; while on it drains the meter (and the health toll with it) faster than a steady fight fills it,
    /// and switches itself off when the meter is empty. <see cref="A.SwitchCooldown"/> between switches on.
    ///   Fire  FURNACE    a buff inside you: attack speed while on. Nothing round you is harmed.
    ///   Water FONT       ribbons of water circle you: regeneration; the drain slows while you hit soaked bodies.
    ///   Earth STONESKIN  a crust sets while you stand still and cuts the damage you take; moving sheds it.
    ///                    Melee hits on it strike back.
    ///   Air   BREEZE     attack speed and reach; the drain slows while you keep moving.
    /// Fire's Curse, KINDLE, is switched the same way (ReleaseArsenal.Curse).
    /// Distillations: I a slower drain, II stronger and wider, III when the meter runs dry it bursts once.
    /// </summary>
    public partial class ReleaseArsenal
    {
        float _auraFxAt, _stillFor, _fontSoakedHitAt = float.NegativeInfinity;

        bool IsKindle => Spell == MetalKind.Lead && Element == ElementType.Fire;
        float AuraStrength => Lv >= 2 ? 1f + A.DistilStrength : 1f;

        static M AuraMotion(ElementType e, WeaponClass w) => e switch
        {
            ElementType.Fire => Pick(w, M.Rise, M.DiscUppercut, M.HighDraw),
            ElementType.Water => Pick(w, M.Wind, M.DiscPirouette, M.TwinDraw),
            ElementType.Earth => Pick(w, M.SunderSlam, M.DiscChop, M.KneelDraw),
            _ => Pick(w, M.CrescentRise, M.DiscPirouette, M.HighDraw),
        };

        void ToggleAura()
        {
            if (AuraOn) { AuraOff(); return; }
            AuraOn = true;
            _stillFor = 0f;
            Cooldown(A.SwitchCooldown);
            Pc.PlayReleaseMotion(AuraMotion(Element, Weapon), R.MotionWindow, Pc.Facing);
            if (Element == ElementType.Fire) FlameOutline.Play(transform);
            TexelFx.Ring(Feet, Ramp, 0.3f, 1.4f, 0.35f, 1.4f);
            Pc.OnSpellCast(0f);
        }

        void AuraOff()
        {
            AuraOn = false;
            _stillFor = 0f;
            TexelFx.Ring(Feet, Ramp, 1.2f, 0.2f, 0.25f, 1.2f, dotted: true);
        }

        void TickAura()
        {
            float dt = Time.deltaTime;
            float drain = A.DrainPerSecond * (Lv >= 1 ? 1f - A.DistilDrain : 1f);
            if (!IsKindle)
            {
                if (Element == ElementType.Water && Time.time - _fontSoakedHitAt < 1f) drain *= A.FontSoakedDrain;
                if (Element == ElementType.Air && Pc.IsMoving) drain *= A.BreezeMovingDrain;
            }
            float share = Mathf.Min(_r.Fill01, drain * dt);
            _r.Spend(share);
            PayToll(share);
            _barSpent += share;   // the drain adds up to bars, as casts do (PlayerController.OnSpellCast)
            if (_barSpent >= 1f) { _barSpent -= 1f; Pc.OnSpellCast(1f); }

            if (IsKindle) TickKindle();
            else
            {
                if (Element == ElementType.Water && Pc.Health != null) Pc.Health.Heal(A.Regen * AuraStrength * Pc.Health.Max * dt);
                _stillFor = Element == ElementType.Earth && !Pc.IsMoving ? _stillFor + dt : 0f;
            }

            if (Time.time >= _auraFxAt)
            {
                _auraFxAt = Time.time + 0.3f;
                switch (Element)
                {
                    case ElementType.Fire: TexelFx.Rise(Feet, TexelFx.Fire, 0.9f, ReleaseCanvas.UnderBody(transform)); break;
                    case ElementType.Water: TexelFx.Swirl(Feet, Tuning.ReleaseFx.Water, 0.9f, 0.35f, TexelFx.Ground); break;
                    case ElementType.Earth: if (_stillFor > 0.2f) TexelFx.Puff(Feet, TexelFx.Stone, 3, 3f, 0.3f, TexelFx.Ground); break;
                    default: TexelFx.Flicks(Feet + Vector2.up * 0.5f, Tuning.ReleaseFx.Gust, -Pc.Facing, TexelFx.Air); break;
                }
            }

            if (_r.Fill01 <= 0.002f)
            {
                if (Lv >= 3) DryBurst();
                AuraOff();
            }
        }

        /// <summary>The bars a running drain has spent toward the next release (the ledger's reactions).</summary>
        float _barSpent;

        /// <summary>The third distillation: when the meter runs dry the aura lets go once round you.</summary>
        void DryBurst()
        {
            float r = A.Radius * Area * (Lv >= 2 ? 1f + A.DistilRadius : 1f);
            foreach (var h in Bodies(Me, r)) { SpellHit(h, A.DryBurst, (Vector2)h.transform.position - Me, 1.5f); SpellMark(h); }
            TexelFx.Ring(Feet, Ramp, 0.3f, r, 0.35f, 1.8f);
        }

        // ---- what the aura gives the player while on (ElementalResource's *Now, read by the controller) ----

        bool AuraGiving => AuraOn && Spell == MetalKind.Tin;

        public float AuraAttackSpeedPoints
            => !AuraGiving ? 0f
             : Element == ElementType.Fire ? A.AttackSpeedPoints * AuraStrength
             : Element == ElementType.Air ? A.BreezeAttackSpeedPoints * AuraStrength : 0f;

        public float AuraRange => AuraGiving && Element == ElementType.Air ? A.BreezeReach * AuraStrength : 0f;

        public float AuraDamageReduction
            => AuraGiving && Element == ElementType.Earth
               ? A.StoneskinMax * AuraStrength * Mathf.Clamp01(_stillFor / A.StoneskinSeconds) : 0f;

        /// <summary>Stoneskin: a melee hit on you strikes back at the one who landed it.</summary>
        void OnHitOnMe(DamageInfo info)
        {
            if (!AuraGiving || Element != ElementType.Earth || info.Source == null || info.Thrown) return;
            var attacker = info.Source.GetComponent<Health>();
            if (attacker == null || attacker.IsDead) return;
            if (((Vector2)attacker.transform.position - Me).sqrMagnitude > 3.5f * 3.5f) return;
            SpellHit(attacker, A.Thorns * AuraStrength, (Vector2)attacker.transform.position - Me, 0.8f);
            TexelFx.Chips(attacker.transform.position, TexelFx.Stone, (Vector2)attacker.transform.position - Me);
        }

        // ---- KINDLE: Fire's Curse, switched like the aura ----

        float _kindleAt;

        void TickKindle()
        {
            if (Time.time < _kindleAt) return;
            _kindleAt = Time.time + 0.4f;
            float r = C.KindleRadius * Area * (Lv >= 1 ? 1f + C.DistilRadius : 1f);
            foreach (var h in Bodies(Me, r)) Curse(h, 1f);
            TexelFx.FaintRing(Feet, TexelFx.Fire, r, r, 0.45f);
        }
    }
}
