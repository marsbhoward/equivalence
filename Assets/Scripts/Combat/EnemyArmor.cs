using UnityEngine;

namespace Convergence.Combat
{
    /// <summary>
    /// A shield-style absorb pool standing in front of HP: fully absorbs incoming damage until
    /// it is spent, and only the remainder reaches Health. Every Basic enemy grows one of these
    /// every 20 floors (each bar worth half the enemy's own max HP, additive on top of whatever
    /// base armor its own type carries by default); Elites start with a full extra HP's worth
    /// from floor 1 and grow at the same per-20-floor rate on top of THAT - see EnemyFactory for
    /// the actual numbers, this component only knows the pool itself.
    ///
    /// Hooked in through Health.ModifyIncoming rather than a new field on Health - the same seam
    /// the exchange ledger's boons and costs already use to reach in without Health needing to
    /// know what an armor bar even is.
    /// </summary>
    public class EnemyArmor : MonoBehaviour
    {
        public float Max { get; private set; }
        public float Current { get; private set; }

        /// <summary>How much absorb capacity one visual bar represents.</summary>
        public float BarSize { get; private set; }

        /// <summary>
        /// Whole bars left to show. A bar counts as present until its OWN chunk of capacity is
        /// fully spent, not drained smoothly - "drop off a bar" is a discrete event, not a
        /// continuous shrink, so this rounds UP: a bar sitting at 1 HP of its own 40 still shows.
        /// </summary>
        public int BarsRemaining => Mathf.CeilToInt(Current / Mathf.Max(0.0001f, BarSize));
        public int TotalBars => Mathf.CeilToInt(Max / Mathf.Max(0.0001f, BarSize));

        public static EnemyArmor Attach(GameObject go, float max, float barSize)
        {
            var a = go.AddComponent<EnemyArmor>();
            a.Max = max;
            a.Current = max;
            a.BarSize = barSize;
            a.Regrows = Core.Tuning.CombatDepth.On;   // only enemies carry this pool, never a boss

            var health = go.GetComponent<Health>();
            if (health != null) health.ModifyIncoming = a.Absorb;
            return a;
        }

        // ---- regrowth (COMBAT-DEPTH.md, "Enemies answer it") ----

        /// <summary>Lost bars come back after a time without a blow. On for every enemy with the combat depth switch (Attach).</summary>
        public bool Regrows;
        /// <summary>0..1 through the cue before the first bar starts back; -1 outside it.</summary>
        public float Cue { get; private set; } = -1f;
        /// <summary>0..1 through the bar being built; -1 when none is. The pool only grows when it is whole.</summary>
        public float Building { get; private set; } = -1f;
        float _quiet;
        Health _health;

        void Start()
        {
            _health = GetComponent<Health>();
            // The event rather than Absorb: it knows a burn's or a bleed's tick, which doesn't hold the armour off.
            if (_health != null) _health.Damaged += info => { if (!info.Tick) _quiet = 0f; };
        }

        void Update()
        {
            Cue = Building = -1f;
            if (!Regrows || Current >= Max || (_health != null && _health.IsDead)) { _quiet = 0f; return; }
            _quiet += Time.deltaTime;
            float wait = Core.Tuning.CombatDepth.ArmourRegrowDelay, cue = Core.Tuning.CombatDepth.ArmourRegrowCue;
            if (_quiet < wait) { if (_quiet > wait - cue) Cue = (_quiet - wait + cue) / cue; return; }
            float k = (_quiet - wait) / Core.Tuning.CombatDepth.ArmourRegrowBarSeconds;
            if (k < 1f) { Building = k; return; }
            // A whole bar more, and the chipped one it stands beside made good.
            Current = Mathf.Min(Max, (BarsRemaining + 1) * BarSize);
            _quiet = wait;
            if (Current < Max) Building = 0f;
        }

        /// <summary>
        /// Consumes as much of the incoming amount as the pool has left and returns whatever
        /// remains for Health to actually apply. Runs AFTER Vulnerability and a Mark multiplier
        /// (Health.ModifyIncoming is consulted post both), so a crit or a marked hit chews
        /// through armor at its full amplified value rather than the base one.
        /// </summary>
        /// <summary>
        /// Set for exactly one incoming hit, immediately before it is applied, by Mercury's Phase
        /// Strike. A flag rather than a parameter because absorption happens inside
        /// Health.ModifyIncoming, which takes a bare float and has no room for one - and a flag
        /// set and consumed around a single synchronous Take cannot be left dangling.
        ///
        /// It PASSES THROUGH rather than breaking: the pool is untouched, the damage simply does
        /// not meet it. That is Mercury's signature - amalgamation, not combustion - and it is why
        /// the chain is penetration rather than a damage bonus.
        /// </summary>
        public bool PierceNextHit;

        /// <summary>The pool scaled as the body spawns, full (the exchange's Induration and
        /// Mollification - GameBootstrap.Harden).</summary>
        public void Scale(float mul)
        {
            Max *= mul;
            Current = Max;
            BarSize *= mul;
        }

        /// <summary>
        /// Set for one incoming hit by the ledger's Keen Edge: that hit spends the pool this much
        /// faster (it takes amount x shred off the pool, and what was left over passes on at its
        /// own size). 1 is an ordinary hit. A flag like PierceNextHit, for the same reason.
        /// </summary>
        public float ShredNextHit = 1f;

        /// <summary>Mollification's shatter has been paid for this pool - once a body.</summary>
        public bool Shattered;

        /// <summary>Maturation: the whole pool gone at once (the next hit meets the body).</summary>
        public void Strip() => Current = 0f;

        float Absorb(float amount)
        {
            float shred = Mathf.Max(1f, ShredNextHit);
            ShredNextHit = 1f;
            if (PierceNextHit) { PierceNextHit = false; return amount; }
            if (Current <= 0f) return amount;
            float absorbed = Mathf.Min(Current, amount * shred);
            Current -= absorbed;
            return amount - absorbed / shred;
        }
    }
}
