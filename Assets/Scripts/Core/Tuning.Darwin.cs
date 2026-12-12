namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// DARWIN (the user's planned mini-boss, 2026-11-30; fight mocks 1-3 signed off 2026-12-05, looks 1-4 signed off
        /// 2026-12-05 - BOSSES-PLANNED.md "Darwin"). A warrior who failed to reach the Stone: a knight with a sword-spear,
        /// a shield and a helmet, each with its own bar, broken by WHERE you hit (front = shield, the planted spear = the
        /// spear, behind = the helmet). A broken piece is gone; it fights on with what it still holds. Numbers are the
        /// mock's (round 3), carried into the room's units (the arena IS the mock's 24 x 14); every one is unplayed.
        /// Bands index 0..4.
        /// </summary>
        public static class Darwin
        {
            public const float Hp = 1000f;    // the shared base, through FloorDifficulty.BossHp
            public const int TopBand = 4;
            public const float StartPause = 1.6f;
            public const float BodyR = 0.7f, Knockback = 2.5f;

            // ---- the parts: shares of its max health; the first break also takes FirstBreak of its bar ----
            public const float SpearPart = 0.12f, ShieldPart = 0.2f, HelmPart = 0.12f, FirstBreak = 0.2f;
            /// <summary>CHIP (the user's pick): what reaches its own bar from a blow on a part - none from the
            /// shield, half from the spear, all from the helmet.</summary>
            public const float ChipShield = 0f, ChipSpear = 0.5f, ChipHelm = 1f;
            /// <summary>A break is a moment: it reels, the piece flies off; blows do nothing.</summary>
            public const float Beat = 1.1f;
            /// <summary>Behind it: the player this far round from its facing (x along its facing, in units).</summary>
            public const float BehindX = 0.3f;

            // ---- the opening: everything it has ----
            public const float Walk = 2.2f, Turn = 0.35f, TurnAdapted = 0.12f;
            public const float SwingTell = 0.5f, SwingR = 2.6f, SwingHalf = 1.0f, SwingGap = 0.35f, Planted = 1.0f, OverheadPlanted = 1.2f;
            public const float BashTell = 0.4f, BashLunge = 2.2f;
            public const int BaseBounces = 1;
            public const float BaseShieldSpeed = 10f;

            // ---- the grab (a clock while close; the shield fighter reaches once a phase instead) ----
            public static readonly float[] CloseFor = { 5f, 5f, 5f, 4f, 4f };
            public const float CloseR = 2.4f, GrabTell = 0.7f, GrabR = 1.7f, ThrowDist = 7f, ThrowSeconds = 0.35f, ThrowStagger = 0.8f;

            // ---- a shield in flight: parried, it flies back into him and knocks him flat ----
            public const float ThrowTell = 0.6f, ShieldSpeed = 11f, ShieldR = 0.55f, Rebound = 1.6f, Flat = 2.2f;
            public static readonly int[] Bounces = { 1, 2, 2, 3, 3 };

            // ---- spear broken: the shield fighter ----
            public const float HerdWalk = 1.9f, HerdGap = 3.2f, EdgeNear = 2.8f, Patience = 6f;
            public const float ChargeTell = 0.55f, ChargeSpeed = 14f, Pin = 1f, Skid = 1.2f, BaseChargeLen = 4.5f;
            public const float FighterThrowTell = 0.4f, FighterShieldSpeed = 16f, FighterThrowEvery = 3.5f;
            public static readonly int[] FighterBounces = { 3, 3, 4, 4, 5 };
            public const float SlamAfter = 1.6f, SlamTell = 0.6f, SlamR = 2.6f, GuardBreak = 1f, PhaseGrabR = 1.9f;
            /// <summary>The shove (the user's round-2 pick): crowded with the shield in hand, it shoves and steps
            /// back - hit or parried you're pushed, dodged you aren't, but it steps back all the same.</summary>
            public const float ShoveR = 2.2f, ShoveTell = 0.35f, ShovePush = 2.2f, ShoveBack = 2.4f, ShoveEvery = 1.6f;

            // ---- shield broken: reckless (and bare-handed once both weapons are gone) ----
            public const float ReckWalk = 3.6f, ReckTell = 0.8f, ReckReach = 1.25f, MoveCost = 12f, Fatigue = 1.5f, Reckless = 0.5f;
            public static readonly float[] Stamina = { 48f, 54f, 60f, 66f, 72f };
            /// <summary>Parrying a spear blow after the first break strains the spear by this share of its bar.</summary>
            public const float ParrySpear = 0.25f;
            /// <summary>THE JAVELIN (the user's pick): it returns to his hand; open while it flies home.</summary>
            public const float JavelinReturn = 1f, JavelinChance = 0.5f;
            /// <summary>Strings: a roll each time (the user's pick), this many moves.</summary>
            public const int StringMin = 2, StringMax = 3;

            // ---- helmet broken: the hunter ----
            public static readonly int[] Dashes = { 1, 1, 2, 2, 3 };
            public const float DashTell = 0.35f, DashLen = 6f, DashTime = 0.18f;
            public const float CatchWindow = 2.6f, CounterTell = 0.6f, SpinR = 2.3f;

            // ---- all three broken: the last stand ----
            public const float LastClock = 2.5f, LastWalk = 3.2f;

            // ---- it adapts (at each break, to what the player did most: from behind, shots, parries) ----
            public const int AdaptAt = 4;
            public const float BackspinAfter = 1.2f, BackspinTell = 0.5f, BackspinR = 2.2f, AdaptSpeed = 1.3f;

            // ---- the moves (tell seconds, reach, half-angle in radians or a line's half-width) ----
            public struct Move { public float Tell, R, Half, Fraction; public bool Line, Spear; public float Len => R; }
            public static readonly Move Quick = new() { Tell = 0.22f, R = 2.3f, Half = 0.8f, Fraction = 0.1f, Spear = true };
            public static readonly Move Quick2 = new() { Tell = 0.14f, R = 2.3f, Half = 0.8f, Fraction = 0.08f, Spear = true };
            public static readonly Move Delayed = new() { Tell = 0.9f, R = 2.8f, Half = 1.1f, Fraction = 0.18f, Spear = true };
            public static readonly Move Feint = new() { Tell = 0.55f, R = 2.8f, Half = 1.1f, Fraction = 0f, Spear = true };
            public static readonly Move Pommel = new() { Tell = 0.3f, R = 1.5f, Half = 0.7f, Fraction = 0.08f, Spear = true };
            public static readonly Move Poke = new() { Tell = 0.45f, R = 4.4f, Half = 0.42f, Fraction = 0.14f, Line = true, Spear = true };
            public static readonly Move Sweep = new() { Tell = 0.6f, R = 2.7f, Half = 1.45f, Fraction = 0.12f, Spear = true };
            public static readonly Move Overhead = new() { Tell = 0.75f, R = 3.8f, Half = 0.5f, Fraction = 0.2f, Line = true, Spear = true };
            public static readonly Move Javelin = new() { Tell = 0.65f, R = 30f, Half = 0.4f, Fraction = 0.2f, Line = true, Spear = true };
            public static readonly Move Jab = new() { Tell = 0.2f, R = 1.7f, Half = 0.6f, Fraction = 0.07f };
            public static readonly Move Hook = new() { Tell = 0.3f, R = 1.8f, Half = 1.0f, Fraction = 0.09f };
            public static readonly Move Haymaker = new() { Tell = 0.6f, R = 2.0f, Half = 0.8f, Fraction = 0.15f };
            public const float PommelStep = 1.2f;

            // ---- damage, as shares of the player's max health ----
            public const float SwingFraction = 0.14f, BashFraction = 0.1f, GrabFraction = 0.18f, ShieldFraction = 0.12f,
                               ChargeFraction = 0.16f, BaseChargeFraction = 0.12f, SlamFraction = 0.14f, ShoveFraction = 0.08f,
                               DashFraction = 0.12f, SpinFraction = 0.16f, BackspinFraction = 0.1f;

            // ---- the look ----
            /// <summary>Texels a unit: THE PLAYER'S DENSITY (the user, 2026-12-05 - Locomotion8.ArenaTexelsPerUnit),
            /// twice the earlier bosses'. Poses are painted once into cached sprites, never every frame.</summary>
            public const float Ppu = 112.5f;
            /// <summary>Texels a rig unit (the look page's U): its 2.28-unit figure stands 232 texels to the helm,
            /// Icarus's height (116 texels at his 56.25) - about 2.06 world units.</summary>
            public const float RigTexels = 102f;
            public const float DeathFall = 1.2f;
        }
    }
}
