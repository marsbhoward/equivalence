namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// THE COLOSSUS (the user's design, 2026-11-30; mocks 1-5g signed off 2026-12-02 - BOSSES-PLANNED.md,
        /// BOSSES.md "The Colossus"). A stone being so tall only its legs are seen. Numbers are the mock's,
        /// carried into the room's units (the arena IS the mock's 24 x 14); every one is unplayed.
        /// Positions are world units, the room's centre at the origin.
        /// </summary>
        public static class Colossus
        {
            public const float Hp = 840f;    // the shared base, through FloorDifficulty.BossHp

            // ---- the health the fight is cut at ----
            /// <summary>Feet damage stops at each of these and the Colossus falls to its knees (a fist phase).</summary>
            public static readonly float[] FistsAt = { 0.7f, 0.4f };
            /// <summary>Under this it kneels for good: THE LAST STAND.</summary>
            public const float LastStandAt = 0.2f;
            /// <summary>The most of max health one fist phase's palms may take (the shared window cap's job here).</summary>
            public const float PalmCap = 0.15f;
            /// <summary>The same in the last stand, so it takes two windows and the sweeps between them.</summary>
            public const float LastStandCap = 0.1f;
            /// <summary>A red palm struck HEALS this share of the blow, never above the health the phase began at.</summary>
            public const float RedHealShare = 0.8f;

            // ---- the body ----
            public static readonly UnityEngine.Vector2 FootL = new(-4.2f, 3.4f), FootR = new(4.2f, 3.4f);
            public const float FootW = 3.4f, FootD = 1.6f, FootH = 1.1f;
            /// <summary>Kneeling, the knee comes down this far in front of the foot, its front this far further.</summary>
            public const float KneeReach = 1.9f, KneeFront = 0.7f;
            public static readonly UnityEngine.Vector2 FistL = new(-7.7f, -0.4f), FistR = new(7.1f, -1.8f);
            public const float FistW = 3.0f, FistD = 1.8f, FistH = 1.4f;
            /// <summary>The block fallen between the feet long ago - solid.</summary>
            public static readonly UnityEngine.Rect Toppled = new(-1.5f, 2.45f, 3.0f, 0.8f);   // the Knight's fallen block (round 6), lying between the toes

            // ---- asleep ----
            /// <summary>It wakes when the player comes this close to a foot (or strikes one).</summary>
            public const float WakeRange = 4.6f;
            /// <summary>The first stomp's tell, longer than any other.</summary>
            public const float WakeTell = 1.5f;

            // ---- the stomps ----
            public const float OpenSeconds = 1.8f;      // a landed foot takes damage this long
            public const float StompLift = 2.4f;        // how high the foot rises (world units)
            public const float BlastRadius = 3.0f;
            public const float WaveSpeed = 6f, WaveThick = 0.5f;
            /// <summary>Half the angle of the wave's opening (radians).</summary>
            public const float WaveGap = 0.5f;
            /// <summary>A second ring (band 4) follows the first this long after.</summary>
            public const float WaveSecond = 0.75f;
            /// <summary>Mechanic hits: shares of the player's max health, mitigated (Boss rule 3).</summary>
            public const float StompFraction = 0.2f, WaveFraction = 0.2f, SlamFraction = 0.2f, SwatFraction = 0.22f;
            /// <summary>How hard a mechanic hit throws the player back.</summary>
            public const float Knockback = 3.5f;
            /// <summary>A healed clench (POWER) multiplies every hit by this; a hurt one (SPEED) shortens every tell.</summary>
            public const float PowerScale = 1.4f, SpeedTell = 0.8f;

            // ---- the feet's plate (the user's rule, 2026-12-11) ----
            /// <summary>A plated foot takes this share of a blow (chip damage) until its plate breaks.</summary>
            public const float PlateChip = 0.25f;
            /// <summary>Blows landed on a foot (in its open window, not ticks) that crack, crumble and break its plate.
            /// The plate is whole again at every kneel.</summary>
            public const int PlateCrack = 2, PlateCrumble = 4, PlateHits = 6;

            // ---- the kneel and the fists ----
            public const float KneelDown = 1.0f, KneelUp = 0.9f;
            public const float FistFall = 1.2f, FistDrop = 8f, FistBeat = 0.55f;
            /// <summary>Strikes on a closed fist that open it.</summary>
            public const int HitsToOpen = 3;
            /// <summary>A fist phase lasts this long before it rises (the last stand: <see cref="FinalDown"/>).</summary>
            public const float FistDown = 9f;

            // ---- band 4: the re-clench ----
            public const float ReclenchGrace = 1.2f, ReclenchEvery = 2f, ReclenchChance = 0.35f;
            public const int ReclenchMax = 1;
            public const float ReclenchBoth = 0.5f, ReclenchSwap = 0.5f, ReclenchRise = 0.5f, ReclenchSlam = 0.35f, ReclenchLift = 2.2f;

            // ---- the last stand: it never stands again ----
            public const float FinalDown = 5.5f, FinalBeat = 0.4f;
            public const float SweepMove = 0.6f, SweepRecover = 0.7f, SweepGap = 0.25f, PunchGap = 0.3f;
            /// <summary>THE SWAT, rigid: the hand moves on a circle round the body's pivot, the arm always
            /// <see cref="SwatArm"/> long from shoulder to hand. The reach comes from the body leaning.</summary>
            public static readonly UnityEngine.Vector2 SwatPivot = new(0f, 7.5f);
            public const float SwatArm = 9f, SwatHalf = 1.0f;
            public const float SwatNearR = 9f, SwatNearShoulder = 6.5f, SwatFarR = 11.5f, SwatFarShoulder = 4.5f;
            public const float SwatFromDeg = 70f, SwatToDeg = 35f;
            /// <summary>Band 4: the second swat may sweep the same strip as the first.</summary>
            public const float SwatSameChance = 0.35f;
            /// <summary>The punches' rise: from the hover height to this, before they come down.</summary>
            public const float Hover = 2.6f, PunchPeak = 3.6f;

            // ---- death ----
            public const float CrumbleAt = 2.2f;

            // ---- by band 0..4 ----
            public static readonly float[] StompInterval = { 3.4f, 3.4f, 3.4f, 3.4f, 2.8f };
            public static readonly float[] StompTell = { 1.3f, 1.3f, 1.3f, 1.3f, 1.05f };
            public static readonly float[] SwatTell = { 1.0f, 1.0f, 1.0f, 1.0f, 0.8f };
            /// <summary>Band 1 on: every other stomp (and punch) is a WAVE STEP; band 2 on: a random foot;
            /// band 3 on: the clench; band 4: two openings, the re-clench, the same-strip swat.</summary>
            public const int WaveFromBand = 1, RandomFootFromBand = 2, ClenchFromBand = 3, TopBand = 4;

            // ---- the look ----
            /// <summary>The Monolith's stone ramp, dark to light (the user's pick, look 1-4).</summary>
            public static readonly string[] Stone = { "#474a41", "#6c6f63", "#949786", "#bcbda9", "#d9d9c7" };
            public const string Vein = "#7a7d6d", Joint = "#2c2e27", Outline = "#17150f";
            public static readonly string[] Moss = { "#22341b", "#3a5726", "#5c7f34", "#86a84a" };
            /// <summary>The light inside it: teal (the user's pick).</summary>
            public const string Glow = "#4fd9c8", GlowHi = "#d4fff8";
            /// <summary>The palm marks: the red square and the yellow-green circle (the user's pick).</summary>
            public const string Red = "#e0402f", RedDark = "#4a0f0a", Lime = "#c4e04a", LimeDark = "#36400c";
            /// <summary>How many steps the wear (1 - health) is drawn in.</summary>
            public const int WearTiers = 4;
            /// <summary>Milliseconds of painting a frame for the pieces redrawn in the background.</summary>
            public const float PaintBudgetMs = 3f;
        }
    }
}
