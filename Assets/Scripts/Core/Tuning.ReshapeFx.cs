using System.Collections.Generic;

namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// THE EFFECTS (EXCHANGE-DEPTH.md 16): what a Light or Heavy door gives once that attack is reshaped. Each is an entry of the
        /// exchange (ExchangeCatalog.Reshaped), offered only to the reshape it belongs to; what it does is
        /// PlayerController.ReshapeFx. Damage is in basics. Every number is mine and unplayed.
        /// </summary>
        public static class ReshapeFx
        {
            /// <summary>Held without a door: the Editor window's ticks (Convergence/Dev/Reshape Effects). Builds never fill it.</summary>
            public static readonly HashSet<string> DevHeld = new();

            // ---- the offer ----
            /// <summary>How often the second of a Light door's own two is one of the old light benefits (never both), and how often a
            /// pair's effect already shown once comes back as the first.</summary>
            public const float OldShare = 0.4f, PairAgain = 0.15f;
            /// <summary>A reshape's own two against each of the three any reshape may be offered.</summary>
            public const float OwnWeight = 2.5f;

            // NEEDLE. Held Off: rooted this long by a tip hit. Threaded: each body on the line past the first, up to so many.
            public const float HoldSeconds = 1.2f, ThreadedPerBody = 0.30f;
            public const int ThreadedMost = 4;

            // DANCER. Red Thread: what one takes, the others take this share of, for so long after the last pass. Empty Shape: how near
            // the outline an enemy is held off, and how long.
            public const float ThreadShare = 0.30f, ThreadSeconds = 4f, ShapeReach = 2.2f, ShapeSeconds = 0.9f;

            // MARKS. Slow Bleed: each cut, a second (opened it is MarksCutDamage at once). Spatter: from so many cuts, this far, each cut.
            public const float BleedPerCut = 0.06f, BleedEvery = 0.5f, SpatterReach = 1.8f, SpatterPerCut = 0.25f;
            public const int SpatterFrom = 5;

            // ONE STROKE. Long Wave: how far, half its width, units a second, its damage. Hit and Gone: the walk while the next stroke waits.
            public const float WaveFar = 6.5f, WaveHalf = 0.8f, WaveSpeed = 13f, WaveDamage = 2.0f, GoneSpeed = 1.45f;

            // WHIRL. Loose Edge: how far the ring goes from the player, units a second, and what it does to each the blade missed.
            public const float EdgeFar = 4.2f, EdgeSpeed = 10f, EdgeDamage = 1.0f;
            // Swept Round: how far round a turn takes each it hits, never past the front (within SweepFront degrees of it is there),
            // over how long, the ring they are eased onto so that they meet, how far one must have
            // come for a meeting to hurt, and what it does to each, once a turn.
            public const float SweepDegrees = 90f, SweepFront = 14f, SweepSeconds = 0.2f, SweepRing = 1.5f, SweepEase = 0.6f, SweepLeast = 0.3f, SweepDamage = 0.5f;

            // THROWN BLADE. Drag Home: at most this far.
            public const float DragFar = 4f;

            // CHARGE. Scored Ground: a patch every so far, its size, its life, and a fire one's burn against Residue's. Turnabout: a press this long after the run still turns it.
            public const float GroundEvery = 0.8f, GroundRadius = 0.75f, GroundSeconds = 4f, GroundBurn = 0.35f, TurnGrace = 0.18f;

            // LEAP. Twice Struck: how long a crack waits, how near a landing sets it off, how far it bursts and for what.
            public const float CrackSeconds = 8f, CrackNear = 1.2f, CrackReach = 1.9f, CrackDamage = 2.4f;

            // WHIRLWIND. Let Fly: how far and how fast it flings, what it does to each, and what a wall (or another body) adds.
            public const float FlyFar = 4.2f, FlySeconds = 0.28f, FlyDamage = 1.2f, FlyWall = 3.0f, FlyBody = 1.2f;

            // CADENCE. Walking Beat: how far a perfect heavy goes to reach who it is aimed at.
            public const float WalkFar = 4.5f;

            // ANY LIGHTS. Last Word: the share of the alchemy meter. Straight Back: this soon after the dash or guard. Lead-In: the
            // heavy's charge against its own, and how long after the last light it may still start.
            public const float LastMeter = 0.08f, BackSeconds = 1.5f, BackMul = 2f, LeadCharge = 0.5f, LeadSeconds = 0.6f;

            // ANY HEAVIES. Branded: what lights gain on the target, and how long. Spent Breath: what is left of the wait, once a use
            // of the dash or guard (five perfect heavies in a Cadence must not make it free). Thrown Body: how far, how fast, what it does.
            public const float BrandLights = 0.40f, BrandSeconds = 4f, BreathLeft = 0.5f;
            public const float BodyFar = 4.5f, BodySpeed = 13f, BodyRadius = 0.6f, BodyDamage = 2.0f;

            // PAIRS. Needle + Charge: a run this soon after a tip hit. Dancer + Thrown Blade: how far a pass goes to the sword, what it
            // cuts all round, and what the pass does on the way. One Stroke + Cadence: longer than a beat's link to press.
            public const float TipSeconds = 0.9f;
            public const float BladeFar = 8f, BladeRound = 1.7f, BladeDamage = 1.6f, BladePass = 0.6f;
            public const float BeatExtra = 0.35f;
        }
    }
}
