using UnityEngine;
using Convergence.Core;

namespace Convergence.Combat
{
    public struct DamageInfo
    {
        public float Amount;
        public ElementType Element;
        public bool Crit;
        public GameObject Source;
        public Vector2 Knockback;

        /// <summary>
        /// This effect's PURPOSE is to move the target, so it moves even an
        /// <see cref="Health.Immovable"/> body.
        ///
        /// Deliberately opt-in and rare. Undertow is the case it exists for: gathering the fight
        /// into one place is the whole move, and it is the one displacement a player aims with.
        /// Ordinary hits and heavy finishers alike leave this false - they land, they do not
        /// push.
        /// </summary>
        public bool Displaces;

        /// <summary>
        /// This damage arrived from a projectile rather than from a swing.
        ///
        /// Elements read it because "did you have to be there" is the question several of them
        /// are really asking - fire's heat is meant to come from closing in, and a thrown weapon
        /// would otherwise hand it to you from across the room for free.
        /// </summary>
        public bool Thrown;

        /// <summary>
        /// This is the killing blow of the katana signature's draw-cut. Read only by the death
        /// VFX (a non-boss body cut in two); it changes a picture and nothing about the hit.
        /// Opt-in and rarer even than <see cref="Displaces"/> - exactly one AttackStep sets it.
        /// </summary>
        public bool Bisects;

        /// <summary>
        /// This is a Magnum Opus hit (the reactive weapons' weapon art). Read only by the death VFX:
        /// a non-boss it kills comes apart into its own texels (Combat.Disintegration) while a
        /// reactive weapon is drawn. A picture, nothing about the hit - same footing as
        /// <see cref="Bisects"/>.
        /// </summary>
        public bool Disintegrates;

        /// <summary>
        /// This hit is a FINISHER - basic or not, Light through Heavy, however it was delivered
        /// (a swing, a thrown blade, a disc volley, an echo of one). Nothing in the game read
        /// finisher-ness at the DamageInfo level before Bubbles needed it: EnemyController.Health
        /// pops a bubbled enemy's shield through Health.BlocksHit, which only ever sees the
        /// DamageInfo a hit arrives with, never the AttackStep or the bool ResolveArc computed it
        /// from. Deliberately NOT set for an elemental release, a principle-chain payoff, or any
        /// other proc damage - "finisher" here means specifically the combo-wheel move, matching
        /// the exact word the mechanic was asked for in.
        /// </summary>
        public bool IsFinisher;

        /// <summary>
        /// This hit must not trigger <see cref="Hitstop"/>, even though it's a finisher - the
        /// katana signature's two pre-cuts set this so the sequence produces one freeze (off the
        /// draw-cut) rather than three. See Moveset.AttackStep.SuppressHitstop.
        /// </summary>
        public bool SuppressHitstop;

        /// <summary>
        /// A weapon art's hit that must NOT spend a Mark (Health.MarkMultiplier) - the Four Birds'
        /// spectral arrows, so the Phoenix's own shot is the one that cashes the target's in and the
        /// marks they leave on the rest wait for the next art.
        /// </summary>
        public bool SparesMark;

        /// <summary>
        /// A PRICE the run's ledger charges (Blood Price, Backfire, Toll, a bleed it owes) rather
        /// than a hit: Health takes it straight off - no immunity, no mitigation, no ward or armour,
        /// none of the incoming hooks - and only Second Wind may still catch it. Listeners that
        /// treat a hit as a hit (armour wear, Salt's Ward) skip it.
        /// </summary>
        public bool Price;

        /// <summary>
        /// The run clock's HEAT does not apply (Core.RunClock): a boss MECHANIC sized as a share of
        /// the player's max health (an eruption, Medusa's gaze and debris, a fall) - its whole point
        /// is a fixed share whatever the depth, and heat would make it a different share.
        /// </summary>
        public bool IgnoresHeat;

        /// <summary>
        /// A damage-over-time TICK (a burn, a bleed, a fire pit, a tornado, the spire's lines)
        /// rather than a blow. Read only by the sounds (Audio.CombatSounds): a body burning would
        /// otherwise thud twice a second. Changes nothing about the damage.
        /// </summary>
        public bool Tick;

        /// <summary>The player's spell (Alchemy) dealt it - so a curse or an aura reacting to hits
        /// never answers its own.</summary>
        public bool Spell;

        /// <summary>
        /// The exchange entry this damage came from (a form's strike, a cost's burn), or null for
        /// the hit itself. Read only by the ledger's meter (Exchange.LedgerMeter) - changes nothing
        /// about the damage.
        /// </summary>
        public string Entry;

        public DamageInfo(float amount, ElementType element, GameObject source)
        {
            Amount = amount; Element = element; Source = source; Crit = false; Knockback = Vector2.zero;
            Displaces = false;
            Thrown = false;
            Bisects = false;
            Disintegrates = false;
            IsFinisher = false;
            SuppressHitstop = false;
            SparesMark = false;
            Price = false;
            IgnoresHeat = false;
            Tick = false;
            Spell = false;
            Entry = null;
        }
    }
}
