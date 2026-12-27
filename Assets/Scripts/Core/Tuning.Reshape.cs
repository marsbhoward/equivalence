namespace Convergence.Core
{
    /// <summary>What a LIGHT is, reshaped (EXCHANGE-DEPTH.md 12). Append only: a run will save it.</summary>
    public enum LightReshape
    {
        None, Whirl, Needle, Dancer, Marks, OneStroke,
        Catch, Lodged, DownTheLine, TossUp,             // discs
        Planted, WeakSide, OnTheBeat, CountedArrows,    // the bow
    }
    /// <summary>What a HEAVY is, reshaped (EXCHANGE-DEPTH.md 12). Append only: a run will save it.</summary>
    public enum HeavyReshape
    {
        None, ThrownBlade, Charge, Leap, Whirlwind, Cadence,
        Grindstone, Saw, InStep,                        // discs
        Fuse, Gate, Nerve,                              // the bow
    }

    public static partial class Tuning
    {
        /// <summary>
        /// THE RESHAPES (EXCHANGE-DEPTH.md 12): a deal that changes what an attack asks of the player, not how much
        /// it hits for. A PROTOTYPE on the greatsword, only while CombatDepth is on: picked from the Editor menu
        /// (Convergence/Dev/Light Reshape, Heavy Reshape), or given by a door (GameBootstrap.Doors). Every number is mine and unplayed.
        /// </summary>
        public static partial class Reshape
        {
            /// <summary>The one held now. Saved with the run (GameBootstrap.Doors).</summary>
            public static LightReshape Light = LightReshape.None;
            public static HeavyReshape Heavy = HeavyReshape.None;
            /// <summary>What a run begins with when the doors are off: the Editor menu's pick, or the phone test page's.</summary>
            public static LightReshape DevLight = LightReshape.None;
            public static HeavyReshape DevHeavy = HeavyReshape.None;

            // ---- CADENCE: a perfect release leads straight into another heavy, each charging faster ----
            /// <summary>Seconds to full charge, beat by beat; the last beat is the finale. The perfect window is
            /// every heavy's (CombatDepth.PerfectWindow): only the wait before it shrinks.</summary>
            public static readonly float[] CadenceCharge = { CombatDepth.ChargeSeconds, 0.46f, 0.39f, 0.33f, 0.28f };
            public static int CadenceBeats => CadenceCharge.Length;
            /// <summary>Seconds after a beat's blow lands to press again before the chain lapses (no penalty).</summary>
            public const float CadenceLinkSeconds = 0.75f;
            /// <summary>Each beat's damage against the same heavy unshaped, and the finale's: five beats come far
            /// quicker than five heavies.</summary>
            public const float CadenceBeatShare = 0.6f, CadenceFinaleShare = 1.5f;
            /// <summary>The perfect bell's pitch, beat by beat: up a five-note scale to the octave.</summary>
            public static readonly float[] CadenceNotes = { 1f, 1.125f, 1.25f, 1.5f, 2f };
            /// <summary>A beat missed: this long before anything can be swung again. A dash is still allowed.</summary>
            public const float CadenceStumble = 0.5f;

            // ---- MARKS: a light barely hurts but leaves a cut on each body it hits; a heavy that lands opens every cut ----
            /// <summary>A light's share of its damage; the cuts it leaves, and the light combo's last hit; the most a body holds.</summary>
            public const float MarksLightShare = 0.35f;
            public const int MarksPerLight = 1, MarksPerEnder = 2, MarksCap = 8;
            /// <summary>What each cut is worth opened, in basics; a perfect heavy opens them harder (CombatDepth.PerfectMul).</summary>
            public const float MarksCutDamage = 0.8f;
            /// <summary>Seconds without a new cut before a body's close, and the gap between one body opening and the next.</summary>
            public const float MarksSeconds = 9f, MarksOpenGap = 0.07f;

            // ---- NEEDLE: every light is a long thrust, and only its tip hits hard ----
            /// <summary>Further than a cut reaches, units; the thrust's width; where the tip starts, as a share of the reach.</summary>
            public const float NeedleReach = 0.7f, NeedleWidth = 0.7f, NeedleTipFrom = 0.62f;
            /// <summary>A body at the tip, and one nearer than it.</summary>
            public const float NeedleTip = 1.5f, NeedleNear = 0.4f;

            // ---- THROWN BLADE: every heavy throws the sword, and it stays where it lands ----
            /// <summary>How far, let go at once and at full charge; a perfect release's extra; out and home, units a second.</summary>
            public const float ThrowNear = 2.4f, ThrowFar = 5.0f, ThrowPerfect = 0.8f, ThrowSpeed = 17f, RecallSpeed = 24f;
            /// <summary>What the way home does against the throw, and each body past the first on one way.</summary>
            public const float RecallShare = 0.6f, ThrowKeep = 0.78f, ThrowRadius = 0.55f;
            /// <summary>Walk this near and the sword is pulled out with a rising cut worth this many basics.</summary>
            public const float FetchRadius = 0.75f, FetchDamage = 3.0f;
            /// <summary>The throw's swing, in the harness's seconds.</summary>
            public const float ThrowWindow = 0.8f;

            // ---- WHIRLWIND: a heavy held on past full spins for as long as the art meter lasts ----
            /// <summary>Charges of the meter a second; seconds a turn (0.36 was "a touch too fast, makes it hard to read",
            /// the user, 2026-12-23); each turn's damage to every body round, in basics.</summary>
            public const float WhirlDrain = 0.8f, WhirlTurn = 0.50f, WhirlDamage = 1.4f;
            /// <summary>Attack speed never turns it quicker than this; what it is owed past that goes into the damage.</summary>
            public const float WhirlTurnLeast = 0.44f;
            /// <summary>The feet while it spins, against the walk; the reach against a cut's; the least meter that starts one; the
            /// breath after it.</summary>
            public const float WhirlMoveShare = 0.8f, WhirlReach = -0.2f, WhirlLeast = 0.15f, WhirlAfter = 0.3f;

            // ---- ONE STROKE (light): one slow big cut in place of the three ----
            /// <summary>What it is worth in basics (a whole light combo: 3.8); its swing against a light's; the wait before the
            /// next. It fills the meter a whole combo's charge, and a heavy straight after it is the second one.</summary>
            public const float StrokeDamage = 4.8f, StrokeInterval = 1.35f, StrokePause = 0.95f;
            /// <summary>Held at the top of its wind-up this long, seconds: the opening has to be there.</summary>
            public const float StrokeGather = 0.34f;

            // ---- WHIRL (light): every light a full turn; what fills the meter is the bodies struck ----
            /// <summary>Each body's share of a light; its share of a charge (a plain light fills 1/3); the reach against a cut's.
            /// Raised from 0.75 and 0.17 (2026-12-26, the play bot): every sword cut sweeps, so the turn has to earn its keep from
            /// the second body on, not the third; and wider than a cut (was -0.1), or it finds no more bodies than one does.</summary>
            public const float TurnShare = 0.9f, TurnFill = 0.25f, TurnReach = 0.3f;

            // ---- DANCER (light): each light runs through a body to its far side; a new body each time keeps it going ----
            /// <summary>How far away a body may be danced to; how far past it the pass ends; a pass with nobody there.</summary>
            public const float DanceReach = 3.8f, DancePast = 1.05f, DanceIdle = 0.7f;
            public const float DanceSeconds = 0.17f, DanceWidth = 0.75f;
            /// <summary>A body already danced through takes this much; each new one after the first adds this, up to so many.</summary>
            public const float DanceAgain = 0.6f, DanceStep = 0.15f;
            public const int DanceMost = 6;
            /// <summary>After a pass, before the next; the wait once the dance is over.</summary>
            public const float DanceRest = 0.10f, DancePause = 0.55f;

            // ---- CHARGE (heavy): a run down a line; the further it has run when it meets a body, the harder it hits ----
            /// <summary>How far, let go at once and at full charge; a perfect release's extra; units a second.</summary>
            public const float ChargeNear = 1.4f, ChargeFar = 4.4f, ChargePerfect = 0.8f, ChargeSpeed = 11.5f;
            /// <summary>A body met with no run-up, and one met after ChargeFar of it, against a heavy. In between by the distance.</summary>
            public const float ChargeShort = 0.45f, ChargeLong = 1.9f;
            /// <summary>The point's reach ahead of the feet, the line's half width, the breath at its end.</summary>
            public const float ChargePoint = 0.75f, ChargeHalf = 0.55f, ChargeRest = 0.28f;

            // ---- LEAP (heavy): onto a body; a kill lets the next leap go at once, none leaves you stuck ----
            /// <summary>How far, let go at once and at full charge; a perfect release's extra; the seconds in the air and the height.</summary>
            public const float LeapNear = 1.6f, LeapFar = 3.4f, LeapPerfect = 0.6f, LeapAir = 0.46f, LeapPeak = 1.05f;
            /// <summary>The landing's reach against a cut's, and its damage in basics.</summary>
            public const float LeapReach = -0.3f, LeapDamage = 2.6f;
            /// <summary>No kill: held this long (a dash still goes). A kill: this long to press again.</summary>
            public const float LeapStuck = 0.5f, LeapFreeSeconds = 1.1f;
        }
    }
}
