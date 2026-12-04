namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// THE MANTICORE (the user's "Charger", 2026-11-30; fight mocks 1-3 and looks 1-2 signed off 2026-12-04 -
        /// BOSSES-PLANNED.md "The Charger", BOSSES.md "The Manticore"). A winged lion with a scorpion's tail that
        /// charges in a straight line at where the player stood; baited into a column it is dazed, and the second
        /// (third, enraged) column knocks it OPEN - the only time it can be hurt. Numbers are the mock's, carried into
        /// the room's units (the arena IS the mock's 24 x 14); every one is unplayed. Bands index 0..4.
        /// </summary>
        public static class Manticore
        {
            public const float Hp = 900f;    // the shared base, through FloorDifficulty.BossHp
            public const int TopBand = 4;
            /// <summary>It waits this long at the floor's start before its first stalk.</summary>
            public const float StartPause = 2f;

            // ---- the cycle ----
            /// <summary>It stalks to a spot this far off the player, facing them, for this long.</summary>
            public const float Stalk = 1.2f, StalkSpeed = 2.6f, StalkSpot = 6f;
            /// <summary>THE EYES (the user's pick: brightness steps). Steps min..max by band, the gaps between them
            /// random in this range - read the eyes, not a rhythm. It goes a beat after the last step.</summary>
            public static readonly int[] StepsMin = { 1, 1, 2, 2, 2 }, StepsMax = { 2, 3, 3, 3, 4 };
            public const float StepGapMin = 0.3f, StepGapMax = 0.8f, GoAfter = 0.12f;
            /// <summary>Band 3: a false step - once, the eyes dim back a step before going on.</summary>
            public const int FeintFromBand = 3;
            public const float FeintChance = 0.4f;

            // ---- the charge ----
            /// <summary>Straight at where the player stood as it set off (the user's pick), on past it by
            /// <see cref="Overshoot"/> unless a column or the edge stops it. Band 1 on: faster (the ladder pick).</summary>
            public static readonly float[] Speed = { 13f, 15f, 15f, 15f, 16f };
            public const float Overshoot = 3f, BodyR = 0.9f, HitR = 0.35f;
            /// <summary>Band 4: a charge that meets nothing turns and goes again after this wind-up.</summary>
            public const int DoubleFromBand = 4;
            public const float DoubleWind = 0.4f;
            /// <summary>Against a column: dazed this long (or OPEN), against the room's edge staggered this long.</summary>
            public const float Daze = 1.2f, Stagger = 0.45f, Skid = 0.65f;

            // ---- the window ----
            public const int HitsToOpen = 2, HitsEnraged = 3;
            public const float Open = 4.5f, Cap = 0.3f;

            // ---- the columns (the user's pick: break and rebuild) ----
            /// <summary>Four, at the mock's places. Each takes this many charges, then breaks and stands again after
            /// <see cref="Rebuild"/> seconds. The player's blows do not mark them.</summary>
            public static readonly float[] ColumnX = { -6f, 6f, -6f, 6f }, ColumnY = { 3f, 3f, -3f, -3f };
            public const int ColumnCharges = 3;
            public const float Rebuild = 8f;
            /// <summary>THE LINES (the user's call, "similar to spires", longer at round 2): each standing column turns
            /// lines on the floor out to <see cref="LineReach"/>. 1 at band 1, 2 at bands 2-3, 4 at band 4.</summary>
            public static readonly int[] Lines = { 0, 1, 2, 2, 4 };
            public const float LineReach = 4f, LineSpin = 38f, LineHalfWidth = 0.22f, LineCool = 0.6f;

            // ---- after a charge: the stamp, then the tail (the user's pick: both) ----
            public const float StampR = 3f, StampTell = 0.6f;
            public const float SweepR = 3.6f, SweepHalf = 0.9f, SweepTell = 0.5f;

            // ---- the venom ----
            /// <summary>Every other cycle the tail spits globs (more from band 2) that land as pools; the first lands on
            /// the player, the rest scattered round them.</summary>
            public static readonly int[] Globs = { 2, 2, 4, 4, 4 };
            public const float GlobFlight = 0.8f, GlobStagger = 0.12f, PoolR = 1.2f, PoolLife = 8f;
            /// <summary>Band 2: pools last longer.</summary>
            public const int LongPoolsFromBand = 2;
            public const float LongPoolMul = 1.4f;
            /// <summary>Each second in a pool adds a stack (the user's cap: 5); each slows by <see cref="SlowPer"/> and
            /// poisons; all wear off <see cref="WearOff"/> s after leaving.</summary>
            public const int VenomCap = 5;
            public const float StackEvery = 1f, SlowPer = 0.12f, WearOff = 4f;

            // ---- the roars and the wings ----
            public static readonly float[] RoarAt = { 0.66f, 0.33f };
            public const float Roar = 1f;
            /// <summary>From the first roar, every third cycle its wings beat before the charge: a flourish, then the
            /// player is carried toward the nearest pool unless standing still (BRACE, the user's pick).</summary>
            public const int WingsEvery = 3;
            public const float WingFlourish = 0.8f, WingPull = 2.5f, WingTime = 0.4f;

            // ---- damage, as shares of the player's max health ----
            public const float ChargeFraction = 0.2f, StampFraction = 0.15f, SweepFraction = 0.13f, LineFraction = 0.07f;
            /// <summary>Poison per stack per second.</summary>
            public const float PoisonFraction = 0.01f;
            public const float Knockback = 3f;

            // ---- the look ----
            /// <summary>Texels a unit (the look's density, as the Colossus and the Alkahest).</summary>
            public const float Ppu = 75f;
            public const float DeathFall = 1.1f;
        }
    }
}
