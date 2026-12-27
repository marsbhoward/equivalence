namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// THE DISCS' AND THE BOW'S RESHAPES (EXCHANGE-DEPTH.md 19), rough, the user's picks of 2026-12-27. Every number is
        /// mine and unplayed; damage is in basics of the thing it replaces (a light throw, a shot) unless it says otherwise.
        /// </summary>
        public static partial class Reshape
        {
            // ==== DISCS, LIGHTS ====

            // ---- CATCH: press as the disc comes home and the next throw leaves at once, harder each time ----
            /// <summary>Seconds the disc takes to come home (the ring closes on the hand in just that long): the first
            /// throw's, less this much a catch, never under the least.</summary>
            public const float CatchHome = 0.46f, CatchHomeStep = 0.035f, CatchHomeLeast = 0.30f;
            /// <summary>The press counts this long before it reaches the hand, and this long after.</summary>
            public const float CatchBefore = 0.13f, CatchAfter = 0.06f;
            /// <summary>Each catch running adds this to the throw, up to so many; how much quicker the arm goes.</summary>
            public const float CatchStep = 0.2f, CatchPace = 1.7f;
            public const int CatchMost = 4;
            /// <summary>A press off its moment: the disc is caught badly, and the player braces this long, the feet at this share.</summary>
            public const float BraceSeconds = 0.55f, BraceMoveShare = 0.2f, BraceBack = 0.35f;

            // ---- LODGED: discs stay where they stop; holding a heavy calls them all home ----
            /// <summary>A throw's share; what a disc coming home does to each body on its way (the one it stood in too).</summary>
            public const float LodgedLightShare = 0.5f, LodgedHomeShare = 1.1f;
            /// <summary>The most out at once (the oldest comes home for the next); units a second home; how near a body is met.</summary>
            public const int LodgedMost = 6;
            public const float LodgedHomeSpeed = 20f, LodgedRadius = 0.42f;

            // ---- DOWN THE LINE: through everyone in its path, harder with each ----
            /// <summary>The first body's share, what each one after adds, the most; the reach against a throw's; its half width.</summary>
            public const float LineFirst = 0.55f, LineStep = 0.65f, LineMost = 3.0f, LineReach = 1.4f, LineHalf = 0.42f;

            // ---- TOSS UP: a hit bounces the disc high; stand on the ring where it falls and it goes again, harder ----
            /// <summary>Seconds in the air, how high, how near the ring's middle is standing on it.</summary>
            public const float TossAir = 1.0f, TossHigh = 1.9f, TossNear = 0.62f;
            /// <summary>How far from the player it comes down; what each toss running adds, up to so many.</summary>
            public const float TossMin = 0.9f, TossMax = 1.8f, TossStep = 0.45f;
            public const int TossMost = 5;
            /// <summary>Missed: it lies this long, then comes back to the hand.</summary>
            public const float TossLies = 0.7f;

            /// <summary>With a disc left out by a heavy, the other hand throws at this pace.</summary>
            public const float OneHandPace = 0.74f;

            // ==== DISCS, HEAVIES ====

            /// <summary>A placed disc's flight out, and home.</summary>
            public const float PlaceSpeed = 14f, PlaceHomeSpeed = 20f;

            // ---- GRINDSTONE: one disc left spinning on the floor ----
            /// <summary>How far it can be sent, let go at once and at full charge; its radius; a cut's worth, in basics, and the
            /// seconds between them; how near to walk to take it back.</summary>
            public const float GrindNear = 1.6f, GrindFar = 3.6f, GrindRadius = 0.8f, GrindDamage = 0.55f, GrindEvery = 0.42f, GrindFetch = 0.55f;

            // ---- SAW: both discs grind where they were placed for as long as attack is held ----
            /// <summary>How far ahead they are set when nobody is near; a target within this is set upon.</summary>
            public const float SawAhead = 1.0f, SawReach = 2.0f, SawRadius = 0.75f;
            /// <summary>A beat's worth in basics, what each beat running adds, the most; what anyone past the first takes of it.</summary>
            public const float SawFirst = 0.4f, SawStep = 0.13f, SawMost = 1.5f, SawOthers = 0.5f;
            public const float SawEvery = 0.32f, SawLongest = 5f, SawAfter = 0.25f;
            /// <summary>Whoever stands on it walks at this share.</summary>
            public const float SawSlow = 0.45f;
            /// <summary>The beat that fills the art meter as a heavy does.</summary>
            public const int SawFeeds = 3;

            // ---- IN STEP: a disc hangs out ahead and copies the player's steps ----
            /// <summary>How far out, let go at once and at full charge; its steps against the player's; how long it stays.</summary>
            public const float StepNear = 1.3f, StepFar = 2.8f, StepTimes = 2f, StepSeconds = 6f;
            /// <summary>Each pass's worth in basics; how near a body is met; before the same one is met again; the least it must be moving.</summary>
            public const float StepDamage = 1.2f, StepRadius = 0.5f, StepAgain = 0.45f, StepMoving = 1.2f;

            // ==== THE BOW, LIGHTS ====

            // ---- PLANTED: while the feet stay put each shot comes quicker ----
            /// <summary>Each shot's time against the plain one's, shot by shot; the art meter fills by time, not by shot.</summary>
            public static readonly float[] PlantedTime = { 1f, 0.84f, 0.71f, 0.62f, 0.56f, 0.52f, 0.50f };
            public const float PlantedShare = 0.9f;

            // ---- WEAK SIDE: one side of the target glows ----
            /// <summary>From that side; from any other; half its width, degrees; how far round it goes next, least and most.</summary>
            public const float WeakShare = 3.0f, WeakElse = 0.65f, WeakHalf = 45f, WeakTurnMin = 75f, WeakTurnMax = 130f;

            // ---- ON THE BEAT: a ring closes on the player; press as it touches ----
            /// <summary>Seconds a beat; how far off either way still counts; a shot off it.</summary>
            public const float BeatSeconds = 0.78f, BeatWindow = 0.10f, BeatOff = 0.5f;
            /// <summary>What each beat running adds, up to so many.</summary>
            public const float BeatStep = 0.3f;
            public const int BeatMost = 6;

            // ---- COUNTED ARROWS: six, each worth two, that stay where they fall ----
            public const int CountedArrows = 6;
            public const float CountedShare = 2f, CountedFetch = 0.7f;
            /// <summary>How far past the body struck an arrow falls, least and most.</summary>
            public const float CountedPastMin = 0.5f, CountedPastMax = 1.2f;

            // ==== THE BOW, HEAVIES ====

            // ---- FUSE: sticks in a body and goes off later; every light that hits its carrier makes it bigger ----
            /// <summary>Seconds; the arrow's own hit against a full draw's; the blast's; what each light adds of a shot, up to so many.</summary>
            public const float FuseSeconds = 3.2f, FuseHit = 0.2f, FuseBlast = 0.9f, FuseLight = 0.55f;
            public const int FuseMost = 8;
            public const float FuseRadius = 1.35f, FuseRadiusLight = 0.10f;

            // ---- GATE: a gate of light; arrows through it hit twice as hard ----
            /// <summary>How far, let go at once and at full charge, and never past this share of the way to the target; half its
            /// width; how long it stands.</summary>
            public const float GateNear = 1.2f, GateFar = 3.0f, GateShare = 0.55f, GateHalf = 0.8f, GateSeconds = 10f, GateMul = 2f, GateSpeed = 16f;

            // ---- NERVE: the closer the enemy as it is let go, the harder it hits and the further back it is thrown ----
            /// <summary>All of it at this distance or nearer, the least at this one or further.</summary>
            public const float NerveNear = 1.1f, NerveFar = 3.6f, NerveMost = 2.1f, NerveLeast = 0.45f, NerveThrow = 11f;
        }
    }
}
