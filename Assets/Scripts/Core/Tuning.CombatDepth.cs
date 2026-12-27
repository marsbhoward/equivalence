namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// THE COMBAT DEPTH PROTOTYPE (COMBAT-DEPTH.md; designed with the user 2026-12-19, motion picked over mock
        /// rounds heavy1-7): on the GREATSWORD, a tap on attack is the light combo (three hits), a hold charges a
        /// heavy (two make the heavy combo), and the weapon art leaves the chain for its own button, paid from an
        /// art meter the hits fill - its weight is its price. Every number here is a mock number, mine unless
        /// marked; the user plays it before anything is balanced (the derived damage model is side-tabled).
        /// </summary>
        public static class CombatDepth
        {
            /// <summary>The switch the prototype sits behind. Not a const, so the Editor menu and evals can flip
            /// it (Convergence/Dev/Combat Depth); off, every weapon plays as it always has. Every class since 2026-12-21.</summary>
#if EQ_PERFTEST
            public static bool On = true;   // the phone test build (WebBuild.BuildWebPerfTest) plays what is being tested
#else
            public static bool On = false;
#endif

            // ---- the attack button: tap for a light, hold for a heavy ----
            /// <summary>A press held this long is a heavy; let go sooner it is a light, swung on the release.</summary>
            public const float HoldToHeavy = 0.18f;
            /// <summary>Seconds of charge to full (the user: the same timer on every class and every heavy).</summary>
            public const float ChargeSeconds = 0.55f;
            /// <summary>The PERFECT RELEASE: a window this long from full charge (mock heavy1, kept).</summary>
            public const float PerfectWindow = 0.10f;
            /// <summary>Held this long, the heavy goes by itself (full, not perfect).</summary>
            public const float MaxHoldSeconds = 2.0f;
            /// <summary>Released before full charge: this share of the heavy's damage at no charge, rising to all.</summary>
            public const float EarlyDamageFrom = 0.6f;
            /// <summary>A perfect release's damage.</summary>
            public const float PerfectMul = 1.3f;
            /// <summary>The light a perfect release throws (HeavyChargeRing draws the rest of its verdict).</summary>
            public const float PerfectFlashRadius = 1.1f, PerfectFlashSeconds = 0.18f;
            /// <summary>Both heavies of a combo released perfect: a white flash for now (the hook deals will hang
            /// utility on, COMBAT-DEPTH.md).</summary>
            public const float BothPerfectFlashRadius = 1.2f, BothPerfectFlashSeconds = 0.25f;
            /// <summary>The feet while a heavy charges (the user: commitment, the basics' slow - 0.35 of the walk).</summary>
            public const float ChargeMoveShare = 0.35f;
            /// <summary>The bow's full draw is STATIONARY (the user, 2026-12-21): the feet stay put while it charges;
            /// the defensive ability still breaks out of it (and drops the charge).</summary>
            public const float BowChargeMoveShare = 0f;

            // ---- the two heavies (the user's strings: heavy combo = Drive, then the spin crash; three lights,
            // then the spin crash) ----
            /// <summary>Damage, in basics: the Drive (the poke) and the crash after the spin.</summary>
            public const float DriveDamage = 2.5f, CrashDamage = 3.0f;
            /// <summary>The release's swing, as a share of a basic's interval.</summary>
            public const float HeavyIntervalMul = 1.4f;
            /// <summary>The spin's part of the charge (round heavy7): played over SpinSwing, then the crash's
            /// first frame is held from SpinSeconds until the release.</summary>
            public const float SpinSeconds = 0.5f, SpinSwing = 0.55f;
            /// <summary>The small real step with each (the user: "a bit", never dash-like): the Drive's and the
            /// crash's with the release, the spin's into the turn; over StepSeconds.</summary>
            public const float DriveStep = 0.40f, CrashStep = 0.30f, SpinStep = 0.22f, StepSeconds = 0.22f;

            // ---- discs and the bow (phase 4, 2026-12-21; mine, priced like the greatsword's until the Assay) ----
            /// <summary>The disc's and the bow's heavies, in basics: the first of a combo and the second.</summary>
            public const float HeavyFirstDamage = 2.5f, HeavySecondDamage = 3.0f;
            /// <summary>DISC MELEE against the sword's (the user, 2026-12-22): shorter (Disc.RangeMul), one body a swing (as
            /// every basic and heavy is), and FASTER - its swing's interval against the greatsword's, in place of
            /// Disc.MeleeIntervalMul (1.45, slower), which is still the old combat's and the arts'. The charge before it is
            /// every class's, so at the base speed a heavy combo is ~12% more a second than the sword's.</summary>
            public const float DiscMeleeIntervalMul = 0.8f;
            /// <summary>THE SWORD HITS EVERYTHING ITS SWING CROSSES, lights and heavies (the user, 2026-12-22): a cut reaches
            /// this far to each side of the facing - the front half and a little past it, as the drawn arcs do (measured; and
            /// the swing's own step leaves a body beside the player a little behind it) - scaled by
            /// swing width; a stab (Thrust, the Drive) its line ahead, each body past the first taking ChainFalloff
            /// (0.78) of the one before.</summary>
            public const float SweepHalfAngle = 110f;
            /// <summary>A CUT'S BODIES, BY PLACE AND BY NUMBER (the user, 2026-12-22): the one aimed at takes it all; the
            /// others a share falling evenly from all, dead ahead, to SweepEdgeShare at the edge - times SweepCrowdKeep
            /// for each body struck before it, from the centre outward. Never under Attack.CleaveFalloffFloor. Five
            /// bodies come to ~3.25 hits and ten to ~5, as the plain 0.78 a body did.</summary>
            public const float SweepEdgeShare = 0.6f, SweepCrowdKeep = 0.85f;
            /// <summary>The disc heavy's small real step with the release (the melee pair, charged).</summary>
            public const float DiscHeavyStep = 0.30f;
            /// <summary>The bow's full draw: the window its draw is played over (the rig reaches full near
            /// ChargeSeconds), and the recovery after the loose before the next shot.</summary>
            public const float BowDrawWindow = 0.65f, BowLooseRecovery = 0.30f;

            // ---- the art meter (the user's numbers) ----
            /// <summary>A light hit that lands fills a third of a charge (a light combo is one charge).</summary>
            public const float LightFill = 1f / 3f;
            /// <summary>A heavy hit that lands fills three quarters (a heavy combo is one and a half).</summary>
            public const float HeavyFill = 0.75f;
            /// <summary>A light combo, then a heavy straight after, all four landing: this on top.</summary>
            public const float MixBonus = 0.25f;
            /// <summary>The meter holds two charges.</summary>
            public const float MeterCap = 2f;
            /// <summary>An art's price by its weight: Light 1, Medium 1.5, Heavy 2 (weight = cost).</summary>
            public const float CostLight = 1f, CostMedium = 1.5f, CostHeavy = 2f;
            /// <summary>OVERCHARGE: the meter past the art's cost is spent with it, for this much more damage per
            /// charge over (mine - only Light and Medium can carry any).</summary>
            public const float OverchargeDamagePerCharge = 0.5f;

            // ---- the light combo's last hit (the user's picks off mocks ender1 + ender2, 2026-12-21; greatsword
            //      only so far - discs and the bow get their own round) ----
            /// <summary>The third light's swing window against the basics' (0.5 -> 0.85 in the mock): the follow-through
            /// runs long, and a dash or the next attack cuts it once the hit is out.</summary>
            public const float EnderSwingMul = 1.7f;
            /// <summary>The cut drawn at this share of its speed (twice as long).</summary>
            public const float EnderStrikeRate = 0.5f;
            /// <summary>THE GATHER: at the top of the wind-up the swing all but stops (its clock at EnderGatherRate)
            /// for this long before the cut.</summary>
            public const float EnderGather = 0.12f, EnderGatherRate = 0.05f;
            /// <summary>The real step into the cut, from the end of the gather; it LANDS on the contact (the user's
            /// pick: a step still moving at the hit read as jitter).</summary>
            public const float EnderStep = 0.30f;
            /// <summary>Where in the (slowed) strike the blow lands, as a share of it.</summary>
            public const float EnderContactShare = 0.75f;
            // THE PAUSE after the light combo's last hit (2026-12-22, measured off Hades II's staff, COMBAT-DEPTH.md
            // "Reference"): the next light waits. A dash or the art button skips it, and so does a hold - a heavy
            // straight after three lights is the same string, and its charge is a longer beat than this.
            /// <summary>Seconds, at the base attack speed (attack speed shortens it): the greatsword's from the contact,
            /// the discs' on top of their throw's own interval.</summary>
            public const float EnderPause = 0.35f;
            /// <summary>The last hit's damage, in basics - it buys back the time the pause costs: a string held to its
            /// end does a little more a second than the even thirds did (greatsword +6-9%, discs level), one dropped
            /// early does less.</summary>
            public const float EnderDamage = 1.8f, DiscEnderDamage = 2.0f;
            /// <summary>The discs' last throw leaves this much later (at the base speed): held at the top of its
            /// wind-up (EnderGatherRate).</summary>
            public const float DiscEnderGather = 0.20f;
            // The freeze is a finisher's (Tuning.Hitstop.FinisherSeconds), with no camera kick; the last frame holds
            // Tuning.Smear.HeldFinishSeconds.

            // ---- the bow's light combo (the user, 2026-12-21): SHOT, MOVING SHOT, SHOT for every bow art - each a
            //      shot worth a basic (a third of a charge). The middle one goes by the move input: held, a snap draw
            //      as the body slides this far along it (the arrow leaves as the slide ends, full damage on the move);
            //      none, a canted shot loosed at this share of its draw (a little quicker than a full draw). The last
            //      shot freezes the game when it lands and holds its pose (the user's pick B off mock bow1). ----
            public const float BowMoveShotDistance = 1.5f;
            public const float BowCantedRelease = 0.8f;
            // The moving shot by the stick's direction (the user's map, round bow4): toward a forward ROLL (this
            // long, then a draw from the knee), the forward diagonals the slide, up or down a
            // SPIN shot, the backward diagonals the recoil hop, away the backflip (Disengage's, at a light's size).
            public const float BowRollSeconds = 0.42f;
            /// <summary>Attacking faster than the base pace, the roll or hop takes at most this share of the shot,
            /// so the draw after it always fits.</summary>
            public const float BowMoveMaxShare = 0.57f;
            /// <summary>The roll's body travels between these shares of it (the dip and the rise stand still).</summary>
            public const float BowRollGoFrom = 0.10f, BowRollGoTo = 0.85f;
            /// <summary>The spin's body travels over this share of the shot.</summary>
            public const float BowSpinGoTo = 0.62f;
            /// <summary>The light backflip's height, drawing only (Disengage's is 0.75).</summary>
            public const float BowFlipHop = 0.4f;

            // ---- ECHO (PlayerController.Shadow): the called shadow's chain. Its blows are the player's own lights and
            //      heavies, so a chain is worth its price: ~3.2 basics for 1 charge, 5.5 for 1.5, ~6.2 for 2 ----
            /// <summary>Charge over Echo's price that buys the heavy combo, and the light combo with the heavy after it.</summary>
            public const float ShadowHeavyOver = 0.5f, ShadowFullOver = 1f;
            /// <summary>Where it steps out beside the player; how near its target it stands; how far it slides toward it a
            /// beat, over how long; and how far off it looks for another once its target is dead.</summary>
            public const float ShadowBeside = 0.9f, ShadowStandOff = 1.25f, ShadowStep = 2.2f, ShadowStepSeconds = 0.14f, ShadowReach = 5f;
            /// <summary>The Drive's chamber held before the heavy combo's first blow.</summary>
            public const float ShadowReady = 0.25f;
            /// <summary>Its colour, multiplied over the rig as Shadow.Tint is, but lighter: this one is read, not glimpsed.
            /// And the violet arc of each blow.</summary>
            public static readonly UnityEngine.Color ShadowTint = new(0.80f, 0.66f, 1f, 0.92f);
            public const float ShadowArc = 1.15f;

            // ---- enemies answer it: ARMOUR REGROWS (COMBAT-DEPTH.md; elites at the same pace, never a boss) ----
            /// <summary>Seconds without a blow before a lost bar starts coming back, and the seconds each takes. A
            /// blow (not a burn or bleed tick) starts the wait again and drops the bar being built.</summary>
            public const float ArmourRegrowDelay = 4f, ArmourRegrowBarSeconds = 1.5f;
            /// <summary>The cue: the last part of the wait, on the ring.</summary>
            public const float ArmourRegrowCue = 1.0f;

            // ---- enemies answer it: THE STEP BACK (the user's picks, round back1, 2026-12-22; never a boss) ----
            /// <summary>From this band an enemy gives ground when its last armour bar breaks.</summary>
            public const int RetreatFromBand = 2;
            /// <summary>How far, and how long after it lands before it may start an attack (the user: at once).</summary>
            public const float RetreatDistance = 1.8f, RetreatPause = 0f;
            /// <summary>From this band RetreatFlinches flinches in a row do it too: each within RetreatFlinchWindow of the
            /// last, and RetreatFlinchGap apart (one art's many hits are one flinch).</summary>
            public const int RetreatFlinchFromBand = 3, RetreatFlinches = 2;
            public const float RetreatFlinchWindow = 3f, RetreatFlinchGap = 0.6f;
            /// <summary>Reeling, rooted or falling when it should step, it still may for this long after; then the
            /// moment has passed.</summary>
            public const float RetreatDueSeconds = 1f;

            // ---- enemies answer it: COVER FIRE (the user's picks, round cover1, 2026-12-22) ----
            /// <summary>From this band a ranged enemy shoots into the gap while another steps back, at most once every
            /// CoverEvery seconds in a room.</summary>
            public const int CoverFromBand = 3;
            public const float CoverEvery = 6f;
            /// <summary>How far short of where the one stepping back lands the shot goes: where the player would stand to
            /// reach it. A shooter nearer the spot than CoverMinRange doesn't take it.</summary>
            public const float CoverGapFromAlly = 1.5f, CoverMinRange = 1.2f;
        }
    }
}
