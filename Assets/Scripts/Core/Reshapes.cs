using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Core
{
    /// <summary>The ten reshapes as a player reads them: a name, and what the attack does now with what it gives up
    /// (EXCHANGE-DEPTH.md 12). Working names.</summary>
    public static class Reshapes
    {
        public static string Name(LightReshape l) => l switch
        {
            LightReshape.Whirl => "Whirl", LightReshape.Needle => "Needle", LightReshape.Dancer => "Dancer",
            LightReshape.Marks => "Marks", LightReshape.OneStroke => "One Stroke",
            LightReshape.Catch => "Catch", LightReshape.Lodged => "Lodged", LightReshape.DownTheLine => "Down the Line", LightReshape.TossUp => "Toss Up",
            LightReshape.Planted => "Planted", LightReshape.WeakSide => "Weak Side", LightReshape.OnTheBeat => "On the Beat",
            LightReshape.CountedArrows => "Counted Arrows", _ => "",
        };

        public static string Name(HeavyReshape h) => h switch
        {
            HeavyReshape.ThrownBlade => "Thrown Blade", HeavyReshape.Charge => "Charge", HeavyReshape.Leap => "Leap",
            HeavyReshape.Whirlwind => "Whirlwind", HeavyReshape.Cadence => "Cadence",
            HeavyReshape.Grindstone => "Grindstone", HeavyReshape.Saw => "Saw", HeavyReshape.InStep => "In Step",
            HeavyReshape.Fuse => "Fuse", HeavyReshape.Gate => "Gate", HeavyReshape.Nerve => "Nerve", _ => "",
        };

        /// <summary>Whose attack it reshapes. The doors offer a class its own only.</summary>
        public static Art.Gear.WeaponClass ClassOf(LightReshape l) => l >= LightReshape.Planted ? Art.Gear.WeaponClass.Bow
            : l >= LightReshape.Catch ? Art.Gear.WeaponClass.Disc : Art.Gear.WeaponClass.Greatsword;
        public static Art.Gear.WeaponClass ClassOf(HeavyReshape h) => h >= HeavyReshape.Fuse ? Art.Gear.WeaponClass.Bow
            : h >= HeavyReshape.Grindstone ? Art.Gear.WeaponClass.Disc : Art.Gear.WeaponClass.Greatsword;

        // ---- Refine: the three steps of each, one of which it can be raised to ----

        public static ReshapeStep[] Steps(LightReshape l) => l switch
        {
            LightReshape.Whirl => new[] { ReshapeStep.Brimming, ReshapeStep.ThickOfIt, ReshapeStep.NoRest },
            LightReshape.Needle => new[] { ReshapeStep.LongPoint, ReshapeStep.SameSpot, ReshapeStep.ArmsLength },
            LightReshape.Dancer => new[] { ReshapeStep.Untouched, ReshapeStep.PartingCut, ReshapeStep.LongStep },
            LightReshape.Marks => new[] { ReshapeStep.Deeper, ReshapeStep.PassedOn, ReshapeStep.Ripe },
            LightReshape.OneStroke => new[] { ReshapeStep.Patience, ReshapeStep.StraightIn, ReshapeStep.FullMeasure },
            _ => System.Array.Empty<ReshapeStep>(),
        };

        public static ReshapeStep[] Steps(HeavyReshape h) => h switch
        {
            HeavyReshape.ThrownBlade => new[] { ReshapeStep.Restless, ReshapeStep.HardHome, ReshapeStep.QuickHands },
            HeavyReshape.Charge => new[] { ReshapeStep.OpenRoad, ReshapeStep.SecondWind, ReshapeStep.Carry },
            HeavyReshape.Leap => new[] { ReshapeStep.SpringBack, ReshapeStep.Appetite, ReshapeStep.LowMark },
            HeavyReshape.Whirlwind => new[] { ReshapeStep.TheEye, ReshapeStep.Fed, ReshapeStep.Gathering },
            HeavyReshape.Cadence => new[] { ReshapeStep.SecondChance, ReshapeStep.Crescendo, ReshapeStep.RoundAgain },
            _ => System.Array.Empty<ReshapeStep>(),
        };

        /// <summary>The first, second or third step of a reshape by number; None for 0 or past them.</summary>
        public static ReshapeStep StepAt(ReshapeStep[] steps, int n) => n >= 1 && n <= steps.Length ? steps[n - 1] : ReshapeStep.None;

        public static string Name(ReshapeStep s) => s switch
        {
            ReshapeStep.Brimming => "Brimming", ReshapeStep.ThickOfIt => "Thick of It", ReshapeStep.NoRest => "No Rest",
            ReshapeStep.LongPoint => "Long Point", ReshapeStep.SameSpot => "Same Spot", ReshapeStep.ArmsLength => "Arm's Length",
            ReshapeStep.Untouched => "Untouched", ReshapeStep.PartingCut => "Parting Cut", ReshapeStep.LongStep => "Long Step",
            ReshapeStep.Deeper => "Deeper", ReshapeStep.PassedOn => "Passed On", ReshapeStep.Ripe => "Ripe",
            ReshapeStep.Patience => "Patience", ReshapeStep.StraightIn => "Straight In", ReshapeStep.FullMeasure => "Full Measure",
            ReshapeStep.Restless => "Restless", ReshapeStep.HardHome => "Hard Home", ReshapeStep.QuickHands => "Quick Hands",
            ReshapeStep.OpenRoad => "Open Road", ReshapeStep.SecondWind => "Second Wind", ReshapeStep.Carry => "Carry",
            ReshapeStep.SpringBack => "Spring Back", ReshapeStep.Appetite => "Appetite", ReshapeStep.LowMark => "Low Mark",
            ReshapeStep.TheEye => "The Eye", ReshapeStep.Fed => "Fed", ReshapeStep.Gathering => "Gathering",
            ReshapeStep.SecondChance => "Second Chance", ReshapeStep.Crescendo => "Crescendo", ReshapeStep.RoundAgain => "Round Again",
            _ => "",
        };

        static string Pct(float k) => UnityEngine.Mathf.RoundToInt(k * 100f) + "%";

        public static string Text(ReshapeStep s) => s switch
        {
            ReshapeStep.Brimming => $"While your art meter is full, your turns hit {Pct(R.BrimmingMul - 1f)} harder.",
            ReshapeStep.ThickOfIt => $"A turn hits {Pct(R.ThickPerBody)} harder for each enemy it strikes past the first.",
            ReshapeStep.NoRest => "A third turn that strikes two or more enemies leads straight into the next, with no pause.",
            ReshapeStep.LongPoint => "Your thrusts reach further.",
            ReshapeStep.SameSpot => $"Each tip hit in a row on one enemy lands {Pct(R.SameSpotStep)} harder, up to {Pct(R.SameSpotStep * R.SameSpotMost)}. A close hit starts it over.",
            ReshapeStep.ArmsLength => "Anything you strike too close is pushed out to the tip.",
            ReshapeStep.Untouched => "Nothing can hit you while you pass through an enemy.",
            ReshapeStep.PartingCut => "When the dance ends, everyone you passed through is cut again, harder the more there were.",
            ReshapeStep.LongStep => "You pass to enemies much further away, and each new one keeps adding damage for longer.",
            ReshapeStep.Deeper => $"An enemy can hold {R.DeeperCap} cuts, up from {R.MarksCap}.",
            ReshapeStep.PassedOn => "When an enemy with cuts dies, its cuts jump to the nearest one.",
            ReshapeStep.Ripe => $"An enemy holding all the cuts it can takes {Pct(R.RipeMul - 1f)} more when they open.",
            ReshapeStep.Patience => $"The longer you wait between strokes, the harder the next one lands, up to {Pct(R.PatienceMul - 1f)}.",
            ReshapeStep.StraightIn => "Right after your dash or guard, the stroke comes out with no wind-up.",
            ReshapeStep.FullMeasure => "The stroke fills half as much of your art meter again.",
            ReshapeStep.Restless => "While the sword stands in the ground it keeps cutting whoever is near it.",
            ReshapeStep.HardHome => "The sword hits harder coming home than it did going out.",
            ReshapeStep.QuickHands => "Walk to the sword and pull it out, and your next throw is ready at once.",
            ReshapeStep.OpenRoad => "You can run much further, and the end of a long run hits harder still.",
            ReshapeStep.SecondWind => "Start another run soon after one ends and it keeps the run-up you had.",
            ReshapeStep.Carry => "Enemies you run through are carried to the end of the line with you.",
            ReshapeStep.SpringBack => "A leap that kills nobody springs you back out, in place of leaving you stuck.",
            ReshapeStep.Appetite => $"Each kill in a row makes the next leap hit {Pct(R.AppetiteStep)} harder, up to {Pct(R.AppetiteStep * R.AppetiteMost)}.",
            ReshapeStep.LowMark => $"A leap kills any enemy under {Pct(R.LowMarkShare)} health. Bosses are spared.",
            ReshapeStep.TheEye => "Each turn draws nearby enemies in.",
            ReshapeStep.Fed => "Each enemy a turn strikes gives back a little of your art meter.",
            ReshapeStep.Gathering => $"Each turn hits {Pct(R.GatheringStep)} harder than the one before, up to {Pct(R.GatheringStep * R.GatheringMost)}.",
            ReshapeStep.SecondChance => "The first heavy you miss in a chain doesn't end it.",
            ReshapeStep.Crescendo => "Each heavy in the chain reaches further than the last, and the fifth hits much harder.",
            ReshapeStep.RoundAgain => "A perfect fifth heavy leads back to the second, and the chain goes on.",
            _ => "",
        };

        public static string Text(LightReshape l) => $"{Does(l)} {Gives(l)}";
        public static string Text(HeavyReshape h) => $"{Does(h)} {Gives(h)}";

        /// <summary>What the attack does now; <see cref="Gives(LightReshape)"/> is what it gives up for it.</summary>
        public static string Does(LightReshape l) => l switch
        {
            LightReshape.Whirl => "Every light is a full turn. Each enemy it strikes fills your art meter.",
            LightReshape.Needle => "Lights are long thrusts down a line. The tip hits hard.",
            LightReshape.Dancer => "Each light runs you through an enemy. Keep finding a new one and the combo never ends.",
            LightReshape.Marks => "Lights leave cuts. The next heavy that lands opens every cut in the room.",
            LightReshape.OneStroke => "One slow, heavy cut in place of three. It fills a whole charge of your art meter.",
            LightReshape.Catch => "Press as a disc comes home and the next throw leaves at once, harder each time.",
            LightReshape.Lodged => "Discs stay where they stop. Hold a heavy to call them all home through everyone on the way.",
            LightReshape.DownTheLine => "Discs fly through everyone in their path, hitting each one harder than the last.",
            LightReshape.TossUp => "A disc that hits bounces high. Stand on the ring where it falls and it goes out again, harder each time.",
            LightReshape.Planted => "While your feet stay put, each arrow comes quicker than the last.",
            LightReshape.WeakSide => "One side of your target glows. An arrow from that side hits far harder, and then the glow moves.",
            LightReshape.OnTheBeat => "A ring closes on you in a steady beat. Shoot as it touches and each arrow hits harder than the last.",
            LightReshape.CountedArrows => $"You carry {R.CountedArrows} arrows. Each hits like two, and stays where it falls until you walk over it.",
            _ => "",
        };

        public static string Gives(LightReshape l) => l switch
        {
            LightReshape.Whirl => "A turn hits softer than a cut.",
            LightReshape.Needle => "Anything nearer is barely scratched.",
            LightReshape.Dancer => "Against a lone enemy it stops at three.",
            LightReshape.Marks => "The lights themselves do little.",
            LightReshape.OneStroke => "A long wait before the next one.",
            LightReshape.Catch => "Press at the wrong moment and you have to brace for a beat.",
            LightReshape.Lodged => "The throws themselves do little.",
            LightReshape.DownTheLine => "The first one in the row barely feels it.",
            LightReshape.TossUp => "It falls where it likes. Miss it and you start over.",
            LightReshape.Planted => "One step and you start over.",
            LightReshape.WeakSide => "From anywhere else it hits softer.",
            LightReshape.OnTheBeat => "Shoot off the beat, or skip one, and you start over.",
            LightReshape.CountedArrows => "Run out and you have to go and get them.",
            _ => "",
        };

        public static string Does(HeavyReshape h) => h switch
        {
            HeavyReshape.ThrownBlade => "Heavies throw the sword, and it stays where it lands. Attack calls it back.",
            HeavyReshape.Charge => "Heavies run you down a line through everyone. The further you run, the harder it hits.",
            HeavyReshape.Leap => "Heavies leap onto an enemy. A kill lets you leap again at once.",
            HeavyReshape.Whirlwind => "Hold a heavy past its moment to spin while you walk.",
            HeavyReshape.Cadence => "A perfect heavy leads straight into another, five in all, each quicker.",
            HeavyReshape.Grindstone => "Heavies leave a disc spinning on the floor, cutting whoever stands on it. Walk over it to take it back.",
            HeavyReshape.Saw => "Hold and both discs grind where you placed them, harder every beat, while you walk.",
            HeavyReshape.InStep => "Heavies hang a disc in the air. It copies your steps at twice the distance, cutting whoever it passes.",
            HeavyReshape.Fuse => "A heavy arrow sticks in an enemy and goes off a few seconds later. Every light that hits its carrier makes the blast bigger.",
            HeavyReshape.Gate => "Heavies stand a gate of light. Arrows you shoot through it hit twice as hard.",
            HeavyReshape.Nerve => "The closer an enemy is when you let go, the harder the heavy hits and the further it throws them.",
            _ => "",
        };

        public static string Gives(HeavyReshape h) => h switch
        {
            HeavyReshape.ThrownBlade => "Until then your hands are empty.",
            HeavyReshape.Charge => "Up close it does little.",
            HeavyReshape.Leap => "Without a kill you are stuck for a moment.",
            HeavyReshape.Whirlwind => "It burns your art meter, and ends when that runs out.",
            HeavyReshape.Cadence => "Miss one and you stumble.",
            HeavyReshape.Grindstone => "Until then you throw with one hand.",
            HeavyReshape.Saw => "Your hands are empty, and if the enemy steps off you start over.",
            HeavyReshape.InStep => "You throw with one hand while it's out.",
            HeavyReshape.Fuse => "Nothing much happens until then.",
            HeavyReshape.Gate => "The heavy itself does no damage.",
            HeavyReshape.Nerve => "Against anyone far away it's a weak shot.",
            _ => "",
        };
    }
}
