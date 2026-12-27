namespace Convergence.Core
{
    /// <summary>
    /// REFINE (EXCHANGE-DEPTH.md 10-13): what a reshape held can be raised to, three each, in the reshapes' own order. A step only
    /// makes its reshape's ONE rule matter more; one taken shuts the other two. Append only: a run saves it.
    /// </summary>
    public enum ReshapeStep
    {
        None,
        Brimming, ThickOfIt, NoRest,            // Whirl
        LongPoint, SameSpot, ArmsLength,        // Needle
        Untouched, PartingCut, LongStep,        // Dancer
        Deeper, PassedOn, Ripe,                 // Marks
        Patience, StraightIn, FullMeasure,          // One Stroke
        Restless, HardHome, QuickHands,         // Thrown Blade
        OpenRoad, SecondWind, Carry,            // Charge
        SpringBack, Appetite, LowMark,          // Leap
        TheEye, Fed, Gathering,                 // Whirlwind
        SecondChance, Crescendo, RoundAgain,    // Cadence
    }

    public static partial class Tuning
    {
        public static partial class Reshape
        {
            /// <summary>The step each attack's reshape has been refined to. Saved with the run (GameBootstrap.Doors).</summary>
            public static ReshapeStep LightStep = ReshapeStep.None, HeavyStep = ReshapeStep.None;
            /// <summary>Which of the three (1-3) a run begins with when the doors are off: the Editor menu's pick, or the phone
            /// test page's; 0 none.</summary>
            public static int DevLightStep, DevHeavyStep;

            public static bool Has(ReshapeStep s) => LightStep == s || HeavyStep == s;

            // Every number below is mine and unplayed.

            // WHIRL. Brimming: a full meter makes the turns hit this much harder (spend it, or keep it?). Thick of It: each body past
            // the first in one turn. No Rest: a third turn on this many starts the next string at once.
            public const float BrimmingMul = 1.5f, ThickPerBody = 0.12f;
            public const int ThickMost = 5, NoRestBodies = 2;

            // NEEDLE. Long Point: further still. Same Spot: each tip hit in a row on one body. Arm's Length: anything nearer than the
            // tip is put out to this share of the reach.
            public const float LongPointReach = 0.6f, SameSpotStep = 0.25f, ArmsLengthTo = 0.82f;
            public const int SameSpotMost = 4;
            public static float NeedleReachNow => NeedleReach + (Has(ReshapeStep.LongPoint) ? LongPointReach : 0f);

            // DANCER. Parting Cut: as the dance ends, each body in it takes this many basics for every body in it.
            public const float PartingPerBody = 0.35f, LongStepReach = 1.7f;
            public const int LongStepMost = 10;
            public static float DanceReachNow => DanceReach + (Has(ReshapeStep.LongStep) ? LongStepReach : 0f);
            public static int DanceMostNow => Has(ReshapeStep.LongStep) ? LongStepMost : DanceMost;

            // MARKS. Deeper: the most a body holds. Passed On: how far a dead body's cuts jump. Ripe: a body holding its most.
            public const int DeeperCap = 14;
            public const float PassedOnReach = 4.5f, RipeMul = 1.6f;
            public static int MarksCapNow => Has(ReshapeStep.Deeper) ? DeeperCap : MarksCap;

            // ONE STROKE. Patience: seconds since the last stroke at which waiting starts to pay, and where it stops; what it pays.
            // Straight In: this soon after the dash or guard the cut has no wait at the top. Full Measure: the charge it fills.
            public const float PatienceFrom = 2.2f, PatienceTo = 5.0f, PatienceMul = 1.8f, StraightInSeconds = 0.6f, FullMeasure = 1.5f;

            // THROWN BLADE. Restless: standing, it cuts everything this near, this often, for so many basics. Hard Home: the way back
            // against the throw. Quick Hands: walked to, the next throw is ready at once for this long.
            public const float RestlessRadius = 1.25f, RestlessEvery = 0.55f, RestlessDamage = 0.45f, HardHomeShare = 1.25f, QuickHandsSeconds = 2.5f;

            // CHARGE. Open Road: how far, and what the end of it is worth. Second Wind: a run started this soon after another keeps
            // its run-up, up to this many times a full one.
            public const float OpenRoadFar = 6.4f, OpenRoadLong = 2.6f, SecondWindSeconds = 1.4f, SecondWindMost = 1.5f;
            public static float ChargeFarNow => Has(ReshapeStep.OpenRoad) ? OpenRoadFar : ChargeFar;
            public static float ChargeLongNow => Has(ReshapeStep.OpenRoad) ? OpenRoadLong : ChargeLong;

            // LEAP. Spring Back: no kill carries you this far off, and this long until you can act. Appetite: each kill in a row.
            // Low Mark: a leap finishes anything but a boss under this share of its health.
            public const float SpringBackFar = 1.8f, SpringBackSeconds = 0.18f, AppetiteStep = 0.25f, LowMarkShare = 0.25f;
            public const int AppetiteMost = 4;

            // WHIRLWIND. The Eye: each turn draws bodies in from this far past its reach, by this much. Fed: the meter each body
            // struck gives back, and the most a turn does (a turn costs WhirlDrain x its seconds, about 0.4). Gathering: each turn on.
            public const float EyeReach = 1.6f, EyePull = 0.6f, FedPerBody = 0.10f, FedMost = 0.32f, GatheringStep = 0.10f;
            public const int GatheringMost = 10;

            // CADENCE. Crescendo: each beat's further reach, and the finale's damage in place of CadenceFinaleShare.
            public const float CrescendoReach = 0.18f, CrescendoFinale = 2.0f;
        }
    }
}
