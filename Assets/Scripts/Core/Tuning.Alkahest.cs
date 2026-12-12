namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// THE ALKAHEST (the user's "Jelly", 2026-11-30; fight mock 10 and look 3 approved 2026-12-03 -
        /// BOSSES-PLANNED.md "The Jelly", BOSSES.md "The Alkahest"). A body of one element that floats over the
        /// player and slams down; the floor is the four elements in the alchemical square and it can be hurt only
        /// from the quarter of its OPPOSITE. Numbers are the mock's, carried into the room's units (the arena IS
        /// the mock's 24 x 14); every one is unplayed. Bands index 0..4.
        /// </summary>
        public static class Alkahest
        {
            public const float Hp = 840f;    // the shared base, through FloorDifficulty.BossHp
            public const int TopBand = 4;

            // ---- the body ----
            /// <summary>Its radius (the look pick "bigger", 2.0 from the mock's 1.6); each half's after the split.</summary>
            public const float R = 2.0f, RSplit = 1.44f;
            /// <summary>It shrinks as it wears (the look pick): at no health it would be this much smaller. The
            /// target shrinks with it; the slam's reach does not.</summary>
            public const float WearShrink = 0.25f;
            /// <summary>How the body is drawn: texels a unit - the player's density (the redraw, 2026-12-12).</summary>
            public const float Ppu = 112.5f;
            /// <summary>The inside (its moving element) is painted at Ppu / this, for cost: it is repainted many times a
            /// second. 1 would match the skin; check the phone's frame first.</summary>
            public const float InsideDiv = 2f;
            /// <summary>The gel: its opacity in the clear middle and how much milk thickens toward the rim (the Drop).</summary>
            public const float GelClear = 0.1f, GelMilk = 0.6f;
            /// <summary>Beads of moisture on the skin.</summary>
            public const int Beads = 40;

            // ---- the matter (redesign rounds 2-4) ----
            /// <summary>THE ATTACK STATE builds through the chase (the user's pick): this much of it while it gathers,
            /// the rest over the float until the lock, where it is whole; it lets go at the last landing of a set.</summary>
            public const float AtkAtGather = 0.15f;
            /// <summary>At that landing it falls into the state its opposite forces (the window), over this long.</summary>
            public const float OpenIn = 0.35f;
            /// <summary>Wear thins the matter (with the shrink): matter left = 1 - this x wear, never under MinThin.</summary>
            public const float WearThin = 0.93f, MinThin = 0.25f;
            /// <summary>Feeding: how long the added matter's splash and ripple show (the fight's Absorb clock).</summary>
            public const float FeedShow = 0.45f;
            /// <summary>THE FALSE FLOURISH: how far it turns toward the false element before it cracks, and how hard.</summary>
            public const float FeintTurn = 0.6f, FeintCrack = 0.7f;
            /// <summary>The inside is repainted this often (its element moving); the shape changes repaint at once.</summary>
            public const float PaintEvery = 1f / 12f;
            /// <summary>What one body's inside may spend painting in a frame (ms); a shape or element change gets three times it.
            /// The skin is painted once per shape, size and element and kept.</summary>
            public const float PaintBudgetMs = 2.5f;
            /// <summary>What painting the skins it will need may spend a frame while it waits (ms).</summary>
            public const float WarmMs = 2.5f;

            /// <summary>The floor's first seconds: it sits still, so the player can walk in and read the square.</summary>
            public const float StartPause = 2f;

            // ---- the window ----
            /// <summary>Open this long after the last slam of a set lands.</summary>
            public const float Window = 5.5f;
            /// <summary>One window takes at most this share of max health (the shared cap's job, per body).</summary>
            public const float Cap = 0.3f;
            /// <summary>A blow from any quarter but the opposite's HEALS this share of it instead.</summary>
            public const float Heal = 0.6f;

            // ---- the flourish: as a window closes it changes element BEFORE it chases (the user's fix, round 4) ----
            public static readonly float[] Flourish = { 0.9f, 0.9f, 0.9f, 0.9f, 0.6f };
            /// <summary>THE FALSE FLOURISH (band 3+): it flares a false element, then shows its real one this long in.</summary>
            public const int FeintFromBand = 3;
            public const float FeintChance = 0.4f, FeintFlip = 0.55f;

            // ---- the chase and the slam ----
            public const float Gather = 0.7f;
            public static readonly float[] Float = { 1.6f, 1.6f, 1.6f, 1.2f, 1.2f };
            /// <summary>The last part of the float: the disc is down and it no longer follows.</summary>
            public const float Lock = 0.6f, Drop = 0.22f, Splat = 0.35f;
            public const float FloatSpeed = 5.5f, LockedSpeed = 8.8f, FloatHeight = 3.2f;
            /// <summary>The slam's reach (the red disc) and the bludgeon's half-width - the same (the user's note).</summary>
            public const float Reach = 2.75f;
            /// <summary>Slams in a row before the window, by band.</summary>
            public static readonly int[] Slams = { 1, 1, 2, 2, 3 };
            /// <summary>Locked on a player in a WRONG quarter, the slam is wider and harder (the user's pick).</summary>
            public static readonly float[] WideMul = { 1f, 1.15f, 1.3f, 1.45f, 1.6f };
            public static readonly float[] WrongMul = { 1f, 1.3f, 1.6f, 1.9f, 2.2f };

            // ---- mechanic hits: shares of the player's max health, mitigated (Boss rule 3) ----
            public const float SlamFraction = 0.18f, SpikeFraction = 0.12f, ShardFraction = 0.07f, PuddleFraction = 0.06f;
            public const float Knockback = 3f;

            // ---- the spikes ----
            /// <summary>A slam may be SPIKED (band 1+): the bludgeon bristles at the lock and 8 fly out on landing.</summary>
            public static readonly float[] SpikeChance = { 0f, 0.3f, 0.4f, 0.5f, 0.6f };
            public const int Spikes = 8;
            public const float SpikeSpeed = 7f, SpikeLife = 1.6f, SpikeHit = 1.1f;
            /// <summary>SPLINTERING (band 4): in turn round the ring each spike cracks and bursts into shards aimed at
            /// the player - the first at SplinterAt, then one every SplinterStep; one reaching a wall bursts there.</summary>
            public const int SplinterFromBand = 4, Shards = 3;
            public const float SplinterAt = 0.4f, SplinterStep = 0.08f, SplinterTell = 0.15f;
            public const float ShardFan = 0.2f, ShardHit = 0.6f, ShardSpeed = 6f, ShardLife = 1.6f;

            // ---- the puddles ----
            public const float PuddleR = 2.375f, PuddleLife = 6f;
            /// <summary>Hurt every this long while stood in.</summary>
            public const float PuddleTick = 0.5f;
            /// <summary>From band 2 they last longer as it wears (life x (1 + wear)).</summary>
            public const int LongPuddlesFromBand = 2;

            // ---- the square ----
            /// <summary>The square turns a quarter as each window closes; from band 3 once more mid-window.</summary>
            public const int TurnMidFromBand = 3;
            public const float TurnAt = 0.45f, TurnTell = 1.5f;

            // ---- the split (band 4) ----
            public const int SplitFromBand = 4;
            public const float SplitAt = 0.5f, SplitApart = 1.4f;

            // ---- the look ----
            /// <summary>The light each body gives, by element: fire, water, earth, air (ElementType's order).</summary>
            public static readonly string[] Hex = { "ef7a45", "5aa3e8", "9fb04a", "d9eef5" };
            public static readonly string[] HexDark = { "6e2612", "163a64", "343a18", "46606c" };
            public const float GlowRadius = 3.2f, GlowIntensity = 0.55f;
            /// <summary>THE ARENA'S OWN LIGHT (the user's call, 2026-12-03 - the biome's pools of light read as more
            /// circles on a floor already marked in quarters): every light the floor brought is put out and the room is lit
            /// evenly at this darkness (0 bright .. 1 black), so only its own bodies cast coloured light.</summary>
            public const float RoomDarkness = 0.2f;
            /// <summary>The death: the skin cracks this long, then bursts; what was inside spills and stays.</summary>
            public const float DeathCrack = 1.2f, DeathBurst = 1.4f;
            /// <summary>Before the crack it DISSOLVES ITSELF (the user's pick): the colour bleeds out into the gel this long.</summary>
            public const float DeathDissolve = 1.1f;
            /// <summary>The burst: shards of the skin flying out, how many a body, how fast, how long they fall.</summary>
            public const int BurstShards = 14;
            public const float BurstSpeed = 3.2f, BurstLife = 0.7f;
        }
    }
}
