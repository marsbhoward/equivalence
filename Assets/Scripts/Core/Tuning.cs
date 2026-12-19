namespace Convergence.Core
{
    /// <summary>
    /// The one place to tweak how the game FEELS.
    ///
    /// Every value here was previously a literal buried in the component that used it. They are
    /// gathered so a balance pass is one file open, not a scavenger hunt. Each field is the
    /// DEFAULT the matching component starts from - the components still expose their own
    /// serialized fields, so a scene or prefab can override any single value without touching
    /// code, but nothing in this project does that today (everything is built at runtime via
    /// AddComponent), so in practice editing a number here IS the change.
    ///
    /// After editing, recompile: `unity command recompile` (these are compile-time constants).
    ///
    /// OUT OF SCOPE on purpose:
    ///  - Per-element mechanics (Fire stacks, Water meter, Earth charge, Air momentum) live next
    ///    to their own logic in Assets/Scripts/Player/*Resource.cs - they are element identity,
    ///    not global feel.
    ///  - Economy and progression (durability wear, mastery XP, XP per kill, floor counts, repair
    ///    and heal fractions) are already collected under [Header] groups on GameBootstrap.
    ///  - One-shot finisher shapes (leap rise/fall/height, charge trembles) stay local to the
    ///    coroutine that plays them.
    /// </summary>
    public static partial class Tuning
    {
        /// <summary>
        /// Test harness. OFF for anything resembling a real playtest - these deliberately break
        /// the game to make one thing observable.
        /// </summary>
        public static class Testing
        {
            /// <summary>
            /// Practice-dummy mode. Replaces every floor's spawn with ONE stationary target that
            /// cannot die, cannot be moved, and deals no damage - so a swing can be watched over
            /// and over with nothing else happening on screen.
            ///
            /// Turn it OFF (and recompile) to get the real game back. It is checked at spawn
            /// time, so toggling it mid-run takes effect on the next floor.
            /// </summary>
            /// <remarks>
            /// static readonly, not const. As a const the compiler folds it and every branch it
            /// gates becomes provably dead code the moment it is false - which is a warning on a
            /// switch whose entire purpose is to be flipped. This keeps the toggle honest while
            /// still needing a recompile, same as everything else here.
            /// </remarks>
            public static readonly bool PracticeDummy = false;

            /// <summary>How far in front of the player the dummy is parked, in world units.</summary>
            public const float DummyDistance = 2.2f;

            // ---- what the chain does, for studying one animation at a time ----
            //
            // Normally the chain is 2 basics then a finisher, and the finisher ROTATES across
            // the three earned moveset slots - so watching one swing means waiting for it to
            // come round. These two pin it down.

            /// <summary>
            /// Forces all three finisher slots to one moveset, by <c>MovesetLibrary</c> id, so the
            /// rotation always lands on the same move. Empty string = leave the loadout alone.
            ///
            /// Valid ids: "default" (Overhand), "cleave", "flurry", "lunge", "hammer",
            /// "undertow", "ruin", "wanderblade", "meteor", "impale", "riposte".
            ///
            /// OFF. It was left on from the swing-animation work and was pinning every finisher
            /// slot to Overhand, which made nine of the ten movesets unreachable in normal play.
            /// It also no longer composes with the weapon class, which resets the slots after
            /// this runs.
            /// </summary>
            public const string ForceMovesetId = "";

            /// <summary>
            /// Every swing plays the moveset's FINISHER instead of its basics - so with
            /// ForceMovesetId = "default" every swing is the Overhand.
            ///
            /// Also suppresses the alternating reversed replay, since that only exists to vary
            /// consecutive BASICS: with this on, the chain is the same move every time, which is
            /// the point when the question is "does this one swing read correctly".
            /// </summary>
            public const bool EverySwingIsFinisher = false;

            /// <summary>
            /// Fill the showcase with invented art so the frames and the trophy placement system
            /// can be used before any wallet exists. Off now that DemoWalletAddress below reads a
            /// real one - the two are mutually exclusive, and a real wallet always wins if both are
            /// somehow left on.
            /// </summary>
            public const bool DemoShowcase = false;

            /// <summary>
            /// The run-format toggle. The Short Descent is the players' run; CLASSIC is internal only
            /// (the user's call, 2026-10-25): F8 in the hub flips the NEXT run to Classic and back, a
            /// label at the top of the hub says which, and the choice is remembered between sessions
            /// (PlayerPrefs). Editor and development builds only, so a release build always plays
            /// the Short Descent.
            /// </summary>
            public static readonly bool FormatToggle = true;

            /// <summary>
            /// The eight-direction figure's pose cache, measured (2026-11-12, for the phone test): a line at the top of
            /// the screen with poses drawn fresh a second, how many were reused, how full the cache is and its memory,
            /// and a log line every 10 s. Shown while eight directions is on, in the Editor and development builds only.
            /// It answers whether the 192-pose cache churns when a player keeps turning (RIG.md, "A swing frame").
            /// </summary>
            public static readonly bool PoseCacheStats = true;

            /// <summary>
            /// Read a real wallet's holdings straight from the equivalence-service REST API on
            /// startup, bypassing WebChainBridge entirely - that bridge only exists inside a
            /// browser build, so this is the one way to see the showcase/crate wired to real chain
            /// data from the Editor. Empty means off; GameBootstrap only calls it when this is set.
            ///
            /// Never used by the shipped game - see WalletInventory.RefreshFromServiceAsync's own
            /// note for why this has to stay a testing path rather than a second production one.
            /// </summary>
            public const string DemoWalletAddress =
                "addr_test1qpluffpk6kew7ed6y453m6l2gudfgvp7cw8rwz2g6yacgrhs3cykq95zr24svxakxnkla9hqjht5rdwgc6jkdncty2ws8v86aj";

            /// <summary>Where equivalence-service is listening - the Railway deployment (Cardano
            /// Preview); `http://localhost:8787` for a local `npm run dev`. See web/service/README.md.</summary>
            public const string DemoWalletServiceUrl = "https://equivalence-service-production.up.railway.app";
        }

        /// <summary>
        /// The character's baseline before any element, gear, or mastery is applied.
        ///
        /// THESE ARE THE GAME'S UNITS, and 100% of any stat means exactly the number here. They
        /// stay absolute because something has to be - a percentage needs something to be a
        /// percentage OF - but every one is annotated with what it is worth against a real enemy,
        /// because "10 damage" on its own tells you nothing and reading it should not require
        /// opening Tuning.Enemy to find out.
        ///
        /// Everything that MODIFIES them - gear, grid nodes - works in percentage points on top.
        /// See <see cref="Art.Gear.StatPercents"/>.
        /// </summary>
        public static class Player
        {
            /// <summary>
            /// How much bigger than authored the character is DRAWN in the arena - visual only,
            /// see ICharacterRig.SetVisualScale. Nothing gameplay reads it.
            ///
            /// 4/3 because it is the scale that puts every density the character is drawn at on
            /// whole screen pixels at the arena camera (Camera.Size 4.8): the body/helm/weapon
            /// 150 ppu becomes 112.5, one screen pixel per texel at 1080p and two at 4K, and the
            /// gear still at 75 becomes 56.25, two and four. At 1.0 those were 0.75 / 1.5 and
            /// 1.5 / 3 - fractional, so every thin feature shimmered as the character moved.
            /// 1440p is the one common height this does not land (1.33); only a whole-frame
            /// render at the art's own resolution fixes that.
            ///
            /// The same picture as zooming the camera in by a quarter and shrinking the whole
            /// world to match - chosen over that because it changes no gameplay number at all.
            /// The cost is that the character reads a third larger next to enemies and columns.
            /// </summary>
            public const float ArenaVisualScale = 4f / 3f;

            /// <summary>
            /// Walk speed, world units per second. 100%.
            ///
            /// Player and every enemy speed were cut 30% together (from a 6.5 baseline) to slow
            /// overall pacing - the RATIO between them is what matters for the escape-ratio math
            /// documented across this file, and that ratio is unchanged by scaling both sides by
            /// the same factor.
            ///
            /// For scale: a bomb enemy walks at 1.82 and an elite at 1.47, so the player still
            /// moves about two and a half times the speed of the thing chasing them - disengaging
            /// is always possible, which is what makes the crowd a positioning problem rather than
            /// a race.
            ///
            /// Cut a further 10% on its own (4.55 -> 4.1), enemies untouched - the player still
            /// out-walks every chaser by better than 2x.
            ///
            /// RAISED 3.7 -> 4.6 (the user's pick off the Pace Lab, 2026-11-18,
            /// https://claude.ai/artifact/PGfExupKu1riKqNFuUHNvG): measured in BODY HEIGHTS the walk had
            /// fallen 58% since the 6.5 baseline (the 4/3 ArenaVisualScale grew the figure a third) while
            /// attacks fell 20%, so the legs no longer kept pace with the swings or the room. 4.6 is 3.7
            /// body heights a second, 5.2 s wall to wall. Enemy walks rose with it (<see cref="EnemyPace"/>),
            /// so every escape ratio below still holds.
            /// </summary>
            public const float MoveSpeed = 4.6f;

            /// <summary>
            /// Every enemy's WALKING speed (approach, retreat, kite, evade, a boss's walk) is multiplied by
            /// this: the player's raise from 3.7 (2026-11-18), so chaser-to-player ratios are unchanged.
            /// Attacks, dashes, lunges and projectiles are not walks and stay as tuned.
            /// </summary>
            public const float EnemyPace = MoveSpeed / 3.7f;

            /// <summary>
            /// The body's linearDamping on dry ground - about 11% of its velocity gone every
            /// physics step, on top of the movement blend. Re-solved on low-GRIP ground each step
            /// (Hazards.FloorPits.DampingFor): water that capped only the blend would leave this
            /// fighting it, and the player would WADE at ~30% speed instead of sliding.
            /// </summary>
            public const float BodyDamping = 6f;

            /// <summary>
            /// ANALOG WALK (the user's go, 2026-11-09): a stick or the touch stick tilted part way
            /// walks slower - for placing the feet against a tell. Past this much tilt (after the
            /// dead zone) it is the full walk, so a thumb that is roughly all the way over never
            /// loses speed; just past the dead zone it walks at <see cref="AnalogWalkMinShare"/>.
            /// Keys are always full tilt.
            /// </summary>
            public const float AnalogWalkFullTilt = 0.75f;
            public const float AnalogWalkMinShare = 0.3f;

            /// <summary>
            /// Damage of a 1.0x swing before the element's own multiplier. 100%.
            ///
            /// For scale: a bomb enemy has 65 HP and an elite 185, so an unbuffed basic swing is
            /// about a SIXTH of a common enemy and a eighteenth of an elite. A Medium finisher
            /// (5 basics) is most of a common enemy in one blow, and a Heavy (6.5) kills one.
            ///
            /// Those HP figures were scaled x1.54 alongside the finisher weight classes: a chain
            /// went from 2 basics + a ~2x finisher (4 basics of damage) to 2 basics + a 5x Medium
            /// (7 basics), so enemies grew to hold time-to-kill roughly steady. What CHANGED is
            /// the shape rather than the pace - the finisher went from about half a chain's damage
            /// to about seventy percent of it, which is the whole point of the weight classes:
            /// basics are setup, the finisher is the payoff.
            /// </summary>
            public const float BaseDamage = 10f;

            /// <summary>
            /// Reach of a basic swing, world units. 100%. Finishers add their own RangeBonus.
            ///
            /// For scale: the character is about 1.24 units tall on the arena (the eight-direction figure's
            /// 140 texels under the 4/3 ArenaVisualScale; 0.9 before both), so a swing reaches about one and
            /// a half body-heights. Nothing draws it as a circle any more (strikes are capsules along the
            /// facing); Player.TargetHighlight shows whether the locked target is inside it.
            /// </summary>
            public const float BaseRange = 1.9f;

            /// <summary>
            /// Outward shove a basic swing applies. 100%. Finishers set their own Knockback.
            ///
            /// For scale: knockback is not in world units - measured displacement runs about a
            /// quarter of the number, so 3.2 shoves a bomb enemy roughly 0.8 units, half a swing's
            /// reach. See the knockback table in CLAUDE.md.
            /// </summary>
            public const float Knockback = 3.2f;

            /// <summary>
            /// Crit chance every character has before gear or element. Exists so a Crit Damage
            /// roll is never a dead stat on a character with no crit chance - crit is a playstyle
            /// any element can build into, not an Air exclusive. Air's own crit rides on top.
            /// </summary>
            public const float BaseCritChance = 0.05f;

            /// <summary>Every crit's multiplier before Crit Damage points - the same for every element;
            /// an element that crits harder gets Crit Damage points as a head start (Tuning.Elements).</summary>
            public const float BaseCritMultiplier = 1.8f;

            /// <summary>Swing cone: lower is wider. 0.25 ~ a 150-degree arc dead ahead.</summary>
            public const float SwingArcDot = 0.25f;

            /// <summary>
            /// The character's attack speed as a PERCENTAGE. 100 is the baseline cadence; 130 is
            /// thirty percent faster; 80 is a fifth slower.
            ///
            /// This is the BASELINE the points from gear and grid nodes ride on - see
            /// <see cref="Art.Gear.StatPercents"/> for why the modifier layer is points rather
            /// than multipliers.
            ///
            /// Distinct from <see cref="Attack.GlobalTempo"/>, which it multiplies against: tempo
            /// is the designer's global feel dial for everyone, this is one character's stat.
            /// </summary>
            public const float AttackSpeedPercent = 135f;

            // Starting max HP. 100% is whichever of these the element uses.
            //
            // For scale: a bomb enemy's blast hits for 20 and an elite for 15, so unarmoured
            // these are about 6 / 5 / 6 bomb hits, or 8 / 6.5 / 8.5 elite ones. The spread between them is
            // the element's whole durability identity.
            //
            // RAISED x1.3 (the user's call, 2026-11-03 - two base-kit playtests took ~4.5 Chaser-sized
            // blows a floor and fell on floors 4-5; the target is a good player reaching the floor-10
            // boss in Bronze, BALANCE.md "The next pass"). Was 115 / 98.5 / 125; the ratios held, so
            // the elements keep their identity. Phase 7 reprices enemy damage against it.

            /// <summary>Fire and Water - the mid-durability elements.</summary>
            public const float HpFireWater = 150f;

            /// <summary>Air, the glass cannon. Calibrated with the elements (Tuning.Elements).</summary>
            public const float HpAir = 128f;

            /// <summary>Earth, the tank. Calibrated with the elements.</summary>
            public const float HpEarth = 163f;

            /// <summary>
            /// How steeply the facing has to point toward the top of the screen (away from the
            /// camera) before the rig turns round to show its back - the same treatment
            /// <see cref="Art.Gear.ICharacterRig.SetFacingAway"/> gives the scripted door beat -
            /// the hub avatar's walk (<c>Hub.HubRoom.UpdateAvatarFacingAway</c>). The arena's
            /// player chooses its view from its aim on steeper lines of its own
            /// (PrimitiveCharacterRig's Facing partial, AwayFromY / FrontFromY).
            ///
            /// In the hub, a plain deadzone rather than two asymmetric thresholds, the same shape
            /// <c>PrimitiveCharacterRig.MirrorDeadzone</c> already uses on the x axis: state only
            /// flips on a clear vertical commitment, so a mostly-sideways stride never chatters
            /// between front and back as it wobbles across zero.
            /// </summary>
            public const float FacingAwayDot = 0.5f;
        }

        /// <summary>Swing cadence and how long a swing animation is allowed to run.</summary>
        public static class Attack
        {
            /// <summary>How far a Splash hit spills from its target. Small on purpose - the stat
            /// is a nudge toward fighting in a clump, not a second area-of-effect attack.</summary>
            public const float SplashRadius = 1.1f;

            /// <summary>
            /// Every hit's damage is a RANGE either side of its average: 0.2 is 80% to 120%. The
            /// average is what it always was, so nothing moves until Accuracy is invested - which
            /// raises the range's BOTTOM toward its top, and at 100 points every hit lands at the
            /// top: +20% on average, with that ceiling built in. Rolled once per swing or throw
            /// (PlayerController.DamageRoll).
            /// </summary>
            public const float DamageSpread = 0.2f;

            /// <summary>How far past its target a Pierce arrow carries on, and how wide the strip
            /// it hits is either side of the line.</summary>
            public const float PierceLength = 4f;
            public const float PierceHalfWidth = 0.35f;

            /// <summary>
            /// Universal attack-speed dial for the UNBUFFED baseline. 1 = as originally tuned;
            /// below 1 slows every swing and its animation by the same factor. Per-element
            /// attack-speed buffs multiply on top, so a ramped late-run character still climbs
            /// back above 1 - this sets the floor, not the ceiling.
            /// </summary>
            /// 0.8 -> 0.9 with the move speed raise (the user's Pace Lab pick, 2026-11-18): a sword basic
            /// every 0.467 s instead of 0.525.
            public const float GlobalTempo = 0.9f;

            /// <summary>Seconds between basic swings at a 1.0x interval, before GlobalTempo.</summary>
            public const float BaseInterval = 0.42f;

            /// <summary>Fraction of the gap to the next swing that the animation fills, leaving a little recovery.</summary>
            public const float SwingFillFraction = 0.85f;

            /// <summary>Shortest a swing may animate, however fast the attack-speed buff gets.</summary>
            public const float SwingMinSeconds = 0.09f;

            /// <summary>
            /// Longest a swing may animate. Raised from 0.45 once GlobalTempo made the baseline
            /// interval longer - at the old ceiling a slowed swing hit the clamp, finished its
            /// arc early and held the pose, so the tempo dial moved the cadence but not the
            /// visible speed of the swing.
            ///
            /// Raised again from 0.55 for the same reason, this time hit by HEAVY finishers.
            /// Heavy's 2.5x lock (Tuning.Finisher.LockHeavy) puts its interval at
            /// 0.42 * 0.8 * 2.5 = 0.840s and its animation at 0.714s, which the old 0.55 ceiling
            /// cut by a quarter - the arc finished early and the character stood in the pose, so
            /// the heaviest swing in the game would not have LOOKED any slower than a Medium.
            ///
            /// Note this never threatened the damage model: cooldown is taken from the raw
            /// interval, so DPS was always correct and only the animation was short. That is
            /// precisely what makes it the dangerous kind of bug - every number reads right and
            /// the swing just feels wrong.
            ///
            /// Only Heavy binds against this today; Medium animates 0.428s and Light 0.286s.
            /// </summary>
            public const float SwingMaxSeconds = 0.75f;

            /// <summary>
            /// Floor on the per-body damage taper of a cleaving swing, so a wide finisher still
            /// means something on its fifth target instead of decaying to nothing.
            /// </summary>
            public const float CleaveFalloffFloor = 0.35f;
        }

        /// <summary>
        /// The disc class: slow heavy melee inside your reach, faster ricocheting throws outside
        /// it. The switch is automatic - see PlayerController.ThrowsInsteadOfSwinging.
        ///
        /// NEITHER HALF IS THE MAIN ONE, and neither half is the BEST at what it does. That is
        /// the hybrid's whole price:
        ///
        ///   melee  - hits exactly as hard as a greatsword swing, but slower. Strictly less
        ///            damage per second than the dedicated melee class.
        ///   throw  - as fast as the dedicated ranged class will be, but hits for less.
        ///
        /// So the disc is never the right answer to a problem a specialist owns, and never the
        /// wrong answer to any of them. Versatility is the thing being paid for, and the payment
        /// is that both halves sit just under the specialist.
        /// </summary>
        /// <summary>Carousel (the user's calls, 2026-10-15) - PlayerController.CarouselStrike.</summary>
        public static class Carousel
        {
            /// <summary>Full turns; each strikes every body in the circle once, for its share of
            /// the step's damage.</summary>
            public const int Revolutions = 2;
        }

        /// <summary>Gyre (the user's call, 2026-10-16 - a "helicopter style" melee pull; the name
        /// and numbers mine): the discs spun overhead as a rotor, a cone along the aim drawn in,
        /// then the cut - PlayerController.GyreStrike, Combat.DiscRotor.</summary>
        public static class Gyre
        {
            /// <summary>The cone: how far it reaches and its half-angle either side of the aim.</summary>
            public const float Reach = 4.0f;
            public const float HalfAngle = 35f;
            /// <summary>How long the draft pulls, how fast a body is drawn, and where it stops
            /// (from the player's centre - inside melee reach, in front).</summary>
            public const float PullSeconds = 0.6f;
            public const float DragSpeed = 9f;
            public const float DragStopAt = 0.9f;
            /// <summary>The rotor: IN FRONT of the body (the user's call - not overhead), at chest
            /// height and RotorAhead out along the aim, spinning in the plane facing the aim.</summary>
            public const float RotorHeight = 0.55f;
            public const float RotorAhead = 0.6f;
            public const float RotorRadius = 0.42f;
            public const float RotorDegreesPerSecond = 1260f;
            /// <summary>Out of the hands up onto the rotor.</summary>
            public const float RiseSeconds = 0.1f;
            /// <summary>The rotor GRINDS what comes close while it turns (the user's call): every
            /// GrindEvery seconds each body within GrindRadius of the rotor's ground point takes
            /// GrindShare of the step - a melee hit, no hit-stop. The cut is CutShare of it, so a
            /// lone body drawn in and held there totals about the Light (0.8 + ~3 x 0.1).</summary>
            public const float GrindEvery = 0.15f;
            /// <summary>Wide enough for the PILE: bodies drawn in jam against each other (enemies
            /// collide), and at 0.75 the second one stopped out of reach of everything.</summary>
            public const float GrindRadius = 1.1f;
            public const float GrindShare = 0.1f;
            public const float CutShare = 0.8f;
            /// <summary>The draft's streaks.</summary>
            public const float StreakEvery = 0.022f;
            public const float StreakSeconds = 0.28f;
            public const float StreakSpeed = 9f;
            public const float StreakLength = 0.32f;
        }

        /// <summary>Orrery (the user's calls, 2026-10-16): the pair flung out of ORBIT onto two
        /// orbits round the player - Combat.OrbitingDiscs, PlayerController.OrreryStrike.</summary>
        public static class Orrery
        {
            /// <summary>The main hand's orbit - melee reach, so a body pressed against the player
            /// is cut too.</summary>
            public const float InnerRadius = 1.3f;
            /// <summary>The off hand's orbit, wider and slower, as an outer planet.</summary>
            public const float OuterRadius = 2.4f;
            public const float InnerRevolutions = 2f;
            public const float OuterRevolutions = 1f;
            /// <summary>Of the step's damage per pass: a body under either path for the whole art
            /// takes the step once (2 x 0.5, or 1 x 1).</summary>
            public const float InnerShare = 0.5f;
            public const float OuterShare = 1f;
            /// <summary>Out of the hands onto the orbits, and back in, each.</summary>
            public const float SpiralSeconds = 0.2f;
            /// <summary>How near a disc's ground point a body must be as it passes.</summary>
            public const float HitRadius = 0.45f;
            /// <summary>The disc is drawn this far over its ground point (drawing only).</summary>
            public const float DrawnHeight = 0.35f;
            /// <summary>The rails on the ground at their brightest.</summary>
            public const float RailAlpha = 0.35f;
        }

        /// <summary>Sublimate (the user's calls, 2026-10-16): discs flung out of CROSS that fly to
        /// hang over their enemies, following them, and go off with the next weapon art -
        /// PlayerController.SublimateStrike, Combat.SuspendedDiscs.</summary>
        public static class Sublimate
        {
            /// <summary>Seconds from the hand to the hang, slowing to a stop.</summary>
            public const float FlightSeconds = 0.3f;
            /// <summary>How high over the ground (its enemy's feet) a disc hangs, drawing only -
            /// the blast is on the ground under it.</summary>
            public const float HangHeight = 0.75f;
            /// <summary>How fast a disc follows its enemy (a Chaser walks at about 2.5).</summary>
            public const float FollowSpeed = 3f;
            /// <summary>Several over one enemy stand this far round it.</summary>
            public const float Cluster = 0.25f;
            /// <summary>Each disc's blast radius on the ground (x Area): its own enemy and the
            /// edge of what is pressed against it. At 1.2 a clump walking in took every blast on
            /// every body - 9 hits, ~7.4 basics off a Light.</summary>
            public const float BlastRadius = 0.7f;
            /// <summary>Damage at the blast's rim, of its centre - the area rule.</summary>
            public const float EdgeDamageFraction = 0.5f;
            /// <summary>The vapour: one wisp per disc this often, rising and thinning.</summary>
            public const float WispEvery = 0.12f;
            public const float WispSeconds = 0.7f;
            public const float WispRise = 0.45f;
        }

        /// <summary>Mark (the user's calls, 2026-10-16): one disc flicked out, bouncing far and
        /// painting what it strikes for the next weapon art - PlayerController.MarkStrike,
        /// Combat.MarkSigil.</summary>
        public static class Mark
        {
            /// <summary>What the next weapon art's hit on a painted body is multiplied by.</summary>
            public const float Multiplier = 1.5f;
            /// <summary>How long a mark waits for that art - past a chain's two basics.</summary>
            public const float Seconds = 8f;
            /// <summary>Its bounce reach, x melee reach (an ordinary disc's is 2).</summary>
            public const float BounceRangeMul = 3f;
        }

        /// <summary>Scattershot (the user's calls, 2026-10-16): a jump, a ring of discs flung out
        /// at its top - PlayerController.ScattershotStrike, ThrownDisc.Spoke.</summary>
        public static class Scattershot
        {
            /// <summary>The jump's height (drawing only - the swing hop).</summary>
            public const float HopHeight = 0.5f;
            /// <summary>How far through the motion's strike the discs leave: the arms well open,
            /// the body still near the top of the jump.</summary>
            public const float ReleaseAt = 0.6f;
        }

        /// <summary>Heavy Cleaver (the user's calls, 2026-10-15): an overhand chop out of HALO,
        /// one disc that reads HEAVY - PlayerController.CleaverStrike.</summary>
        public static class Cleaver
        {
            /// <summary>The disc's size in flight, x an ordinary thrown disc's.</summary>
            public const float FlightScale = 1.3f;
            /// <summary>Its speed (an ordinary disc flies at 17).</summary>
            public const float Speed = 11f;
            /// <summary>Its spin, x an ordinary disc's.</summary>
            public const float SpinMul = 0.45f;
            /// <summary>Each bounce carries this much of the hit before it - the weight is in the
            /// first (5 basics, then 2.5, then 1.25: about the old crowd total, near a Heavy alone).</summary>
            public const float BounceFalloff = 0.5f;
        }

        /// <summary>Carom (the user's calls, 2026-10-15): the pair combined and hurled as one
        /// disc that reflects off walls and pillars - ThrownDisc's carom,
        /// PlayerController.CaromStrike.</summary>
        public static class Carom
        {
            /// <summary>How close the disc passes to strike a body.</summary>
            public const float HitRadius = 0.3f;
            /// <summary>The disc's radius against walls and pillars.</summary>
            public const float DiscRadius = 0.12f;
            /// <summary>A leg's longest flight (a bank shot's two parts together), x the
            /// bounce range.</summary>
            public const float LegReach = 1.6f;
            /// <summary>When the hands meet over the head and the pair becomes one disc, as a
            /// share of the hurl's drawn strike.</summary>
            public const float CombineAt = 0.5f;
        }

        /// <summary>Ripple (the user's call, 2026-10-15): four discs, two from each hand, fanned
        /// out and homing - PlayerController.HomingVolley, ThrownDisc.Home.</summary>
        public static class Ripple
        {
            /// <summary>The fan the discs leave on, centred on the facing.</summary>
            public const float SpreadDegrees = 140f;
            /// <summary>How far each disc's curve bows out along its fan heading, as a share of
            /// the distance to its target (at least 0.4) - the fan's width at any range.</summary>
            public const float Bow = 1.1f;
        }

        /// <summary>Cross Cut thrown (the target out of reach): the pair on mirrored curves that cross
        /// on the target - PlayerController.CrossThrow, ThrownDisc.Home.</summary>
        public static class CrossCut
        {
            /// <summary>Each disc's heading off the aim, one each side.</summary>
            public const float SplitDegrees = 35f;
            /// <summary>How far each curve bows out along its heading, as a share of the distance.</summary>
            public const float Bow = 0.6f;
            /// <summary>Units each disc flies on past the crossing before it turns home - the X.</summary>
            public const float Overshoot = 0.6f;
            /// <summary>Nothing in throw reach: where the discs cross, as a share of the throw reach.</summary>
            public const float EmptyCross = 0.6f;
            /// <summary>In reach, the step in toward the target with the cut (the user's call,
            /// 2026-11-06): at most this far, stopping Impale.StopShort off the body, on the floor.</summary>
            public const float StepIn = 0.8f;
            /// <summary>The step's seconds, ending as the strike is drawn.</summary>
            public const float StepSeconds = 0.14f;
        }

        public static class Disc
        {
            /// <summary>Melee cadence against the greatsword's. Above 1 is slower.</summary>
            public const float MeleeIntervalMul = 1.45f;

            /// <summary>
            /// Melee damage against a greatsword swing. ONE, deliberately: the disc hits exactly
            /// as hard up close as the greatsword does, and MeleeIntervalMul is the whole
            /// difference. Same punch, fewer of them.
            ///
            /// Raising this is what would make the disc a better greatsword than the greatsword,
            /// which is the one thing a hybrid must never be.
            /// </summary>
            public const float MeleeDamageMul = 1.00f;

            /// <summary>
            /// Throw cadence. This is the RANGED cadence, not a disc-specific one - the dedicated
            /// ranged class, when it exists, should fire at the same rate. The disc keeps up; it
            /// just does less with each shot.
            /// </summary>
            public const float ThrowIntervalMul = 1.14f;

            /// <summary>
            /// Each throw's damage against the old cadence's (the user's call, 2026-10-15): the
            /// throws became a DANCE (the ranged pairs - AttackStep.ThrowMotion) at ~0.6 s a throw
            /// where they were 0.38 s, and each hits harder by exactly the cadence lost, so ranged
            /// damage per second is where it was. Was 0.72 / 0.72.
            /// </summary>
            public const float ThrowDamagePerThrow = ThrowIntervalMul / 0.72f;

            /// <summary>
            /// <summary>
            /// Damage of a basic disc throw landing at POINT-BLANK (right at the melee/throw
            /// boundary), against Player.BaseDamage - the floor of a curve that scales up to
            /// FULL (1.0, no penalty at all) at ThrowReach. Replaces the old flat 0.70 nerf:
            /// that number was never wrong, it was the AVERAGE case rather than the floor -
            /// 0.70 sits almost exactly at the midpoint of 0.45..1.0, so a throw at medium
            /// distance still lands about where it always did, while a point-blank throw is
            /// now a real mistake and holding the range circle is a real reward, instead of
            /// every ranged hit being flatly punished regardless of distance.
            ///
            /// At the far end this is 1.0, not below whatever a future dedicated ranged class
            /// lands on per shot - that constraint now applies to the CURVE'S PEAK, still
            /// enforced by hand until that class exists.
            /// </summary>
            public const float ThrowDamageNear = 0.45f;

            /// <summary>
            /// How far a throw reaches, as a MULTIPLE of the character's own melee reach.
            ///
            /// Relative rather than a fixed distance so the two never converge. Reach grows -
            /// Long Reach, a finisher's RangeBonus - and a constant throw range would let melee
            /// creep up on it until the band between them vanished and the weapon silently
            /// stopped being a hybrid. At 2x there is always exactly as much throwing space as
            /// swinging space.
            /// </summary>
            public const float ThrowRangeMul = 2f;

            /// <summary>
            /// How far a bounce looks for the next body, also as a multiple of melee reach. Equal
            /// to the throw itself: a ricochet should carry about as far as your arm does.
            /// </summary>
            public const float BounceRangeMul = 2f;

            /// <summary>
            /// Scales the disc's melee reach against every other weapon's.
            ///
            /// The disc is a hand-held ring, not a greatsword - it has no blade length to lend it
            /// the sword's reach, and at parity the two rings drawn on the floor were bigger than
            /// the swing they described. Because ThrowRangeMul is expressed as a multiple of THIS,
            /// one number moves both circles together and the hybrid's inner/outer band keeps its
            /// proportions.
            /// </summary>
            public const float RangeMul = 0.70f;

            /// <summary>Ricochets before the disc turns for home. Class progression raises it.</summary>
            public const int BaseRicochets = 1;

            /// <summary>Each successive hit deals this much of the last.</summary>
            public const float BounceFalloff = 0.85f;
        }

        /// <summary>
        /// The bow: pure ranged, single target, no bounce, no melee mode to fall back on.
        /// </summary>
        public static class Bow
        {
            /// <summary>
            /// Cadence against the greatsword's own baseline (BaseAttackInterval * this). Must
            /// clear Disc.MeleeIntervalMul (1.45 - the previous slowest attack in the game) by a
            /// real margin, or a later tuning pass on either class could silently swap which
            /// weapon actually holds "slowest."
            /// </summary>
            public const float AttackIntervalMul = 1.75f;

            /// <summary>
            /// Range against the character's own melee reach. Must clear Disc's own throw circle
            /// (RangeMul 0.70 x ThrowRangeMul 2.0 = 1.40x reach) by a real margin - the widest
            /// circle in the game is this class's whole identity. Raised from 2.4 (2026-10-12).
            /// </summary>
            public const float RangeMul = 2.7f;

            /// <summary>
            /// PLANT TO FIRE (the user's call, 2026-10-12): the bow never locks the player, but a
            /// shot drawn on the move hits for less. This is the damage of a shot whose WHOLE draw
            /// was spent moving; in between it scales with the share of the draw spent moving
            /// (PlayerController.DrawWatch), so a step at the end of the draw costs a little and
            /// a planted draw costs nothing. Every bow shot - basics, finishers, Swarm's draw,
            /// Prima Materia's gather. Movement after the release is free.
            /// </summary>
            public const float MovingDamage = 0.7f;

            /// <summary>
            /// Damage at point-blank against damage at the rim, the floor of a curve shaped like
            /// Disc.ThrowDamageNear. Held well above the disc's 0.45: the disc still has melee to
            /// fall back on when caught close, so its floor can afford to punish indecision. The
            /// bow has no fallback mode at all, and the sticky nearest-enemy lock can drag a
            /// target into its face with no decision on the player's part at all - so a bad
            /// position it did not choose should cost less than one the disc player did.
            /// </summary>
            public const float NearFraction = 0.6f;

            /// <summary>The roll to the KNEEL connector (AttackStep.KneelRoll): how far the body
            /// travels, and over how long at most (it never outlasts the basic's animation).
            /// Mine, unconfirmed.</summary>
            public const float RollDistance = 1.5f;
            public const float RollSeconds = 0.3f;

            /// <summary>The hop back to the RECOIL connector (AttackStep.RecoilHop): how far, over how
            /// long at most, and how high the drawing leaves the ground. Mine, unconfirmed.</summary>
            public const float RecoilDistance = 2f;
            public const float RecoilSeconds = 0.25f;
            public const float RecoilHopHeight = 0.14f;

            /// <summary>The HIGH pair's lob: its peak as a share of the distance to the target, and
            /// how far above the aim the bow is raised to loose it. Mine, unconfirmed.</summary>
            public const float LobArc = 0.35f;
            public const float LobRaiseDegrees = 45f;

            /// <summary>The SNAP shot leaves at this share of its swing. The CANTED bow's height on
            /// screen, as a share of its upright height (turned flat, toward the camera). Mine.</summary>
            public const float SnapRelease = 0.6f;
            public const float CantSquash = 0.45f;
            /// <summary>The CANTED shot is sidearm: the bow arm this far under the aim. Mine.</summary>
            public const float CantDropDegrees = 15f;

            /// <summary>TWIN NOCK: how far from the target its neighbour may be to take the second
            /// arrow, and how far apart the two leave the string. Mine.</summary>
            public const float TwinReach = 2.5f;
            public const float TwinSpread = 0.05f;
        }

        /// <summary>
        /// FIRST-RUN HINTS (UI/FirstRunHints; the user's picks, 2026-10-31: a callout that
        /// pauses, six moments, once per character). Unscaled seconds - a hint holds the game.
        /// </summary>
        public static class Hints
        {
            /// <summary>No hint in a floor's first seconds - the first look at a room stays clear.</summary>
            public const float FloorQuietSeconds = 2f;
            /// <summary>Seconds after one hint closes before another may open - short, since the
            /// aim hint (a finisher is next) is followed at once by the bar's (it is pressed).</summary>
            public const float GapSeconds = 1.5f;
            /// <summary>A hint ignores presses this long after it opens, so the press that
            /// brought its moment on (the finisher's own tap) cannot dismiss it unread.</summary>
            public const float ReadSeconds = 0.4f;
            /// <summary>World units: an enemy winding up this close asks the Guard hint.</summary>
            public const float GuardReach = 4f;
        }

        /// <summary>
        /// THE SHOWCASE (SHOWCASE.md): the Short Descent's first ten floors, on its own mainnet
        /// instance, before the full beta - and wiped at it (the user's call, 2026-10-31). Read only
        /// while RunFormat.Showcase; nothing here moves the real game.
        /// </summary>
        /// <summary>
        /// Anonymous run events for the service (Chain/Service/Telemetry.cs, SHOWCASE.md "Telemetry") -
        /// posted once a floor and at the run's end. Only where the game talks to a service (the
        /// browser build); the service can refuse them all (TELEMETRY=off).
        /// </summary>
        public static class Telemetry
        {
            public const bool Enabled = true;
            /// <summary>A batch is sent early once it holds this many events (the service takes 60).</summary>
            public const int FlushAt = 40;
            /// <summary>Distinct exceptions reported per run - the first few say what broke.</summary>
            public const int ErrorsPerRun = 3;
            /// <summary>Frame-time buckets, in milliseconds: over 33 is under 30 fps, over 100 a stall.</summary>
            public const float SlowFrameMs = 33f, VerySlowFrameMs = 50f, StallMs = 100f;
            /// <summary>A screen this many inches across its short side or more reads as a tablet.</summary>
            public const float PadInches = 4.5f;
        }

        public static class Showcase
        {
            /// <summary>The run ends here: the first mini-boss, then its Blue Rift (FloorPlanner).</summary>
            public const int EndFloor = 10;

            /// <summary>
            /// The mastery level an element's board may spend to (Tuning.Mastery.Cap) - my call, as
            /// the user left it: 12 of the grid's levels fill most of one forked path, enough to feel
            /// the board shape a build, far short of the full game's 50, which it is balanced past.
            /// </summary>
            public const int LevelCap = 12;

            /// <summary>Stacks a taken boon or cost gains (RunModifiers.Take), up to its cap - the user's
            /// faster exchange: nine deals reach a Rubedo's third stack and a maxed cost for the circle's
            /// Albedos, which the full game builds over many more. Boons and costs alike.</summary>
            public const int ExchangeStackStep = 2;

            /// <summary>Enemy gear drops and Rift Box drops, on top of every other scale - the user's
            /// higher drops: ten floors should end with gear to compare and boxes to secure.</summary>
            public const float GearDropScale = 2f;
            public const float RiftBoxDropScale = 6f;

            /// <summary>
            /// The user's floor under the showcase's Rift Boxes (2026-11-02): at least one drops in
            /// every window of this many floors, so a ten-floor run always sees one. A window with
            /// none by its owed floor - hashed from the run's seed between the two below, early
            /// enough to reach a Rift with it - lays one off that floor's last body (or a later
            /// floor's, if the owed floor had no fight).
            /// </summary>
            public const int RiftBoxEveryFloors = 10;
            public const int RiftBoxOwedFirst = 2, RiftBoxOwedLast = 7;

            /// <summary>The kit a new character starts the showcase with: a Bronze weapon of the class
            /// the player picks, and Bronze in these armour slots, rolled at random (the user's call).
            /// EVERY SLOT BUT THE ACCESSORY (the user's call, 2026-11-02): shoulders, back, belt and a
            /// scarf at the neck joined head, torso, legs, boots and gloves.</summary>
            public const Art.Gear.LootTier KitTier = Art.Gear.LootTier.Bronze;
            public static readonly Art.Gear.GearSlot[] KitArmour =
            {
                Art.Gear.GearSlot.Head, Art.Gear.GearSlot.Neck, Art.Gear.GearSlot.Shoulders,
                Art.Gear.GearSlot.Back, Art.Gear.GearSlot.Torso, Art.Gear.GearSlot.Belt,
                Art.Gear.GearSlot.Legs, Art.Gear.GearSlot.Boots, Art.Gear.GearSlot.Gloves,
            };

            /// <summary>The kit holds a Bronze chest for EVERY defensive ability, one worn, so each
            /// can be tried (the user's call, 2026-10-31).</summary>
            public const bool KitChestPerDefensive = true;

            /// <summary>THE STAKE IN THE SHOWCASE (the user's call, 2026-11-02): every stake's gate is the
            /// showcase's last floor, the floor-10 boss - the full game's gates (20 and up) are past its
            /// end, so a stake could never pay.</summary>
            public const int StakeGate = 10;

            /// <summary>The floor that is always a Rift (the user's call, 2026-11-02): its kind still drawn by
            /// the Rift shares, Collapsing included - before PaceSamples clears its clock is the floor's own
            /// estimate (FloorPlanner.CollapseSeconds).</summary>
            public const int RiftFloor = 5;

            /// <summary>The floor that is always a puzzle (the user's call, 2026-11-03): its kind still drawn
            /// (FloorPlanner.PickPuzzle). Other floors may draw a puzzle too.</summary>
            public const int PuzzleFloor = 3;

            /// <summary>The floor whose deal is the BRAND DEAL (the user's call, 2026-11-04): the showcase ends
            /// at its first mini-boss, so the Concords against a brand come the floor before it and are
            /// carried into the boss. It replaces that floor's ordinary deal - still nine deals.</summary>
            public const int BrandDealFloor = 9;

            /// <summary>Seconds between the Forge's sparks while a new character's weapon waits there.</summary>
            public const float ForgeBeckonSeconds = 2.5f;

            /// <summary>The hub theme every showcase character owns, beside the Cloister - one to try, the
            /// same for all, never a draw (the user's call, 2026-11-02). Not granted to the save: the
            /// showcase reads it (Hub.HubThemes.Owned).</summary>
            public const Convergence.Hub.HubTheme HubTheme = Convergence.Hub.HubTheme.Crypt;

            /// <summary>The highest gear goes in the showcase (the user's call, 2026-11-02): a piece of
            /// this tier at full stars no longer combines or stakes (GearForge.Combinable) - progression
            /// past it is the full game's. Bronze 3 stars.</summary>
            public const Art.Gear.LootTier GearCeiling = Art.Gear.LootTier.Bronze;

            /// <summary>The kit's relic: a standard look at random, carrying the class's MOBILITY art
            /// (the user's call, 2026-10-31: mobility relics for the demo; any look, any art). The
            /// greatsword's is Impale (the user's call, 2026-11-07; was the Grappling Hook).</summary>
            public static string KitRelicArt(Art.Gear.WeaponClass weaponClass) => weaponClass switch
            {
                Art.Gear.WeaponClass.Disc => "disc_kickback",
                Art.Gear.WeaponClass.Bow  => "bow_disengage",
                _                         => "impale",
            };

            /// <summary>The closing card's Discord (the user's, 2026-10-31).</summary>
            public const string DiscordUrl = "https://discord.gg/V9qEGPcMW";

            /// <summary>
            /// TIPS - the closing card's support card (the user's: Cash App, Venmo, ADA). Each method shows
            /// only once it is filled in; with none, the card is not drawn. Cash App and Venmo open their
            /// pages; an ADA address (or $handle) is shown to copy.
            /// </summary>
            public const string CashAppTag = "MarsHoward";
            public const string VenmoUser = "technicallyMars";
            public const string AdaAddress = "$fourgod";   // an ADA Handle - wallets resolve it

            /// <summary>SHARING (UI/SupportCard, the user's words 2026-11-03): the title's share, and the
            /// link every shared run ends with.</summary>
            public const string ShareLine = "Equivalence - a pixel roguelite ascent extraction.";
            public const string ShareUrl = "https://equivalence-showcase-production.up.railway.app/play/";
            /// <summary>How long the support card's "copied" / "opened" line stays.</summary>
            public const float SupportToastSeconds = 3.5f;
        }

        /// <summary>
        /// The mastery board's economy. See Progression/MasteryBoard for the board itself.
        /// </summary>
        /// <summary>THE RELEASE ARSENAL (2026-11-05, RELEASES.md): what each kind costs, how a hold
        /// is told from a tap, and what opens a kind on the mastery board.</summary>
        public static class Releases
        {
            /// <summary>Points spent on a kind's path that open it, at no cost of its own (the user's
            /// call: around level 5, so a new character has time with Blast first).</summary>
            public const int UnlockPathPoints = 5;

            /// <summary>Seconds the release button is held before it fires the HOLD release; let go
            /// sooner and it fires the TAP one. With nothing on hold a press fires at once.</summary>
            public const float HoldSeconds = 0.3f;

            /// <summary>A combo strike spends a third; a mobility move a half; the rest a full meter.</summary>
            public const float ComboStrikeCost = 1f / 3f, MobilityCost = 0.5f;

            /// <summary>Seconds after a combo strike in which the next one chains.</summary>
            public const float ComboChainSeconds = 2f;

            /// <summary>Charges a Guard release gives, each spent by a use of the defensive ability.</summary>
            public const int GuardCharges = 3;

            // ---- GUARD: each defensive use spends a charge and throws the element round the body.
            // Radial, so it fits every defensive ability; it adds, never moves a window or a cooldown.

            /// <summary>Radius of a guard's effect round the body (Area grows it).</summary>
            public const float GuardRadius = 1.8f;
            /// <summary>Ember Guard: the burst in hit units, and the attackers' burn as hit units a second.</summary>
            public const float EmberGuardHitUnits = 1.2f, EmberGuardBurnHitUnits = 0.5f, EmberGuardBurnSeconds = 3f;
            /// <summary>Mist Veil: the soak on attackers, and the heal as a share of max health (lifesteal's limit).</summary>
            public const float MistVeilSoakSeconds = 3f, MistVeilHeal = 0.04f;
            /// <summary>Stone Thorns: the spikes' hit and stagger, round wherever the defensive ends.</summary>
            public const float StoneThornsHitUnits = 0.8f, StoneThornsStagger = 0.8f, StoneThornsRadius = 1.4f;
            /// <summary>Windbreak: how far the gust shoves every attacker.</summary>
            public const float WindbreakPush = 2.6f, WindbreakRadius = 2.4f;

            // ---- MOBILITY: one move for half a meter. No immunity, and nothing that looks like it.

            /// <summary>Comet: the leap's length and time, and the landing's burst.</summary>
            public const float CometDistance = 3.6f, CometSeconds = 0.32f, CometRadius = 1.6f, CometHitUnits = 1.5f,
                               CometKnockback = 5f, CometBurnHitUnits = 0.4f, CometBurnSeconds = 3f;
            /// <summary>Wavecrest: the ride's length and time; the soak and sideways shove on what it passes;
            /// how long the line stays wet.</summary>
            public const float WavecrestDistance = 4.4f, WavecrestSeconds = 0.4f, WavecrestHalfWidth = 0.8f,
                               WavecrestPush = 1.4f, WavecrestSoakSeconds = 3f, WavecrestWetSeconds = 3f;
            /// <summary>Mudslide: the slide away, and the wall it sets behind you (width, life).</summary>
            public const float MudslideDistance = 3.2f, MudslideSeconds = 0.36f, MudWallHalfWidth = 1.1f,
                               MudWallSeconds = 4f, MudWallGap = 0.7f;
            /// <summary>Zephyr: three blinks, each this far and this quick, this far apart, each landing's gust.</summary>
            public const int ZephyrBlinks = 3;
            public const float ZephyrDistance = 1.5f, ZephyrSeconds = 0.06f, ZephyrBetween = 0.16f,
                               ZephyrPush = 1.2f, ZephyrRadius = 1.3f;

            // ---- COMBO: three strikes, a third of the meter each, on the quarry in hit units; the
            // third is the payoff. Set 2026-11-05 so a full chain out-damages its element's Blast on
            // one target by RoleMargin (Assay.Arsenal: ~4 s of a fresh character's damage).
            public const float Strike1HitUnits = 3.25f, Strike2HitUnits = 3.75f, Strike3HitUnits = 6.25f;
            /// <summary>Each element's strikes against the shared numbers: a hit unit is worth more
            /// seconds to a slow heavy chain than to Air's quick light one (Assay.Arsenal), and Water's
            /// strikes soak, which is half their worth.</summary>
            public static float ComboScale(ElementType e) => e switch
            {
                ElementType.Water => 0.7f,
                ElementType.Air => 1.75f,
                _ => 1f,
            };
            /// <summary>How far a strike reaches for its target, and the reach of its shapes.</summary>
            public const float ComboReach = 5f, ComboRadius = 1.5f;
            /// <summary>With a bow, a Blast lands round a point BowBlastShort short of the nearest enemy within
            /// BowBlastReach - where a blade would stand - instead of round the player: a bow never closes in
            /// for its crowd release, and catches what a blade's would (RELEASES.md "The bow at range").</summary>
            public const float BowBlastReach = 6f, BowBlastShort = 1.4f;
            /// <summary>How far a bow's fans, lines and whips run - past its standoff (an enemy ~4.5 off),
            /// where a blade's stop at the blade's reach.</summary>
            public const float BowStrikeReach = 5.5f;
            /// <summary>A strike lands whole on its quarry (the nearest body when it starts); everything
            /// else its shape catches takes this share - the combo is the single-target kind, the
            /// Blast the crowd's (RELEASES.md "Single target and the crowd").</summary>
            public const float ComboSpillShare = 0.4f;
            /// <summary>The statuses a strike leaves: burn as hit units a second, soak, stagger.</summary>
            public const float ComboBurnHitUnits = 1f, ComboBurnSeconds = 2.5f, ComboSoakSeconds = 3f,
                               ComboStagger = 0.6f;

            // ---- MOTIONS: every release is swung (ReleaseArsenal.MotionFor, PlayerController.PlayReleaseMotion).
            /// <summary>The swing window a full-meter release and a combo strike play over; a payoff and
            /// a move's longer. The rig draws a swing over SwingFillFraction of it.</summary>
            public const float MotionWindow = 0.5f, MotionWindowHeavy = 0.65f, MotionWindowQuick = 0.4f;

            // ---- TREMOR STANCE (Earth's Buff): every swing sends a crack along the floor.
            public const float TremorSeconds = 8f, TremorCrackLength = 3.2f, TremorCrackHalfWidth = 0.55f,
                               TremorCrackHitUnits = 1.5f, TremorCrackSeconds = 0.25f;
        }

        public static class Mastery
        {
            /// <summary>
            /// Hard ceiling on levels ONE element's board may spend.
            ///
            /// The identity dial is this against the board's size, not this alone: since the
            /// 2026-10-05 rebuild a board holds 119 buyable levels (one 21-level branch in each of
            /// five forked domains, the Rift's 13, the Rebis), so 50 buys 42% of one - two whole
            /// branches and a taste of a third. Before it, fillers reachable only through an owned
            /// keystone left 66 buyable and the cap bought 76%.
            ///
            /// The number that actually governs the feel is this against a PRINCIPLE, though:
            /// spent toward one principle, 50 levels finish its chain (MasteryBoard.Thresholds) and
            /// put the rest partway into a second; no spend finishes two. One chain completed, one
            /// tasted, one untouched - which falls out of the cap rather than needing a rule.
            /// </summary>
            public const int LevelCap = 50;

            /// <summary>The cap in force: the showcase's own (Tuning.Showcase.LevelCap), else LevelCap.</summary>
            public static int Cap => RunFormat.Showcase ? Showcase.LevelCap : LevelCap;
        }

        /// <summary>
        /// The mastery board's numbers (Progression.MasteryBoard, rebuilt 2026-10-05): the size of
        /// a node's stat, and every Tincture's, Opus's and status keystone's rule. The rules are
        /// in Progression.BoardEffects; their words are generated from these (MasteryBoard.Describe).
        /// </summary>
        public static class Board
        {
            // ---- sizes ----

            /// <summary>One stat unit on the board, as a share of a Gold armour primary of the
            /// stat (GearRoller.PrimaryPoints): a whole branch's nine units of its primary are about
            /// a third of the stat's character knee, because a targeted Gold three-star piece is a
            /// half (GearRoller.KindScale).</summary>
            public const float StatUnitOfGoldPrimary = 0.25f;

            /// <summary>For a stat with a character knee, units in the knee: 27, so a branch's nine
            /// units of its primary are a third of the knee.</summary>
            public const float UnitsPerKnee = 27f;

            /// <summary>Lifesteal per unit, as a fraction - nine units is 7.2%, under the one pool's
            /// 12% cap (Tuning.Stats.LifestealCap).</summary>
            public const float LifestealUnit = 0.008f;

            /// <summary>Percentage points of a status's strength per unit - nine units, +45%.</summary>
            public const float StatusPowerUnit = 5f;

            // Vitriol, Cohobation, Alkahest, Exaltation, Precipitation and Fermentation were
            // CALIBRATED 2026-10-12 with the elements (Balance.Assay.CalibrateElements, build spread
            // 37% -> 13%; docs/balance/2026-10-12-calibration.md) - re-run it before moving one.

            // ---- Strikes ----
            public const float VitriolPerHit = 0.02f, VitriolMax = 0.05f;
            public const float CohobationPerBasic = 0.04f, CohobationMax = 0.40f;

            // ---- Element ----
            public const float AlkahestRefund = 0.3f;
            public const float ExaltationSeconds = 5f, ExaltationDamagePoints = 40f;

            // ---- the four humours: status keystones any element can take ----
            /// <summary>Choler: a weapon art burns for this share of its hit each second. Low on
            /// purpose - burn riding every hit once added ~40% to Fire on its own.</summary>
            public const float CholerBurnFraction = 0.10f, CholerSeconds = 3f;
            /// <summary>Phlegm: a weapon art soaks - slowed, and taking this much damage.</summary>
            public const float PhlegmSeconds = 3f, PhlegmVulnerability = 1.12f;
            public const float SanguineBleedFraction = 0.15f, SanguineSeconds = 4f;
            public const float MelancholySeconds = 2f;

            // ---- status Tinctures and Opuses ----
            public const float SaltpetreBonus = 0.10f;
            public const float CinerationRadius = 2.5f;
            public const float AquaFortisRadius = 3f;
            /// <summary>Solution: what a soaked enemy's hits on you are worth.</summary>
            public const float SolutionDamageMul = 0.75f;
            public const int OrpimentStacks = 3;
            public const float MortificationBonus = 0.30f;
            /// <summary>Antimony: a staggered enemy's attack cooldown runs this much slower.</summary>
            public const float AntimonyAttackSlow = 0.30f;
            public const float CongelationSeconds = 1.5f, CongelationVulnerability = 1.2f;
            /// <summary>One congealing per enemy per this long - three staggers inside a chain or two
            /// would otherwise hold a body rooted for the whole fight.</summary>
            public const float CongelationCooldown = 4f;

            // ---- Survival ----
            public const float AlumDamageMul = 0.7f;
            /// <summary>Fixation: the most of max health one hit can take - mechanic hits and falls
            /// included, which is what makes it the tank's capstone.</summary>
            public const float FixationMaxHitFraction = 0.25f;
            public const float SalAmmoniacWindowMul = 1.5f;
            public const float AquaVitaeHealFraction = 0.02f;
            public const float CibationShieldFraction = 0.2f, CibationFadeSeconds = 5f;

            // ---- Tempo ----
            public const int RealgarBasics = 2;
            public const float RealgarSpeedMul = 1.2f;
            public const float CirculationWindow = 1f, CirculationPointsPerHit = 3f, CirculationMaxPoints = 30f;
            public const float TartarDamagePoints = 12f;
            public const float PrecipitationFraction = 0.25f, PrecipitationRadius = 2f;

            // ---- Space ----
            public const float AquaRegiaReachFraction = 0.667f, AquaRegiaSlow = 0.7f, AquaRegiaSeconds = 1.5f;
            public const float IncerationBonus = 0.15f;
            public const float BoraxPullDistance = 1.5f;
            /// <summary>The reach of a release for Borax and Fermentation, before Area: releases
            /// differ in shape, so the board's area rules read one radius round the player.</summary>
            public const float ReleaseRadius = 4f;
            public const float FermentationSeconds = 3f, FermentationSlow = 0.7f;
            public const float FermentationHitFractionPerSecond = 0.35f, FermentationRadius = 2.5f;
        }

        /// <summary>
        /// The equivalent exchange (Exchange/, rebuilt 2026-10-05 - docs/balance/2026-10-05-phase5-
        /// catalogue.md is the signed-off design). Every entry's number is here and its card text
        /// is generated from the same constant (ExchangeCatalog), so the two cannot drift.
        ///
        /// RUN-LAYER POINTS. "Damage", "Attack Speed" and the other stat names are points on the
        /// run layer, which MULTIPLIES the character layer: +10 Damage is +10% to every hit on any
        /// character. Boons bend through the Vessel (StatCurves.Run); costs pass straight through.
        /// </summary>
        public static class Exchange
        {
            // ---------------------------------------------------------------- the deal

            /// <summary>A deal after the first floor and every DealEvery-th floor after it (1, 3, 5
            /// ... 99): 50 a run. A deal every floor drained the pool under any refusal cap.</summary>
            public const int DealEvery = 2;

            /// <summary>Refusals a run may spend. At none left the refuse slate is gone, so 38 of
            /// the 50 deals at least are taken - the exchange cannot be skipped.</summary>
            public const int RefusalsPerRun = 12;

            public const int BasePairs = 2;
            public const int MaxPairs = 3;

            /// <summary>Deals a recurring (deal-shaping) entry rests after it is taken.</summary>
            public const int RecurringRestDeals = 4;

            /// <summary>THE PITY TIMER: a stackable boon held below max returns within this many
            /// deals of when it was last offered.</summary>
            public const int PityDeals = 3;

            /// <summary>THE MERCY PULL: a cost one stack short of its Nigredo returns within this
            /// many deals - chasing an Albedo is a strategy, so it must be reachable.</summary>
            public const int MercyDeals = 3;

            /// <summary>
            /// THE CIRCLES' LIMIT: transmutations one run may make (the user's call, 2026-10-10).
            /// With a circle at every Rift a run made ~10, and a maxed cost became an investment:
            /// held until the next Rift, then gone with an Albedo on top - random picks out-damaged
            /// careful ones (3.6x against 2.3x at floor 100) and a damage-only player never paid
            /// for its costs. Five keeps "max a cost on purpose" a strategy, not the strategy
            /// (docs/balance/2026-10-10-exchange-pricing.md). Spent, no circle is drawn and the
            /// mercy pull stops.
            /// </summary>
            public const int TransmutationsPerRun = 5;

            /// <summary>The floor by which cost weights have climbed to the top and the bargain
            /// (a boon one weight heavier than its cost) has drifted from near-certain to rare.
            /// Twice the old 9: there are half as many deals.</summary>
            public const float BargainUntilFloor = 20f;
            public const float BargainEarly = 0.9f;
            public const float BargainDeep = 0.5f;

            /// <summary>Past the first floors, the chance a slate draws its cost (and so its boon)
            /// light instead of at the floor's weight - a nudge still turns up late rather than
            /// vanishing after the first floors.</summary>
            public const float LightShareDeep = 0.25f;

            // ---------------------------------------------------------------- the deal's scales

            /// <summary>How far a slate's scale tips per point of boon weight over cost weight.
            /// 12 was offered for phone legibility and not yet chosen (2026-10-10).</summary>
            public const float ScaleTiltDegrees = 9f;

            /// <summary>The scale's stops: a weight difference past this tips no further.</summary>
            public const int ScaleMaxSteps = 2;

            /// <summary>An EMPTY boon pan (Debt) slams past the stops to here - the one deal that
            /// should look alarming.</summary>
            public const float ScaleSlamDegrees = 30f;

            /// <summary>Each slate's scale starts swinging this much after the one before.</summary>
            public const float ScaleStaggerSeconds = 0.12f;

            /// <summary>Canvas units per texel at the 1920 x 1080 reference: whole screen pixels
            /// per texel at 1080p.</summary>
            public const float ScaleUnitsPerTexel = 5f;

            /// <summary>Taking a slate: the icons lift out of the pans, fly to the ledger strip,
            /// then the row holds a beat before it dissolves into the floor reward.</summary>
            public const float TakeLiftSeconds = 0.2f;
            public const float TakeFlySeconds = 0.6f;
            public const float TakeHoldSeconds = 1.3f;

            // ---------------------------------------------------------------- Edge
            public const float WhetstoneDamage = 10f;
            public const float QuickeningSpeed = 8f;
            public const float VeinFinderCrit = 0.07f;
            public const float ExecutionerBelow = 0.30f;
            public const float ExecutionerDamage = 25f;
            public const float CoupDeGraceBelow = 0.10f;
            /// <summary>First Blood: the share of a full-health body's own health the attack's main
            /// target loses on top of the hit. Damage points (+60, then +100) fell to nothing as
            /// bodies grew - one hit in twenty on a floor-50 Chaser.</summary>
            public const float FirstBloodShare = 0.12f;
            /// <summary>Every Nth landed hit repeats - N at one stack, one sooner at two.</summary>
            public const int ReiterationEvery = 5;
            public const float ReiterationFraction = 0.5f;
            public const float LongReachRange = 6f;
            /// <summary>Far Strike: hits past this share of the reach count as at its edge.</summary>
            public const float FarStrikeFrom = 0.75f;
            public const float FarStrikeDamage = 20f;
            public const float WideArcWidth = 0.25f;
            public const float FulminateFraction = 0.25f;
            public const float FulminateRadius = 2.2f;

            /// <summary>
            /// What Stoop and Cementation add to ONE hit's crit chance. They used to
            /// make the hit a crit outright, which stepped past the one crit pool's cap
            /// (Tuning.Stats.CritChanceCap); now it joins the pool, so a player already at the cap
            /// gets the overflow as crit damage (StatCurves.Crit) like any other source.
            /// </summary>
            public const float ForcedCritChance = 0.5f;

            /// <summary>Honed: hits on a body above this share of its health get HonedCrit - while
            /// its armour lasts and for half its health, most hits. "The first hit on each enemy"
            /// was one hit in twenty deep down.</summary>
            public const float HonedAbove = 0.5f;
            public const float HonedCrit = 0.15f;

            /// <summary>Keen Edge: your hits spend enemy armour this much faster. It made them
            /// ignore armour outright, which deep down is most of a body's effective health
            /// (an armour bar every 20 floors, half the body's health each) - over 3x the damage
            /// at floor 100 from one Rubedo, and Mercury's Phase Strike made redundant.</summary>
            public const float KeenEdgeShred = 1.25f;

            /// <summary>Cleaving Habit: run-layer Cleave, a Gold weapon's Cleave primary
            /// (12 x 1.5 x 2). Basics losing NOTHING through a crowd made Cleave rolls worthless.</summary>
            public const float CleavingHabitCleave = 36f;   // retired 2026-10-20 (Scything); kept for old balance notes
            /// <summary>SCYTHING (Wide Arc II): a swing that strikes this many bodies staggers every one -
            /// a Rubedo that only added Cleave had no behaviour (docs/balance/2026-10-20-exchange-review.md).</summary>
            // ---------------------------------------------------------------- the status layer
            // Phase 1 (2026-10-20, EXCHANGE.md): sources and payoffs on the mastery board's four
            // humours, through PlayerController.Burn/Soak/Bleed/Stagger so the board's power and
            // rules apply. Each avoids a board rule: the board's sources are arts and crits, its
            // payoffs damage against a status, spreading, stacking, slowing attacks and congealing.
            // Names and numbers are Claude's, unconfirmed.

            // ---------------------------------------------------------------- forms (Phase 2)

            /// <summary>THE SHARED SLOT (the user's call, 2026-10-20): a slot's total strength is 1 for
            /// its first form plus this for every one after, split equally - two forms run at 75%
            /// each, three at 67%, and no form ever drops below half (EXCHANGE.md 5.3).</summary>
            public const float SlotShareStep = 0.5f;
            /// <summary>The most form visuals alive at once (the clutter guard, decided at about 24 -
            /// to be measured on the WebGL build). Past it a form still applies but draws nothing.</summary>
            public const int FormVisualCap = 24;

            public const float AftershockRadius = 1.1f, AftershockSeconds = 3f;
            public const float ShockwaveRadius = 3f, ShockwaveHitUnits = 2.5f, ShockwaveBurnShare = 0.3f, ShockwaveBurnSeconds = 2f;
            public const float RiptideLength = 6f, RiptideHalfWidth = 0.9f, RiptideSoakSeconds = 3f, RiptideVulnerability = 1.12f;
            public const int FaultLineBodies = 3;
            public const float FaultLineLength = 3f, FaultLineHalfWidth = 0.6f, FaultLineDelay = 0.5f, FaultLineHitUnits = 1f;
            public const float SplinterShare = 0.4f, SplinterReach = 3f, SplinterBleedShare = 0.3f, SplinterBleedSeconds = 3f;
            public const float ThornfieldRadius = 0.9f, ThornfieldSeconds = 4f;
            public const float PyreRadius = 1.2f, PyreSeconds = 2f;

            // The second batch of forms (the user's picks, 2026-10-21; numbers Claude's, to be played).
            /// <summary>LONE CUT (greatsword basics, Sanguine): a swing that strikes ONE enemy bleeds it.</summary>
            public const float LoneCutBleedShare = 0.4f, LoneCutBleedSeconds = 3f;
            /// <summary>DRAWDOWN (a kill, Phlegm): enemies within the radius are drawn a step toward the body.</summary>
            public const float DrawdownRadius = 3f, DrawdownStep = 1f;
            /// <summary>AFTERBURN (the defensive ability, Choler): the next basic inside the window gains
            /// Damage points and burns.</summary>
            public const float AfterburnWindow = 2f, AfterburnDamage = 30f, AfterburnBurnShare = 0.5f, AfterburnBurnSeconds = 3f;

            // The class basics batch (the user's picks, 2026-10-21; numbers Claude's, to be played).
            /// <summary>LODESTAR (disc basics, Phlegm): a basic throw banks off this many walls instead of
            /// dropping home; a banked hit gets the bonus (per wall) and soaks.</summary>
            public const int LodestarBanks = 1;
            public const float LodestarBonus = 0.15f, LodestarSoakSeconds = 3f, LodestarSoakVulnerability = 1.12f;
            /// <summary>SNAPBACK (disc basics, Choler): a basic thrown within the window of a disc landing
            /// back in the hand burns what it strikes - a share of the hit a second.</summary>
            public const float SnapbackWindow = 0.3f, SnapbackBurnShare = 0.5f, SnapbackBurnSeconds = 3f;
            /// <summary>PATIENT STRING (bow basics, Sanguine): a shot drawn without moving bleeds this share of
            /// the hit over the seconds.</summary>
            public const float PatientBleedShare = 0.5f, PatientBleedSeconds = 3f;
            /// <summary>LONG EMBER (bow basics, Choler): a shot landing past this share of the reach burns.</summary>
            public const float LongEmberFrom = 0.8f, LongEmberBurnShare = 0.4f, LongEmberBurnSeconds = 2f;
            /// <summary>SPINDRIFT (greatsword basics, Phlegm): a swing throws spray this far past its reach,
            /// across this half-angle of the facing, soaking (no damage) what stands there.</summary>
            public const float SpindriftBeyond = 1.5f, SpindriftHalfAngle = 70f;
            public const float SpindriftSoakSeconds = 3f, SpindriftSoakVulnerability = 1.12f;
            public const float LacerateRadius = 2.5f, LacerateBleedHitUnits = 1f, LacerateSeconds = 3f;
            // ---------------------------------------------------------------- schools (Phase 3)

            /// <summary>LEANING (the user's call, 2026-10-20): at a full lean - every humour boon held
            /// from one humour - this share of a deal's costs is drawn from the opposite humour; it
            /// scales with how far the lean goes (the leading humour less its opposite, over all held).</summary>
            public const float LeanCostShare = 0.5f;
            /// <summary>The most a held humour pulls its own boons forward: this share of boon draws
            /// at most, a humour picked by how many of its boons are held.</summary>
            public const float LeanBoonMax = 0.4f, LeanBoonPerHeld = 0.06f;
            /// <summary>THE UNIONS: two opposite humours each held this many boons deep, within one of
            /// each other, unlock their union for the run.</summary>
            public const int UnionAtEach = 3, UnionWithin = 1;
            /// <summary>STEAM (Choler + Phlegm): a burn on a soaked enemy - or a soak on a burning one -
            /// bursts, striking everything near it; once per enemy per cooldown.</summary>
            public const float SteamHitUnits = 1.5f, SteamRadius = 1.5f, SteamCooldown = 3f;
            /// <summary>CLOT (Sanguine + Melancholy): staggering a bleeding enemy deals this many seconds
            /// of its bleed at once.</summary>
            public const float ClotSeconds = 2f;

            // ---------------------------------------------------------------- costs (Phase 4)

            /// <summary>FERMENT (decided 2026-10-20, replacing a timed curse): a cost held at its Nigredo
            /// ferments for every floor of depth it is carried - each FermentFloorsPerStep is one step,
            /// up to FermentSteps, and its Albedo comes out FermentStep stronger a step.</summary>
            public const int FermentFloorsPerStep = 3, FermentSteps = 3;
            public const float FermentStep = 0.1f;
            /// <summary>UNBLOODIED (an Oath): damage taken until a floor is cleared without a hit.</summary>
            public const float UnbloodiedTaken = 0.5f;
            /// <summary>BLOOD DEBT (an Oath): no healing until this many Chaser-equivalents are killed.</summary>
            public const float BloodDebtWorth = 30f;
            /// <summary>SHACKLED (Encumbered III, re-cut from an exposure): the defensive ability is
            /// shut for this long after every weapon art.</summary>
            public const float ShackledSeconds = 2f;
            /// <summary>The reworked Albedos (Phase 4: transform, never the cost read backwards).</summary>
            public const float PelicanReach = 6f;
            public const int TributeFloorsPerRefusal = 3;
            public const float ReboundDashDistance = 2.5f, ReboundDashSeconds = 0.18f;
            public const float VitalSparkKillHeal = 0.04f, VitalSparkBelow = 0.5f;
            public const float FelicityReach = 4f, FelicityHalfWidth = 0.7f, FelicityShare = 0.6f;
            public const float FuryBleedShare = 0.3f, FuryBleedSeconds = 3f;

            // ---------------------------------------------------------------- evolutions, growth (Phase 5)

            /// <summary>NOVA (Shockwave + Tinder): a wider ring, a harder hit, a longer burn.</summary>
            public const float NovaRadius = 4.5f, NovaHitUnits = 3.5f, NovaBurnShare = 0.5f, NovaBurnSeconds = 3f;
            /// <summary>MAELSTROM (Riptide + Tidewater): the wave leaves a soaking pool where it ends.</summary>
            public const float MaelstromPoolRadius = 2f, MaelstromPoolSeconds = 4f;
            /// <summary>HEMORRHAGE (Lacerate + Serrated): a wider, deeper bleed that staggers too.</summary>
            public const float HemorrhageRadius = 3.5f, HemorrhageBleedHitUnits = 1.5f, HemorrhageStagger = 0.5f;
            /// <summary>EARTHQUAKE (Aftershock + Knell): the broken ground staggers what stands on it.</summary>
            public const float EarthquakeStagger = 0.5f;
            /// <summary>KINDLING (grows): burns stronger for every BurningDeathsPerStep enemies that die
            /// burning this run, a step each, up to the cap.</summary>
            public const int KindlingDeathsPerStep = 10;
            public const float KindlingStep = 0.04f, KindlingCap = 0.40f;
            /// <summary>SWELL (grows): soaks last longer for every enemy that dies soaked this floor.</summary>
            public const float SwellPerDeath = 0.25f, SwellCap = 3f;

            /// <summary>The socket costs an Art form is paid with, on its own socket.</summary>
            public const float HeavyHandLock = 0.50f, DulledScriptDamage = 0.30f;

            /// <summary>THE PROC WEIGHT: a thrown disc's share of a swing's chance for an on-hit
            /// status - discs land three to five times as often.</summary>
            public const float ProcDisc = 0.35f;
            /// <summary>TINDER (Choler): a basic's chance to set what it strikes burning.</summary>
            public const float TinderChance = 0.25f, TinderBurnShare = 0.7f, TinderSeconds = 3f;
            /// <summary>TIDEWATER (Phlegm): an enemy whose blow lands on you is soaked.</summary>
            public const float TidewaterSeconds = 3f, TidewaterVulnerability = 1.12f;
            /// <summary>SERRATED (Sanguine): the first basic of every chain opens a bleed.</summary>
            public const float SerratedBleedShare = 0.55f, SerratedSeconds = 4f;
            /// <summary>KNELL (Melancholy): a PERFECT weapon art staggers everything round you.</summary>
            public const float KnellRadius = 2.5f, KnellStagger = 1.5f;
            /// <summary>BACKDRAFT (Choler): a burning enemy that strikes you takes the rest of its burn at once.</summary>
            public const float BackdraftShare = 1f;
            /// <summary>SATURATE (Phlegm): soaking an enemy already soaked staggers it.</summary>
            public const float SaturateStagger = 0.6f;
            /// <summary>LANCET (Sanguine): a weapon art ends every bleed it strikes for this share of what was left.</summary>
            public const float LancetShare = 2f;
            /// <summary>PIN DOWN (Melancholy): a basic on a staggered enemy holds the stagger at least this long.</summary>
            public const float PinDownSeconds = 0.6f;

            public const int ScythingBodies = 3;
            public const float ScythingStagger = 0.6f;
            /// <summary>EDDY (Ricochet II): a disc's bounce soaks what it strikes.</summary>
            public const float EddySoakSeconds = 3f;
            public const float EddySoakVulnerability = 1.2f;
            /// <summary>BROADHEAD (Fletching II): an arrow leaves a bleed of this share of its hit.</summary>
            public const float BroadheadBleedShare = 0.3f;
            public const float BroadheadBleedSeconds = 3f;
            /// <summary>TIN WARD (Aegis II): the breaking ward strikes everything near you for this many
            /// of your own hits. It used to throw them back with the same push as Updraft and Phoenix.</summary>
            public const float TinWardHitUnits = 2f;
            /// <summary>PHOENIX: the rising blast sets everything near you burning, this many of your own
            /// hits over its seconds.</summary>
            public const float PhoenixBurnHitUnits = 3f;
            public const float PhoenixBurnSeconds = 4f;
            /// <summary>SEALED VESSEL (transformed 2026-10-21, the user's pick): every SplashEvery of
            /// meter LOST (faded or spilled, never spent on a release) splashes the element's own
            /// status on every enemy within the radius - Fire burns, Water soaks, Earth staggers,
            /// Air bleeds (the humours' elements). It used to make the meter fade half as fast.</summary>
            public const float SealedVesselSplashEvery = 0.2f;
            public const float SealedVesselRadius = 2.5f;
            public const float SealedVesselSeconds = 3f;
            /// <summary>A burn's or a bleed's damage a second, in the player's own hits.</summary>
            public const float SealedVesselDotHitUnits = 0.4f;
            public const float SealedVesselStagger = 1f;
            /// <summary>PATINA (transformed 2026-10-21, the user's pick): each PLATE a blow breaks throws a
            /// shard back at the enemy that broke it, in the player's own hits. It used to halve worn
            /// armour's penalty.</summary>
            public const float PatinaShardHitUnits = 2f;

            // ---------------------------------------------------------------- Anvil
            public const float HeavyPayoffArt = 12f;
            public const float OuroborosChance = 0.25f;
            public const float GreenLionArt = 25f;

            /// <summary>Crushing Blow: seconds a weapon art staggers what it hits. It made every art
            /// flinch armoured enemies - the one thing that defines a Heavy art.</summary>
            public const float CrushingBlowStagger = 1.5f;

            /// <summary>Celerity: the weapon art's lock at this share. Half took a Medium chain
            /// from 3.5 intervals to 2.75 - an unbent +27% damage that stepped past the run's
            /// attack-speed threshold and erased the weight classes' lock price.</summary>
            public const float CelerityLockMul = 0.75f;

            // ---------------------------------------------------------------- Hide
            public const float ThickenedHideHp = 10f;
            public const float FortitudeBelow = 0.30f;
            public const float FortitudeMul = 0.70f;
            public const float BloodletterLifesteal = 0.0075f;
            public const float StonestanceBrace = 20f;
            public const float LapisStillSeconds = 1f;
            public const float LapisMul = 0.5f;

            /// <summary>EQUIPOISE (the user's call, 2026-10-21: Fleetfoot, Evanescence's Graze and
            /// Stonestance's Brace coupled into one mitigation arc - "move, then stand"): stack I moves
            /// and grazes, stack II braces, and its Rubedo POISE halves the next hit taken after a change
            /// of pace held this long in the pace before it. Names Claude's, unconfirmed.</summary>
            public const float EquipoiseMove = 5f, EquipoiseGraze = 20f, EquipoiseBrace = 20f;
            public const float PoiseAfterSeconds = 1f, PoiseMul = 0.5f;
            public const float ReactivePlateSeconds = 2f;
            public const float ReactivePlateReduction = 0.20f;
            public const float ReactivePlateReductionII = 0.35f;
            public const float ReactivePlateCooldown = 5f;

            /// <summary>Tempered: the window's own cooldown at max stacks. It used to take 2 s off
            /// the DEFENSIVE ABILITY's cooldown on every window - Parry Stance's is 2.5 s, so a
            /// hit taken handed the parry straight back: parry spam, an unbroken immunity loop.
            /// No ledger entry shortens the defensive ability; the gear stat
            /// (AbilityCooldownReduction) is its one threshold.</summary>
            public const float ReactivePlateCooldownTempered = 3f;
            public const float AegisRenewSeconds = 10f;
            public const float AegisRenewSecondsII = 7f;
            public const float TinWardRadius = 3f;
            /// <summary>How far the ward's break throws a body (DragToward.Push), world units.</summary>
            public const float TinWardKnockback = 2.5f;
            public const float SecondWindHeal = 0.08f;
            public const float SecondWindHealSeconds = 3f;
            public const float GhostwalkSeconds = 0.6f;
            public const float GhostwalkCooldown = 6f;

            /// <summary>
            /// ONE CLOCK for everything the ledger makes land as nothing - Aegis's ward, Ghostwalk's
            /// window, Vapour's pass. After any of them turns a hit, none can for this long. Held
            /// together they were each priced alone and stacked to well over half of all hits
            /// negated, OUTSIDE the mitigation floor; the clock makes their sum a ceiling (one hit
            /// in this many seconds) rather than a product nobody priced.
            /// </summary>
            public const float NegationGapSeconds = 4f;

            // ---------------------------------------------------------------- Quicksilver
            public const float FleetfootMove = 5f;
            public const float WakeAfterSeconds = 1f;
            public const float WakeDamage = 50f;
            public const float EagleMove = 20f;
            public const float EagleSeconds = 2f;
            public const float EagleSecondsII = 3f;
            public const float StoopSeconds = 2f;
            public const float EvanescenceGraze = 20f;
            public const int VapourEvery = 4;

            // ---------------------------------------------------------------- Azoth
            public const float AttunementFill = 0.50f;
            public const float RichVeinGrowth = 15f;
            public const float MotherLodeRefill = 0.10f;
            public const float ElixirPower = 20f;
            public const float DilationArea = 8f;

            /// <summary>Expansion: the share of an area attack's edge LOSS it keeps (half). Full
            /// damage to the edge erased the falloff the Area stat is priced against.</summary>
            public const float ExpansionEdgeLoss = 0.5f;
            public const float ResidueSeconds = 4f;
            public const float ResidueRadius = 2.2f;
            /// <summary>Fire's residue burns, in the player's own hit units a second.</summary>
            public const float ResidueBurnHitUnits = 2.0f;
            public const float ResidueSoakSeconds = 3f;
            public const float ResidueSlow = 0.6f;
            public const float ResiduePull = 6f;
            public const float OverflowRefund = 0.40f;
            public const float TwinSparkDelay = 1f;
            public const float TwinSparkScale = 0.75f;

            // ---------------------------------------------------------------- Ledger
            public const int CuratorCards = 1;   // rerolls of the floor reward per stack
            public const int LodestoneFloors = 1;

            // ---------------------------------------------------------------- Blunted
            public const float DulledDamage = 12f;
            public const float HeavyArmsSpeed = 12f;
            /// <summary>Cold Iron: each stack takes this share of a crit's bonus damage.</summary>
            public const float ColdIronShare = 1f / 3f;
            public const float QuenchedMul = 0.75f;
            public const int CementationEvery = 4;
            public const float FumblerChance = 1f / 9f;
            /// <summary>Lapsus (Fumbler's Nigredo): seconds a swing that passed through holds the
            /// player where they stand - no moving, no attacking.</summary>
            public const float LapsusStumble = 0.4f;
            public const float FelicityChance = 1f / 9f;
            public const float OvercommittedLock = 0.30f;
            public const float OverextendedTaken = 0.60f;
            /// <summary>COMMITTED (transformed 2026-10-21, the user's pick): this share of every blow taken
            /// while an art locks you is added to your next art's first hit, banked up to CapHitUnits
            /// of your own hits. It used to cut the damage taken while locked.</summary>
            public const float CommittedShare = 0.5f;
            public const float CommittedCapHitUnits = 5f;
            public const float ShortArmRange = 10f;
            public const float CrampedFrom = 0.5f;
            public const float CrampedDamage = 40f;
            public const float CloseQuartersWithin = 0.5f;
            public const float CloseQuartersDamage = 25f;
            public const float DeliberateDamagePerBasic = 8f;

            /// <summary>Dross, per stack: Weapon Art lost - Heavy Payoff's missing mirror, on the
            /// half of every build's damage its arts deal. Slag (III): arts can't crit. Gilding
            /// (its Albedo): Weapon Art.</summary>
            public const float DrossArt = 12f;
            /// <summary>GILDING (transformed 2026-10-21, the user's pick - the whole chain): an art gilds
            /// what it strikes, and every basic on a gilded body until the next art adds this crit chance,
            /// into the one pool (past the cap it is crit damage - nothing forces a crit). It used to be
            /// +20 Weapon Art.</summary>
            public const float GildingCrit = 0.25f;
            /// <summary>How long Gilding's gilt ring stays on the floor under a body it marked.</summary>
            public const float GildingMarkSeconds = 1.2f;

            // ---------------------------------------------------------------- Brittle
            public const float ThinBloodHp = 11f;
            public const float AnaemiaAbove = 0.5f;
            public const float AnaemiaMul = 0.5f;
            public const float FuryBelow = 0.5f;
            public const float FuryDamage = 50f;
            /// <summary>Paper Guard, per stack: damage taken, OUTSIDE the mitigation floor.</summary>
            public const float PaperGuardTaken = 0.17f;
            public const float ExposedFloor = 0.60f;

            /// <summary>Adamant: run-layer Resilience, inside the mitigation floor. It LOWERED the
            /// floor from 35% to 25% - a boon moving the threshold every mitigation stat is
            /// tuned against, worth -29% damage taken to exactly the build already at it.</summary>
            /// <summary>ADAMANT (transformed 2026-10-21, the user's pick): a blow taking over BlowShare of
            /// max health tempers you - this much Resilience for AdamantSeconds, inside the one floor.</summary>
            public const float AdamantResilience = 30f;
            public const float AdamantBlowShare = 0.15f;
            public const float AdamantSeconds = 5f;
            public const float SlowKnitHeal = 0.20f;
            public const float HollowCeiling = 0.60f;
            public const float VitalSparkRegen = 0.01f;
            /// <summary>RUST: blows a floor's PLATING covers fewer, a stack (Tuning.Defense.ArmorPerPlate) -
            /// a cost may lower a gear threshold. It made armour wear 50% faster until plating
            /// (2026-10-20), when that stopped reaching a geared player at all. KILN-FIRED, its mirror,
            /// was CUT the same day (the user's call): a boon may not raise plating, and slower wear
            /// under plating was worth about 1%.</summary>
            public const float RustPlates = 3f;
            public const float CorrosionRepairMul = 0.5f;
            /// <summary>Corrosion strips armour's cover this much faster than its condition falls -
            /// 2 leaves nothing at half condition (Durability.DamageTakenMultiplier). Replaced "worn
            /// armour's penalty lands outside the floor" when armour became protection (2026-11-03).</summary>
            public const float CorrosionCoverLossMul = 2f;
            public const int OpenStanceHits = 1;

            // ---------------------------------------------------------------- Tithe
            /// <summary>Blood Price, per stack: max health a swing costs.</summary>
            public const float BloodPriceSwing = 0.008f;
            public const float HaemorrhageBelow = 0.5f;
            public const float PelicanHeal = 0.006f;
            public const float WitheringPerFloor = 0.02f;
            public const float WitheringCap = 0.35f;
            /// <summary>VIRIDITAS (transformed 2026-10-21, the user's pick): each floor starts you with a
            /// shield of this share of max health, spent before health. It used to grow max health.</summary>
            public const float ViriditasShield = 0.10f;
            public const float TollFraction = 0.10f;
            public const float TributeHeal = 0.20f;
            /// <summary>Souring, per stack: Damage lost for every SouringEverySeconds on a floor,
            /// up to SouringCap a stack.</summary>
            public const float SouringDamage = 5f;
            public const float SouringEverySeconds = 10f;
            public const float SouringCap = 20f;
            public const float AcetumTaken = 0.05f;
            // MATURATION (transformed 2026-10-21, the user's pick): every SouringEverySeconds on a floor,
            // the next art strips the armour of everything it hits. No number of its own.
            public const float BackfireFraction = 0.12f;
            public const float RecoilSeconds = 0.6f;
            public const float ReboundHeal = 0.08f;

            /// <summary>Induration, per stack: enemies' health (not bosses'). Coagulation (III):
            /// elites have this much more on top. Mollification (its Albedo): enemies' health.
            /// The one cost on what the ENEMY brings - it taxes every damage source at once,
            /// releases, burns and repeats included, which Dulled's Damage points miss.</summary>
            public const float IndurationHealth = 0.12f;
            public const float CoagulationEliteHealth = 0.25f;
            /// <summary>MOLLIFICATION (transformed 2026-10-21, the user's pick): an enemy's armour broken by
            /// your hit shatters - every OTHER enemy within the radius takes the shards, in your own hits.
            /// It used to take health and armour off every enemy.</summary>
            public const float MollificationRadius = 1.8f;
            public const float MollificationShardHitUnits = 1f;

            // ---------------------------------------------------------------- Leaden
            public const float AnchoredMove = 10f;
            public const float MiredSlowMul = 2f;
            /// <summary>Mired (Anchored III) also slides you after you stop, as in water - the
            /// slide that was Drag's, a one-stack cost careful players took for free.</summary>
            public const float MiredSlide = 0.6f;
            /// <summary>LIGHTFOOT (transformed 2026-10-21, the user's pick): the defensive ability drops
            /// an ANCHOR; pressing it again inside AnchorSeconds, while it recharges, snaps the player
            /// back along the ground, cutting every enemy within CutWidth of the line. Movement only -
            /// no immunity, no parry window, the cooldown untouched. It used to be +12 Move Speed.</summary>
            public const float LightfootAnchorSeconds = 4f;
            public const float LightfootSnapSpeed = 20f;
            public const float LightfootCutWidth = 0.7f;
            public const float LightfootCutHitUnits = 2.5f;
            public const float EncumberedCooldown = 0.35f;

            // ---------------------------------------------------------------- the Nigredos' exposures
            // Every Nigredo taxes every build (the user's call, 2026-10-10): the cost's own weak
            // moment becomes a window of damage taken, OUTSIDE the mitigation floor. With five
            // circles a run a Nigredo is the price of an Albedo, and a narrow one (a Striker maxing
            // Leaky Vessel) cost nothing to carry to a circle.

            /// <summary>Shackled (Encumbered III): while the defensive ability recharges.</summary>
            public const float ShackledTaken = 0.25f;
            /// <summary>Barren (Stubborn Ore III): while the meter is under BarrenBelow.</summary>
            public const float BarrenTaken = 0.15f;
            public const float BarrenBelow = 0.5f;
            /// <summary>Wet Ash (Smother III): while under WetAshBelowStacks heat.</summary>
            public const float WetAshTaken = 0.15f;
            public const int WetAshBelowStacks = 3;
            /// <summary>Ebb (Low Water III): while not surging.</summary>
            public const float EbbTaken = 0.10f;
            /// <summary>Doldrums (Becalmed III): while under DoldrumsBelow momentum.</summary>
            public const float DoldrumsTaken = 0.15f;
            public const float DoldrumsBelow = 0.5f;
            // UNSHACKLED (transformed 2026-10-21, the user's pick): using the defensive ability
            // readies the next art - the chain moves on one basic. No number. It was a parry's
            // stagger round you - Antipathy's twin.

            // ---------------------------------------------------------------- Leaking
            public const float StubbornOreGrowth = 20f;
            /// <summary>CONCENTRATE (transformed 2026-10-21, the user's pick): a release from a FULL
            /// meter reaches this much further. It used to be +60 Elemental Power.</summary>
            public const float ConcentrateFullRadiusMul = 2f;
            public const float LeakyVesselDecay = 0.50f;
            public const float CrackedVesselSpill = 0.15f;
            public const float FrayingComboMul = 0.5f;
            public const int GoldenChainEvery = 3;

            // ---------------------------------------------------------------- Blindfold
            public const float MurkStrength = 0.5f;
            public const float DeadWeightSeconds = 1f;   // + one per stack: 2, 3, 4
            public const float RetrogradeEvery = 10f;
            public const float RetrogradeEveryII = 6f;
            public const float RetrogradeSeconds = 2f;
            public const float RetrogradeWarning = 0.75f;
            public const float ContrarySeconds = 1f;
            public const float AntipathyEvery = 10f;
            public const float AntipathySeconds = 1.5f;
            public const float AntipathyRadius = 3f;
            public const float ProjectionEvery = 12f;
            public const float ProjectionEveryII = 7f;
            public const int ProjectionLines = 4;
            public const float ProjectionWarning = 1f;
            public const float ProjectionBurn = 2f;
            /// <summary>A line's burn a second on the player, scaled like a spire's lines and every
            /// other hazard (FloorDifficulty.Damage).</summary>
            public const float ProjectionDamagePerSecond = 14f;
            public const float ProjectionHalfWidth = 0.35f;
            public const float LeyLinesEvery = 8f;
            public const float LeyLinesHitUnits = 5f;

            // ---------------------------------------------------------------- the elements
            /// <summary>The trap boons' stack II: the same bonus for all four, for the same time
            /// after contact (the user's call).</summary>
            public const float TrapBonusDamage = 20f;
            public const float TrapBonusSeconds = 4f;
            public const int HearthStacks = 3;
            public const float HighTideSeconds = 3f;
            public const float DeepRootsHold = 1f;
            public const float BedrockHold = 1f;
            public const float TailwindFadeMul = 0.5f;
            public const float TailwindHoldII = 1f;
            public const float UpdraftRadius = 3f;
            public const float UpdraftKnockback = 2.5f;
            public const float SmotherPoints = 3.5f;
            /// <summary>PHLOGISTON (transformed 2026-10-21, the user's pick): each heat that fades or spills
            /// flares round you, burning every enemy within the radius. It doubled heat's Damage.</summary>
            public const float PhlogistonRadius = 2.2f;
            public const float PhlogistonBurnHitUnits = 0.5f;
            public const float PhlogistonBurnSeconds = 3f;
            public const float LowWaterSurge = 12f;
            public const float FloodVulnerability = 0.25f;
            public const float RestlessStillSeconds = 2f;
            public const float RestlessTaken = 0.20f;
            public const float QuicksandSpeed = 25f;
            /// <summary>MOUNTAIN (transformed 2026-10-21, the user's pick): after RestlessStillSeconds
            /// still, an enemy that strikes you is slowed. It used to be +20 Damage planted.</summary>
            public const float MountainSlowMul = 0.5f;
            public const float MountainSlowSeconds = 2f;
            /// <summary>LUCID (transformed 2026-10-21, the user's pick): an outlined enemy whose
            /// wind-up ends without its attack landing on you inside DodgeWindow is EXPOSED.</summary>
            public const float LucidDodgeWindow = 0.8f;
            public const float LucidExposed = 0.25f;
            public const float LucidExposedSeconds = 3f;
            /// <summary>OSSUARY (transformed 2026-10-21, the user's pick): kills leave a corpse that
            /// BURSTS when an enemy walks into it, striking every enemy within the radius. It used
            /// to block enemies.</summary>
            public const float OssuaryCorpseSeconds = 8f;
            public const float OssuaryBurstRadius = 1.4f;
            public const float OssuaryBurstHitUnits = 3f;
            public const float BecalmedAccuracyPerHit = 3f;
            /// <summary>GALE (transformed 2026-10-21, the user's pick): a streak of at least MinStreak lost
            /// to a whiff gusts out, throwing back every enemy within the radius. It doubled the crit
            /// floor's climb.</summary>
            public const int GaleMinStreak = 3;
            public const float GaleRadius = 2.5f;
            public const float GalePush = 1.6f;
            /// <summary>BASILISK (transformed 2026-10-21, the user's pick): one target held this long is
            /// stoned - slowed and taking more - for as long as it stays held.</summary>
            public const float BasiliskHoldSeconds = 3f;
            public const float BasiliskSlowMul = 0.5f;
            public const float BasiliskVulnerability = 0.15f;

            // ---------------------------------------------------------------- the weapon classes
            public const float FletchingPierce = 15f;
            public const int RicochetBounces = 1;

            /// <summary>Broadhead and Boomerang: run-layer Pierce / Cleave at a Gold weapon primary's
            /// worth. "Pierced enemies take the full hit" and "ricochets lose nothing" erased the
            /// stats their gear rolls are.</summary>
            public const float BroadheadPierce = 36f;
            public const float BoomerangCleave = 36f;

            /// <summary>
            /// The most one kill counts for in the per-kill entries (Ouroboros, Mother Lode), in
            /// Chaser-equivalents of its wave cost - the Rift Box's measure. Counted per BODY they
            /// scaled with how many enemies a floor had, not how much killing it took: a swarm floor
            /// banked an art every few kills. An elite still counts for up to this many.
            /// </summary>
            public const float KillWorthCap = 4f;

            // ---------------------------------------------------------------- combinations
            public const float PhoenixRise = 0.40f;
            public const float PhoenixRadius = 3f;
            public const float DamasceneDamage = 18f;
            /// <summary>Damascene: hits on the scored body that get the bonus - the next chain's
            /// basics AND its art. Basics alone were a fifth of a chain's damage.</summary>
            public const int DamasceneHits = 3;
            public const float HuntSeconds = 3f;
            /// <summary>Wellspring: every Nth release fires twice. "The first each floor" was one
            /// release in three or four - a boon the model priced at 4%.</summary>
            public const int WellspringEvery = 2;
            public const float CataclysmStagger = 2f;
            public const float GlassBonesBelow = 0.5f;
            public const float GlassBonesTaken = 0.40f;
            public const float SolNigerBeyond = 6f;
            public const float HaemophiliaFraction = 0.15f;
            public const float HaemophiliaSeconds = 3f;
            public const float SenescenceTaken = 0.02f;
            /// <summary>Bloodstone: one Damage point for every this-much health missing.</summary>
            public const float BloodstoneMissingPerPoint = 0.02f;
            public const float BloodstoneCap = 30f;
            public const float SlowFirePowerPerSecond = 3f;
            public const float SlowFireCap = 60f;
            public const float BlindsightCrit = 0.10f;
            public const float RetrogradeMotionMove = 40f;
            public const float RetrogradeMotionTakenMul = 0.70f;
        }

        /// <summary>
        /// The three principle chains - the identity half of the mastery board.
        ///
        /// Every node on a board carries a point in exactly one principle, and crossing a
        /// threshold (<see cref="Progression.MasteryBoard.Thresholds"/>, 8/16/22/28) unlocks the
        /// next link of that principle's chain. Four links each. The board holds roughly 47 points
        /// per principle and the cap is 50, so a capped character completes ONE chain outright and
        /// gets partway into a second - one completed, one tasted, one untouched. That shape is
        /// the whole reason the two-layer design exists, and it falls out of the cap rather than
        /// needing a rule.
        ///
        /// EVERY CHAIN TRIGGERS OFF A UNIVERSAL, COUNTABLE EVENT - attacks landed, hits taken,
        /// distance moved - and never anything element- or weapon-specific. That is what lets one
        /// principle layer sit under all four boards without secretly favouring one element's kit.
        ///
        /// EACH CHAIN CLOSES ON ITSELF at its last link: the final effect scales off the thing the
        /// chain spent its earlier links accumulating. More commitment produces a bigger final
        /// number rather than a flat one.
        /// </summary>
        public static class Principle
        {
            // ---------------------------------------------------------------- Sulfur: the volatile

            /// <summary>
            /// SEASON (link 1) - every landed BASIC marks its target.
            ///
            /// Basics only, deliberately. Sulfur is the aggression principle and its verb is
            /// sustained pressure; letting finishers season too would make the chain fire hardest
            /// off the swing that already pays best.
            /// </summary>
            public const int SeasonMaxStacks = 5;
            public const float SeasonSeconds = 6f;

            /// <summary>DETONATE (link 2) - an elemental release sets off every mark on the field.
            /// 0.4 of the player's own basic hit per stack (PlayerController.HitUnit), so five
            /// stacks on one body is two basics and a marked crowd is the real payoff - and it grows
            /// with the character, where a flat 0.4 of the BASE hit was outgrown by floor 30.</summary>
            public const float DetonateHitUnitsPerStack = 0.4f;

            /// <summary>SPLASH (link 3) - each detonation also catches what is near it.</summary>
            public const float DetonateSplashRadius = 1.6f;
            public const float DetonateSplashFraction = 0.35f;

            /// <summary>SWELL (link 4) - the splash grows with how many marks went off at once,
            /// which is the chain closing on itself. Capped so a very large crowd cannot run away
            /// with it.</summary>
            public const float DetonateSplashPerMark = 0.04f;
            public const float DetonateSplashFractionMax = 0.9f;

            // ---------------------------------------------------------------- Salt: the fixed

            /// <summary>WARD (link 1) - every hit TAKEN stacks temporary damage reduction.
            /// 8% a stack to a cap of five, so a character being worn down gets progressively
            /// harder to wear down - which is Salt's whole claim.</summary>
            public const float WardPerStack = 0.08f;
            public const int WardMaxStacks = 5;
            public const float WardSeconds = 5f;

            /// <summary>
            /// RETURN (link 2) - at full Ward the next hit taken reflects onto whatever is near,
            /// and the Ward is spent.
            ///
            /// Over 1.0 because it is paid for: five hits taken to arm it, and it costs the whole
            /// Ward. "Equivalent exchange" made literal in a combat mechanic.
            /// </summary>
            public const float ReturnFraction = 1.2f;
            public const float ReturnRadius = 3f;

            /// <summary>GUARD (link 3) - Return also buys a moment of real protection, so the hit
            /// that triggers it is not immediately followed by the one that kills you.</summary>
            public const float ReturnGuardSeconds = 1.2f;
            public const float ReturnGuardReduction = 0.4f;

            /// <summary>TEMPER (link 4) - Return scales with the character's own Resilience, so a
            /// tankier build hits back harder. The chain closing on itself.</summary>
            public const float ReturnPerResilience = 1.5f;

            // ---------------------------------------------------------------- Mercury: the fluid

            /// <summary>QUICKSILVER (link 1) - moving builds a charge. World units of travel for
            /// a full one; about three and a half seconds of running at base speed.</summary>
            public const float QuicksilverDistance = 22f;

            /// <summary>
            /// PHASE STRIKE (link 2) - at full charge the next hit ignores the target's armour.
            ///
            /// PENETRATION, NOT MORE DAMAGE, because Mercury's signature is amalgamation rather
            /// than combustion - it passes through rather than breaking. It is also the only
            /// answer in the game to a shielded elite other than chewing the shield down.
            /// </summary>
            public const float PhaseStrikeSeconds = 6f;

            /// <summary>SLIPSTREAM (link 3) - a Phase Strike refunds speed.</summary>
            public const float SlipstreamBonus = 0.45f;
            public const float SlipstreamSeconds = 1.5f;

            /// <summary>FLOW (link 4) - the refund lasts longer the further was travelled to earn
            /// it. Measured over the charge that was actually spent, so standing still and letting
            /// it sit does nothing. The chain closing on itself.</summary>
            public const float SlipstreamPerExtraDistance = 0.06f;
            public const float SlipstreamSecondsMax = 4f;
        }

        /// <summary>
        /// The between-floors reward screen (UI.FloorRewardScreen): two weapon art cards and one
        /// RESTORE card drawn from Heal / Repair / Experience. Heal is in the draw only while hurt,
        /// Repair only while armour is worn; Experience always is, so a full player is offered it.
        /// </summary>
        public static class FloorRewards
        {
            /// <summary>Weapon art cards offered side by side (fewer when the class pool runs short).</summary>
            public const int ArtOffers = 2;

            /// <summary>
            /// The Experience card's element MASTERY XP, as a share of what the floor itself paid
            /// (GameBootstrap.MasteryXpPerFloor, after the daily taper - so the card tapers with it).
            /// It used to grant a flat 150 to the character's profile XP, untapered: fifteen kills'
            /// worth into a number that drives nothing.
            /// </summary>
            public const float XpCardFloorShare = 0.5f;

            /// <summary>
            /// The odds the restore draw's always-present entry is CALX instead of Experience. Calx
            /// only competes with XP - never with a Heal or Repair a hurt player needs.
            /// </summary>
            public const float CalxChance = 0.5f;

            /// <summary>
            /// Calx one card pays, always of <see cref="CalxTier"/>, within the allowance
            /// (<see cref="FloorsPerCalx"/>).
            /// </summary>
            public const int CalxPerCard = 1;

            /// <summary>
            /// BRONZE ONLY, whatever the depth. Banding it with the drops (Gold from floor 50) would
            /// make a calx card a third of a Gold box every floor of a deep run; Bronze can't be
            /// farmed into anything that matters.
            /// </summary>
            public const Art.Gear.LootTier CalxTier = Art.Gear.LootTier.Bronze;

            /// <summary>
            /// The calx ALLOWANCE grows with depth: one calx per this many floors cleared, an
            /// unspent one carried forward. While none is left, the draw's entry is Experience.
            ///
            /// Sized against the drop budget (Tuning.GearRoll.EnemyGearDropChance + boss boxes) in
            /// calx-equivalents (a piece ~1.3 with stars, a box 3): an extract at floor 25 drops
            /// ~10, a full clear ~48. The allowance is 2 and 10 - about a fifth either way, and
            /// all Bronze where the drops are mostly Silver and Gold deep down. A flat per-run cap
            /// was tried first and paid shallow runs the most: 6 calx was half again a floor-25
            /// extract's drops.
            /// </summary>
            public const int FloorsPerCalx = 10;
        }

        /// <summary>
        /// The daily reward taper - the run economy's anti-farming measure.
        ///
        /// IT APPLIES TO XP ONLY, AND NOT TO LOOT. That is a change from the original design note,
        /// which tapered both, and the reason is the extraction system that was built after it.
        ///
        ///     XP     accrues per floor cleared and is BANKED WHATEVER HAPPENS - EndRun grants it
        ///            on a death exactly as on an extraction. Nothing throttles it, so without a
        ///            taper an account can grind mastery without limit.
        ///
        ///     LOOT   is the run's STAKE. Lose without extracting and all of it is gone, and only
        ///            Diamond and Black Diamond are tradeable at all - both gated behind deep
        ///            floors. Risk, depth and tier-gating already throttle it three ways over.
        ///
        /// So tapering loot as well would tax the same thing twice, and it would do it in the worst
        /// possible shape: a player who pushed to 100 and died would lose every item AND face worse
        /// drop rates on the run they go back for. Losing everything and then finding it harder to
        /// replace is a compounding punishment for a bad night, and bad-night spirals are the one
        /// thing an extraction economy most needs to avoid - the loss is supposed to sting and then
        /// be answerable.
        ///
        /// A LOST RUN STILL SPENDS THE TAPER for the floors it cleared, and that is fair rather
        /// than harsh: it also BANKED the XP for those floors. The taper counts what was paid out,
        /// not what was survived.
        /// </summary>
        public static class Taper
        {
            /// <summary>
            /// Floors per day that pay FULL XP. Set to a full clear, so a player doing one deep run
            /// a day never feels the taper at all - it exists for grinding, not for playing.
            /// </summary>
            public const int FullUntilFloors = 100;

            /// <summary>
            /// The floor the curve settles to, and it is deliberately well above zero. An account
            /// is never told to stop playing, only that the marginal run pays less - a taper that
            /// reached zero would be a daily lockout wearing a curve's clothing.
            /// </summary>
            public const float MinMultiplier = 0.25f;

            /// <summary>
            /// XP multiplier for the next floor, given how many have been cleared today.
            ///
            /// Flat until the allowance, then 1/n - so the SECOND full clear of a day pays half,
            /// the third a third, settling at a quarter. Harmonic rather than exponential because
            /// exponential decay reaches "pointless" fast enough that a long session stops being
            /// worth playing, which is the outcome this is shaped to avoid.
            /// </summary>
            public static float Multiplier(int floorsToday)
                => floorsToday < FullUntilFloors
                    ? 1f
                    : UnityEngine.Mathf.Max(MinMultiplier, FullUntilFloors / (float)floorsToday);
        }

        /// <summary>
        /// A run carried on across sessions - a closed tab, a crash, a lost connection, or a player
        /// leaving to come back later (CONTINUATION.md; Chain/RunSnapshot, GameBootstrap's
        /// "continuation" section). The run is SNAPSHOTTED at every floor's start and clear; between
        /// those a HEARTBEAT carries health and armour, and a resume replays the floor from its
        /// snapshot at the lower of the two healths.
        /// </summary>
        /// <summary>
        /// THE RUN CLOCK and its HEAT (Core.RunClock; SHORT-DESCENT.md). The clock runs from a floor's
        /// start to its clear, as the service times it (web/service/src/runFormat.ts walkInSeconds -
        /// keep the two in step). Heat - the Short Descent's - steps x TierStep each TierSeconds for
        /// Tiers tiers (1.00 .. 1.40 at 50-60 min), then from CollapseAtSeconds (the GATE COLLAPSE)
        /// x CollapseStep more every CollapseStepSeconds, uncapped (the user's call). Set "whatever
        /// matches Classic best": the smallest step the hourglass can still make felt, with the
        /// depth curve divided by an on-pace player's heat (RunClock.OnPaceHeat).
        /// </summary>
        public static class RunClock
        {
            /// <summary>Seconds of each floor attempt not counted: its start is written as the floor
            /// begins to build, a few seconds before the first spawn.</summary>
            public const float WalkInSeconds = 3f;
            public const float TierSeconds = 600f;

            /// <summary>
            /// THE SHORT DESCENT's flat LIFESTEAL for every class (the user's call, 2026-10-25): its
            /// reward rings come every second floor, so half the Heal cards are gone - 1% of every hit
            /// dealt comes back as health instead. Joins the one lifesteal pool, under its cap and its
            /// per-second limit (Tuning.Stats.LifestealCap / LifestealHealPerSecond). Short only.
            /// </summary>
            public const float ShortLifesteal = 0.01f;
            public const int Tiers = 6;
            public const float TierStep = 1.07f;
            public const float CollapseAtSeconds = 3600f;
            public const float CollapseStepSeconds = 300f;
            public const float CollapseStep = 1.10f;

            /// <summary>
            /// THE SHORT DESCENT'S OPENING RAMP (the user's call, 2026-10-21 - ten playtests died on
            /// floors 2-4, every enemy kind met by floor 3): its first RampEasyFloors floors are
            /// Classic's depth, one a floor, so enemy kinds debut one a floor and damage climbs
            /// Classic's 10% a floor; from there depth climbs linearly to twice the floor at
            /// RampCatchUpFloor (2.5 a floor), and is twice the floor after it. Floor 50 is still
            /// depth 100. Core.RunFormat.Depth.
            /// </summary>
            public const int RampEasyFloors = 5;
            public const int RampCatchUpFloor = 15;
        }

        public static class Continuation
        {
            /// <summary>
            /// Seconds between heartbeats while health or armour is changing - none while they hold
            /// still. Also sent at once when the window loses focus. What a hard close can win is at
            /// most this long of damage, on a floor it must then fight again from the start. ~200
            /// bytes a beat: at 1,000 players mid-fight, ~200 small writes a second.
            /// </summary>
            public const float BeatSeconds = 5f;

            /// <summary>How long leaving a run (SUSPEND) waits for its last snapshot to reach the store
            /// before going back to the hub anyway - the run is then as the snapshot before it left.</summary>
            public const float LeaveFlushSeconds = 6f;

            /// <summary>
            /// A BOSS FIGHT LEFT PART-WAY is resumed with the boss's health kept in steps of
            /// 1/BossSteps, ROUNDED UP (the user's call, 2026-10-14): a boss at 40% comes back at
            /// 50%, one at 75% at 75%. The fight is replayed from its start like any floor, but
            /// the damage done is not all thrown away - and quitting can never take MORE off a boss
            /// than fighting did, so it buys nothing. Each step crossed is sent at once, not on the
            /// heartbeat's clock.
            /// </summary>
            public const int BossSteps = 8;

            /// <summary>
            /// A CLOCK left running - the Labyrinth's, a Collapsing Rift's - is NOT started again on a
            /// resume (the user's call, 2026-10-14): a fresh clock would sell a second attempt at the
            /// race for a quit. It goes on from the seconds already spent, plus this much to find
            /// one's feet. Granted once against the true time spent, so quitting again and again
            /// never adds up. The Labyrinth is put back exactly as left (where the player stood);
            /// a Collapsing Rift's fight replays fresh, so its clock runs against a fresh wave.
            /// </summary>
            public const float ReorientSeconds = 1f;

            /// <summary>While a clock runs, a heartbeat every this many seconds (whatever health does).</summary>
            public const float ClockBeatSeconds = 1f;
        }

        /// <summary>
        /// Bosses.
        ///
        /// THE SHAPE, WHICH EVERY BOSS SHARES: a cadence of abilities the player has to LEARN,
        /// with the specific phrase randomised so it must be read live rather than memorised
        /// between attempts, and an enrage that plays the same material harder rather than
        /// introducing new material. A boss whose enrage is a different fight teaches nothing with
        /// its first two minutes.
        ///
        /// THE FIRST ONE - the Wreathe (it was the Cantor) - is a teleporting singer on a floor cut
        /// into eight slices round a safe centre (see <see cref="Bosses.ArenaSectors"/>), and its
        /// cycle is CALL AND RESPONSE (the user's rules, 2026-10-26):
        ///
        ///     PRELUDE  rings rise from its hood: the phrase is about to begin.
        ///     CALL     it teleports round the slices, SINGING each slice's note; its voice flies at
        ///              the player as rings. Untouchable. This is the melody.
        ///     BREATH   it holds still above the room - time to recall the phrase.
        ///     ANSWER   the player STEPS the phrase: on each beat, stand in the slice it sang that
        ///              note from. Every other slice hurts; the centre is safe but cuts nothing.
        ///              Each note landed cuts one ring of its guard.
        ///     REST     every ring cut, it unravels into the middle, open. A miss and the guard
        ///              holds: no window, a new phrase of the same length.
        ///
        /// The answer never shows which slice is right - every slice fills together (the clock),
        /// and only the cut, AFTER the beat, confirms it.
        /// </summary>
        public static class Boss
        {
            /// <summary>The bosses' figures are drawn at weapon density (75 texels a unit): each figure's code
            /// redraws on a grid this many times finer than the body's 37.5 (ENGINEERING.md, densities).
            /// 1 puts them back at body density.</summary>
            public const int FigureFine = 2;

            /// <summary>
            /// Health, and it is DERIVED from the windows rather than picked.
            ///
            /// A boss is only damageable during REST, so its health is really a statement about
            /// how many windows the fight lasts. The reference player is an unbuffed greatsword on
            /// the Medium chain: 2 basics + a 5x finisher is 7 basics of damage over 3.5 basic
            /// intervals, so 70 damage per 1.47s - about 47.6 DPS.
            ///
            /// A REST of 5.5s is not 5.5s of swinging. The player has to arrive: up to
            /// TeleportRadius away at MoveSpeed 6.5 is about 0.85s, leaving ~4.65s, which is three
            /// full chains (4.41s) with a little slack rather than three-and-a-fraction. Three
            /// chains is 210 damage, and it is countable - a player can feel that the window is
            /// exactly three.
            ///
            /// 840 is four of those windows. With <see cref="EnrageAt"/> at 35% the fight comes
            /// out as three normal cycles and two shorter enraged ones - learn it, execute it
            /// twice, then survive it - and lands around a minute, which is a boss rather than an
            /// elite with more health.
            ///
            /// This is the FLOOR-1 figure: scaled by Enemies.FloorDifficulty.BossHp (HpPerFloor),
            /// which follows the ledger's growth so a typical player at any depth still meets
            /// about four windows. A geared character kills it faster, which is what gear is
            /// for - but never in fewer windows than WindowCap allows.
            /// </summary>
            public const float Hp = 840f;

            /// <summary>Boss health per floor, as a fraction of Hp. 0.03 tracks the ledger's
            /// measured x3.70 by floor 100, so the reference player's window count holds with
            /// depth. Deliberately NOT Enemy.HpPerFloor (0.09) - see FloorDifficulty.BossHp.</summary>
            public const float HpPerFloor = 0.03f;

            /// <summary>
            /// The most of a boss's MAX health one REST window can take. Once it is reached the
            /// boss closes early (Health.Floor, then the window ends) - it does not stand there
            /// absorbing hits for nothing.
            ///
            /// THIS IS WHAT KEEPS THE FIGHT A FIGHT AT ENDGAME. Max gear and a capped board put a
            /// player near 4.8x the reference DPS before the ledger, which empties an uncapped
            /// boss inside one window and skips the cadence the fight is built to teach. 0.30 means
            /// 100 -> 70 -> 40 -> 10 -> dead: at least four windows, the fourth after EnrageAt -
            /// three cycles learned and executed, one survived - whatever is brought to it. Gear
            /// still pays: a strong player reaches the cap in the first seconds of the window and
            /// is out of danger sooner. Every boss uses it.
            /// </summary>
            public const float WindowCap = 0.30f;

            /// <summary>Fraction of health at which the cycle compresses. With WindowCap at 0.30
            /// this lands after the third window.</summary>
            public const float EnrageAt = 0.35f;

            /// <summary>How far out the boss stands when it appears in a slice. Inside the arena's
            /// SHORT half-extent (7) with clearance, so the ring is a circle rather than an
            /// ellipse squashed to the room.</summary>
            public const float TeleportRadius = 5.5f;

            /// <summary>Seconds per note while calling; from band <see cref="EnemyBands.WreatheFastCallFromBand"/>
            /// the faster tempo.</summary>
            public const float CallNoteSeconds = 0.85f;
            public const float CallNoteSecondsFast = 0.60f;

            /// <summary>How long it holds a slice before its voice leaves, so an appearance is a
            /// beat rather than a hit.</summary>
            public const float CallAimSeconds = 0.35f;

            /// <summary>
            /// THE CADENCE HOLDS THE CAMERA (the user's call): from the prelude to the last beat the
            /// view eases onto the room's centre and out to the whole room - the shift in focus says
            /// this matters - and back to the player for the rest. 7.2 puts 75 screen pixels on a unit
            /// at 1080p - a whole number per texel for the floors and walls (1.5x the arena's 4.8).
            /// </summary>
            public const float HoldViewHalfHeight = 7.2f;
            public const float HoldEaseSeconds = 0.8f;
            /// <summary>The highest a northern note is sung from (its root), so the figure stays
            /// clear of the boss bar in the held view. Above InnerRadius, so a split's outer half.</summary>
            public const float StationMaxNorth = 4.0f;

            /// <summary>Where it waits through the prelude and the breath: over the north slice, low
            /// enough that the whole figure is clear of the north wall and the boss bar.</summary>
            public const float AboveY = 3.6f;

            /// <summary>The rings rising from the hood before the call: the phrase begins.</summary>
            public const float PreludeSeconds = 1.2f;

            /// <summary>ITS VOICE IS THE ATTACK: the sung rings fly at the player. CHIP damage, a
            /// floor-1 figure scaled by FloorDifficulty.Damage like every other enemy's.</summary>
            public const float VoiceDamage = 12f;
            public const float VoiceSpeed = 7.5f;
            public const float VoiceLifetime = 3f;
            public const float VoiceHitRadius = 0.32f;
            /// <summary>From band 1 it LEADS: aimed where the player will be when it arrives, at
            /// most this far ahead.</summary>
            public const float VoiceLeadMax = 2.5f;

            // ---- BREATH: time to recall ----

            /// <summary>The breath grows with the phrase (the user's pick): Base + PerNote x notes,
            /// 2.5 s for five, 3.4 s for eight.</summary>
            public const float BreathBaseSeconds = 1.0f;
            public const float BreathPerNoteSeconds = 0.3f;

            // ---- ANSWER: the phrase, stepped ----

            /// <summary>Seconds per note while answering (the user's pick). Crossing the centre to
            /// the opposite slice is ~3 units, ~1.1 s at a walk.</summary>
            public const float AnswerNoteSeconds = 1.4f;
            /// <summary>Share of a note spent filling (every slice together - the clock) before the
            /// beat; the rest is the vents and the step to the next.</summary>
            public const float AnswerFillShare = 0.75f;
            /// <summary>How long the wrong slices vent after the beat (a picture - the test is the beat).</summary>
            public const float VentSeconds = 0.45f;

            /// <summary>The SAFE CENTRE's radius, and (enraged) the ring that splits every slice in
            /// two, and where the boss stands to sing an inner half.</summary>
            public const float SafeRadius = 1.6f;
            public const float InnerRadius = 3.7f;
            public const float InnerStation = 2.65f;

            /// <summary>
            /// What standing in a WRONG slice on the beat costs, as a fraction of the player's MAX
            /// health - a MECHANIC hit, so it costs the same at floor 10 and floor 90 whatever the
            /// build. MITIGATED like any hit (Health.Take applies Vulnerability), so defensive gear
            /// still matters; MaxHp does not help against it, by design. The centre costs nothing.
            /// </summary>
            public const float EruptionFraction = 0.26f;

            /// <summary>The guard held (a note missed): a beat before it sings again.</summary>
            public const float GuardHoldsSeconds = 1.0f;

            /// <summary>Notes in the first phrase, and one more for every window OPENED (a failed
            /// phrase is sung again at the same length). Capped at the eight slices.</summary>
            public const int BaseNotes = 5;
            public const int MaxNotes = ArenaSectorCount;

            // ---- REST: the window ----

            public const float StunSeconds = 5.5f;
            public const float StunSecondsEnraged = 3.5f;

            /// <summary>Beat between movements, so the fight reads as phrased rather than
            /// continuous.</summary>
            public const float BeatSeconds = 0.7f;

            /// <summary>
            /// The mini-boss cadence, in floors - every tenth floor is a boss floor.
            ///
            /// It used to set where Rifts opened too. Rifts are now drawn per floor by
            /// Rifts.FloorPlanner (see Tuning.Floors), with a guaranteed one only after each avatar.
            /// </summary>
            public const int RiftInterval = 10;

            /// <summary>How many carried pieces fit through a Rift before the capacity domain is
            /// spent on. One, so the first real decision is which ONE.</summary>
            public const int BaseRiftCapacity = 1;

            /// <summary>
            /// How many gear pieces a run can carry at risk (the user's call, 2026-11-06): 5 until
            /// floor 10 is cleared, 7 after it, 10 once floor 25 is cleared. A pickup past it stays on
            /// the floor. Boxes don't count - they stack, and a boss box is a reward, not a pickup.
            /// Secured pieces don't count either; the bag is what rides on the next death.
            /// </summary>
            public const int CarrySlots = 5;
            public const int CarrySlotsFirstFloor = 10, CarrySlotsFirst = 7;
            public const int CarrySlotsSecondFloor = 25, CarrySlotsSecond = 10;

            /// <summary>The bag's size once <paramref name="cleared"/> is the deepest floor cleared
            /// this run.</summary>
            public static int CarrySlotsAfter(int cleared)
                => cleared >= CarrySlotsSecondFloor ? CarrySlotsSecond
                 : cleared >= CarrySlotsFirstFloor ? CarrySlotsFirst
                 : CarrySlots;

            /// <summary>
            /// Chance any ENEMY drops a Rift Box, PER BASIC CHASER IT IS WORTH - its wave cost over
            /// a Chaser's on the same floor (Enemies.WaveComposer). An elite is likelier to drop
            /// one than a Bubbles, and a floor pays in proportion to its pool whatever mix it rolled.
            ///
            /// PER ENEMY RATHER THAN PER FLOOR, and the reason is not parity - it is that pools
            /// already grow with depth, so a per-enemy rate makes boxes scale with how deep the run
            /// went without needing a second rule to say so. "Deeper floors pay better" falls out
            /// of it.
            ///
            /// THE ARITHMETIC, because "one in N" is meaningless without the population. Measured
            /// off the composer: a run through floor 24 fights about 149 Chasers' worth, floor 50
            /// 485, floor 75 863, and a full clear 1166:
            ///
            ///     rate      f24    f50    f75    f100
            ///     1/250     0.6    1.9    3.5     4.7
            ///     1/500     0.3    1.0    1.7     2.3     &lt;- here
            ///     1/1000    0.15   0.5    0.9     1.2
            ///
            /// The table this replaced (0.4 / 1.6 / 3.3 / 5.6 at 1/500, "five or six a full clear")
            /// was written for UNCAPPED waves - 2800 bodies to floor 100. The 14-enemy cap halved
            /// the real yield without the rate moving, and the budget kept that yield rather than
            /// silently doubling it. If five or six a full clear is still the intent, 1/250 is it.
            ///
            /// 1/1000 WAS CONSIDERED AND IS TOO RARE: a player meets the mechanic too seldom for
            /// the pickup, its prompt or the spend decision to ever become familiar. The old
            /// per-floor 1/6 was too generous in the other direction - four boxes against a base
            /// capacity of one meant securing five pieces at a single Rift, which flattens the
            /// exact tension the Rift exists to create.
            /// </summary>
            public const float RiftBoxDropChance = 1f / 500f;

            /// <summary>
            /// How long a dropped box lasts before it collapses.
            ///
            /// THE TIMER IS WHAT GIVES THE INTERACT REQUIREMENT TEETH. Without one the box waits
            /// forever, so the player clears the floor at leisure and strolls over - and "picking
            /// it up costs you a beat mid-fight", which is the whole reason it is a press rather
            /// than a walk-over, is not true of anything. A timer turns the press from friction
            /// into a decision: break off now, or trust you can finish this pack first.
            ///
            /// IT IS NOT ABOUT REACHABILITY, and the numbers say so. The arena's full diagonal is
            /// 27.8 units and the player moves at 6.5, so the worst sprint in the game is 4.3s -
            /// ten seconds is two and a third times that. What ten seconds is short of is the
            /// FLOOR: a full chain (2 basics + a Medium) takes 1.47s, so the window holds about
            /// seven, against 8 enemies on floor 10 and 15 on floor 24. Enough to finish what is
            /// on top of you, never enough to finish the room.
            ///
            /// IT MUST BE VISIBLY WOUND DOWN, which is the condition on the whole idea. Losing a
            /// one-in-five-hundred drop is only acceptable if the player watched it happen and
            /// chose to keep swinging - a box that vanished without warning would be exactly the
            /// reflex test this was nearly rejected for being.
            ///
            /// Scaled time, so opening the loadout mid-fight does not burn it.
            /// </summary>
            public const float RiftBoxLifeSeconds = 10f;

            /// <summary>A Rift Box DROPPED from the inventory (the user's call, 2026-11-06): it stands
            /// and bobs as a dropped one does for the first span, winds down over the second, then
            /// implodes. It can't be taken back - dropping one is giving it up, behind a confirm.</summary>
            public const float DroppedRiftBoxHoldSeconds = 1.0f, DroppedRiftBoxCloseSeconds = 0.45f;

            /// <summary>Floors that hold a boss. The reincarnation bosses of the run economy sit
            /// at 25 / 50 / 75 / 100; only the first exists so far.</summary>
            public const int FirstBossFloor = 25;

            /// <summary>Mirrors ArenaSectors.Count. Restated because Tuning may not reference the
            /// Bosses namespace, and asserted against it in ArenaSectors' own build.</summary>
            public const int ArenaSectorCount = 8;
        }

        /// <summary>
        /// Medusa, the second mini-boss - see <see cref="Bosses.Medusa"/>. She never attacks the
        /// player directly. The fight is one rule - be behind a pillar when she looks - and the
        /// adds, debris and push/pull are what make keeping it hard.
        ///
        ///     BREAK      she shatters one pillar (with a push or pull, from PushPullFromFloor)
        ///     TELEGRAPH  the arena fills red everywhere her gaze would reach
        ///     GAZE       anyone in the open: GazeFraction of max HP, then STONE for the window
        ///     WINDOW     she is open, capped by Boss.WindowCap like every boss
        ///     DEBRIS     falling circles; once half the ring is gone they bring pillars back
        /// </summary>
        public static class Medusa
        {
            /// <summary>Pillars in the ring, evenly spaced, the first straight below her so the
            /// player's arrival point (Arena.SouthSpawnPoint) starts in cover.</summary>
            public const int PillarSlots = 8;

            /// <summary>Ring radius around her. At 4 a Medium pillar's shadow is ~20 degrees, so
            /// eight cover a little under half the room - the rest is red.</summary>
            public const float RingRadius = 4f;

            /// <summary>Breakable by her AND by the player. Higher than a hazard column's so a
            /// stray swing does not take the player's own cover by accident; a deliberate one
            /// still can.</summary>
            public const float PillarHp = 60f;

            /// <summary>The empty slots refill once at least this share of the ring is gone.</summary>
            public const float RebuildAtMissingFraction = 0.5f;

            /// <summary>The pillar she is about to break shakes and glows this long first, so the
            /// player leaves its shadow before the cover vanishes.</summary>
            public const float BreakWarnSeconds = 1.0f;

            /// <summary>How long the red takes to fill before she looks. The first one is longer:
            /// the player has never seen the rule yet.</summary>
            public const float TelegraphSeconds = 2.4f;
            public const float TelegraphSecondsEnraged = 1.9f;
            public const float OpeningTelegraphSeconds = 3.6f;

            /// <summary>
            /// How long she LOOKS. Anyone exposed and not immune at any moment of it is caught. Held
            /// rather than one instant so a dash's i-frames (0.18s) cannot step through a gaze - you
            /// cannot dodge a look. A leap that keeps the player airborne the whole time can.
            /// </summary>
            public const float GazeHoldSeconds = 0.45f;

            /// <summary>The gaze hit, as a share of the player's max health. A MECHANIC hit like the
            /// Wreathe's beat: mitigated through Health.Take, so Brace and the ledger still count.</summary>
            public const float GazeFraction = 0.5f;

            /// <summary>
            /// STONE SKIN: the statue's incoming-damage multiplier, before depth. At the point of use
            /// it is multiplied by FloorDifficulty.AttackInterval(floor) and divided by
            /// FloorDifficulty.Damage(floor) - both depth curves cancelled - so on a statue every
            /// add hits as hard and as often as a floor-1 enemy would. Depth makes adds dangerous
            /// everywhere except on the stone.
            ///
            /// Sized against the worst case: MaxAdds chasers on the statue for the WHOLE window.
            /// Three floor-1 chasers are 3 x 15 / 1.3s = 34.6 DPS; x 4.5s x 0.15 = 23 before the
            /// player's own vulnerability. The thinnest base character (Air, 85) caught at full
            /// health keeps 42 and survives the adds with ~20; at a vulnerability of 1.2 it keeps
            /// 34, takes 28, and still survives. A geared one has far more room. A player caught
            /// hurt, or a second time, can die - by design.
            ///
            /// 0.35 without the cadence term was tried first and killed a 163-HP character at
            /// floor 40 (three adjacent chasers, ~80 damage against 67 left after the gaze).
            /// </summary>
            public const float StoneSkinBase = 0.15f;

            /// <summary>The window. Long enough to cross from behind a pillar to her and land a
            /// chain or two: ~4 units at MoveSpeed 4.1 is a second.</summary>
            public const float WindowSeconds = 4.5f;
            public const float WindowSecondsEnraged = 3.5f;

            public const float EnrageAt = 0.35f;

            /// <summary>A beat between the moves, so each reads as its own.</summary>
            public const float BeatSeconds = 0.5f;

            /// <summary>Debris: circles land over DebrisSpreadSeconds, each warned for
            /// DebrisWarnSeconds. A mechanic hit, a share of max health, one test at impact.</summary>
            public const int DebrisCount = 5;
            public const int DebrisCountDeep = 7;        // from AddsFromFloor
            public const float DebrisRadius = 1.1f;
            public const float DebrisWarnSeconds = 1.1f;
            public const float DebrisSpreadSeconds = 1.4f;
            public const float DebrisFraction = 0.15f;

            /// <summary>Adds: summoned at the top of each cycle from this floor, never more than
            /// MaxAdds alive. They are her only pressure - she does not attack.</summary>
            public const int AddsFromFloor = 30;
            public const int AddsPerCycle = 2;
            public const int MaxAdds = 3;
            /// <summary>Ranged adds join the chasers from here. Pillars block their shots too.</summary>
            public const int RangedAddsFromFloor = 60;

            /// <summary>Push / pull on the BREAK beat, from this floor. A push shoves the player
            /// away from her (walls and pillars stop it); a pull drags them THROUGH the ring to
            /// PullToRadius, into the open, just before the red starts.</summary>
            public const int PushPullFromFloor = 40;
            public const float PushPullWindupSeconds = 0.7f;
            public const float PushDistance = 3.5f;
            public const float PullToRadius = 2.0f;
            public const float PushPullSpeed = 14f;

            public const float Hp = 840f;    // same base as the Wreathe, through FloorDifficulty.BossHp

            // ---- the redesign's pictures and band twists (group 5, 2026-10-26)

            /// <summary>A pillar her third eye sees through is drawn this clear (enraged: it casts no shadow).</summary>
            public const float GlassAlpha = 0.4f;
            /// <summary>How long a pillar takes to turn to glass as her third eye fixes it.</summary>
            public const float GlassSeconds = 0.3f;

            /// <summary>Her statues (the adds) stand this long before her crown hisses, then crack
            /// for StatueCrackSeconds and wake. Immune and still while stone.</summary>
            public const float StatueHoldSeconds = 1.0f;
            public const float StatueCrackSeconds = 0.5f;

            /// <summary>VENOM (from band EnemyBands.MedusaVenomFromBand): VenomCount globs lobbed over
            /// the pillars through each tell at where the player stands - chip, flat, scaled by
            /// FloorDifficulty.Damage like any enemy blow. Not a mechanic share.</summary>
            public const int VenomCount = 3;
            public const float VenomDamage = 9f;
            public const float VenomRadius = 0.45f;
            public const float VenomFlightSeconds = 0.8f;
            public const float VenomArc = 1.4f;

            /// <summary>Stones falling DURING the tell too (from band EnemyBands.MedusaTellDebrisFromBand),
            /// so cover stops being a place to stand still.</summary>
            public const int TellDebrisCount = 2;

            /// <summary>She LOOKS TWICE (from band EnemyBands.MedusaLooksTwiceFromBand): after the
            /// first look she breaks the player's pillar (a shorter warning) and looks again after a
            /// short tell, before the window opens.</summary>
            public const float SecondBreakWarnSeconds = 0.6f;
            public const float SecondTellSeconds = 1.2f;
        }

        /// <summary>
        /// Viriditas, the third mini-boss - see <see cref="Bosses.Viriditas"/> and BOSSES.md. A beetle
        /// knight in a grove of saplings (the user's design, 2026-10-27, mixed from their outline and
        /// two Eternal Hero bosses):
        ///
        ///     STOMPS   it walks at the player and stomps a CONE aimed at them; saplings inside grow
        ///              into TREES, the player inside is hurt. Hittable throughout
        ///     ROLL     it curls into its seed and HOMES, faster and faster, until it breaks
        ///              HitsToStop of the grove: a tree gives nothing (two = VULNERABLE), a sapling
        ///              raises its damage. Reaching the player first: the GRAB, then the WARD
        ///     BLOOM    enraged (and from band 4 always): a lotus opens over it and pollen fills the
        ///              room - only a tree's shadow is safe. Then it pauses
        ///
        /// It is never immune, so Tuning.Boss.WindowCap is spent per CYCLE rather than per window.
        /// Its mechanic hits are shares of max HP like every boss's, times its POWER (1 at the start,
        /// the user's "mid power", +PowerPerSapling for each sapling it rolls into, capped).
        /// </summary>
        public static class Viriditas
        {
            public const float Hp = 840f;    // the shared base, through FloorDifficulty.BossHp
            public const float EnrageAt = 0.35f;

            // ---- the grove: Glaciron's layout (the user's screenshots), trimmed to 19 ----

            /// <summary>Saplings per diagonal column, bottom left to top right; neighbouring columns
            /// interlock. 3-4-5-4-3 = 19 (the user's pick).</summary>
            public static readonly int[] GroveColumns = { 3, 4, 5, 4, 3 };
            /// <summary>Between neighbours along a column, before the room's stretch.</summary>
            public const float GroveSpacing = 3.2f;
            /// <summary>The lattice is drawn on a square then stretched to the room's wider shape.</summary>
            public const float GroveStretchX = 1.35f, GroveStretchY = 0.85f;
            /// <summary>A tree's trunk: solid to the player, the roll's target, and its shadow from
            /// the Bloom. Saplings are not solid.</summary>
            public const float TreeRadius = 0.5f;
            public const float SaplingRadius = 0.3f;
            public const float GrowSeconds = 0.45f;

            // ---- the stomps ----

            public const int Stomps = 3;
            /// <summary>Band 1 on: 1 to 4 at random (the user's outline).</summary>
            public const int RandomStompsMin = 1, RandomStompsMax = 4;
            /// <summary>Slow on purpose: it is leading the player round the grove, not chasing.</summary>
            public const float WalkSpeed = 1.4f * Player.EnemyPace;
            /// <summary>It walks until the player is this close, or for WalkMaxSeconds.</summary>
            public const float StompReach = 2.6f;
            public const float WalkMaxSeconds = 2.4f;
            /// <summary>The cone: aimed where the player stands, tracking them through the tell and
            /// LOCKED for the last AimLockSeconds - so stepping out is possible.</summary>
            public const float ConeLength = 3.8f;
            public const float ConeHalfAngleDegrees = 34f;
            /// <summary>The cone fills from both ends, meeting this share of the way out as it stomps; its dotted edge
            /// turns SOLID once the aim locks (the user's picks 2026-11-20, mock UR8MF7MKmfCamVdgX6mGp3).</summary>
            public const float ConeMeet = 0.65f;
            public const float StompTellSeconds = 0.95f;
            public const float AimLockSeconds = 0.35f;
            public const float StompFraction = 0.12f;
            public const float StompGapSeconds = 0.45f;

            // ---- the roll ----

            public const float CurlSeconds = 0.55f;
            /// <summary>The ball's radius - what touches a tree, a sapling or the player.</summary>
            public const float BallRadius = 0.65f;
            /// <summary>It starts as fast as the player (Tuning.Player.MoveSpeed) and quickly speeds up
            /// (the user's call), turning toward them the whole time.</summary>
            public const float RollAccel = 2.6f;
            public const float RollMaxSpeed = 8.5f;
            public const float RollTurnDegrees = 200f;
            public const int HitsToStop = 2;
            public const int HitsToStopEnraged = 3;
            /// <summary>Staggered by every hit, tree or sapling (the user's rule); it rolls on at
            /// the starting speed.</summary>
            public const float StaggerSeconds = 0.5f;
            public const float BounceDistance = 0.6f;
            /// <summary>A roll that has found nothing by now is over, as a catch would be (the ward)
            /// but without the damage - it cannot run forever round a player who never stands still.</summary>
            public const float RollMaxSeconds = 14f;

            // ---- the catch (Glaciron's grab, the user's pick) ----

            /// <summary>Big damage (the user's call) - but it never raises its POWER.</summary>
            public const float CatchFraction = 0.35f;
            public const float GrabSeconds = 1.0f;
            public const float ThrowDistance = 3f;
            public const float ThrowSpeed = 12f;

            // ---- power, ward, vulnerable ----

            public const float PowerPerSapling = 0.1f;
            public const float PowerCap = 1.6f;
            /// <summary>Two flowers open in its seams per sapling (the user's pick), to the cap.</summary>
            public const int FlowersPerSapling = 2;
            /// <summary>Damage it takes while the beetles cover it, until the next roll; never stacked.</summary>
            public const float WardTaken = 0.1f;
            /// <summary>Two trees stopped the roll: it takes this much for VulnerableSeconds.</summary>
            public const float VulnerableTaken = 1.5f;
            public const float VulnerableSeconds = 4f;
            public const int TreesForVulnerable = 2;
            /// <summary>The breath after a roll that did not open it.</summary>
            public const float RecoverSeconds = 1.2f;

            // ---- the sap ----

            /// <summary>Sap where a sapling or tree broke: spreads to SapGrowth x its first size over
            /// SapSpreadSeconds and ticks until the grove regrows (the user's call).</summary>
            public const float SapRadius = 0.7f;
            public const float SapGrowth = 2f;
            public const float SapGrowthBand = 3f;
            public const float SapSpreadSeconds = 3f;
            public const float SapTickSeconds = 0.5f;
            /// <summary>Chip damage (flat, times FloorDifficulty.Damage) - a Tick, so it blinks.</summary>
            public const float SapTickDamage = 3f;

            // ---- the Bloom (enraged; Mechanar's nuke) ----

            public const float BloomTellSeconds = 2.4f;
            /// <summary>Held, like Medusa's look, so a dash's i-frames cannot step through it.</summary>
            public const float BloomHoldSeconds = 0.45f;
            public const float BloomFraction = 0.6f;
            /// <summary>After the Bloom it must pause (the user's rule) - vulnerable or not.</summary>
            public const float PauseSeconds = 1.6f;

            // ---- the grove regrows: the enrage, and the fallback ----

            public const float RegrowSeconds = 2.2f;

            // ---- adds (band 3: beetles crawl out of each broken tree) ----

            public const int MaxAdds = 3;
        }

        /// <summary>
        /// Mercurius (the user's design, 2026-10-28 - BOSSES.md): a bullet hell of water holding up bronze.
        /// One limb a phase unwinds into the sequence's pattern; a recovery decides whether it grows back.
        /// Distances in world units, times in seconds. The room is Arena.HalfExtents (12 x 7 each side).
        /// </summary>
        public static class Mercurius
        {
            public const float Hp = 840f;    // the shared base, through FloorDifficulty.BossHp

            // ---- one phase ----

            public const float GatherSeconds = 1.0f;
            public const float PatternSeconds = 9f;
            public const float RecoverySeconds = 3f;
            /// <summary>Band 2 on (Tuning.EnemyBands.MercuriusShortRecoveryFromBand): a second shorter.</summary>
            public const float RecoveryShorter = 1f;
            /// <summary>Hit it for this share of its max health in a recovery and the limb stays gone.</summary>
            public const float KeepLostFraction = 0.10f;
            /// <summary>Below this share it is the skull alone - its last window, always.</summary>
            public const float SkullAt = 0.10f;
            /// <summary>Bronze pieces circling back in a recovery; one is knocked away per share of
            /// KeepLostFraction dealt.</summary>
            public const int Pieces = 6;
            /// <summary>A regrown limb adds one to the next pattern's density; this many at most.</summary>
            public const int DenseCap = 2;

            // ---- the repulse: too close as a phase begins ----

            public const float RepulseRadius = 3f;
            public const float RepulseSpeed = 12f;

            // ---- the cap: stagger, sink, surface far from the player ----

            public const float StaggerSeconds = 0.6f;
            public const float SinkSeconds = 0.9f;
            public const float UnderSeconds = 0.8f;
            public const float SurfaceSeconds = 0.9f;
            /// <summary>Where it may surface: the farthest point from the player inside this share of the
            /// room's half extents, so no pattern starts from a corner (the user's "no cheese").</summary>
            public const float SurfaceZone = 0.42f;

            // ---- projectiles: chip damage, flat x FloorDifficulty.Damage; nothing cuts them ----

            public const float ShotDamage = 5f;
            public const float ShotRadius = 0.16f;
            /// <summary>The player's body for a shot's touch, from the body's centre.</summary>
            public const float PlayerRadius = 0.22f;
            /// <summary>After a shot lands, the next lands no sooner than this - a stream never shreds.</summary>
            public const float HurtGraceSeconds = 0.3f;
            /// <summary>Where shots leave from: the swirl round its body, centred this far above its feet.</summary>
            public const float SwirlRadius = 1.0f, OriginUp = 0.9f;

            // BEADS: a turning spiral; ride the gap between two arms
            public const int BeadArms = 3;
            public const float BeadTurn = 1.0f, BeadTurnPerLimb = 0.15f;   // radians a second
            public const float BeadSpeed = 3.6f, BeadEvery = 0.08f;

            // SHARDS: a ring flies out, sticks, flies back; the next is turned half a gap
            public const int ShardRing = 14, ShardRingPerLimb = 2, ShardDense = 4;
            public const float ShardSpeed = 8f, ShardReach = 6.5f, ShardStuckSeconds = 0.9f, ShardEvery = 2.7f;

            // HOOPS: rings spreading out, one gap each, turned from the last
            public const int HoopRing = 32, HoopGap = 4;
            public const float HoopSpeed = 2.8f, HoopEvery = 1.25f, HoopEveryPerLimb = 0.1f, HoopTurnDegrees = 50f;

            // CRESCENTS: arcs aimed where the player stands; step past the end
            public const float CrescentHalfDegrees = 35f, CrescentHalfPerLimb = 4f;
            public const float CrescentSpeed = 4.2f, CrescentEvery = 1.1f, CrescentEveryPerLimb = 0.08f, CrescentStep = 0.22f;

            // BONES: chains sweep round like clock hands, each missing a bone at its own distance
            public const float ChainTurn = 1.9f, ChainTurnPerLimb = 0.2f;   // radians a second
            public const float BoneEvery = 0.3f, BoneFrom = 0.9f, ChainReach = 15f;
            /// <summary>Each chain's hole, on the bone grid (BoneFrom + k x BoneEvery); bones within
            /// HoleHalf of it are missing, leaving room for the player's body with some to spare.</summary>
            public static readonly float[] HoleAt = { 2.4f, 4.5f, 6.3f };
            public const float HoleHalf = 0.66f;
            public const float ChainGrowSeconds = 0.4f;

            // ---- the tide (band 1 on): a ring from its body to the walls, parried ----

            public const float TideFraction = 0.30f;
            public const float TideSpeed = 6f;
            /// <summary>Its depth: at TideSpeed it takes Thickness / Speed to pass a point - longer than
            /// a dash's i-frames, so only the parry answers it (the user's rule).</summary>
            public const float TideThickness = 2f;
            public const float TideTellSeconds = 0.8f;
            /// <summary>When in a pattern it comes: one tide, or two (band 4) - at least 5 s apart, the
            /// longest chest-ability cooldown.</summary>
            public const float TideAt = 3.5f, TideFirstAt = 1.2f, TideSecondAt = 6.4f;
        }

        /// <summary>
        /// Icarus (the user's design, 2026-10-28 - BOSSES.md "Icarus"): a sword duellist in the Malenia
        /// mould. Never immune but at the cap; heals on every blow that lands; strings near, the lunge far,
        /// the well on a clock. Distances in world units, times in seconds (at 1x - the enrage divides them).
        /// </summary>
        public static class Icarus
        {
            public const float Hp = 840f;    // the shared base, through FloorDifficulty.BossHp
            public const float EnrageAt = 0.35f;
            /// <summary>The enrage (the user's pick): EVERYTHING this much faster.</summary>
            public const float EnragedSpeed = 1.3f;

            /// <summary>The 30% cap (Boss.WindowCap) counts over ANY stretch this long (the user's pick).</summary>
            public const float CapSeconds = 12f;
            /// <summary>He heals this share of HIS max health for every blow that lands on the player
            /// (all the way back to full - the user's pick). A parried or clashed blow heals nothing.</summary>
            public const float HealFraction = 0.02f;

            public const float WalkSpeed = 1.9f * Player.EnemyPace;      // half the player's walk (both raised 2026-11-18)
            public const float PlayerRadius = 0.22f;

            // ---- strings ----

            /// <summary>A blow lands on the player within this reach, inside BlowArcDegrees of where it was aimed.</summary>
            public const float BlowReach = 2.3f, BlowArcDegrees = 80f;
            /// <summary>Chip damage, flat x FloorDifficulty.Damage (the Boss base's rule).</summary>
            public const float BlowDamage = 9f;
            public const float WindSeconds = 0.28f, StrikeSeconds = 0.1f, FollowSeconds = 0.14f, BlowGapSeconds = 0.12f;
            /// <summary>HELD BLOWS (the user's pick): raised and held before they fall, so they can't be counted.</summary>
            public const float HeldWindSeconds = 0.95f, HeldChance = 0.35f;
            /// <summary>How far each blow steps him in.</summary>
            public const float StepPerBlow = 0.25f;
            /// <summary>Blows in a string, drawn from these; band 1 on adds one (EnemyBands.IcarusLongerStringsFromBand).</summary>
            public static readonly int[] StringBlows = { 2, 3, 3, 4 };
            public const float PauseSeconds = 1.0f;
            /// <summary>A clashed blow ends the string: he reels this long.</summary>
            public const float ClashedSeconds = 0.55f;
            /// <summary>A parried blow throws him back this long.</summary>
            public const float ParriedSeconds = 0.5f;

            // ---- the lunge: he rises, a wide circle follows you, locks, he dives into it ----

            /// <summary>Past this he lunges (the user's pick: near strings, far the lunge).</summary>
            public const float FarRange = 5.5f, LungeCooldown = 4f;
            public const float RiseSeconds = 0.55f, LiftUnits = 1.3f;
            /// <summary>The long tell (1.4 s), the circle LOCKING 0.3 s before the dive.</summary>
            public const float LungeTellSeconds = 1.4f, LockBeforeSeconds = 0.3f, DiveSeconds = 0.24f;
            /// <summary>WIDE (the user's pick): about three of the player's widths across.</summary>
            public const float LungeRadius = 0.9f;
            public const float MissRecoverSeconds = 0.8f;
            /// <summary>CAUGHT - impaled and lifted: this share of the player's max health over CaughtBlows
            /// (a mechanic hit, mitigated), each blow healing him; then flung.</summary>
            public const float CaughtFraction = 0.5f, CaughtSeconds = 1.8f;
            public const int CaughtBlows = 4;
            public const float ThrowSpeed = 9f, ThrowDistance = 3f;
            /// <summary>A PARRY of the dive: a stun - vulnerable, no extra damage (the user's rule) - and every
            /// stun ENDS IN THE FAN.</summary>
            public const float StunSeconds = 1.5f;

            // ---- the fan (bands 3 and 4; and the end of every stun) ----

            /// <summary>The tell: the wing GLINTS this long, then the fan stands this long - a hit that lands
            /// in it is fanned away.</summary>
            public const float GlintSeconds = 0.3f, FanSeconds = 0.45f;
            /// <summary>The fan blows the player back (no damage), and a held blow follows.</summary>
            public const float FanReach = 2.8f, BlowBackSpeed = 9f, BlowBackDistance = 2.4f, FollowWindSeconds = 0.55f;
            /// <summary>An arrow or a disc fanned back at the player: a bolt this fast, chip damage.</summary>
            public const float FannedShotSpeed = 8f;

            // ---- the dance (band 2): three dives in a flurry, closing in ----

            public static readonly float[] DanceTells = { 1.1f, 0.8f, 0.55f };
            public static readonly float[] DanceRadii = { 1f, 0.8f, 0.65f };
            /// <summary>Where through each dive's tell its circle locks (later each time).</summary>
            public static readonly float[] DanceLockAt = { 0.7f, 0.8f, 0.9f };
            public const float DanceSpringSeconds = 0.3f;
            /// <summary>Every this many far moves is the dance (band 4: every DanceEveryTwice).</summary>
            public const int DanceEvery = 3, DanceEveryTwice = 2;

            // ---- the well: the blade's star opens over the middle and pulls ----

            public const float WellEvery = 25f, WellSeconds = 6f, StarRiseSeconds = 0.6f;
            /// <summary>The pull: just under walking speed - walk out slowly, a dash gains ground. Band 3 on
            /// pulls harder (EnemyBands.IcarusHarderWellFromBand).</summary>
            public const float PullSpeed = 3.0f, PullSpeedHard = 3.4f;
            /// <summary>Stones torn from the walls: every one costs the same (the user's pick - simply more near
            /// the middle), a mechanic hit.</summary>
            public const float StoneEvery = 0.12f, StoneFlightSeconds = 1.6f, StoneRadius = 0.18f, StoneFraction = 0.04f, StoneGraceSeconds = 0.35f;
            public const float StarHeight = 0.6f;

            // ---- the room ----

            /// <summary>The north wall's fallen stretch: real sky, this far either side of the middle.</summary>
            public const float OpenHalf = 4.8f;
            /// <summary>The room comes apart as his HP falls: 0 at (1 - DecayFrom), 1 at its end (DecaySpan on).
            /// It follows the LOWEST he has been, so it never rebuilds.</summary>
            public const float DecayFrom = 0.15f, DecaySpan = 0.75f;
            /// <summary>How far the floor's edge crumbles in, at most (inside the walls' colliders).</summary>
            public const float EdgeBite = 0.45f;
            public const float ShaftRadius = 5f, ShaftIntensity = 0.6f;

            // ---- the look (redesign signed off 2026-12-06: the Duellist's helm, the Bastion's pauldron, the Fallen
            // Sun's scorched body, the eagle wing - BOSSES.md "Icarus") ----
            /// <summary>Texels a unit: THE PLAYER'S DENSITY (Locomotion8.ArenaTexelsPerUnit), as Darwin's.</summary>
            public const float Ppu = 112.5f;
            /// <summary>Texels a rig unit (the redesign page's U): about 2.3 rig units to the helm's top, 2.09 world units.</summary>
            public const float RigTexels = 102f;
            /// <summary>The wing is painted once per upper-arm angle step and lift step, and turned the rest of the way.</summary>
            public const int WingSteps = 24, WingLifts = 3;
            /// <summary>His melt (the death) starts from one painted picture: the pose is held this long first.</summary>
            public const float DeathHold = 2.4f;
        }

        /// <summary>The Wreathe's figure (the Vestment, redesign signed off 2026-12-07 - BOSSES.md "The Wreathe").</summary>
        public static class WreatheLook
        {
            /// <summary>Texels a unit: THE PLAYER'S DENSITY, four to each of the old body texels.</summary>
            public const float Ppu = 112.5f;
            /// <summary>The robe's sway: this many cached frames, played forward and back, each held this long.</summary>
            public const int RobeFrames = 8;
            public const float RobeFrameSeconds = 0.12f, RobeFrameClock = 0.15f;
            /// <summary>Enraged, the double runs this far behind, this dark and this see-through, swaying this many
            /// old texels round its offset.</summary>
            public const float DoubleLag = 0.35f, DoubleAlpha = 0.55f, DoubleSway = 5f, DoubleOffset = 4f;
            public static readonly UnityEngine.Color DoubleTint = new(0.62f, 0.26f, 0.26f, DoubleAlpha);
            /// <summary>Open: each strand spreads this many old texels a band out from the middle, and bobs this much.</summary>
            public const float StrandSpread = 2.2f, StrandBob = 2f;
            /// <summary>The swap from the whole figure to its strands, over this share of the opening.</summary>
            public const float StrandSwap = 0.3f;
            public const float DeathSeconds = 1.6f;
        }

        /// <summary>Medusa at the player's density (the Oracle, slender: the user's redesign signed off 2026-12-07).</summary>
        public static class MedusaLook
        {
            /// <summary>Texels a unit: THE PLAYER'S DENSITY, four to each of the old body texels.</summary>
            public const float Ppu = 112.5f;
            /// <summary>Her crown's sway, the blindfold's ends and the tail's tip: one loop this long, in this many cached frames.</summary>
            public const float LoopSeconds = 1.9635f;   // 2 pi / 3.2, the crown's own sway
            public const int LoopFrames = 10;
            /// <summary>The scales tip through this many cached steps, level to the gaze's full tilt (radians).</summary>
            public const int TiltSteps = 6;
            public const float TiltMax = 0.45f;
            /// <summary>The tail's heave: the coil spreads this much wider and taller at a full heave, its tip lashing this
            /// much faster.</summary>
            public const float HeaveWide = 0.42f, HeaveTall = 0.28f, HeaveLash = 2.5f;
            /// <summary>Open: she sinks this many old texels and her head bows this far right and down.</summary>
            public const float BowX = 1.5f, BowY = 1.6f;
            /// <summary>Her death: the stone climbs her in Climb seconds, holds, then she breaks over Break.</summary>
            public const float DeathClimb = 0.9f, DeathHold = 0.25f, DeathBreak = 0.9f;
        }

        /// <summary>Viriditas at the player's density (the Conker; the Grove-Old from band 3: the user's redesign signed
        /// off 2026-12-07).</summary>
        public static class ViriditasLook
        {
            /// <summary>Texels a unit: THE PLAYER'S DENSITY, four to each of the old body texels.</summary>
            public const float Ppu = 112.5f;
            /// <summary>The Grove-Old (moss, lichen, sprouts from the seam) from this band on; the Conker below it.</summary>
            public const int GroveFromBand = 3;
            /// <summary>Its rear for the stomp, cached in this many steps past level; the upper body rises Lift old texels a
            /// full rear.</summary>
            public const int RearSteps = 4;
            public const float Lift = 6f;
            /// <summary>Split open, each half of the shell slides this many old texels from the seam.</summary>
            public const float SplitApart = 7f;
            /// <summary>Curling, the upper body sinks this many old texels by the moment it turns to the seed.</summary>
            public const float CurlSink = 9f;
            /// <summary>The seed's spin, cached in this many frames a turn.</summary>
            public const int RollFrames = 24;
            /// <summary>The lotus, cached in this many sizes up to Full Bloom; enraged, it stays open at Enraged.</summary>
            public const int LotusSteps = 10;
            public const float Enraged = 0.38f;
            /// <summary>The ward's beetles, cached facing this many ways.</summary>
            public const int BugHeadings = 16;
            /// <summary>Walking, a leg lifts its foot this many old texels (its knee half that), three legs at a time, a
            /// step each half of a stride this fast (radians a second).</summary>
            public const float WalkLift = 2f, WalkRate = 9f;
            /// <summary>Dazed, the stars circle this high over its feet (standing, or curled into the seed).</summary>
            public const float StarsUp = 45f, SeedStarsUp = 42f;
            /// <summary>Its death: it curls for Curl seconds, then lies as a seed (turned DeathRoll); the husk darkens from
            /// HuskAt over HuskSeconds and the sapling grows from SproutAt over SproutSeconds, in DeathFrames cached steps.</summary>
            public const float DeathCurl = 0.4f, DeathRoll = 0.15f, HuskAt = 1.0f, HuskSeconds = 1.0f, SproutAt = 1.1f, SproutSeconds = 1.6f;
            public const int DeathFrames = 20;
        }

        /// <summary>
        /// Mercurius at the player's density (the user's redesign signed off 2026-12-09: the Relic's coil, tail, halo,
        /// wings and belly scales round the Wyrm's torso and raised forelegs, the mixed skull; abyss water, heavy wear,
        /// green patina in bloom, azure eyes). Lengths in the mock's body texels (four frame pixels each).
        /// </summary>
        public static class MercuriusLook
        {
            /// <summary>Texels a unit: THE PLAYER'S DENSITY, four to each body texel.</summary>
            public const float Ppu = 112.5f;
            /// <summary>Its pattern's spout (the swirl), cached in this many frames a turn, turning this many times a second.</summary>
            public const int SpoutFrames = 12;
            public const float SpoutTurns = 0.8f;
            /// <summary>The foam turning on its coil as it gathers and pours, cached in this many frames, this many a second.</summary>
            public const int FoamFrames = 8;
            public const float FoamRate = 10f;
            /// <summary>The recovery's bow (Sag 1): its head and halo settle HeadDrop and lean HeadLean, its wings WingDrop.</summary>
            public const float HeadDrop = 7.5f, HeadLean = 0.75f, WingDrop = 4.5f;
            /// <summary>Gathering, a limb that has no lifted pose rises this much.</summary>
            public const float RaiseUp = 1.5f;
            /// <summary>Its pale (open) water from this much Sag; the water limb's alpha; how much paler the water.</summary>
            public const float PaleFrom = 0.5f, GhostAlpha = 0.55f, Pale = 0.35f;
            /// <summary>The recovery: a piece starts rising at Gather RiseStart + its order x RiseStagger, taking RiseSpan;
            /// it rises from the floor's water this far out to the side of its place.</summary>
            public const float RiseStart = 0.04f, RiseStagger = 0.09f, RiseSpan = 0.32f, RiseOut = 5f;
            /// <summary>A knocked piece falls this fast (texels a second) and lies in the floor's water SinkSeconds, sinking;
            /// the burst where the hit lands shows SpraySeconds; the regrown limb's ring of spray RingSeconds.</summary>
            public const float FallSpeed = 60f, SinkSeconds = 1.5f, SpraySeconds = 0.25f, RingSeconds = 0.4f;
            /// <summary>The regroup: at Sink 1 it is this far under the floor's water (whose surface is WaterU up).</summary>
            public const float SinkDepth = 92f, WaterU = 1.2f;
            /// <summary>Standing, the surface mask is parked this far below the water (texels), under all it clips.</summary>
            public const float MaskPark = 40f;
            /// <summary>The sequence's shape, hung round its head as a tell: this many, this far out (and up and down),
            /// turning this fast (radians a second).</summary>
            public const int Icons = 5;
            public const float IconRx = 13f, IconRu = 4f, IconU = 66f, IconTurn = 0.9f;
            /// <summary>Breathing: its head bobs a frame pixel up and down this fast (radians a second).</summary>
            public const float BobRate = 2.6f;
            /// <summary>Its death (always the skull alone): the water drains in DrainSteps cached levels, the skull riding
            /// it down; dark-eyed, it tips onto its side in ToppleSteps (ToppleAngle radians).</summary>
            public const int DrainSteps = 8, ToppleSteps = 6;
            public const float ToppleAngle = 1.38f, DrainAt = 0.2f, DrainSeconds = 1.0f, ToppleAt = 1.8f, ToppleSeconds = 0.7f;
            /// <summary>Its light: azure, as its eyes.</summary>
            public const float LightR = 0.44f, LightG = 0.61f, LightB = 1f;
        }

        /// <summary>
        /// Fortuna, the gambler (the user's design, 2026-11-02 - BOSSES.md "Fortuna"). A GAME per opening
        /// phase, dealt from her tarot deck at random: the Shell Game (the Magician), the Wheel (the Wheel
        /// of Fortune), Blackjack (the Tower), the Bluff (the Moon). A win opens her window; a loss is a
        /// mechanic hit and the same game dealt again. She CHEATS in any phase, a tell shuffled from a pool
        /// (every real tell GLINTS); striking her while it glints CATCHES her. Per-band numbers are in
        /// EnemyBands.Fortuna*.
        /// </summary>
        public static class Fortuna
        {
            public const float Hp = 840f;    // the shared base, through FloorDifficulty.BossHp
            public const float EnrageAt = 0.35f;
            /// <summary>Where she deals from: north of the middle, behind the games.</summary>
            public static readonly UnityEngine.Vector2 DealerSpot = new(0f, 2.6f);
            public const float WalkSpeed = 1.53f * Player.EnemyPace;   // 1.9 units/s: her strut at ~4 steps a second (round 42; was 2.2, 2.73/s, read as hurrying)
            public const float BodyRadius = 0.55f;

            // ---- the deal: a tarot card flips over her head and names the game ----
            public const float DealSeconds = 1.6f;
            /// <summary>A lost game: a share of the player's max health (a mechanic hit, Boss rule 3).</summary>
            public const float LossFraction = 0.2f;
            /// <summary>Her window after a win; a CAUGHT cheat opens it for longer.</summary>
            public const float RestSeconds = 5f, CaughtRestSeconds = 7f;
            public const float BetweenGamesSeconds = 0.8f;

            // ---- the shell game ----
            public const float CupRadius = 0.32f, CupRowSpacing = 1.5f;
            public static readonly UnityEngine.Vector2 TableCentre = new(0f, 0.2f);
            public const float ShowSeconds = 1.1f, SwapSeconds = 0.55f, ChooseSeconds = 4.5f, RevealSeconds = 1.0f;
            /// <summary>A last-second switch's honest tell: the two cups shimmer this long before they trade.</summary>
            public const float SwitchTellSeconds = 0.35f;

            // ---- the wheel ----
            public const float WheelRadius = 3.4f, BallRadius = 0.28f;
            public const int Pockets = 12;
            /// <summary>The ball's start speed (radians a second) and how fast it slows; a hit adds or takes away this much.</summary>
            public const float BallSpin = 4.2f, BallDrag = 0.42f, BallKick = 1.6f, BallSettle = 0.35f;
            public const float WheelMaxSeconds = 14f;

            // ---- blackjack ----
            public const int Limit = 21;
            public const float BlackjackSeconds = 14f, ChipRadius = 0.55f, DrawCooldown = 0.25f;
            public static readonly UnityEngine.Vector2[] Chips = { new(-3f, -3.4f), new(0f, -3.8f), new(3f, -3.4f) };
            /// <summary>The cards' values: a deck's mix, tens four times as often as any other.</summary>
            public static readonly int[] Deck = { 2, 3, 4, 5, 6, 7, 8, 9, 10, 10, 10, 10, 11 };
            /// <summary>Band 2 on, she plays her own hand: she draws to this, and you must beat it.</summary>
            public const int HouseStands = 17;

            // ---- the bluff ----
            public const int BluffBlows = 4;
            public const float BluffWindSeconds = 0.85f, BluffReach = 2.0f, BluffApproach = 1.5f, BluffGapSeconds = 0.6f;
            public const float BluffBlowDamage = 10f;   // chip, x FloorDifficulty.Damage

            // ---- the cheat ----
            /// <summary>How long a tell plays (the glint is up for its middle), and how long after it a strike still catches her.</summary>
            public const float TellSeconds = 1.4f, CatchGraceSeconds = 0.25f;

            // ---- her cards (chip) ----
            public const float CardDamage = 6f, CardSpeed = 7.5f, CardLifetime = 2.2f, CardHitRadius = 0.18f;
            public const int SpreadCards = 5;
            public const float SpreadDegrees = 48f;
            public const int OrbitCards = 6;
            public const float OrbitSeconds = 1.4f, OrbitRadius = 1.1f;
            public const float ThrowTellSeconds = 0.35f;

            // ---- the enrage: the band and the cape fall, the armour breaks ----
            public const float FallSeconds = 0.8f;

            // ---- the look at the player's density (redraw signed off 2026-12-11 - BOSSES.md "Fortuna", the redraw) ----
            /// <summary>Texels a unit: THE PLAYER'S DENSITY, four to each of the mock's body texels.</summary>
            public const float Ppu = 112.5f;
            /// <summary>The outfits a fight rolls from (Court, Mail, Drape in order); one a fight, from its seed.</summary>
            public const int Outfits = 3;
            /// <summary>The tail's loop is cached at this many frames a second of each mood's loop.</summary>
            public const float TailFps = 8f;
            /// <summary>The band's two ribbon tails: frames over their loop (2pi/3 s).</summary>
            public const int RibbonFrames = 8;
            /// <summary>Steps cached for the hips' sway, a tell's amount, the Bluff arm's raise and claws, the hand to the
            /// band, the band's slip.</summary>
            public const int SwaySteps = 5, TellSteps = 4, RaiseSteps = 6, ClawSteps = 2, HandSteps = 4, SlipSteps = 6;
            /// <summary>Painting ahead stops for the frame past this (one layer is always painted).</summary>
            public const float PaintBudgetMs = 4f;
            /// <summary>Her walk (rounds 42-43): whole-figure frames a cycle (two steps) in each of her four views, turned to
            /// the way she moves (sideways the profile, up her back, down face on); face on again once she stops.</summary>
            public const int WalkFrames = 8;
            /// <summary>The mask tell's coin-flip: steps cached over the turn (edge on at the middle), and how thin it gets edge
            /// on (a share of its width).</summary>
            public const int MaskSteps = 6;
            public const float MaskEdge = 0.14f;
            /// <summary>The enrage's falls: the band drifts across (units) and tumbles (degrees) as it drops, flattening to this
            /// share of its height; the cape crumples to this share of its height, spreading this much wider.</summary>
            public const float FallDrift = 0.05f, FallTumble = 35f, FallFlat = 0.35f, CapeCrumple = 0.08f, CapeSpread = 1.08f;
            /// <summary>Her death, "the house folds" (rounds 44-45): she drops to her knees over <see cref="DeathKneel"/> (seconds
            /// from the blow; the picture comes down the shin's length, <see cref="DeathDrop"/> body units, in
            /// <see cref="DeathKneelFrames"/> painted steps); her deck spills from her hand (<see cref="DeathSpillCards"/> cards
            /// from <see cref="DeathSpill"/>, one every <see cref="DeathSpillGap"/>); the mask spins down over
            /// <see cref="DeathMask"/> and lands on a face the fight's seed picks; she comes apart into cards over
            /// <see cref="DeathApart"/>; from <see cref="DeathFold"/> the spread's <see cref="DeathSlots"/> places turn face down,
            /// one every <see cref="DeathFoldGap"/>, each turn lasting <see cref="DeathFoldTurn"/>. The spread and mask stay.</summary>
            public static readonly UnityEngine.Vector2 DeathKneel = new(0.45f, 0.95f), DeathMask = new(1.05f, 1.75f), DeathApart = new(1.75f, 3.35f);
            public const float DeathSpill = 1.0f, DeathSpillGap = 0.045f, DeathFlight = 0.42f, DeathCellFlight = 0.4f, DeathFold = 3.5f, DeathFoldGap = 0.07f, DeathFoldTurn = 0.14f, DeathDrop = 12f;
            public const int DeathKneelFrames = 8, DeathSpillCards = 12, DeathSlots = 26;
            /// <summary>The bust on its springs (round 22, BOUNCY signed off round 23; jig.js): each side a damped spring hung
            /// from the chest, thrown by her body's acceleration - her steps' bob and her starts and stops. Hz, damping (0 rings
            /// forever), how far it is thrown (sideways a share of that), the sides' frequencies apart by this much, the reach
            /// each way (body units: four to a texel), the squash a unit of drop gives, the step it is cached at (a texel), the
            /// integration step.</summary>
            public const float JigHz = 2.5f, JigDamp = 0.15f, JigThrow = 0.85f, JigSideThrow = 0.55f, JigSpread = 0.05f;
            public const float JigMaxX = 0.45f, JigMaxY = 0.95f, JigSquash = 0.12f, JigStep = 0.25f, JigDt = 1f / 480f;

            // ---- breakage (the redraw's round 19): the blow that crosses a mark breaks the piece nearest where it landed;
            // at the last mark everything still on comes off ----
            public static readonly float[] BreakMarks = { 0.8f, 0.6f, EnrageAt, 0.15f };
            /// <summary>The cloth at each mark: the Court's tear, the Drape's tear and holes (the Mail has none).</summary>
            public static readonly float[] CourtTear = { 0f, 0f, 0.45f, 1f }, DrapeTear = { 0f, 0f, 0.5f, 0.9f }, DrapeHoles = { 0.12f, 0.2f, 0.35f, 0.5f };
            /// <summary>Where a blow lands, from the striker (its feet + BlowChest up) to her feet: across, the middle within
            /// BlowSide either way; up her, low below BlowLow (struck from in front), high past BlowHigh (from behind her).</summary>
            public const float BlowChest = 0.5f, BlowSide = 0.35f, BlowLow = 0f, BlowHigh = 0.9f;
            /// <summary>Picking the nearest piece: a step in height counts this much against one across.</summary>
            public const float BlowHeightWeight = 1.5f;
        }


        /// <summary>
        /// The gear stake - see <see cref="Chain.GearStake"/>. The floor a staked piece's run must
        /// clear before extracting pays out its matching piece, by the stake's star level.
        ///
        /// SCALED BY STARS because a flat gate is a farm: at floor 10 a competent player survives
        /// nearly every run, and a guaranteed combine partner for no real risk is the Forge's
        /// hardest search handed out free. The higher the stake, the more it is worth losing, and
        /// the deeper it has to be carried.
        ///
        /// A THREE-star stake's partner PROMOTES it (the Forge turns two 3-star pieces into the
        /// next tier at base), which is a bigger prize than a star and sits deeper again. Gold
        /// three-star is the cap and cannot be staked at all.
        /// </summary>
        /// <summary>
        /// What each floor IS - see <see cref="Rifts.FloorPlanner"/>. Boss floors are fixed; every
        /// other floor is drawn by weight, and a category's weight GROWS for every floor it has
        /// been missing, so randomness never turns into a drought.
        ///
        /// A category's chance on a given floor is its weight over the sum:
        ///
        ///     combat  CombatWeight                                (constant)
        ///     rift    RiftBase + RiftStep * floors since a Rift was REACHED
        ///     puzzle  PuzzleBase + PuzzleStep * floors since a puzzle
        ///
        /// "Reached" matters: a Collapsing Rift whose timer ran out does not reset the Rift count,
        /// so a failed one is followed by better odds rather than by a full reset. And past
        /// MaxRiftGap floors the next eligible floor is a Rift outright - and never a Collapsing
        /// one, or a player failing timers could fail the guaranteed exit too.
        ///
        /// Numbers here are a STARTING POINT to be read against FloorPlanner.Simulate, which
        /// reports how often each category appears, the gap between exits, and how often a base
        /// stake (gate 20) finds an exit before the floor-25 avatar.
        /// </summary>
        public static class Floors
        {
            public const float CombatWeight = 1f;

            /// <summary>No Rift rolls before this floor - an exit on floor 2 is a way out of a
            /// run that has not had anything in it yet.</summary>
            public const int RiftMinFloor = 4;
            public const float RiftBase = 0.04f;
            public const float RiftStep = 0.07f;

            /// <summary>Added to the Rift's weight on every eligible floor of ENEMY BAND 0 (the user's
            /// call, 2026-10-30: the first Rift came too late). Short, measured on the planner: the first
            /// Rift's mean floor 8.1 -> 6.7, and by floor 7 ~40% -> ~63%. The gap limit is unchanged.</summary>
            public const float BandZeroRiftBonus = 0.25f;

            /// <summary>The longest run of eligible floors without a REACHED Rift; the floor after
            /// is a Blue Rift outright. A rule rather than a probability, because the player
            /// carrying a Diamond toward floor 98 cares about the worst case, not the mean.</summary>
            public const int MaxRiftGap = 9;

            /// <summary>THE SHORT DESCENT's gap limit (SHORT-DESCENT.md, "Rifts"): its floors are half as
            /// many and each stands for two of Classic's depth, so 7 - measured with
            /// FloorPlanner.Simulate to bring its exits per HOUR level with Classic's and cut its
            /// longest stretches without one.</summary>
            public const int ShortMaxRiftGap = 7;
            public static int RiftGapLimit => RunFormat.Short ? ShortMaxRiftGap : MaxRiftGap;

            /// <summary>
            /// After a Collapsing Rift runs out, no Rift of any kind for this many floors (drawn
            /// from the run seed between the two). A failed timer answered by an exit on the very
            /// next floor would make the failure cost nothing and the next Rift feel handed out -
            /// both kill the tension the timer exists for. The Rift count keeps climbing through
            /// the quiet stretch, so the odds are high once it ends, without being certain. The
            /// gap limit waits it out too.
            /// </summary>
            public const int QuietAfterCollapseMin = 2;
            public const int QuietAfterCollapseMax = 3;

            /// <summary>Once a floor is a Rift, which kind. Collapsing waits until enough ordinary
            /// floors have been timed for the clock to be fitted to the player (see
            /// CollapsingRift.PaceSamples).</summary>
            public const float BlueShare = 0.45f;
            public const float CollapsingShare = 0.35f;
            public const int CollapsingMinFloor = 6;

            /// <summary>
            /// A RED Rift is torn shut at the first wave with a guard of elites at it; the floor's
            /// clear opens it. No extra reward, by decision - the luck of the draw. Never on a
            /// boss floor (a boss floor is the boss and nothing else).
            /// </summary>
            public const float RedShare = 0.20f;
            /// <summary>Elites guarding a Red Rift, on top of the floor's own wave; one more from
            /// RedGuardsExtraFloor. Spawned beside the tear, past the on-screen cap.</summary>
            public const int RedGuards = 2;
            public const int RedGuardsExtraFloor = 50;
            /// <summary>How far from the player a Red Rift is torn - farther than an open one, so
            /// its guard does not arrive on top of them.</summary>
            public const float RedTearDistance = 7f;
            /// <summary>A dormant Red Rift's ember, against its full burn once the seal is broken
            /// (Rift.Seal/Wake) - dull enough that a sealed tear reads as waiting, not started.</summary>
            public const float RedDormantGlow = 0.4f;

            /// <summary>Puzzle floors (see Tuning.Puzzle). Same growing-weight rule as the Rift:
            /// the longer since the last one, the likelier the next. Never on a boss floor.</summary>
            public const int PuzzleMinFloor = 3;
            public const float PuzzleBase = 0.02f;
            public const float PuzzleStep = 0.015f;
        }

        /// <summary>
        /// Puzzle floors - Puzzles/. The floor's exit is a SHUT sigil door; solving the puzzle
        /// opens it and the floor pays exactly as a cleared one would (drop, exchange, reward).
        /// A wrong answer seals it. An open SIDE DOOR stands far left or right the whole time:
        /// through it is the adjacent room, the same floor's ordinary fight. Giving up and
        /// failing land in the same place.
        /// </summary>
        public static class Puzzle
        {
            public const float PlateRadius = 0.6f;
            /// <summary>The side door's distance in from the east/west wall, on the door line.</summary>
            public const float SideDoorInset = 2.4f;

            /// <summary>ECHO - watch and repeat (reworked 2026-11-12, the user's picks: it was too
            /// easy). Six stones in a line to the NORTH, the pale start stone where it was. Played in
            /// ROUNDS, each call the last one plus a note; a stone may sound twice running.
            /// By EnemyBand (RunFormat.EnemyBand - structure, the floor).</summary>
            public const int EchoStones = 6;
            public const float EchoLineRise = 2.8f;      // the line's height over the pale stone
            public const float EchoLineSpacing = 1.8f;   // wide enough to walk round a stone below the line
            public static readonly int[] EchoRounds = { 2, 2, 3, 3, 3 };
            /// <summary>The first round's call; each round after adds one note.</summary>
            public static readonly int[] EchoFirstLength = { 4, 4, 4, 5, 5 };
            /// <summary>From this band the stones SWAP places after every call from round 2 on.</summary>
            public const int EchoSwapFromBand = 2;
            /// <summary>From this band every call is answered BACKWARDS (stacked on the swap).</summary>
            public const int EchoReverseFromBand = 3;
            /// <summary>Replays of a call (stepping back on the pale stone before answering): this
            /// many for the whole puzzle, each costing this much of the Short's clock. The first
            /// hearing of each call is free.</summary>
            public const int EchoReplays = 3;
            public const float EchoReplaySeconds = 8f;
            public const float EchoNoteSeconds = 0.55f;
            public const float EchoGapSeconds = 0.25f;
            /// <summary>The breath between a round answered and the next call.</summary>
            public const float EchoNextRoundSeconds = 0.9f;
            public const float EchoSwapShakeSeconds = 0.35f;
            public const float EchoSwapSlideSeconds = 0.9f;

            /// <summary>ELEMENTS - four stones, an order deduced from clues. From this floor the
            /// clues stop naming a first or last stone outright.</summary>
            public const int ElementsHardFloor = 50;

            /// <summary>LIGHTS - a 3x3 of stones; stepping one flips it and its four neighbours.
            /// Scrambled by this many presses from all-lit (so it is always solvable, and the
            /// scramble IS the shortest answer), with LightsSlack steps to spare.</summary>
            public const float LightsSpacing = 2.0f;
            public const int LightsPressesBase = 3;
            public const int LightsPressesEvery = 35;
            public const int LightsPressesMax = 5;
            public const int LightsSlack = 3;

            /// <summary>THE LABYRINTH (Puzzles.MazePuzzle) - the whole floor a maze, seen through
            /// the close view. Its own wall mask over the 24x14 arena: MazeGridCols x MazeGridRows
            /// cells of 0.4 units, a corridor MazeCorridorCells wide (1.2; the player is 0.84
            /// across) and a wall MazeWallCells - so 15 x 9 maze cells, the spare column going to
            /// the middle one.</summary>
            public const int MazeGridCols = 60;
            public const int MazeGridRows = 35;
            public const int MazeCorridorCells = 3;
            public const int MazeWallCells = 1;

            /// <summary>The shortest path's band, in maze cells. The backtracker alone ranges from
            /// 10 to 100+ between the start and the door (median ~44, simulated); up to MazeTries
            /// draws are made from the seed and the first inside the band kept. 50-80 cells is
            /// 21-35 s of straight walking at the base move speed.</summary>
            public const int MazePathMin = 50;
            public const int MazePathMax = 80;
            public const int MazeTries = 32;

            /// <summary>The clock, the same on every floor (the user's call, 2026-10-11): 1:15 for
            /// a path of at most 35 s straight walking - the rest is wrong turns, which the close
            /// view is what makes. Shown as a countdown on the HUD (Hud.SetCountdown), urgent
            /// under MazeUrgentSeconds.</summary>
            public const float MazeSeconds = 75f;
            /// <summary>How near the player must come to take the Labyrinth's Quartz box (world units).</summary>
            public const float MazeBoxReach = 0.35f;

            /// <summary>THE SHORT DESCENT's clocks on the puzzles with none of their own (the user's call:
            /// every puzzle floor has a set timer) - room to read and answer, not to wander. The
            /// Labyrinth keeps MazeSeconds. A first pass, to tune in play.</summary>
            public const float ShortEchoSeconds = 45f;
            /// <summary>The Echo's clock from EchoSwapFromBand - three rounds need it.</summary>
            public const float ShortEchoSecondsDeep = 60f;
            public const float ShortElementsSeconds = 60f;
            public const float ShortLightsSeconds = 60f;
            public const float MazeUrgentSeconds = 15f;

            /// <summary>The walls' picture: texels per world unit (a mask cell is 30), and the
            /// share of a wall cell its south face takes - RoomWalls' 0.42 of a whole unit would be
            /// more than a whole 0.4 cell.</summary>
            public const float MazeArtPpu = 75f;
            public const float MazeFaceFraction = 0.6f;

            /// <summary>The collapse on a failure: a wave running outward from the player at this
            /// speed (units/s - the far corner goes ~1.8 s in), each piece rattling, then sinking
            /// into the floor.</summary>
            public const float MazeCollapseSpeed = 14f;
            public const float MazeCollapseShake = 0.18f;
            public const float MazeCollapseSink = 0.35f;

            /// <summary>How long the camera takes to pull back out of the close view once a
            /// puzzle no longer wants it. Unscaled.</summary>
            public const float CloseViewOutSeconds = 0.9f;
        }

        /// <summary>
        /// The Collapsing Rift's clock - see <see cref="Rifts.Rift"/>. It appears unstable as the
        /// floor's first wave arrives; clear the floor before the countdown ends and it
        /// stabilises, otherwise it collapses.
        ///
        /// FITTED TO THE PLAYER, BOUNDED BY THE FLOOR. A fixed number per floor cannot be right:
        /// any timer fair to a weak build is meaningless to a strong one. So the clock is the
        /// player's own median clear time over their last PaceSamples ordinary floors, times
        /// Margin - and clamped to a band around the floor's ESTIMATE, so clearing slowly on
        /// purpose to bank a generous timer only gets as far as the band's edge.
        ///
        /// MARGIN IS THE ONE NUMBER BETWEEN FALSE TENSION (too much) AND FALSE HOPE (too little),
        /// and it is the one to tune by playing.
        /// </summary>
        /// <summary>
        /// How a Rift tears open (the user's pick, 2026-12-07, mock 5RN5sNa4L6qAi9TRdNZfen: "A - point, line,
        /// tear", 1.0 s, with all four extras). The air is drawn in to a point; a hard white point; it stretches
        /// into a line the tear's height; the line is pulled apart, past its width and back. At the rip the
        /// camera kicks, the hub's light spills out and fades, slivers and flakes are thrown off the rim.
        /// Times are fractions of <see cref="Seconds"/> unless named in seconds.
        /// </summary>
        public static class RiftOpening
        {
            /// <summary>Seconds the air spirals in before the point (the opening proper starts after it).</summary>
            public const float Air = 0.5f;
            /// <summary>Seconds from the point to the tear standing open.</summary>
            public const float Seconds = 1.0f;
            /// <summary>The point alone, then the line stretching (ends at <see cref="Rip"/>).</summary>
            public const float Point = 0.15f, Rip = 0.45f;
            /// <summary>The line's width, a share of the tear's.</summary>
            public const float LineWidth = 0.075f;
            /// <summary>How far the pull overshoots the tear's width before it settles (a back-out ease).</summary>
            public const float Overshoot = 1.5f;
            /// <summary>Seconds the white rim takes to cool to its cyan shimmer once open.</summary>
            public const float WhiteFade = 0.4f;
            /// <summary>Seconds the hub's light wash takes to fade from the rip; its strength over the opening and on the light pool.</summary>
            public const float Spill = 0.6f, SpillAlpha = 0.9f, SpillGlow = 0.5f;
            /// <summary>Seconds the slivers and the burst of flakes live, and how many.</summary>
            public const float SliverSeconds = 0.8f, BurstSeconds = 1.2f;
            public const int Slivers = 9, BurstFlakes = 18, AirFlecks = 16;
            /// <summary>The camera's kick at the rip, world units (a hit's is 0.10).</summary>
            public const float Kick = 0.12f;
        }

        public static class CollapsingRift
        {
            public const float Margin = 1.2f;
            public const int PaceSamples = 3;

            /// <summary>
            /// The floor's own estimate is its wave's target seconds of DAMAGE times this - a clear
            /// is longer than the damage in it (walking in, chasing, dodging). 1.4 is the old
            /// measured ratio (a 45s clear around 33s of damage at floor 10). Used alone until
            /// PaceSamples clears exist.
            /// </summary>
            public const float ClearPerDamageSecond = 1.4f;
            public const float BandLow = 0.7f;
            public const float BandHigh = 1.5f;
            public const float MinSeconds = 15f;

            /// <summary>The last stretch in which the tear flickers faster - the clock felt in the
            /// corner of the eye rather than read off the HUD mid-fight.</summary>
            public const float UrgentSeconds = 6f;
        }

        public static class Stake
        {
            public const int GateBase = 20;        // base -> 1 star: second boss, past the first Rift
            public const int GateOneStar = 25;     // 1 -> 2 stars: the first avatar
            public const int GateTwoStar = 50;     // 2 -> 3 stars: the second avatar
            public const int GatePromotion = 75;   // 3 stars -> next tier: the third avatar

            /// <summary>THE SHORT DESCENT's gates (SHORT-DESCENT.md, "Rates"): the same first two floors,
            /// the top two at its own second-to-last boss and its final floor.</summary>
            public const int ShortGateBase = 20, ShortGateOneStar = 25, ShortGateTwoStar = 40, ShortGatePromotion = 50;
        }

        /// <summary>
        /// Finisher weight classes - see <see cref="Combat.FinisherWeight"/>.
        ///
        /// Damage is expressed in BASIC ATTACKS rather than absolute numbers, so the tiers keep
        /// their meaning if <see cref="Player.BaseDamage"/> ever moves. Locks are multiples of a
        /// basic swing's own interval.
        ///
        /// The chain is two basics plus a finisher (<see cref="Player.PlayerController"/>'s
        /// BaseBasicsPerChain), so a full chain pays:
        ///
        ///     Light    2 + 3    = 5.0   over 3.0 time   ->  1.67 DPS
        ///     Medium   2 + 5    = 7.0   over 3.5 time   ->  2.00 DPS
        ///     Heavy    2 + 6.5  = 8.5   over 4.5 time   ->  1.89 DPS
        ///
        /// THE LOCKS WERE CHOSEN TO SHAPE THAT CURVE, NOT TO EQUALISE IT. Medium is the efficient
        /// default; Heavy pays about 6% output for flinching through armour and knocking back;
        /// Light pays about 17% for speed and the shortest commitment. Solving for true parity
        /// instead puts Medium at 2.2x and Heavy at 3.1x - absurdly slow, and it leaves Light
        /// strictly the worst option with nothing to compensate.
        ///
        /// HEAVY AT 2.0x DOES NOT WORK, recorded so it does not get "fixed" there later: it comes
        /// out at 2.13 DPS, ABOVE Medium, which makes it strictly best - more damage AND more
        /// control for a marginally longer lock. 2.5x is what keeps it honest.
        ///
        /// TRAP: at a ~0.35s basic, Heavy's lock lands near 0.88s, past AttackMotions'
        /// SwingMaxSeconds (0.55). Either that clamp rises for Heavy or Heavy's cadence comes down
        /// and its damage with it - left alone the clamp shortens the animation while the damage
        /// stays put, which pushes Heavy above Medium and makes it the best tier by accident. Same
        /// class of bug as the attack gate's clamped-animation / unclamped-cooldown disagreement.
        /// </summary>
        public static class Finisher
        {
            public const float DamageLight = 3.0f;
            public const float DamageMedium = 5.0f;
            public const float DamageHeavy = 6.5f;

            public const float LockLight = 1.0f;
            public const float LockMedium = 1.5f;
            public const float LockHeavy = 2.5f;

            /// <summary>
            /// Seconds into a weapon art's SETTLE (after its strike is drawn) before moving ends
            /// the lock - the follow-through given back to the feet, the next attack still held to
            /// the settle's end (PlayerController.SettleRelease; the user's call, 2026-10-21). A
            /// Heavy art held the player ~0.5 s after its hit, a Medium ~0.2 s.
            /// </summary>
            public const float SettleMoveSeconds = 0.15f;

            /// <summary>
            /// How long a flinched enemy is interrupted for.
            ///
            /// There is deliberately NO per-enemy flinch cooldown, because the chain already is
            /// one: basics never flinch, so even an all-Heavy wheel lands at most one flinch per
            /// chain. That converts the perma-lock worry into a single constraint - THIS MUST STAY
            /// UNDER THE FASTEST POSSIBLE CHAIN CYCLE. Check it against the compressors, not the
            /// base cadence: Air's momentum cap alone is 2.0x attack speed, and the exchange
            /// ledger's BasicsPerChainDelta can shorten the chain itself.
            /// </summary>
            public const float FlinchSeconds = 0.4f;
        }

        /// <summary>
        /// Shadow, the black-diamond greatsword, and the Echo finisher it carries.
        ///
        /// EVERYTHING SHADOW DOES IS HALF, and that is the whole spine of the item: the chain's
        /// second hit is half, and each summoned echo casts its finisher at half. One number to
        /// remember, and it is the same one the exchange ledger's `echo` boon already uses for
        /// the same idea - a repeated hit is worth half of the hit it repeats. Keeping the two
        /// equal means the boon stacking on top of this reads as "more often", never as "and
        /// also harder".
        /// </summary>
        /// <summary>
        /// The Impale art (Light): the blade pulled back over the timing bar's wind-up, then the
        /// player lunges forward with the thrust (AttackStep.LungeDistance, AttackMotion.Lunge).
        /// </summary>
        public static class Impale
        {
            /// <summary>Seconds the lunge (the dash and the thrust) takes. The hit lands as it
            /// ends, so this is the last stretch of the timing bar - StrikeDelay counts it. 0.12
            /// for the old 1.4-unit lunge; 0.2 for the 4-unit one through the crowd (2026-10-14),
            /// 20 units a second. The rig's thrust reads it too (LungeThrustSeconds).</summary>
            public const float LungeSeconds = 0.2f;

            /// <summary>How far short of a locked target in front a lunge that does NOT pierce
            /// stops - Impale itself goes through (AttackStep.PiercesPath).</summary>
            public const float StopShort = 0.6f;

            /// <summary>Floor margin the lunge keeps from a wall or a chasm's edge.</summary>
            public const float EdgeMargin = 0.3f;
        }

        /// <summary>
        /// The Flurry art (Light, rebuilt 2026-10-08): cut down, cut back up, then the hilt turned
        /// and the POMMEL driven into the target. One fixed-time sequence (PlayerController's
        /// FlurryStrike, AttackMotion.Flurry). The two cuts land while the timing bar fills, at its
        /// provisional GOOD rate (StrikeJudge.Multiplier); the bar judges the pommel.
        /// Absolute seconds, so the three beats read at the same speed whatever the attack speed.
        /// The rig keys its own phases off these same numbers.
        /// </summary>
        public static class Flurry
        {
            /// <summary>Seconds from dispatch to the first cut (downward) landing.</summary>
            public const float CutOneAt = 0.07f;

            /// <summary>Seconds from dispatch to the second cut (rising) landing.</summary>
            public const float CutTwoAt = 0.20f;

            /// <summary>Seconds from dispatch to the pommel landing. The bar is judged at CutOneAt,
            /// before the first blow (StrikeDelay).</summary>
            public const float PommelAt = 0.40f;

            /// <summary>The whole motion, recovery included: the hands come back to the opener's
            /// cock over the shoulder, where the next chain starts.</summary>
            public const float Seconds = 0.62f;

            /// <summary>Each cut's damage, in basics.</summary>
            public const float CutShare = 0.75f;

            /// <summary>The pommel's damage, in basics. The sequence sums to 3.5 - half a basic over
            /// the Light table's 3, because the 0.4s before the judged hit is the art's own time
            /// rather than an added wind-up the bar pays back (StrikeJudge.Parity). At GOOD that
            /// puts the chain within ~3% of an ordinary Light art's damage per second.</summary>
            public const float PommelShare = 2.0f;

            /// <summary>Reach the pommel gives up against a swing - it is the end of the hilt, not
            /// the blade. Added to the step's range.</summary>
            public const float PommelRangeBonus = -0.8f;

            /// <summary>The pommel's strike width: narrow, a blow to the one body in front.</summary>
            public const float PommelWidth = 0.6f;

            /// <summary>What each body after the first takes of the pommel - it is not a cleave.</summary>
            public const float PommelFalloff = 0.3f;
        }

        /// <summary>
        /// The Riposte art's WARD (Combat.RiposteWard): a shield of light formed in front of the
        /// character for as long as the guard is up, flaring on every parry. Pixel art at body
        /// density, white-silver and outline-only so it reads as steel and light rather than as
        /// the chest Barrier's blue lattice, and never hides the character.
        /// </summary>
        public static class Riposte
        {
            /// <summary>World units from the player's origin to the ward's centre, toward the
            /// facing (in front of the body), and up from the origin to its centre.</summary>
            public const float WardSideOffset = 0.34f;

            /// <summary>How far the counter (AttackMotion.RiposteTurnabout) steps the player along
            /// the aim, world units - over the turn, until the blade comes level and strikes.</summary>
            public const float CounterStep = 1.2f;

            /// <summary>Seconds from the counter's start to its strike, if the rig cannot say
            /// (ICharacterRig.StrikeDrawnSeconds is the measure).</summary>
            public const float CounterSecondsFallback = 0.36f;
            public const float WardCentreY = 0.02f;

            /// <summary>Seconds the ward takes to form outward from its centre, and to fade
            /// once the strike lands.</summary>
            public const float WardFormSeconds = 0.10f;
            public const float WardFadeSeconds = 0.16f;

            /// <summary>Seconds a parry's flare takes to settle back.</summary>
            public const float WardFlashSeconds = 0.18f;

            public static readonly UnityEngine.Color WardRim = new(0.10f, 0.12f, 0.18f, 0.85f);
            public static readonly UnityEngine.Color WardCore = new(0.86f, 0.93f, 1.00f, 0.95f);
            public static readonly UnityEngine.Color WardFill = new(0.62f, 0.76f, 1.00f, 0.16f);
            public static readonly UnityEngine.Color WardFlash = new(1f, 1f, 1f, 1f);
        }

        /// <summary>
        /// Tria Prima's signature, Separatio: the blade held up, then the character splits into
        /// three figures - Sulfur, Salt, Mercury - each holding one of the three swords the fused
        /// blade is made of, each striking a different way, before they fold back into one.
        /// </summary>
        public static class Separatio
        {
            /// <summary>
            /// Seconds the fused blade is held up before it splits - the charged-blade pose. Short
            /// on purpose: the move's damage is a MEDIUM finisher's, and Skyfall's 1.5s is what a
            /// Heavy pays. This is a tell, not a price.
            /// </summary>
            public const float HoldSeconds = 0.4f;

            /// <summary>
            /// Each figure's share of the step's declared damage. Three thirds of a Medium (5
            /// basics) is exactly one Medium - the move's value is the three DIRECTIONS, not more
            /// damage. Change the step's DamageMultiplier, never this, to retune its strength.
            /// </summary>
            public const float FigureDamageFraction = 1f / 3f;

            /// <summary>How far out each figure stands from the player as it strikes. Small - the
            /// three have just come out of one body.</summary>
            public const float FigureOffset = 0.45f;

            /// <summary>Seconds between one figure's strike and the next, so three hits read as a
            /// ripple rather than one thump.</summary>
            public const float FigureStaggerSeconds = 0.07f;

            /// <summary>Seconds a figure lingers after its swing before it fades out.</summary>
            public const float FigureFadeSeconds = 0.18f;

            /// <summary>
            /// The figures' multiply tints, in Sulfur, Salt, Mercury order - the same order as
            /// GearItem.SplitBlades. A MULTIPLY, like Shadow's, so the art keeps its own shading
            /// and simply takes the principle's colour; alpha is how solid the figure is.
            /// </summary>
            public static readonly UnityEngine.Color[] FigureTints =
            {
                new(1.00f, 0.92f, 0.45f, 0.82f),   // sulfur
                new(0.96f, 0.96f, 1.00f, 0.82f),   // salt
                new(0.70f, 0.82f, 1.00f, 0.82f),   // mercury
            };

            /// <summary>The player's own figure while split - a pale, see-through copy of the
            /// three, so for that beat the character "looks like a clone" as well.</summary>
            public static readonly UnityEngine.Color SplitTint = new(0.72f, 0.74f, 0.86f, 0.38f);

            /// <summary>Seconds per frame of the Pacemaker's bead - 36 frames, about two seconds a
            /// circuit, so the pacing light fires at a resting heart rate.</summary>
            public const float BeadFrameSeconds = 0.055f;
        }

        /// <summary>
        /// The Armillary's signature, QUINTESSENCE: the two halves leave the hands and join
        /// OVERHEAD into the whole four-element armillary, it holds there while four REVERSE CONES
        /// strike - one per side, widest AT the character and narrowing to a point outward - and
        /// then it comes apart and the halves return to the hands. A placeholder shape for the move
        /// the user will design; the flow (combine, hold, separate) is the part that stays.
        /// </summary>
        public static class Quintessence
        {
            /// <summary>Seconds for the halves to rise from the hands and join overhead.</summary>
            public const float MergeSeconds = 0.20f;

            /// <summary>Seconds between one cone and the next, round the four sides.</summary>
            public const float ConeStaggerSeconds = 0.09f;

            /// <summary>Seconds the whole armillary stays up after the last cone.</summary>
            public const float LingerSeconds = 0.22f;

            /// <summary>Seconds for it to come apart and the halves to return to the hands.</summary>
            public const float SplitSeconds = 0.18f;

            /// <summary>
            /// Each cone's share of the step's declared damage. Four quarters of a Medium is
            /// exactly one Medium, the same arithmetic as Separatio's thirds: the move buys four
            /// directions, not more damage. Retune the step's DamageMultiplier, never this.
            /// </summary>
            public const float ConeDamageFraction = 0.25f;

            /// <summary>A cone's full width AT the character, as a fraction of its length - wide,
            /// so the four meet round the character and nothing standing close escapes them.</summary>
            public const float ConeBaseWidthFraction = 0.9f;

            /// <summary>How high above the character's feet the armillary is held, in units.</summary>
            public const float OverheadHeight = 1.05f;

            /// <summary>The whole armillary's size overhead, against one half in the hand.</summary>
            public const float OverheadScale = 1.25f;
        }

        public static class Shadow
        {
            /// <summary>
            /// What the chain's second, echoed hit deals, as a fraction of the first.
            ///
            /// The user's brief said the attack "hits twice", and a literal second hit at full
            /// strength is +100% damage on every swing of the run - three to five times what any
            /// other single item in the game is worth. Half is what the repeat is worth
            /// everywhere else it appears, so the passive lands at +50% sustained: enormous for
            /// one item, which is what a ceiling-tier weapon is meant to be, and still a number
            /// the rest of the damage model can hold. THIS IS THE LEVER - if Shadow is too
            /// strong, it is almost certainly this and not the finisher.
            ///
            /// 0.60, up from 0.5, when finishers gained the timing bar (Tuning.StrikeTiming).
            /// Shadow's finisher slot is a basic, so it has no bar - and it was priced ~10% under
            /// a Light chain to pay for never locking. Left at 0.5 it would sit ~10% under a
            /// Light player at GOOD but ~16% under one landing PERFECT, which is the player the
            /// deep floors are balanced against. At 0.60 a 2-basic Shadow chain (Cut 0.85,
            /// Answer 0.85, Echo 1.0 over 2.72 intervals) deals 1.59 per interval against a Light
            /// chain's 1.77 at PERFECT (10% under, the original pairing) and 1.67 at GOOD (5%
            /// under). The lock exemption still costs something; skill no longer does.
            /// </summary>
            public const float ChainEchoFraction = 0.60f;

            /// <summary>Seconds an echo figure is drawn for, beyond the swing it plays.</summary>
            public const float EchoFadeSeconds = 0.22f;

            /// <summary>
            /// The ghost's colour. MULTIPLIED over the rig, so it can only ever darken what is
            /// already there - which is the whole reason a single flat colour works on art that
            /// carries its own RGB.
            ///
            /// Not as dark as "a shadow" suggests, and that is a correction: at 0.30 brightness
            /// and 0.55 alpha the figures measured darker than the arena floor itself and simply
            /// were not there. A shadow cast on a dark ground has to be LIGHTER than the ground
            /// to be seen at all - what makes it read as a shadow is the violet cast and the
            /// transparency, not the absolute brightness.
            /// </summary>
            public static readonly UnityEngine.Color Tint = new(0.46f, 0.38f, 0.66f, 0.82f);
        }

        /// <summary>The Phantom weapon/relic pair: a purely cosmetic per-swing teleport, and a
        /// Heavy signature finisher that leaps and slams. Neither number here touches damage
        /// resolution - the flicker moves nothing but the drawing, and the finisher's own numbers
        /// are priced the same way every other Heavy signature is.</summary>
        public static class Phantom
        {
            /// <summary>The haze's colour - fixed to the weapon rather than derived from the
            /// played element, the same way Shadow's own tint is. A ghost has one colour whatever
            /// you are playing; letting the element re-tint it would make Phantom read as a
            /// generic effect wearing whatever the current build's colour happens to be, rather
            /// than as its own thing.</summary>
            public static readonly UnityEngine.Color Tint = new(0.58f, 0.30f, 0.78f, 0.85f);

            /// <summary>
            /// Seconds each baked haze frame holds before advancing to the next - see
            /// DemoGear.BuildPhantomFrames and PhantomHaze. Slow enough to read as gas drifting
            /// rather than a flicker: real smoke rolls over itself lazily, and a fast cycle here
            /// would read as a glitching sprite rather than something alive.
            /// </summary>
            public const float HazeFrameSeconds = 0.16f;

            /// <summary>How far the poof can land, as a fraction of the player's own melee reach.
            /// Short of 1 so the character never poofs to the very rim of the ring the player is
            /// reading as their reach - a poof that occasionally lands OUTSIDE what the ring
            /// implies would look like the ring was lying.</summary>
            public const float PoofRadiusFraction = 0.72f;

            /// <summary>Fraction of the swing's own window spent poofed out before returning -
            /// short of the whole swing, so the return itself is visible as part of the read
            /// rather than the character simply popping back on the last frame.</summary>
            public const float PoofDurationFraction = 0.62f;

            /// <summary>Radius of the small departure/return flash, in world units.</summary>
            public const float PoofFlashRadius = 0.30f;

            // ---- the signature finisher ----

            /// <summary>Seconds spent airborne - see AttackStep.LeapSeconds. Shorter than
            /// Meteor's: this is a vertical hop over the target, not a screen-clearing flight, so
            /// the read is quick and the recovery cost below can stay honest rather than needing
            /// to be inflated to pay for a long trip.</summary>
            public const float LeapSeconds = 0.6f;

            /// <summary>Seconds of amplified damage on landing - the same trade every leap
            /// finisher makes for its invulnerable window, see AttackStep.ExposedSeconds.</summary>
            public const float ExposedSeconds = 1.4f;
            public const float ExposedMultiplier = 1.6f;

            /// <summary>Damage at the rim of the slam relative to its centre - a blast, not a
            /// swing, same as every other AreaOfEffect finisher.</summary>
            public const float EdgeDamageFraction = 0.35f;
        }

        /// <summary>The Blood Blade weapon/relic pair: a single-target Medium finisher that
        /// stains the fuller a little deeper every time it lands, and a Heavy AoE release once
        /// the fuller is full. Both halves are ordinary weight-class numbers - see
        /// Combat/AttackStep.ReleaseStep for how the two are wired as one wheel slot.</summary>
        public static class Blood
        {
            /// <summary>The blade's own colour - fixed rather than derived from the played
            /// element, the same reasoning Shadow's and Phantom's tints already carry. Blood is
            /// red whatever build is holding the sword.</summary>
            public static readonly UnityEngine.Color Tint = new(0.62f, 0.05f, 0.08f, 1f);

            /// <summary>Hits needed to fill the fuller - four stains plus the empty stage makes
            /// five sprites, the same cadence WeaponHeat's five-stage cycle already uses.</summary>
            public const int MaxFill = 4;

            /// <summary>Knockback on the release burst - between Vortex's reset-button 9 and
            /// Meteor's 11, since this is a payoff rather than a utility move.</summary>
            public const float ReleaseKnockback = 10f;

            public const float ReleaseRangeBonus = 1.0f;

            /// <summary>Damage at the rim of the release relative to its centre - a blast, not a
            /// swing, same as every other AreaOfEffect finisher.</summary>
            public const float ReleaseEdgeDamageFraction = 0.4f;
        }

        /// <summary>
        /// Zanmato - the katana signature. The finisher runs as a coroutine
        /// (<c>PlayerController.SheathDrawStrike</c>): quick-sheathe and WAIT sheathed while the
        /// timing bar fills, then - the press decided - two crescent cuts across the target, then
        /// an unsheathing vertical draw-cut. The wait is the bar's shortfall, paid back by parity. Heavy damage, single
        /// target, and its killing blow leaves a non-boss body in two halves.
        /// </summary>
        public static class Katana
        {
            /// <summary>The blade's own colour - a cold, pale steel-blue, fixed rather than
            /// derived from the played element, the same rule Shadow's, Phantom's and Blood's
            /// tints already carry. Used for every crescent and flash in the sequence and for the
            /// bisection halves' cut-line.</summary>
            public static readonly UnityEngine.Color Tint = new(0.72f, 0.84f, 0.95f, 1f);

            /// <summary>Beat one: the blade snapping home. Short - it is a flick, not a wind-up.</summary>
            public const float SheathSeconds = 0.12f;

            /// <summary>Beat two: each of the two crescent cuts while the blade is sheathed.</summary>
            public const float CutSeconds = 0.13f;

            /// <summary>Beat three's first half: the blade coming back OUT of the saya along its
            /// axis, before the rig takes it back and swings. The cut itself then runs for the
            /// swing's own animation length on top of this.</summary>
            public const float DrawSeconds = 0.18f;

            /// <summary>The draw-cut's own damage, in the AttackStep's DamageMultiplier units.
            /// The two pre-cuts add <see cref="CutMultiplier"/> each, so the sequence sums to
            /// roughly a Heavy chain's 6.5 (see the finisher weight-class table).</summary>
            public const float DrawCutMultiplier = 4.5f;

            /// <summary>Each sheathed crescent's damage, same units as <see cref="DrawCutMultiplier"/>.</summary>
            public const float CutMultiplier = 1.0f;

            /// <summary>How long the two halves of a bisected body drift and fade before the VFX
            /// removes itself.</summary>
            public const float BisectSeconds = 0.55f;

            /// <summary>World units each half slides along its own vertical - one up, one down -
            /// over <see cref="BisectSeconds"/>. Deliberately small: a shear, not an explosion.</summary>
            public const float BisectSlide = 0.18f;
        }

        /// <summary>
        /// Solve et Coagula - the Gemini Blade's art (Combat.Moveset "solve_et_coagula", run by
        /// PlayerController.SplitDrawStrike, drawn by Art.Gear.GeminiSplit). LIGHT. The blade
        /// splits and each half goes home to a hip (the Gemini Saya) - the wind-up, mobile, held
        /// sheathed while the timing bar fills; then both are cross-drawn in an X that carries the
        /// player forward; then the halves are slammed together and come down as one sword.
        /// </summary>
        public static class SolveCoagula
        {
            /// <summary>The ice of the blade's guard, for the cuts and flashes.</summary>
            public static readonly UnityEngine.Color Tint = new(0.81f, 0.92f, 0.99f, 1f);

            /// <summary>The sword cracking down its seam and the halves pulled apart, one in each
            /// hand - the beat that says it SPLITS (the user: it was hard to tell it ever did).</summary>
            public const float PartSeconds = 0.16f;

            /// <summary>The halves carried from the hands and slid home. Part + this is StrikeDelay;
            /// the bar's shortfall is then held sheathed, Crosscut's rule.</summary>
            public const float SheatheSeconds = 0.22f;

            /// <summary>The cross-draw: out of both sheaths, flung wide, then slashed inward across
            /// each other into the X - the lunge riding all of it.</summary>
            public const float DrawSeconds = 0.28f;

            /// <summary>How far the X throws the player, world units - THROUGH whatever is in the
            /// way (no stop short of the target, the user's call: it should clear space), stopped
            /// only by a wall or a chasm's edge. Longer than Impale's 1.4.</summary>
            public const float LungeDistance = 2.2f;

            /// <summary>The halves rising apart overhead from the X, then clapped together onto the
            /// slam's first frame.</summary>
            public const float RejoinSeconds = 0.26f;

            /// <summary>Shares of the step's damage (3 basics, a Light art): the X, then the slam.
            /// Both land at the bar's verdict.</summary>
            public const float CutShare = 0.4f;
            public const float SlamShare = 0.6f;
        }

        /// <summary>The three-swings-then-finisher chain.</summary>
        public static class Combo
        {
            /// <summary>Seconds of not swinging before a partial chain resets. A banked finisher never expires.</summary>
            public const float ResetSeconds = 1.8f;

            /// <summary>
            /// How long a fresh tap is remembered when it arrives too early to fire.
            ///
            /// This exists to absorb INPUT JITTER and nothing else: three frames of grace covers a
            /// press that landed a hair early or fell between frames. It only ever moves a press
            /// LATER, never earlier: a remembered tap fires the instant the gate it missed opens,
            /// and expires unspent otherwise. Kept small so it never turns into a mash-to-attack
            /// cushion. (It once also fed a basic-attack recovery cancel; that was removed in
            /// favour of the finisher timing bar - see StrikeTiming.)
            ///
            /// ABSOLUTE, not a fraction of the interval - human timing jitter is a fixed number of
            /// milliseconds and does not shrink when a speed buff shortens the swing. Same
            /// reasoning as TelegraphMinSeconds' own absolute floor.
            /// </summary>
            public const float TapBufferSeconds = 0.05f;

            /// <summary>
            /// COMMITMENT (the user's call, 2026-11-03 - deliberate, in the vein of Elden Ring): a
            /// basic swing roots the feet through its strike - from the cock's end until the strike
            /// is drawn - and this much longer into the settle. Walking between swings stays free, so
            /// the cadence is unchanged; what a basic costs is standing where it lands
            /// (PlayerController.BasicRooted).
            /// </summary>
            public const float BasicRootHoldSeconds = 0.06f;

            /// <summary>
            /// Share of the walk left to the player through a basic's strike (BasicRootHoldSeconds
            /// included) - the root SHIFTED to a heavy slow (the user's call, 2026-11-09). Zero was
            /// the full root; fully free made kiting too easy, which is why the Brute now steps in
            /// on every band (EnemyBands.BruteStepReach). A finisher's lock and Planted Link still
            /// root outright.
            /// </summary>
            public const float BasicStrikeMoveShare = 0.35f;

            /// <summary>
            /// THE HOP BACK (the user's call, 2026-11-15): a basic that LANDS while the stick points
            /// away from the swing springs the body back - HopBackDistance over HopBackSeconds,
            /// along the stick, held at a chasm's lip and kept on the floor. The stick must be
            /// tilted past HopBackMinTilt and within acos(HopBackMinAway) of straight back (0.5 =
            /// 60 degrees). Hit and get out - the forward step's mirror; never on a weapon art.
            /// LOCKED ON only (the user's call, 2026-11-15): unlocked, the swing turns to the stick.
            /// </summary>
            public const float HopBackDistance = 0.7f, HopBackSeconds = 0.14f;
            public const float HopBackMinTilt = 0.3f, HopBackMinAway = 0.5f;
            /// <summary>The hop back's late window (2026-11-18): a locked-on basic that landed before the
            /// stick was pulled back still hops if it is pulled back within this long, before the next
            /// swing. Seconds.</summary>
            public const float HopBackWindow = 0.3f;

            /// <summary>
            /// How long a fresh press on a banked weapon art must be HELD before it aims (the
            /// user's call, 2026-10-14: hold to aim, release to fire). Released sooner it was a
            /// tap and the art goes at the auto-target; held past it the aim arrow appears and the
            /// stick, mouse or touch drag points the art until the button is let go. Longer than a
            /// tap's own press, short enough that a deliberate hold never waits for the arrow.
            /// </summary>
            public const float ArtAimHoldSeconds = 0.18f;

            /// <summary>How many finisher movesets a run can hold at once.</summary>
            public const int MaxMovesets = 3;
        }

        /// <summary>
        /// The finisher timing bar: every finisher winds up, a slim arc beside the character
        /// fills from the bottom, and the first tap during it decides how hard the strike lands. See
        /// Combat.StrikeTiming for the rules and PlayerController's strike section for the flow.
        ///
        /// THE BAR IS THE LAST <see cref="BarSecondsFor"/> BEFORE THE STRIKE. The JUDGED part -
        /// good, perfect, good, a <see cref="SegmentSeconds"/> each - is the same on every
        /// finisher; only the red LEAD before it grows with the weight class (Light 0.1, Medium
        /// 0.2, Heavy 0.3). The perfect band then starts 200/300/400ms after the bar appears: a
        /// Light art stays a quick double tap, and a Medium or Heavy one puts the green past
        /// reaction time, so its fill is READ rather than reacted to - and the classes stop
        /// sharing one memorised rhythm. A finisher that already delays its damage (a charge, a
        /// leap, Separatio's hold, the bow's draw) shows the bar during the
        /// end of that delay and gains no time - and shows it for up to
        /// <see cref="DelayedBarSeconds"/>, since that time is already spent; one that resolved on
        /// the press (an ordinary swing, a disc volley, a thrown blade) gains a wind-up of exactly
        /// the shortfall, paid back by parity.
        ///
        /// The meter is always about <see cref="ArcRows"/> tall, so a longer bar FILLS SLOWER
        /// rather than standing taller - the zones keep their share of it in time.
        ///
        /// ABSOLUTE seconds, never scaled by attack speed: human timing is a fixed number of
        /// milliseconds (TapBufferSeconds' reasoning). Speed buffs still shorten the swing, just
        /// not the read.
        /// </summary>
        public static class StrikeTiming
        {
            /// <summary>
            /// The three JUDGED segments above the lead, bottom to top: GOOD (yellow), PERFECT
            /// (green), GOOD - and the strike lands where the last good band ends (the top of the
            /// arc). The same on every finisher: perfect is +-50ms around its centre, a good press
            /// has 100ms either side of that. Was 0.075, then 0.09 - widened for room to read it.
            /// </summary>
            public const float SegmentSeconds = 0.1f;
            public const float JudgedSeconds = SegmentSeconds * 3f;

            /// <summary>The red LEAD segment before the judged ones (a press there is early), by
            /// weight class. The whole bar is the lead plus <see cref="JudgedSeconds"/>; an
            /// ordinary swing winds up for all of it, so these are the by-feel dials.</summary>
            public const float LeadLight = 0.1f;
            public const float LeadMedium = 0.2f;
            public const float LeadHeavy = 0.3f;

            /// <summary>The longest a DELAYED finisher (charge, leap, draw...) shows its bar: the
            /// lead stretches over the time the delay already spends, up to this. Costs nothing -
            /// it only puts the meter up sooner, so the strike is coming from a visible start
            /// rather than appearing at a moment nothing marks.</summary>
            public const float DelayedBarSeconds = 0.8f;

            public static float LeadFor(Combat.FinisherWeight weight) => weight switch
            {
                Combat.FinisherWeight.Light => LeadLight,
                Combat.FinisherWeight.Heavy => LeadHeavy,
                _ => LeadMedium,
            };

            /// <summary>The wind-up a finisher of this weight needs before its strike: lead plus
            /// the judged segments. Light 0.4s, Medium 0.5s, Heavy 0.6s.</summary>
            public static float BarSecondsFor(Combat.FinisherWeight weight)
                => LeadFor(weight) + JudgedSeconds;

            /// <summary>The user's numbers: perfect +20%, good +10%, early or no press -5%.</summary>
            public const float PerfectMultiplier = 1.20f;
            public const float GoodMultiplier = 1.10f;
            public const float MissMultiplier = 0.95f;

            /// <summary>
            /// The meter is a slim ARC standing beside the character on the side AWAY from the
            /// facing (the off hand - the strike goes the other way), filling from the bottom up
            /// like a basketball shot meter; the strike lands as the fill reaches the top. Drawn
            /// pixel by pixel at body density (37.5 px/unit), so it sits on the same grid as the
            /// character. 48 rows = 1.28 units, about the body's height, whatever the bar's length:
            /// each segment gets a whole number of rows in proportion to its time, so a bar comes
            /// out within a couple of rows of this (Light 12 a segment, Heavy 8).
            /// </summary>
            public const int ArcRows = 48;

            /// <summary>Width of the lit core in texels, inside a one-texel dark rim. The perfect
            /// (green) segment's core is one texel WIDER - colour is never the only channel.</summary>
            public const int ArcCoreTexels = 2;

            /// <summary>How far the middle of the arc bows out from its ends, in texels.</summary>
            public const int ArcBowTexels = 4;

            /// <summary>World units from the player's origin out to the arc's ends, on the side
            /// away from the facing - clear of the body and the off arm.</summary>
            public const float ArcSideOffset = 0.58f;

            /// <summary>World units above the player's origin to the arc's middle. The origin is
            /// mid-body (feet ~0.6 below, head ~0.77 above at the arena's visual scale).</summary>
            public const float ArcCentreY = 0.06f;

            /// <summary>How long the meter lingers, showing where the press landed, after the strike.</summary>
            public const float LingerSeconds = 0.22f;

            /// <summary>How bright an unfilled segment is against its lit colour - the zones are
            /// visible from the start, the fill is what lights them.</summary>
            public const float UnlitBrightness = 0.62f;

            public static readonly UnityEngine.Color Track = new(0.08f, 0.07f, 0.10f, 0.95f);
            public static readonly UnityEngine.Color Lead = new(0.80f, 0.24f, 0.22f, 0.95f);
            public static readonly UnityEngine.Color Good = new(1.00f, 0.82f, 0.28f, 0.95f);
            public static readonly UnityEngine.Color Perfect = new(0.30f, 0.82f, 0.38f, 1f);
            public static readonly UnityEngine.Color Fill = new(1f, 1f, 1f, 1f);
            public static readonly UnityEngine.Color Missed = new(0.85f, 0.22f, 0.20f, 0.9f);

            /// <summary>
            /// THE PERFECT STREAK: every consecutive PERFECT finisher that CONNECTS adds crit
            /// chance to every hit - basics included - so a streak is a state the player carries
            /// through the fight, not a bigger number on one swing. Anything else resets it: a
            /// GOOD, an early press, no press, or a perfect that hit nothing (so a cleared room
            /// can't be farmed by swinging at air). Lasts the run (it lives on the player).
            /// The user's numbers: 2 perfects = +4%, 6 = +12%, 10 = +20%, then capped. The COUNT
            /// keeps climbing past the cap; only the bonus stops. PlayerPower prices finishers at
            /// GOOD, so this is skill upside on top of the model, like PERFECT itself.
            /// </summary>
            public const float StreakCritPerPerfect = 0.02f;
            public const int StreakCap = 10;

            /// <summary>How long a PERFECT waits for its finisher to connect before it counts as
            /// hitting nothing. Covers the slowest deferred hits (an arrow across the arena,
            /// Orrery's sweeps); a thrown blade instead waits for as long as it is out.</summary>
            public const float StreakConnectSeconds = 1.6f;

            /// <summary>The streak's pips beside the meter: one per perfect up to the cap, mint
            /// while building, the perfect segment's own green once the cap is reached.</summary>
            public static readonly UnityEngine.Color PipLit = new(0.70f, 0.95f, 0.78f, 1f);
            public static readonly UnityEngine.Color PipPop = new(0.96f, 1.00f, 0.97f, 1f);
            public static readonly UnityEngine.Color PipEmpty = new(0.60f, 0.60f, 0.66f, 0.28f);
            public static readonly UnityEngine.Color PipBroken = new(1.00f, 0.32f, 0.30f, 1f);
        }

        /// <summary>The Undertow / Vortex finisher: the fight's gather-everything reset.</summary>
        public static class Undertow
        {
            /// <summary>
            /// The pull is full strength within this multiple of the reach ring (Player.BaseRange);
            /// past that it eases off with distance, out to the edge of the view.
            /// </summary>
            public const float FullPullRangeMul = 2f;

            /// <summary>
            /// How much of the pull still reaches an enemy at the very edge of the screen, as a
            /// fraction of full strength. Above zero so a scattered fight always closes up.
            /// </summary>
            public const float EdgePullFraction = 0.15f;

            // ---- the wind (Combat/VortexWind) - a picture only ----

            /// <summary>Seconds the wind lines spiral in after the art goes.</summary>
            public const float WindSeconds = 0.6f;

            /// <summary>How far out the lines start, world units - capped so the canvas stays a
            /// sensible size (the pull itself reaches the whole screen).</summary>
            public const float WindRadius = 6.5f;

            /// <summary>How many lines.</summary>
            public const int WindStreaks = 16;

            /// <summary>How far a line turns on its way in: radians per e-fold of radius, so
            /// the lines are log spirals, winding tighter as they near the middle.</summary>
            public const float WindTwist = 1.5f;

            /// <summary>Each line's length as a share of its head's radius.</summary>
            public const float WindTail = 0.7f;

            /// <summary>Where the lines vanish, world units from the player.</summary>
            public const float WindInner = 0.45f;
        }

        /// <summary>Sunder's push (AttackStep.PushesOut, PlayerController.PushOut): the slam
        /// slides every body it catches out past its own rim (the user's call, 2026-10-14 - the
        /// knockback impulse moved a body 0.43 units).</summary>
        /// <summary>Plow, the discs' PUSH (Combat/DiscPlow, AttackStep.Plows; 2026-10-15).</summary>
        public static class Plow
        {
            /// <summary>How far the discs roll (6.5 - the user's call), how fast, and how fast they
            /// come home.</summary>
            public const float Reach = 6.5f;
            public const float Speed = 11f;
            public const float ReturnSpeed = 20f;

            /// <summary>The lanes: each this far either side of the aim, starting this far ahead,
            /// a disc striking what is within LaneRadius of its lane.</summary>
            public const float LaneHalf = 0.4f;
            public const float StartAhead = 0.3f;
            public const float LaneRadius = 0.38f;

            /// <summary>A struck body is slid out to the side until it is this far past the outside
            /// of its lane (at least PushMin), x Finisher Knockback - parting the crowd.</summary>
            public const float PushPast = 0.7f;
            public const float PushMin = 0.6f;

            /// <summary>The drawing: how far under a body's origin the ground is, the rolling
            /// disc's radius, and its width seen edge-on (rolling up or down the screen).</summary>
            public const float GroundBelow = 0.5f;
            public const float DiscRadius = 0.16f;
            public const float EdgeOnWidth = 0.3f;

            /// <summary>The furrows: held, then faded.</summary>
            public const float FurrowHoldSeconds = 1.6f;
            public const float FurrowFadeSeconds = 1.0f;
        }

        /// <summary>Revolve, the discs' defensive art (Combat/DiscOrbit, AttackStep.Orbits;
        /// 2026-10-15).</summary>
        public static class Revolve
        {
            /// <summary>One revolution, straight through (the user's call).</summary>
            public const float Seconds = 1.5f;

            /// <summary>Discs in the ring - the pair and two more (the user's call, 2026-10-15): a
            /// basic knocks one out, the weapon art after two basics takes the last two, so one
            /// chain spends the ring. It turns until then, revolution after revolution, up to
            /// MaxSeconds.</summary>
            public const int Discs = 4;
            public const float MaxSeconds = 6f;

            /// <summary>The circle's radius, world units. What the discs hit and where shots are
            /// stopped is this circle ON THE GROUND round the player's origin.</summary>
            public const float Radius = 0.75f;

            /// <summary>The DRAWN ring (the user's call, 2026-10-15 - it read as a wheel round the
            /// head and feet): a flat ellipse round the TORSO - its centre this far above the
            /// player's origin (the hips), squashed to this - the far half behind the body, the
            /// near half in front and a little larger (DepthScale either way).</summary>
            public const float CentreUp = 0.12f;
            public const float Squash = 0.3f;
            public const float DepthScale = 0.12f;

            /// <summary>An enemy bolt or shell this far past the ring's radius is stopped too.</summary>
            public const float StopMargin = 0.15f;

            /// <summary>A disc's reach into an enemy it runs into, and the hit, in basics.</summary>
            public const float TouchRadius = 0.32f;
            public const float TouchBasics = 0.6f;

            /// <summary>Seconds for what is left to fly home to the hands.</summary>
            public const float HomeSeconds = 0.14f;
        }

        /// <summary>The Tether disc art (Combat/DiscTether, AttackStep.Tethers; 2026-10-15).</summary>
        /// <summary>SPLIT (PlayerController.SplitStrike; built 2026-10-18 at the user's ask, the shape
        /// and numbers mine): LIGHT, from the CANTED. One arrow breaks into three at SplitAt of the
        /// way to the target; the three go to the target and its nearest within Reach of it (the
        /// target again when there are fewer), each a third of the step.</summary>
        public static class Split
        {
            public const float SplitAt = 0.5f;
            public const float Reach = 2.5f;
            public const float Speed = 15f;
            /// <summary>The three leave the break fanned this far apart, perpendicular to the line.</summary>
            public const float Fan = 0.12f;
        }

        /// <summary>PIN (PlayerController.PinStrike; built 2026-10-18, the shape and numbers mine):
        /// LIGHT, from the KNEEL. Two arrows at the target, half the step each; the first to strike
        /// ROOTS it (StatusEffects.ApplyPetrify) - it still attacks. A boss is never rooted.</summary>
        public static class Pin
        {
            public const float RootSeconds = 2.5f;
        }

        /// <summary>TRIPWIRE (Combat.BowTripwire; built 2026-10-18, reworked the same day by the
        /// user's calls: HEAVY, the wire EXPLODES the first time it is crossed - area damage and a
        /// slow round it - and the posts stand a SET distance apart): from the TWIN NOCK. Two arrows
        /// staked either side of the aim, Ahead out (nearer when the target is closer), always
        /// Length apart, a wire between; spares the perfect streak (a trap). The rest mine.</summary>
        public static class Tripwire
        {
            public const float Ahead = 3f;
            /// <summary>The posts' spacing, fixed (the user's call).</summary>
            public const float Length = 2.6f;
            /// <summary>An enemy whose centre comes within this of the wire sets it off - about a
            /// body's half-width, so it goes off as the body MEETS the wire (at 0.3 a Chaser stood
            /// visibly across it for a dozen frames first).</summary>
            public const float HalfWidth = 0.5f;
            /// <summary>The blast, centred where the wire was crossed, x Area: the step at the centre,
            /// EdgeShare of it at the rim.</summary>
            public const float BlastRadius = 1.6f;
            public const float EdgeShare = 0.5f;
            /// <summary>Everything within SlowRadius of the blast (x Area) is slowed.</summary>
            public const float SlowRadius = 2.2f;
            public const float SlowSeconds = 3f;
            public const float SlowMultiplier = 0.5f;
            /// <summary>Unset after this long, the wire goes slack and the posts fade.</summary>
            public const float Seconds = 8f;
            public const float FlightSeconds = 0.22f;
            public const float FadeSeconds = 0.3f;
            public static readonly UnityEngine.Color WireColor = new(0.85f, 0.82f, 0.72f, 0.9f);
            public static readonly UnityEngine.Color BlastCore = new(1f, 0.93f, 0.7f, 1f);
            public static readonly UnityEngine.Color BlastVein = new(1f, 0.55f, 0.2f, 1f);
            public static readonly UnityEngine.Color BlastEmber = new(0.55f, 0.2f, 0.1f, 1f);
        }

        /// <summary>LONGSHOT (PlayerController.LongshotStrike, Combat.LongshotStreak; the user's calls,
        /// 2026-10-18 - HEAVY, a long kneeling draw of about a second, a gentle falloff, across the
        /// room until a wall). The rest mine.</summary>
        public static class Longshot
        {
            /// <summary>Press to loose: held at full draw from the kneel, rooted.</summary>
            public const float DrawSeconds = 1.0f;
            /// <summary>Each body after the first keeps this of the one before (a sword's 0.78).</summary>
            public const float Falloff = 0.85f;
            /// <summary>A body whose centre is within this of the line is struck.</summary>
            public const float HalfWidth = 0.45f;
            /// <summary>The longest line (no wall nearer); the room is 24 wide.</summary>
            public const float MaxReach = 30f;
            /// <summary>The arrow's speed down the line - the hits land as it passes.</summary>
            public const float Speed = 40f;
            /// <summary>The streak behind it, and the arrow stuck in the wall at the end.</summary>
            public const float StreakFadeSeconds = 0.35f;
            public const float StuckSeconds = 0.8f;
        }

        /// <summary>PIERCING RAIN (Combat.ArrowRain; the user's calls, 2026-10-18 - HEAVY, on the
        /// target, radius 1.3, raining over about a second, from the HIGH; "piercing" is the name
        /// only). The rest mine.</summary>
        public static class PiercingRain
        {
            /// <summary>x Area. Fixed where the locked target stood at the loose.</summary>
            public const float Radius = 1.3f;
            /// <summary>With nothing locked, centred this far out along the aim.</summary>
            public const float NoTargetAhead = 3.5f;
            /// <summary>The loosed arrow climbing out of sight before the rain.</summary>
            public const float RiseSeconds = 0.3f;
            public const float RainSeconds = 1.0f;
            /// <summary>How many hits a body standing in it the whole rain takes - spread over the
            /// rain, each 1/Ticks of the step at the centre and RimShare of that at the rim.</summary>
            public const int Ticks = 5;
            public const float RimShare = 0.6f;
            /// <summary>The picture: how many arrows fall, each drop's time and height, how long
            /// one stands stuck.</summary>
            public const int Arrows = 22;
            public const float FallSeconds = 0.12f;
            public const float DropHeight = 1.6f;
            public const float StickSeconds = 0.45f;
        }

        /// <summary>PALISADE, the bow's DEFENSIVE (Combat.BowPalisade; the user's calls, 2026-10-18 -
        /// Intercept and Palisade mixed: arrows land ON shots in flight and stick there, the rest
        /// make a line; a stake blocks ONE more shot; an enemy walking over one breaks it and takes
        /// a hit; 5 arrows; the art spares the perfect streak. The rest of the numbers mine).</summary>
        public static class Palisade
        {
            public const int Arrows = 5;
            /// <summary>Only shots within this of the archer are taken.</summary>
            public const float InterceptReach = 9f;
            /// <summary>The line: how far out along the aim, and the stakes' spacing across it.</summary>
            public const float LineAhead = 2f;
            public const float Spacing = 0.55f;
            /// <summary>Up off the string and down: the flight's time, and its arc's height for a
            /// LineAhead-long flight (longer flights arc higher in proportion).</summary>
            public const float FlightSeconds = 0.3f;
            public const float LobHeight = 0.7f;
            public const float StakeSeconds = 5f;
            /// <summary>A bolt within this of a stake's foot bursts on it.</summary>
            public const float BlockRadius = 0.4f;
            /// <summary>An enemy whose centre comes within this of a stake's foot breaks it.</summary>
            public const float TrampleRadius = 0.4f;
            /// <summary>A trampled stake's hit, as a share of the step - five trampled make the Medium.</summary>
            public const float StakeShare = 0.2f;
            public const float BreakSeconds = 0.25f;
        }

        /// <summary>DISENGAGE, the bow's REPOSITION (PlayerController.DisengageStrike; the user's calls,
        /// 2026-10-18 - a backflip 4 away from the target, one shot at the top, no immunity, Medium;
        /// the phases and the height mine). Phases are shares of the art's animation.</summary>
        public static class Disengage
        {
            public const float Distance = 4f;
            /// <summary>Drawing only - how high the figure is lifted at the top.</summary>
            public const float Height = 0.75f;
            /// <summary>The gather ends and the body leaves the ground (the dash starts).</summary>
            public const float TakeoffAt = 0.12f;
            /// <summary>The turn is done - upright at the top, the draw finishing.</summary>
            public const float FlipEnd = 0.5f;
            /// <summary>The loose, at the top.</summary>
            public const float LooseAt = 0.68f;
            /// <summary>The feet touch down (the dash ends).</summary>
            public const float LandAt = 0.86f;
        }

        /// <summary>CONCUSSION, the bow's PUSH (Combat.ConcussionBurst; the user's calls, 2026-10-18 -
        /// Medium, from the RECOIL, the slow 50% for 3 s, Sunder's push-out; the cone's size mine).</summary>
        public static class Concussion
        {
            /// <summary>The cone in front of the archer: how far, and its half-angle either side of the aim.</summary>
            public const float Reach = 3.0f;
            public const float HalfAngle = 45f;
            /// <summary>Where the arrow bursts, out along the aim from the nocked arrow.</summary>
            public const float BurstAhead = 0.35f;
            /// <summary>Sunder's rule: each body slides out until it stands PushPast beyond the
            /// cone's reach, at least PushMin - a near body goes further.</summary>
            public const float PushPast = 0.8f;
            public const float PushMin = 1.0f;
            /// <summary>The group round the point of contact (the nearest body struck) is slowed:
            /// everything struck, and anything within SlowRadius of that body.</summary>
            public const float SlowRadius = 1.5f;
            public const float SlowSeconds = 3f;
            public const float SlowMultiplier = 0.5f;
            /// <summary>The burst's picture: fronts running out through the cone, then fading.</summary>
            public const float WaveSeconds = 0.22f;
            public const float WaveFadeSeconds = 0.18f;
            public static readonly UnityEngine.Color Core = new(1f, 0.97f, 0.88f, 1f);
            public static readonly UnityEngine.Color Dust = new(0.72f, 0.64f, 0.52f, 1f);
        }

        /// <summary>HARPOON, the bow's pull (Combat.BowHarpoon; the user's calls, 2026-10-17 -
        /// the numbers are mine). Two arrows off the Twin nock: the LINE arrow carries
        /// <see cref="LineShare"/> of the art, the other the rest.</summary>
        public static class Harpoon
        {
            public const float LineShare = 0.5f;
            /// <summary>Others within this of the struck enemy are reeled with it, at most Extra.</summary>
            public const float GrabRadius = 1.5f;
            public const int Extra = 2;
            /// <summary>Where the struck enemy stops in front of the archer - out of their face,
            /// so the next shots land near full strength.</summary>
            public const float StopAt = 2.2f;
            public const float DragSpeed = 9f;
            /// <summary>The reel lets go after this, wherever the bodies are.</summary>
            public const float MaxSeconds = 1.0f;
            public static readonly UnityEngine.Color LineColor = new(0.30f, 0.24f, 0.17f, 1f);
        }

        public static class Tether
        {
            /// <summary>How far a target may be to be tethered, and how far the disc goes with
            /// none, world units.</summary>
            public const float Reach = 5.5f;

            /// <summary>Disc speed out and on the hook back, and home again, units a second.</summary>
            public const float Speed = 16f;
            public const float ReturnSpeed = 20f;

            /// <summary>How far PAST the target the curve carries the disc before it hooks back,
            /// and how far the curve bows out beside the target.</summary>
            public const float PastBy = 0.9f;
            public const float Bow = 1.0f;

            /// <summary>How far behind the target (from the player) the disc holds it.</summary>
            public const float HoldBehind = 0.35f;

            /// <summary>The drag: speed, where it stops (from the player's centre - in front, at
            /// melee reach), and a backstop.</summary>
            public const float DragSpeed = 13f;
            public const float DragStopAt = 1.0f;
            public const float MaxDragSeconds = 0.8f;

            /// <summary>Radius the flying disc tags other enemies in, and the share of the art's
            /// damage a tag deals (the swing's falloff in order after the first).</summary>
            public const float TagRadius = 0.35f;
            public const float TagShare = 0.35f;
        }

        /// <summary>Falling Star's spinning leap (AttackStep.SpinLeap, PlayerController.LeapStrike).
        /// The leap's length is the step's LeapSeconds; the fall is as long as the slam takes to
        /// draw its strike, so the blade plants as the feet touch.</summary>
        public static class FallingStar
        {
            /// <summary>How high the drawing has risen when the takeoff's turn is done - the
            /// spin happens close to the ground, where it can be seen.</summary>
            public const float SpinHeight = 1.3f;

            /// <summary>Then up off the top of the screen in this long.</summary>
            public const float LaunchSeconds = 0.16f;

            /// <summary>The flight's height, world units - clears the top of the camera.</summary>
            public const float PeakHeight = 9f;

            /// <summary>How far the leap CARRIES the body along the aim over the flight, world
            /// units - less, to land on a locked target in front. Walking steers on top.</summary>
            public const float LeapDistance = 5f;
        }

        public static class Sunder
        {
            /// <summary>How far past the circle's rim a body lands, world units.</summary>
            public const float PushPast = 0.8f;

            /// <summary>The least any body is moved - one already at the rim still goes.</summary>
            public const float PushMin = 1.0f;

            // ---- the blade in the ground (Art/Gear/GroundPierce, Combat/GroundCracks) ----

            /// <summary>The ground line the planted blade is cut at, world units under the feet.</summary>
            public const float PierceBelowFeet = 0.05f;

            /// <summary>Seconds after the slam ends that the cut is kept - the follow-through
            /// hold and the carry lifting the blade back out of the floor.</summary>
            public const float PierceLingerSeconds = 0.6f;

            /// <summary>Seconds the cracks stay at full strength, then fade over this long.</summary>
            public const float CrackHoldSeconds = 1.5f, CrackFadeSeconds = 1.2f;
        }

        /// <summary>
        /// The Grappling Hook art (Light, built 2026-10-14 from the user's brief): a hooked chain
        /// thrown along the aim. The first thing it meets decides the move - an ordinary enemy is
        /// reeled in to the player; an elite, a boss, a wall or a pillar pulls the PLAYER there
        /// instead. A miss is spent. No immunity on the way (the user's calls).
        /// </summary>
        public static class Grapple
        {
            /// <summary>How far the hook flies before it gives up, world units.</summary>
            public const float Reach = 7f;

            /// <summary>The hook's speed out, units per second.</summary>
            public const float HookSpeed = 26f;

            /// <summary>The hook's speed home after a miss.</summary>
            public const float RetractSpeed = 34f;

            /// <summary>A caught enemy is reeled in at this speed...</summary>
            public const float ReelSpeed = 15f;

            /// <summary>...and set down this far from the player, inside a sword's reach
            /// (Player.BaseRange 1.9) so the next swing lands.</summary>
            public const float ReelStopAt = 1.0f;

            /// <summary>The player is hauled at this speed...</summary>
            public const float HaulSpeed = 15f;

            /// <summary>...and stops this far short of an elite or a boss, in reach of it...</summary>
            public const float HaulStopShortBody = 0.95f;

            /// <summary>...or this far short of a wall or a pillar.</summary>
            public const float HaulStopShortWall = 0.45f;

            /// <summary>Radius of the hook's catch, world units.</summary>
            public const float HookRadius = 0.2f;

            /// <summary>Backstop: a reel or a haul never runs longer than this.</summary>
            public const float MaxMoveSeconds = 0.8f;
        }

        /// <summary>The lock and the soft assist (PlayerTargeting).</summary>
        public static class Targeting
        {
            /// <summary>
            /// World units of ASSIST reach beyond the pending swing's own range - a swing turns to an enemy
            /// a step short of reach, so the turn reads as anticipation rather than arriving late.
            /// </summary>
            public const float AcquireMargin = 0.85f;

            /// <summary>Fallback assist reach when it is not bounded by the swing's (PlayerTargeting).</summary>
            public const float AcquireRange = 14f;

            // ---- the LOCK (the user's call, 2026-11-12: lock-on replaces auto-target) ----

            /// <summary>A held lock drops this far past where it can be made (the weapon's reach plus
            /// AcquireMargin - auto-target's ranges, per weapon, the user's call 2026-11-12). Above zero, or a
            /// target sitting exactly on the edge flickers in and out.</summary>
            public const float DropMargin = 0.9f;

            /// <summary>A lock reaches this much past the assist (the user's call, 2026-11-12: about half a dash
            /// length, 1.8 today) - so a target can be held a step before a swing would reach it.</summary>
            public const float LockExtra = Defense.DashSpeed * Defense.DashSeconds * 0.5f;

            /// <summary>A tap or the cursor picks the enemy within this many world units of the point.</summary>
            public const float LockPickRadius = 1.4f;

            /// <summary>Making a lock with no point (R3, or Tab with no cursor): the enemy nearest the aim or
            /// the facing within this many degrees either side, else the nearest in range.</summary>
            public const float LockConeDegrees = 60f;

            /// <summary>A flick of the right stick moves the lock to the next enemy that way, within this many
            /// degrees of the flick, measured from the held target.</summary>
            public const float FlickConeDegrees = 60f;

            /// <summary>The right stick counts as flicked when it passes this from below <see cref="FlickRearm"/>.</summary>
            public const float FlickThreshold = 0.8f;
            public const float FlickRearm = 0.3f;

            /// <summary>SOFT ASSIST, with no lock: a swing turns to the enemy in reach within this many degrees
            /// of the aim or the facing - nothing held between swings.</summary>
            public const float AssistConeDegrees = 45f;

            /// <summary>The target rim on the assist's pick, as a share of a lock's (TargetHighlight).</summary>
            public const float AssistRimAlpha = 0.45f;

            /// <summary>A touch on the stick's side counts as a tap (a lock) when it lifts within this many
            /// seconds and travelled less than <see cref="StickTapShare"/> of the screen's short side.</summary>
            public const float StickTapSeconds = 0.3f;

            /// <summary>The stick tap's travel allowance as a share of the screen's short side (2026-11-16): it was a
            /// flat 24 pixels, about 1.5 mm on a phone, and a fingertip's wobble on an enemy over the stick's side
            /// went past it - the tap was read as a step and never locked. 5% is about 4 mm on a phone.</summary>
            public const float StickTapShare = 0.05f;

            /// <summary>The allowance never falls under this many pixels (a small window on a desktop).</summary>
            public const float StickTapMinPixels = 24f;

            public static float StickTapPixels =>
                UnityEngine.Mathf.Max(StickTapMinPixels, StickTapShare * UnityEngine.Mathf.Min(UnityEngine.Screen.width, UnityEngine.Screen.height));
        }

        /// <summary>
        /// The rim drawn round the locked target (Player.TargetHighlight) - what the ground rings
        /// used to answer, moved onto the one enemy the answer is about.
        ///
        ///     SOLID              a swing lands on it
        ///     DASHED             not yet in reach (a sword closing in), or a disc THROWS at it
        ///     bow / disc throw   brighter the more the shot deals at that distance
        /// </summary>
        public static class Highlight
        {
            /// <summary>The rim's thickness in WORLD units: one body art pixel at the arena's
            /// visual scale, the weight of the character's own outline.</summary>
            public const float Thickness = 1f / 37.5f * Player.ArenaVisualScale;

            public static readonly UnityEngine.Color Tint = new(1f, 0.92f, 0.62f, 1f);

            /// <summary>Alpha in reach (or a ranged shot at full value).</summary>
            public const float Bright = 1f;

            /// <summary>Alpha while closing in, and the floor of a ranged shot's curve.</summary>
            public const float Dim = 0.55f;

            /// <summary>Aiming an art by hand (PlayerController.AimingArt), the rim says a press
            /// lands only on a target within this cone of the aim (cos of ~35 degrees) - the art
            /// goes along the stick, not at the lock.</summary>
            public const float AimConeDot = 0.82f;

            /// <summary>How quickly the alpha follows a change (per second, exponential).</summary>
            public const float Ease = 14f;

            /// <summary>A LOCK's rim (the user's call, 2026-11-12: it must read stronger than the assist's): this
            /// many times <see cref="Thickness"/>, and never dimmer than <see cref="LockMinAlpha"/>.</summary>
            public const float LockThickness = 2f;
            public const float LockMinAlpha = 0.85f;

            /// <summary>A pick out of lock range (the user's call, 2026-11-13: mock A): the enemy's rim flashes twice,
            /// dashed, in this warm tint, over this many seconds.</summary>
            public const float RefuseSeconds = 0.9f;
            public static readonly UnityEngine.Color RefuseTint = new(1f, 0.54f, 0.42f, 1f);

            /// <summary>The lock range ring with it (mock E, until the first lock or HudPrefs.LockRangeRing): seconds
            /// shown and peak alpha.</summary>
            public const float RingSeconds = 1.4f;
            public const float RingAlpha = 0.9f;
            /// <summary>The ring's thickness and dot length, in body pixels.</summary>
            public const float RingTexels = 2f, RingDash = 5f;
        }

        /// <summary>
        /// The smear behind a GREATSWORD's blade on every swing (Combat.SwingSmear): the area the
        /// blade swept over the last few hundredths of a second, filled flat at body density.
        /// Basics smear the outer blade only; finishers smear most of it, for longer, warmer.
        /// </summary>
        public static class Smear
        {
            /// <summary>World texels per unit. 37.5 is on the pixel-perfect ladder, so every
            /// smear texel is a whole number of screen pixels.</summary>
            public const float Ppu = 37.5f;

            /// <summary>Seconds of blade path a basic's smear covers.</summary>
            public const float BasicWindow = 0.045f;
            public const float FinisherWindow = 0.07f;

            /// <summary>The span of the blade that smears, as fractions of its height above the
            /// grip. A basic's is the outer half - a crescent, not a fan.</summary>
            public const float BasicFrom = 0.55f, BasicTo = 0.97f;
            public const float FinisherFrom = 0.22f, FinisherTo = 1f;

            /// <summary>How far toward the tip the OLDEST part of the smear narrows, as a fraction
            /// of the smeared span - the tail thins out like a comet's.</summary>
            public const float Taper = 0.7f;

            /// <summary>Fraction of the window drawn in the bright tone; the rest is the tail.</summary>
            public const float LeadFraction = 0.4f;

            public static readonly UnityEngine.Color BasicLead = new(0.96f, 0.98f, 1f, 0.85f);
            public static readonly UnityEngine.Color BasicTail = new(0.80f, 0.86f, 0.96f, 0.45f);
            public static readonly UnityEngine.Color FinisherLead = new(1f, 0.98f, 0.90f, 0.95f);
            public static readonly UnityEngine.Color FinisherTail = new(1f, 0.82f, 0.42f, 0.60f);

            // ---- THE ARC: a basic's swing as a crescent (the user's picks 2026-11-21, real-footage mock
            // https://claude.ai/artifact/2BfQHHC3z6CHNrjANMinSy): from where the swing began to the blade, on the texel
            // grid, translucent WHITE (not the warm ramp), brightest at the blade and fading back; it fades out
            // ArcFadeSeconds after the swing. A weapon art draws no smear: its element's picture (ElementArtFx) is its own.

            /// <summary>The arc's outer radius from the grip, as a share of the blade (2x reach in the mock), and its inner.</summary>
            public const float ArcOuter = 1.24f, ArcInner = 0.68f;
            /// <summary>How far back round the swing the arc reaches at most, degrees.</summary>
            public const float ArcSpanDegrees = 160f;
            public const float ArcFadeSeconds = 0.22f;
            /// <summary>The blade counts as swinging above this turn rate; slower (a wind-up's drift, a follow-through) the arc fades.</summary>
            public const float ArcMovingDegPerSec = 400f;
            /// <summary>Share of a basic's window the arc waits for a reversal (the wind-up turning into the cut) before drawing anyway.</summary>
            public const float ArcWindUpShare = 0.45f;
            /// <summary>THE HELD FINISH: a weapon art's swing holds its last frame this long (drawing only;
            /// Dimraeth holds ~8 frames, the user's pick 2026-11-21) - let go the moment the figure moves
            /// more than HeldFinishSlack world units or another swing starts.</summary>
            public const float HeldFinishSeconds = 0.27f, HeldFinishSlack = 0.06f;
            /// <summary>The arc's tones and their opacity, from the blade's edge back: white to a pale blue-white.</summary>
            public static readonly UnityEngine.Color32[] ArcTones =
            {
                new(255, 255, 255, 230), new(244, 248, 255, 179), new(230, 238, 250, 128), new(214, 226, 242, 87), new(198, 212, 234, 51),
            };
        }

        /// <summary>
        /// Fire's pictures (the user's picks off the mix-and-match sheet, 2026-10-25,
        /// https://claude.ai/artifact/UtCoNRW9EcAE8Kj9ju9tXP): a burning body sheds EMBER MOTES
        /// with small flames on its head (Combat.BurnEmbers), each burn tick BLINKS it orange
        /// (Health's flash), heat SCORCHES the ground under the player (Player.HeatGround), full
        /// heat burns the SIGIL EMBLEM into it, and Ignite's swings smear in FLAME (Combat.SwingSmear) - on discs and arrows a
        /// flame TAIL (Combat.FlameTrail).
        /// </summary>
        public static class FireFx
        {
            /// <summary>The fire ramp, hottest first: white, yellow, orange, red, dark red, ember.</summary>
            public static readonly UnityEngine.Color32[] Ramp =
            {
                new(255, 244, 214, 255), new(255, 214, 90, 255), new(255, 138, 31, 255),
                new(216, 64, 26, 255), new(138, 29, 16, 255), new(58, 12, 8, 255),
            };

            /// <summary>Embers rising off a burning body at once. Denser and quicker than a Cindered
            /// elite's nine slow motes (Enemies.BoostedMotes), and cooling as they climb.</summary>
            public const int BurnEmbers = 14;
            public const float EmberLife = 1.1f;
            /// <summary>Texels a second an ember climbs (each one 0.7-1.3x this).</summary>
            public const float EmberRise = 13f;
            /// <summary>The head's flames: how tall, and how far below the body's highest texel a
            /// column may top out and still count as the head.</summary>
            public const int HeadFlameTexels = 3;
            public const int HeadRows = 3;

            /// <summary>A fire TICK's blink: the hit flash in this colour, starting at this strength
            /// (an ordinary hit starts at 1, white). Health's flash fades 5 a second, so ~0.12 s.</summary>
            public const float TickBlink = 0.6f;
            public static readonly UnityEngine.Color TickBlinkColour = new(1f, 0.55f, 0.15f, 1f);

            /// <summary>The scorched ring under the player: its half-width in ground texels at one
            /// stack and per stack after, its depth as a share of the width, and how fast it eases
            /// toward the size the heat wants.</summary>
            public const float RingBase = 5f, RingPerStack = 2.5f, RingSquash = 0.42f, RingEase = 10f;
            /// <summary>Embers off the ring's BACK half, behind the body, rising to the knee.</summary>
            public const int GroundEmbersPerStack = 3;
            public const float GroundEmberRise = 7f, GroundEmberLife = 1.1f;

            /// <summary>The sigil emblem at full heat (Combat.SigilEmblem - the selector's four rings):
            /// its half-width as a share of the full ring's (past it - the body stands in the
            /// middle, so the side rings must clear it), flattened onto the floor, each ring this
            /// many texels thick, pulsing at this rate, burning in over this long.</summary>
            public const float SigilFill = 1.6f, SigilSquash = 0.5f, SigilPulse = 3f, SigilInSeconds = 0.25f;
            public const int SigilWeight = 2;

            /// <summary>Ignite's flame smear: at least this long a window and this much of the blade,
            /// so a basic's sliver of a smear is big enough to read as fire.</summary>
            public const float SmearWindow = 0.09f, SmearFrom = 0.3f;

            /// <summary>Ignite's flame tail on the discs and the bow (Combat.FlameTrail): seconds of
            /// path a disc's tail covers (in the hand and thrown), its width as a share of the disc's
            /// half-size; an arrow's, and its half-width in texels; and the canvas's half-size in
            /// world units, which a tail must fit inside.</summary>
            public const float TrailDiscWindow = 0.12f, TrailDiscWidth = 0.6f;
            public const float TrailArrowWindow = 0.07f, TrailArrowRadius = 1.5f;
            public const float TrailHalfExtent = 2.4f;
        }

        /// <summary>
        /// The elemental releases' pictures (the user's picks off the mock sheet, 2026-10-25,
        /// https://claude.ai/artifact/QK1ze9roG2X5tfBFwVADHo): Erupt's sigil blast and its pools,
        /// Ignite's flame outline, Soak's ripple, Surge's undertow, Burst's sigil rings, the
        /// Quake's fault sigil, Gust's slipstream and Squall's dust devils. Texel-drawn on the
        /// floor's grid (37.5) unless a note says otherwise. Ground rings are drawn ROUND, at the
        /// release's real radius, so the edge drawn is the edge that hits.
        /// </summary>
        /// <summary>
        /// A weapon art's ELEMENT on the weapon (Combat.ElementArtFx; PICTURES.md, "Element finisher
        /// pictures" - the user's picks per class, 2026-11-03). Strength follows the element meter at
        /// the press: <see cref="MeterFloor"/> + (1 - floor) x fill. Every count below is at full
        /// strength. Speeds are world units a second; gravity units a second squared.
        /// </summary>
        public static class ElementArtFx
        {
            public const float MeterFloor = 0.35f;
            /// <summary>Seconds after the strike the pictures may still run (everything is out by then).</summary>
            public const float Lifetime = 3f;
            /// <summary>The strike's window on a held weapon, either side of the bar's end.</summary>
            public const float StrikeBefore = 0.06f, StrikeAfter = 0.12f;
            /// <summary>How long after the bar's end the strike is waited for - a greatsword's cut, a disc or
            /// arrow leaving the hand (they come a beat after the bar ends) - before it is taken as now.</summary>
            public const float CutWait = 0.6f;
            /// <summary>The peeled ribbon's samples along the cut, one every this many mock px of the tip's path.</summary>
            public const float PeelSpacing = 8f;
            /// <summary>The strike's window on a thrown disc / a loosed arrow, from the release.</summary>
            public const float ThrownDiscWindow = 0.6f, ThrownArrowWindow = 0.3f;
            /// <summary>The canvases, off the texel grid (2026-11-22): the weapon's two at the finest density
            /// (about a screen pixel a texel at 1080), the floor's at half that; sizes in texels.</summary>
            public const float CanvasPpu = 150f, GroundPpu = 75f;
            public const int WeaponCanvas = 512, GroundCanvas = 384;
            /// <summary>The mock's marks were sized in screen pixels at 1080 on the arena camera: this many to a world unit.</summary>
            public const float MockPxPerUnit = 112f;   // measured: a greatsword's grip-to-tip, 130 px at 1080
            public const float Gravity = 5.6f;

            // FORGE FLAME (greatsword): tongues climb the blade with the bar; the cut catches - tongues stand
            // where the tip passed, every FlameSpacing (mock px) on two lanes, and burn out in FlameMin..Max s;
            // embers lift off the cut. The blade's tongues die down over BlazeOutSeconds after the strike.
            public static readonly float[] FlameLanes = { 0.72f, 1f };
            public const float FlameSpacing = 14f, FlameMin = 0.32f, FlameMax = 0.44f, BlazeOutSeconds = 0.24f;
            public const float FlameEmbers = 14f, FlameEmberMin = 0.44f, FlameEmberMax = 0.72f;
            /// <summary>The embers' rise, in mock px a second.</summary>
            public const float FlameEmberRiseMin = 45f, FlameEmberRiseMax = 95f;
            static UnityEngine.Color32 C(byte r, byte g, byte b) => new(r, g, b, 255);
            public static readonly UnityEngine.Color32 FlameBody = C(255, 120, 30), FlameHeart = C(255, 205, 95), FlameRoot = C(255, 250, 225),
                FlameGlow = C(255, 150, 50), SparkFlash = C(255, 220, 140);
            /// <summary>A spark cooling: white, gold, orange, red.</summary>
            public static readonly UnityEngine.Color32[] SparkRamp = { C(255, 250, 225), C(255, 205, 110), C(255, 130, 40), C(200, 50, 20) };
            /// <summary>How much of its flight a spark's streak shows behind it.</summary>
            public const float SparkStreakSeconds = 0.032f;
            public static readonly UnityEngine.Color32 RibbonFront = C(175, 225, 255), RibbonBack = C(70, 130, 200), PeelColour = C(150, 208, 255),
                DropColour = C(185, 228, 255), DropGlint = C(240, 250, 255), SplashColour = C(200, 235, 255),
                SheenLight = C(220, 245, 255), SheenDeep = C(110, 180, 240),
                DustColour = C(170, 150, 120), Shadow = C(0, 0, 0), StreakColour = C(230, 240, 250);

            // FORGE SPARKS (discs, bow): off the edge while the bar fills, a spray on the strike, embers on the floor.
            public const float SparkRate = 16f, SparkBurst = 16f;
            public const float SparkSpeedMin = 0.33f, SparkSpeedMax = 0.8f;
            public const float SprayMin = 1.05f, SprayMax = 2.4f;
            public const float EmberSeconds = 1.4f;
            // MOLTEN EDGE: the edge heats with the bar; the strike sheds drifting embers.
            public const float MoltenCoolDelay = 0.3f, MoltenCoolSeconds = 0.8f;
            public const float DriftEmbers = 14f, DriftSeconds = 0.8f, DriftRise = 0.25f;
            // RIBBON: a helix round the weapon; peeled off along the strike into drops.
            public const float RibbonTurns = 2.2f, RibbonSamples = 26f;
            /// <summary>Round a disc or arrow in flight it fades over this; drops it sheds a second at full strength.</summary>
            public const float RibbonFlightSeconds = 0.8f, RibbonFlightDrops = 17f;
            public const float RibbonHangMin = 0.14f, RibbonHangMax = 0.26f;
            // WATER FILM: a sheen with the bar; thrown off as drops.
            public const float FilmDrops = 14f, DropSpeedMin = 0.95f, DropSpeedMax = 2f;
            public const float WetSeconds = 1.6f;
            // A PERFECT lands them in one even line along the cut: its start past the weapon, the gap.
            public const float FilmLineStart = 0.2f, FilmLineStep = 0.07f;
            // ORBITING GRIT: pebbles lift off the floor, hang by the weapon, follow the strike, drop.
            public const float GritPebbles = 8f, GritLiftSeconds = 0.3f, GritSpeedMin = 1f, GritSpeedMax = 1.8f;
            public const float PebbleSeconds = 1.3f;
            /// <summary>A greatsword's stones ride the cut this long before they fly on (leaving at its start threw them up the backswing).</summary>
            public const float GritRide = 0.08f;
            // STONE CRUST: set on the arrow with the draw; crumbles off after the loose.
            public const float CrustStones = 9f, CrustCrumbleDelay = 0.25f, CrustCrumbleSeconds = 0.6f;
            // GATHERING STREAKS: drawn in while the bar fills; left along the strike's path.
            public const float StreakRate = 50f, StreakSeconds = 0.32f;
            public const float TrailSeconds = 0.28f;
        }

        /// <summary>
        /// THE UNPARRYABLE MARK (Combat.UnparryableMark; the user's picks 2026-11-25): a violet line LinePx wide
        /// just inside the shot's own silhouette, and violet cracks (CrackPx) and specks (SpeckPx) across it, re-formed
        /// every frame from a cycle of Frames - all in screen pixels, the shot's art upsampled to about Ppu a world
        /// unit. A texel more opaque than SolidAlpha is part of the shot's silhouette.
        /// </summary>
        public static class UnparryableMark
        {
            public static readonly UnityEngine.Color32 Violet = new(167, 123, 255, 255);
            public const int Frames = 12;
            public const float Ppu = 150f, LinePx = 1.6f, CrackPx = 1.5f, SpeckPx = 1.1f;
            public const byte SolidAlpha = 128;
        }

        public static class ReleaseFx
        {
            static UnityEngine.Color32 C(byte r, byte g, byte b) => new(r, g, b, 255);

            /// <summary>Ramps, brightest first (the fire one is FireFx.Ramp).</summary>
            public static readonly UnityEngine.Color32[] Water =
                { C(242, 253, 255), C(168, 236, 255), C(86, 198, 242), C(44, 134, 204), C(27, 79, 146), C(15, 42, 82) };
            public static readonly UnityEngine.Color32[] Stone =
                { C(239, 224, 184), C(201, 164, 110), C(148, 108, 67), C(99, 69, 41), C(60, 41, 24), C(31, 21, 12) };
            /// <summary>Earth's light - its element colour - in the cracks.</summary>
            public static readonly UnityEngine.Color32[] Moss =
                { C(233, 255, 208), C(184, 231, 127), C(140, 199, 92), C(94, 154, 60), C(54, 99, 42), C(28, 58, 24) };
            public static readonly UnityEngine.Color32[] Air =
                { C(255, 255, 255), C(232, 236, 255), C(196, 203, 232), C(154, 162, 200), C(108, 115, 154), C(62, 68, 102) };
            /// <summary>Gust's own yellow - the tell the player plans round.</summary>
            public static readonly UnityEngine.Color32[] Gust =
                { C(255, 251, 230), C(255, 240, 160), C(255, 216, 74), C(224, 168, 30), C(154, 106, 16), C(74, 50, 8) };
            /// <summary>Wet floor, laid over the ground at <see cref="WetAlpha"/>; a crack's groove.</summary>
            public static readonly UnityEngine.Color32 Wet = C(15, 26, 44), Groove = C(11, 9, 12);
            public const float WetAlpha = 0.4f;

            /// <summary>ERUPT: the sigil flares white for FlareSeconds, then burns down and is gone by
            /// BurntFadeFrom + BurntFadeSeconds; a ring of fire FrontTexels thick runs out to the
            /// spread over FrontSeconds, flames up to FrontFlame texels on it, and each pool lights
            /// as it passes.</summary>
            public const float EruptFlareSeconds = 0.12f, EruptFrontSeconds = 0.3f;
            public const float EruptBurntFadeFrom = 1.2f, EruptBurntFadeSeconds = 0.8f;
            public const int EruptFrontTexels = 3, EruptFrontFlame = 6;

            /// <summary>A burning pool (Combat.FirePool): its edge, how many flames per texel of
            /// radius and how tall, redrawn this often, lit over PoolInSeconds.</summary>
            public const float PoolEdgeTexels = 1.6f, PoolFlamesPerTexel = 0.35f, PoolFps = 12f, PoolInSeconds = 0.12f;
            public const int PoolFlameMin = 3, PoolFlameMax = 7;

            /// <summary>IGNITE: the figure outlined in flame for OutlineSeconds - solid for
            /// OutlineSolidSeconds, then breaking up - with flames off the head up to
            /// OutlineHeadFlame texels (the body's own texels) on every column within OutlineHeadRows
            /// of the top.</summary>
            public const float OutlineSeconds = 0.9f, OutlineSolidSeconds = 0.35f;
            public const int OutlineHeadFlame = 9, OutlineHeadRows = 5;

            /// <summary>SOAK: one ring running out to the radius over RippleSeconds, the floor wet
            /// behind it, drying from RippleDryFrom over RippleDrySeconds; each body splashes as
            /// the ring passes it.</summary>
            public const float RippleSeconds = 0.3f, RippleFrontTexels = 2.5f;
            public const float RippleDryFrom = 1.2f, RippleDrySeconds = 1.2f, SplashSeconds = 0.45f;

            /// <summary>SOAK BY WEAPON CLASS (2026-11-05, the user's picks; the ripple stays for no class).
            /// WELLSPRING, the greatsword: SpringChannels channels of water crack out to the radius over
            /// SpringSeconds and spout up to SpringSpoutTexels where they end, a fountain at the hilt.</summary>
            public const int SpringChannels = 8, SpringSpoutTexels = 10, SpringFountainTexels = 7;
            public const float SpringSeconds = 0.3f, SpringSpoutSeconds = 0.3f, SpringFountainSeconds = 0.55f;

            /// <summary>WHIRLPOOL, discs: two arms of water spiral out to the radius over WhirlSeconds,
            /// turning WhirlTurns times, a disc's glint at each head; the wake fades over WhirlFadeSeconds.</summary>
            public const float WhirlSeconds = 0.4f, WhirlTurns = 1.2f, WhirlFadeSeconds = 0.3f;

            /// <summary>TIDE VOLLEY, the bow: VolleyArrows arrows fly out to the radius over VolleySeconds,
            /// each trailing VolleyTrailTexels of water, and burst at the edge.</summary>
            public const int VolleyArrows = 8, VolleyTrailTexels = 18;
            public const float VolleySeconds = 0.25f;

            /// <summary>SURGE: two ribbons round the body for the whole window - their half-width,
            /// their heights as shares of the body's, radians a second at no attack speed bonus
            /// (faster by the surge's own), and texels in each ribbon.</summary>
            public const float UndertowRadius = 0.6f, UndertowLow = 0.28f, UndertowHigh = 0.52f;
            public const float UndertowSpin = 5f, UndertowInSeconds = 0.2f;
            public const int UndertowTexels = 34;

            /// <summary>THE UNDERTOW REDRAWN (2026-11-05): a swing throws a splash UndertowSplashTexels out off the
            /// ribbons over UndertowSplashSeconds; moving faster than UndertowWakeMinStep units a second
            /// leaves a ripple at the feet every UndertowWakeEvery seconds.</summary>
            public const int UndertowSplashTexels = 9;
            public const float UndertowSplashSeconds = 0.3f, UndertowWakeMinStep = 0.8f, UndertowWakeEvery = 0.12f;

            /// <summary>BURST: the sigil (this share of the radius) flashes white, then its four
            /// rings spread from its compass points to the radius.</summary>
            public const float BurstSigilShare = 0.47f, BurstFlashSeconds = 0.15f;
            public const float BurstRingsFrom = 0.2f, BurstRingsSeconds = 0.4f, BurstFadeSeconds = 0.25f;

            /// <summary>FOUR SPRINGS (2026-11-05, the user's pick): before its rings spread, a pillar of
            /// water rises at each of the sigil's compass points to SpringsPillarTexels and falls back,
            /// over BurstRingsFrom.</summary>
            public const int SpringsPillarTexels = 26, SpringsPillarHalfWidth = 4;

            /// <summary>QUAKE: the sigil cracked into the floor (this share of the radius), cracks
            /// run out over GrowSeconds, each shock's light runs down them over PulseSeconds;
            /// gone FadeAfter the last shock, over FadeSeconds. An aftershock further than
            /// ReuseDistance from the last fault opens its own.</summary>
            public const float QuakeSigilShare = 0.4f, QuakeGrowSeconds = 0.28f, QuakePulseSeconds = 0.35f;
            public const float QuakeFadeAfter = 1.6f, QuakeFadeSeconds = 0.8f, QuakeReuseDistance = 0.3f;
            public const int QuakeCracks = 9;

            /// <summary>GUST: streaks off the body a second at full walking speed and standing,
            /// each living StreakLife and StreakMin..Max texels long; a puff ring at the feet as it
            /// starts.</summary>
            public const float GustStreaksMoving = 34f, GustStreaksStill = 5f, GustStreakLife = 0.3f;
            public const int GustStreakMin = 3, GustStreakMax = 9;
            public const float GustPuffSeconds = 0.3f, GustPuffTexels = 18f;

            /// <summary>SQUALL: each vortex a standing dust devil this tall (units) and wide at the
            /// top, turning this fast, with grit drawn in across the pull's radius.</summary>
            public const float DevilHeight = 0.95f, DevilTopWidth = 0.62f, DevilSpin = 9f, DevilInSeconds = 0.25f;
            public const int DevilGrit = 10;
        }

        /// <summary>
        /// The light running up the weapon while a finisher is banked (Combat.FinisherGlint) - the
        /// gold ring's old job, moved onto the thing that will deliver the finisher.
        /// </summary>
        public static class Glint
        {
            /// <summary>Seconds between glints. The first runs the moment the finisher banks.</summary>
            public const float Period = 1.1f;

            /// <summary>Seconds one glint takes to travel the blade.</summary>
            public const float Sweep = 0.24f;

            public const int Frames = 8;

            /// <summary>Where on the weapon the glint starts, as a fraction of its height - clear
            /// of the grip the hands close on.</summary>
            public const float From = 0.2f;

            public static readonly UnityEngine.Color Tint = new(1f, 1f, 1f, 0.9f);
        }

        /// <summary>
        /// The Secret Fire (Art.Gear.SecretFire): the one beat every kindled mark - the Aether set
        /// and its greatsword - glows and fades on, in the wearer's element. Unscaled seconds.
        /// </summary>
        public static class SecretFire
        {
            /// <summary>One glow and fade, start to start.</summary>
            public const float PeriodSeconds = 2.6f;

            /// <summary>Fractions of the period: rising to lit, holding lit, fading to black. What is
            /// left is held dark - long enough to read as the marks going OUT, short enough that they
            /// never read as switched off.</summary>
            public const float Rise = 0.30f, Hold = 0.10f, Fade = 0.45f;

            /// <summary>The overlay's alpha is the brightness to this power - see SecretFire.Alpha.</summary>
            public const float Gamma = 2.2f;

            /// <summary>An element change: the marks go out over the first half and come back in the
            /// new colour over the second.</summary>
            public const float SwapSeconds = 0.5f;
        }

        /// <summary>
        /// The MAGNUM OPUS: the reactive weapons' weapon art (Art.Gear.MagnumOpusGlow for the light,
        /// Combat.CrescentBeam for the shot, Combat.Disintegration for a body it kills). Seconds are
        /// measured from the moment the gather begins, in SCALED time - a screen opening mid-art
        /// pauses it with everything else.
        /// </summary>
        public static class MagnumOpus
        {
            /// <summary>The whole gather, press to strike - the step's ChargeSeconds, which the
            /// timing bar and the lead-in checks read. Long enough for the light to make its trip.</summary>
            public const float GatherSeconds = 1.2f;

            /// <summary>The armour's and weapon's marks go out over this, from wherever the beat had them.</summary>
            public const float DrainSeconds = 0.30f;

            /// <summary>The relic swells to full over this, starting with the drain.</summary>
            public const float SwellSeconds = 0.45f;

            /// <summary>When the relic lets go: the flash leaves it and runs out through the armour.</summary>
            public const float FlashAt = 0.50f;

            /// <summary>How fast the flash runs from the relic through the armour to the weapon,
            /// in world units a second. The figure is ~1.4 tall, so head to foot takes ~0.3s.</summary>
            public const float FlashSpeed = 4.5f;

            /// <summary>When the flash reaches the WEAPON: its last stop, after it has run through all
            /// the armour. Fixed rather than measured - the blade is held beside the hip, so by
            /// distance it lit together with the chest and the trip read as one flash.</summary>
            public const float WeaponLitAt = 0.84f;

            /// <summary>One piece's flash as the light passes through it: up, then back out.</summary>
            public const float FlashUpSeconds = 0.06f, FlashDownSeconds = 0.20f;

            /// <summary>The relic's own glow drains after it lets go.</summary>
            public const float RelicFadeSeconds = 0.30f;

            /// <summary>
            /// How far the arms may tilt toward the aim during the art (the rig's own limit is 45):
            /// the slash has to sweep THROUGH the crescent's line, and an aim straight up or down is
            /// 90 away from level. Short of 90 so the blade never lies flat along the arm.
            /// </summary>
            public const float AimRangeDegrees = 80f;

            /// <summary>The crescent's size as it leaves the blade and at the end of its range,
            /// times its drawn size - it GROWS as it travels (the user's call, 2026-10-07). Its hit
            /// strip grows with it.</summary>
            public const float BeamGrowFrom = 0.65f, BeamGrowTo = 1.6f;

            /// <summary>
            /// The SLASH's share of the art's damage (the user's call, 2026-10-07: the swing shares
            /// the damage, but only where it lands). A body the slash strikes takes this much from
            /// the blade and the rest from the crescent when it passes; a body the slash never
            /// touched takes the crescent's whole hit. So a whiffed swing costs nothing, and no body
            /// takes more than one art's worth.
            /// </summary>
            public const float SlashShare = 0.35f;

            /// <summary>The weapon's glow drains with the shot, over this.</summary>
            public const float WeaponDrainSeconds = 0.35f;

            /// <summary>Everything blends back onto the Secret Fire's own beat over this, after the drain.</summary>
            public const float RecoverSeconds = 0.6f;

            /// <summary>The crescent's flight, in world units a second, and how far it goes before it
            /// is spent (scaled by the Range stat and the ledger's range, like a reach).</summary>
            public const float BeamSpeed = 17f, BeamRange = 8f;

            /// <summary>The crescent's span ACROSS its flight - the width of the line it clears, tip
            /// to tip - and the depth of the strip it strikes each frame, in world units. Widened
            /// from 2.3 with the brush-stroke picture (the user's reference, 2026-10-07).</summary>
            public const float BeamSpan = 3.0f, BeamDepth = 0.6f;

            /// <summary>The brush stroke: how much of a circle the arc covers, tip to tip, and how
            /// thick the stroke is at its fullest, in world units.</summary>
            public const float BeamArcDegrees = 165f, BeamThickness = 0.55f;

            /// <summary>The crescent's pixel density: the body's own, so it sits on the character's grid.</summary>
            public const float BeamPpu = 37.5f;

            /// <summary>The crescent fades out over the last share of its range rather than vanishing.</summary>
            public const float BeamFadeFraction = 0.25f;

            /// <summary>A body coming apart: how long its texels take to drift off, the spread
            /// across the body the beam crosses it in, and how far they drift.</summary>
            public const float DisintegrateSeconds = 0.95f, DisintegrateSweepSeconds = 0.22f,
                               DisintegrateDrift = 0.9f;
        }

        /// <summary>
        /// PRIMA MATERIA: the Aether Longbow's weapon art (the Liquid Stone's). The bow thrown like a
        /// boomerang at the target; a hit stops the world into bullet time while the character
        /// throws the stone up; the caught bow looses two rapid shots at every enemy round the one
        /// it struck. Seconds are SCALED (game) time - inside bullet time they last longer in real
        /// time by 1/BulletTimeScale.
        /// </summary>
        public static class PrimaMateria
        {
            /// <summary>The bow out (to the target) and back (to the hand), world units a second.</summary>
            public const float ThrowSpeed = 24f, ReturnSpeed = 22f;

            /// <summary>How far the flight bows sideways, as a share of its length, and how fast it spins.</summary>
            public const float CurveFraction = 0.32f, SpinDegreesPerSecond = 2600f;

            /// <summary>The thrown bow is drawn as a CIRCLE OF LIGHT (the user's call): a ring this
            /// share of the bow's length across, the bow faint inside it, and a short trail of fading
            /// rings - light only, no dust.</summary>
            public const float RingDiameterShare = 0.95f, BowInRingAlpha = 0.12f,
                               TrailEvery = 0.02f, TrailLife = 0.09f, TrailAlpha = 0.4f;

            /// <summary>How close the spinning bow passes to a body to strike it.</summary>
            public const float HitRadius = 0.5f;

            /// <summary>What time runs at once the bow strikes, until the volley is spent.</summary>
            public const float BulletTimeScale = 0.3f;

            /// <summary>Shots per enemy, the seconds between shots, and the cap on enemies in the volley.</summary>
            public const int ShotsPerEnemy = 2, MaxTargets = 6;
            public const float ShotSpacing = 0.06f;

            /// <summary>The volley takes every enemy this close to the one the bow struck.</summary>
            public const float AoeRadius = 3.2f;

            /// <summary>
            /// Shares of the art's damage (its step's whole Heavy): the boomerang's hit, and each
            /// shot. The struck enemy takes the boomerang and two shots - exactly one Heavy
            /// (0.25 + 2 x 0.375); every other enemy in the volley takes two shots - three quarters
            /// of one - less a swing's falloff per enemy before it, nearest the struck one first.
            /// </summary>
            public const float BoomerangShare = 0.25f, ShotShare = 0.375f;

            /// <summary>The stone thrown up: how high over the ground it hangs (EYE LEVEL on the
            /// arena-scaled figure - the shots go through it), where along the line from the wearer
            /// to the struck enemy (halfway, the user's call), and how long the rise and the fall
            /// back onto the hip take.</summary>
            public const float RelicApex = 1.15f, RelicBetween = 0.5f, RelicRiseSeconds = 0.22f, RelicFallSeconds = 0.18f;

            /// <summary>The last shot knocks the stone back to the wearer: how long it flies home,
            /// and how fast it turns as it goes.</summary>
            public const float RelicKnockSeconds = 0.2f, RelicKnockDegreesPerSecond = 1400f;

            /// <summary>The bow leaves the hand AS A BOW and only then spins up into its circle of
            /// light, over this (the user's call).</summary>
            public const float SpinUpSeconds = 0.07f;

            /// <summary>How much bigger the stone is drawn at the top of its throw than on the hip -
            /// a belt-sized stone overhead read as a speck. Grows as it rises, shrinks as it falls.</summary>
            public const float RelicAirScale = 2.5f;

            /// <summary>After the last shot leaves, before the stone comes down and time runs again.</summary>
            public const float SettleSeconds = 0.18f;
        }

        /// <summary>
        /// THE HIVE'S DRAW AND LOOSE (Combat.HiveLoose): every shot is one of the bow's own arrows,
        /// peeled off a limb to the string hand, loosed, and flown home to the limb's tip. A picture
        /// only. Scaled seconds.
        /// </summary>
        public static class HiveLoose
        {
            /// <summary>The share of the draw the peel takes - the rig's reach beat (Draw's
            /// ReachEnd), so the arrow reaches the string hand as the pull begins.</summary>
            public const float PeelEnd = 0.3f;

            /// <summary>How far the peeled arrow lifts off its limb on the way to the hand (units).</summary>
            public const float PeelArc = 0.12f;

            /// <summary>The lane's slide, as shares of the draw: from, to.</summary>
            public const float SlideFrom = 0.05f, SlideTo = 0.4f;

            /// <summary>The way home: speed, the bounds on how long it takes, and how high it arcs
            /// as a share of the distance.</summary>
            public const float ReturnSpeed = 9f, ReturnMinSeconds = 0.25f, ReturnMaxSeconds = 0.7f, ReturnArc = 0.25f;

            /// <summary>A nocked arrow never told of its release goes home this long after the draw.</summary>
            public const float ReleaseGraceSeconds = 0.3f;
        }

        /// <summary>
        /// SWARM: The Hive's weapon art (the Hive Remote's). The bow is drawn as for a shot; on the
        /// release every arrow it is made of leaves as one swarm (Combat.HiveSwarm), balls round the
        /// locked target and darts in at it and at the enemies near it, then flies home and is the
        /// bow again. Scaled seconds. The player moves freely while it is out, but cannot attack -
        /// the bow is only its grip.
        /// </summary>
        /// <summary>
        /// THE FOUR BIRDS, the Phoenix's weapon art (the user's calls, 2026-10-17: a FORMATION of all
        /// the bows, a flanking volley, Heavy) - PlayerController.FormationStrike, Combat.BowFormation.
        /// The target takes exactly one Heavy when every arrow lands: Crow + Swan + Peacock shares,
        /// then the Phoenix's share x the Mark the peacock's arrow just painted (Tuning.Mark).
        /// Each bird's way of flying and every number here are mine, unconfirmed.
        /// </summary>
        public static class Formation
        {
            /// <summary>The three birds' shares of the step on the target, and the Phoenix's -
            /// 0.15 x 3 + 0.367 x 1.5 (the mark) = 1.0.</summary>
            public const float CrowShare = 0.15f, SwanShare = 0.15f, PeacockShare = 0.15f, PhoenixShare = 0.367f;

            /// <summary>The swan's arrow SPLITS on the target into this many, at the nearest others
            /// within the radius, each this share.</summary>
            public const int SplitCount = 3;
            public const float SplitRadius = 2.6f, SplitShare = 0.1f;

            /// <summary>The peacock's arrow bursts into eyes, MARKING every enemy this near the target.</summary>
            public const float MarkRadius = 1.8f;

            /// <summary>How far past the target the crow's arrow carries, piercing.</summary>
            public const float CrowOvershoot = 2f;

            /// <summary>The Phoenix's own shot leaves this long after the three, so it lands last -
            /// onto the peacock's mark.</summary>
            public const float PhoenixDelay = 0.14f;

            /// <summary>Where the spectral bows stand, in the aim's frame (forward, across) from the
            /// player, plus a lift up the screen: a V with the Phoenix at its point.</summary>
            public static readonly UnityEngine.Vector2 CrowAt = new(0.15f, 1.2f), SwanAt = new(0.15f, -1.2f), PeacockAt = new(-1.15f, 0f);
            public const float PeacockLift = 0.1f, BowLift = 0.45f;

            /// <summary>The bows fade in over the first part of the draw, and out after the volley.</summary>
            public const float FadeIn = 0.2f, FadeOut = 0.4f, Alpha = 0.9f;

            /// <summary>How far each spectral bow's arrow is drawn back at full draw, units.</summary>
            public const float Pull = 0.22f;
        }

        public static class Swarm
        {
            /// <summary>How fast an arrow flies (out, darting, home) and how hard it turns, units/s and units/s^2.</summary>
            public const float Speed = 13f, DiveSpeed = 19f, ReturnSpeed = 17f, Accel = 120f;

            /// <summary>The arrows leave the bow over this, grip first, so the bow comes apart
            /// rather than vanishing.</summary>
            public const float LaunchSeconds = 0.14f;

            /// <summary>The ball: how far from the target's middle the arrows circle (each its own
            /// radius in this range), how fast (radians/s), and how high over the target's feet
            /// its middle sits.</summary>
            public const float OrbitRadiusMin = 0.32f, OrbitRadiusMax = 0.8f,
                               OrbitSpeedMin = 6f, OrbitSpeedMax = 10f, BodyLift = 0.3f;

            /// <summary>Seconds between strikes once the ball has formed - one arrow darts in each time.</summary>
            public const float StrikeEvery = 0.11f;

            /// <summary>
            /// Shares of the art's damage (its step's whole Medium). The TARGET takes TargetHits
            /// strikes of TargetShare - exactly one Medium (10 x 0.1). Every enemy within NearRadius
            /// of it (up to MaxNear, nearest first) takes NearHits strikes of NearShare, less a
            /// swing's falloff per enemy before it. Strikes alternate between the target and the
            /// enemies near it while both are owed.
            /// </summary>
            public const int TargetHits = 10, NearHits = 3, MaxNear = 5;
            public const float TargetShare = 0.1f, NearShare = 0.12f, NearRadius = 2.6f;

            /// <summary>An arrow darting in strikes when it comes this close to its mark.</summary>
            public const float HitRadius = 0.2f;

            /// <summary>How much of its speed an arrow keeps through its mark, and how close to its
            /// place on the bow a homing arrow stops steering and flies straight in.</summary>
            public const float DiveCarry = 0.45f, SettleDistance = 0.6f;

            /// <summary>With nothing locked, the swarm goes this far down the facing and takes
            /// the nearest enemy within NearRadius of there; finding none it circles a moment
            /// (EmptySeconds) and comes home.</summary>
            public const float ReachNoTarget = 4f, EmptySeconds = 0.6f;

            /// <summary>The swarm comes home after this whatever is still owed (a target that is
            /// immune, say) - and is forced home after the second.</summary>
            public const float MaxSeconds = 4f, ForceHomeSeconds = 3f;
        }

        /// <summary>
        /// KING AND QUEEN: the Aether Dual Discs' weapon art (the Geode Stone's). After the Magnum Opus's
        /// gather, both discs are thrown in a PINCER - mirrored arcs that meet on the target - and
        /// carry on round their circles, crossing back, while the wielder jumps and catches them
        /// at the top; then hurls both straight down onto the target. Scaled seconds.
        /// </summary>
        public static class KingAndQueen
        {
            /// <summary>How far each arc bows out from the line to the target, as a share of its
            /// length - the pincer's width.</summary>
            public const float Bulge = 0.32f;

            /// <summary>Where the pincer closes with nothing locked: this far down the facing.</summary>
            public const float ReachNoTarget = 4f;

            /// <summary>Seconds for the discs to reach the target, and to come round the rest of
            /// their circles to the wielder's hands.</summary>
            public const float OutSeconds = 0.3f, ReturnSeconds = 0.42f;

            /// <summary>How close a disc passes to a body on the way out to strike it.</summary>
            public const float HitRadius = 0.5f;

            /// <summary>The jump: how high the figure goes (drawing only - the body stays on the
            /// ground, as a leap's does), how long it hangs at the top after the catch, and how fast
            /// the hurled discs reach the target.</summary>
            public const float JumpHeight = 1.3f, HangSeconds = 0.1f, HurlSeconds = 0.12f;
            /// <summary>The hurl's two-handed swing (AttackMotion.DiscPincerHurl) - the discs leave
            /// as its arms come over the top.</summary>
            public const float HurlSwingSeconds = 0.4f;
            /// <summary>Caught, the pair is held OVERHEAD between the raised hands: this far above
            /// the jump's height (the figure's origin is at its hips).</summary>
            public const float CatchAbove = 1.0f;
            /// <summary>The wave of energy off the impact (Combat.EnergyWave): how long its front takes
            /// to reach the blast's edge (the blast lands on each body as it arrives), and how long it
            /// then takes to fade.</summary>
            public const float WaveSeconds = 0.28f, WaveFadeSeconds = 0.18f;

            /// <summary>The jump is a SHADOW STEP (the user's call): the after-image left on the
            /// ground, and how long it takes to fade.</summary>
            public static readonly UnityEngine.Color ShadowColor = new(0.10f, 0.06f, 0.16f, 0.85f);
            public const float ShadowSeconds = 0.45f;

            /// <summary>When in the gather the Geode Stone's rind falls off its crystals - as the
            /// stone swells. The lions' bodies fall when the flash reaches the pair
            /// (Tuning.MagnumOpus.WeaponLitAt).</summary>
            public const float RelicShedAt = 0.3f;

            /// <summary>After the impact: how long the discs, their light out and their cracks showing
            /// again, take to spring back to the landed wielder's hands.</summary>
            public const float RecallSeconds = 0.22f;

            /// <summary>The hurl's blast: radius at the target, and what its edge deals against its
            /// centre.</summary>
            public const float BlastRadius = 1.8f, BlastEdge = 0.5f;

            /// <summary>
            /// Shares of the art's damage (its step's whole Heavy): each disc's pincer hit, and the
            /// hurl's blast at its centre. The target takes both pincer hits and the blast - exactly
            /// one Heavy (2 x 0.2 + 0.6).
            /// </summary>
            public const float PincerShare = 0.2f, BlastShare = 0.6f;

            /// <summary>How fast a flying disc turns.</summary>
            public const float SpinDegreesPerSecond = 1500f;
        }

        /// <summary>Framing. See also GameBootstrap's FloorMargin note about the pan room outside the walls.</summary>
        /// <summary>
        /// Sound (Audio/). Every sound is normalised where it is made, so its loudness is set
        /// HERE and nowhere else. Placeholders are synthesised (Audio.Synth); a recording in
        /// Resources/GameSound replaces one.
        /// </summary>
        public static class Audio
        {
            public const float DefaultMaster = 0.8f;
            /// <summary>Voices for one-shots; with all busy the oldest is cut.</summary>
            public const int Voices = 24;

            /// <summary>World units either side of the camera that pan fully to one ear, and how far
            /// "fully" is - never all the way, or a sound at the edge leaves one ear empty.</summary>
            public const float PanWidth = 8f, PanAmount = 0.55f;

            /// <summary>Past FalloffFrom units from the camera a sound fades over FalloffOver, down to
            /// FalloffFloor - off screen is quieter, never silent (a tell out of sight still warns).</summary>
            public const float FalloffFrom = 7f, FalloffOver = 10f, FalloffFloor = 0.35f;

            /// <summary>A swing at least this long (seconds) whooshes heavy.</summary>
            public const float HeavySwingSeconds = 0.6f;

            public static float Loudness(Convergence.Audio.Sound s) => s switch
            {
                Convergence.Audio.Sound.StepStone => 0.16f,
                Convergence.Audio.Sound.StepSand => 0.20f,
                Convergence.Audio.Sound.StepWater => 0.26f,
                Convergence.Audio.Sound.StepAsh => 0.20f,
                Convergence.Audio.Sound.StepMetal => 0.18f,
                Convergence.Audio.Sound.HitBasic => 0.42f,
                Convergence.Audio.Sound.HitLight => 0.55f,
                Convergence.Audio.Sound.HitMedium => 0.65f,
                Convergence.Audio.Sound.HitHeavy => 0.80f,
                Convergence.Audio.Sound.Crit => 0.30f,
                Convergence.Audio.Sound.PlayerHurt => 0.60f,
                Convergence.Audio.Sound.EnemyDeath => 0.45f,
                Convergence.Audio.Sound.PlayerDeath => 0.80f,
                Convergence.Audio.Sound.Perfect => 0.55f,
                Convergence.Audio.Sound.Good => 0.35f,
                Convergence.Audio.Sound.Miss => 0.30f,
                Convergence.Audio.Sound.Distant => 0.22f,
                Convergence.Audio.Sound.DistantForest => 0.2f,
                Convergence.Audio.Sound.DistantSky => 0.2f,
                Convergence.Audio.Sound.DistantSalt => 0.18f,
                Convergence.Audio.Sound.DistantCaves => 0.2f,
                Convergence.Audio.Sound.DistantPeaks => 0.2f,
                Convergence.Audio.Sound.Alert => 0.34f,
                Convergence.Audio.Sound.Arrive => 0.42f,
                Convergence.Audio.Sound.ArriveNigredo => 0.5f,
                Convergence.Audio.Sound.Swing => 0.22f,
                Convergence.Audio.Sound.SwingHeavy => 0.32f,
                Convergence.Audio.Sound.ReleaseFire or Convergence.Audio.Sound.ReleaseWater
                    or Convergence.Audio.Sound.ReleaseEarth or Convergence.Audio.Sound.ReleaseAir => 0.70f,
                // Tells sit a little under the hits: heard, never louder than the fight itself.
                Convergence.Audio.Sound.Growl => 0.38f,
                Convergence.Audio.Sound.Snarl => 0.36f,
                Convergence.Audio.Sound.Charge => 0.24f,
                Convergence.Audio.Sound.Zap => 0.30f,
                Convergence.Audio.Sound.Lob => 0.40f,
                Convergence.Audio.Sound.Explosion => 0.70f,
                Convergence.Audio.Sound.Hissing => 0.28f,
                Convergence.Audio.Sound.Crackle => 0.30f,
                Convergence.Audio.Sound.Grind => 0.40f,
                Convergence.Audio.Sound.Slam => 0.70f,
                Convergence.Audio.Sound.Roar => 0.50f,
                Convergence.Audio.Sound.Bubbling => 0.34f,
                Convergence.Audio.Sound.Pop => 0.40f,
                Convergence.Audio.Sound.FuseTick => 0.22f,
                Convergence.Audio.Sound.Flame => 0.45f,
                Convergence.Audio.Sound.Swipe => 0.26f,
                Convergence.Audio.Sound.FloorClear => 0.55f,
                Convergence.Audio.Sound.DoorOpen => 0.45f,
                Convergence.Audio.Sound.Sing => 0.50f,
                Convergence.Audio.Sound.Toll => 0.45f,
                Convergence.Audio.Sound.Erupt => 0.50f,
                Convergence.Audio.Sound.Blink => 0.25f,
                Convergence.Audio.Sound.Enrage => 0.60f,
                Convergence.Audio.Sound.Vulnerable => 0.50f,
                Convergence.Audio.Sound.Seal => 0.40f,
                Convergence.Audio.Sound.BossDeath => 0.85f,
                Convergence.Audio.Sound.Rattle => 0.30f,
                Convergence.Audio.Sound.GazeLook => 0.65f,
                Convergence.Audio.Sound.Petrify => 0.60f,
                Convergence.Audio.Sound.Push or Convergence.Audio.Sound.Pull => 0.55f,
                Convergence.Audio.Sound.Chip => 0.35f,
                Convergence.Audio.Sound.Rubble => 0.60f,
                Convergence.Audio.Sound.Clash => 0.55f,
                Convergence.Audio.Sound.Hiss => 0.55f,
                Convergence.Audio.Sound.Spit => 0.35f,
                // The 2026-11-13 pass. Feedback sits under the fight; menus are quiet ticks.
                Convergence.Audio.Sound.Dodge => 0.30f,
                Convergence.Audio.Sound.Ward => 0.40f,
                Convergence.Audio.Sound.Bulwark => 0.50f,
                Convergence.Audio.Sound.ParryReady => 0.32f,
                Convergence.Audio.Sound.Blocked => 0.45f,
                Convergence.Audio.Sound.Empower => 0.40f,
                Convergence.Audio.Sound.LockOn or Convergence.Audio.Sound.LockOff => 0.20f,
                Convergence.Audio.Sound.MeterFull => 0.30f,
                Convergence.Audio.Sound.LevelUp => 0.50f,
                Convergence.Audio.Sound.Afflict => 0.26f,
                Convergence.Audio.Sound.Pickup => 0.40f,
                Convergence.Audio.Sound.BoxPickup => 0.50f,
                Convergence.Audio.Sound.RiftOpen => 0.50f,
                Convergence.Audio.Sound.RiftClose => 0.50f,
                Convergence.Audio.Sound.Spikes => 0.32f,
                Convergence.Audio.Sound.Gust => 0.40f,
                Convergence.Audio.Sound.Fall => 0.35f,
                Convergence.Audio.Sound.Thud => 0.45f,
                Convergence.Audio.Sound.PlatePress => 0.35f,
                Convergence.Audio.Sound.PuzzleSolved => 0.45f,
                Convergence.Audio.Sound.PuzzleFailed => 0.40f,
                Convergence.Audio.Sound.DealTaken => 0.45f,
                Convergence.Audio.Sound.Equip => 0.30f,
                Convergence.Audio.Sound.Shutter => 0.40f,
                Convergence.Audio.Sound.Anvil => 0.35f,
                Convergence.Audio.Sound.Crate => 0.35f,
                Convergence.Audio.Sound.Place => 0.32f,
                Convergence.Audio.Sound.Transmute => 0.40f,
                Convergence.Audio.Sound.UiMove => 0.10f,
                Convergence.Audio.Sound.UiConfirm => 0.18f,
                Convergence.Audio.Sound.UiBack => 0.16f,
                Convergence.Audio.Sound.ColossusStomp => 0.85f,
                Convergence.Audio.Sound.ColossusKneel => 0.60f,
                Convergence.Audio.Sound.ColossusHum => 0.30f,
                Convergence.Audio.Sound.ColossusClench => 0.75f,
                Convergence.Audio.Sound.AlkahestSlam => 0.80f,
                Convergence.Audio.Sound.AlkahestFlourish => 0.45f,
                Convergence.Audio.Sound.AlkahestSplinter => 0.40f,
                Convergence.Audio.Sound.AlkahestGulp => 0.50f,
                Convergence.Audio.Sound.ManticoreEye => 0.35f,
                _ => 0.5f,
            };

            /// <summary>The least time between two plays of one sound - a volley landing on five
            /// bodies in one frame is one hit, and a crowd's deaths don't stack into a roar.</summary>
            public static float Spacing(Convergence.Audio.Sound s) => s switch
            {
                Convergence.Audio.Sound.HitBasic or Convergence.Audio.Sound.HitLight
                    or Convergence.Audio.Sound.HitMedium or Convergence.Audio.Sound.HitHeavy => 0.04f,
                Convergence.Audio.Sound.Crit => 0.06f,
                Convergence.Audio.Sound.EnemyDeath => 0.07f,
                Convergence.Audio.Sound.PlayerHurt => 0.12f,
                // A pack winding up together is one growl, not six.
                Convergence.Audio.Sound.Growl or Convergence.Audio.Sound.Snarl => 0.25f,
                Convergence.Audio.Sound.Charge or Convergence.Audio.Sound.Crackle => 0.2f,
                Convergence.Audio.Sound.Swipe or Convergence.Audio.Sound.Zap => 0.06f,
                Convergence.Audio.Sound.Explosion => 0.12f,
                Convergence.Audio.Sound.Swing or Convergence.Audio.Sound.SwingHeavy => 0.05f,
                // The enraged answer tolls a slice and its opposite on one beat - two notes, a chord.
                Convergence.Audio.Sound.Toll or Convergence.Audio.Sound.Erupt => 0f,
                Convergence.Audio.Sound.Rubble => 0.15f,
                Convergence.Audio.Sound.Chip => 0.05f,
                Convergence.Audio.Sound.Clash => 0.05f,
                // A status spread over a pack lands as one; spikes bite once a tick, not per body.
                Convergence.Audio.Sound.Afflict => 0.15f,
                Convergence.Audio.Sound.Spikes => 0.25f,
                Convergence.Audio.Sound.Blocked => 0.08f,
                Convergence.Audio.Sound.Fall or Convergence.Audio.Sound.Thud => 0.12f,
                Convergence.Audio.Sound.UiMove => 0.04f,
                _ => 0.03f,
            };

            /// <summary>Random pitch either side of 1 - the same clip twice in a row is what makes
            /// a game sound mechanical.</summary>
            public static float PitchJitter(Convergence.Audio.Sound s) => s switch
            {
                Convergence.Audio.Sound.Perfect or Convergence.Audio.Sound.Good
                    or Convergence.Audio.Sound.PlayerDeath or Convergence.Audio.Sound.FloorClear
                    or Convergence.Audio.Sound.FuseTick or Convergence.Audio.Sound.Sing
                    or Convergence.Audio.Sound.Toll or Convergence.Audio.Sound.Enrage
                    or Convergence.Audio.Sound.BossDeath => 0f,   // the Wreathe's notes are a TUNE
                // Signals, not textures: a menu tick or a level's chord should sound the same every time.
                Convergence.Audio.Sound.LockOn or Convergence.Audio.Sound.LockOff or Convergence.Audio.Sound.MeterFull
                    or Convergence.Audio.Sound.LevelUp or Convergence.Audio.Sound.PuzzleSolved
                    or Convergence.Audio.Sound.PuzzleFailed or Convergence.Audio.Sound.UiMove
                    or Convergence.Audio.Sound.UiConfirm or Convergence.Audio.Sound.UiBack => 0f,
                Convergence.Audio.Sound.Distant => 0.15f,
                _ => 0.07f,
            };

            /// <summary>Each room tone's level (before the player's Ambience dial).</summary>
            public static float BedLoudness(Convergence.Audio.Bed b) => b switch
            {
                Convergence.Audio.Bed.Hub => 0.20f,
                Convergence.Audio.Bed.Crypt => 0.30f,
                Convergence.Audio.Bed.Deep => 0.32f,
                Convergence.Audio.Bed.Abyss => 0.34f,
                Convergence.Audio.Bed.Throne => 0.36f,
                Convergence.Audio.Bed.Forest => 0.32f,
                Convergence.Audio.Bed.Sky => 0.30f,
                Convergence.Audio.Bed.Salt => 0.26f,
                Convergence.Audio.Bed.Caves => 0.25f,
                Convergence.Audio.Bed.Peaks => 0.30f,
                _ => 0f,
            };
            public const float BossPulseLoudness = 0.30f;
            /// <summary>Arriving on a floor, the room tone rises in from silence over this long.</summary>
            public const float ArrivalSwellSeconds = 2.4f;
            /// <summary>The Nigredo's roar at full strength (scaled down with it).</summary>
            public const float NigredoLoudness = 0.32f;
            /// <summary>Seconds a bed takes to fade in (and the old one out) when the place changes.</summary>
            public const float BedFadeSeconds = 2.5f;

            /// <summary>The far-off drips, stones and chains: the first a few seconds into a floor,
            /// then one every Min..Max seconds.</summary>
            public const float DistantFirstSeconds = 5f, DistantMinSeconds = 9f, DistantMaxSeconds = 22f;

            /// <summary>Footfalls only once the walk has this much of its weight - the shuffle of
            /// a stop or a turn on the spot is silent.</summary>
            public const float FootstepGaitWeight = 0.45f;
        }

        /// <summary>
        /// The room's darkness and its lights (Art/Lighting). The darkness is an overlay under the
        /// readout band, so telegraphs, flashes and the strike bar are never darkened.
        /// </summary>
        public static class Lighting
        {
            /// <summary>How often the darkness is recomputed (it is cheap, but not free on WebGL).</summary>
            public const float UpdatesPerSecond = 20f;
            /// <summary>Steps in a light's falloff (dithered between) - a pool with rings, not a gradient.</summary>
            public const int Bands = 5;
            /// <summary>Share of a light's radius at full strength before it starts to fall off.</summary>
            public const float CoreFraction = 0.3f;
            /// <summary>The light's own colour laid over a fully lit texel - a warm cast, not a wash.</summary>
            public const float LitTintAlpha = 0f;
            /// <summary>Dither between the bands. Off: the checkerboard lands on bodies as well as
            /// the floor, and a character under it reads as see-through (the user's report).</summary>
            public const bool Dither = false;

            /// <summary>Darkness where no light reaches, by Classic depth (the four ambience bands).
            /// A boss floor is a little darker. Windows let the day in (<see cref="WindowFloorDarkness"/>).</summary>
            public static float DarknessFor(int depth, bool boss)
                => (depth <= 25 ? 0.40f : depth <= 50 ? 0.48f : depth <= 75 ? 0.55f : 0.60f) + (boss ? 0.05f : 0f);
            public const float WindowFloorDarkness = 0.7f;

            /// <summary>
            /// POOLS OF LIGHT (the user's pick, round dress1, 2026-12-19): the room a good step darker
            /// than it was, so the lights it holds read as pools - Hades' rooms are dark between
            /// them. Added to the depth's darkness before a place's own multiply (the sky and the
            /// salt stay open), and capped. The mock's numbers.
            /// </summary>
            public const float PoolDarker = 0.22f, PoolDarkMax = 0.82f;

            /// <summary>
            /// A SOFT light's falloff (Glow.Soft - scenery pools only: braziers, candles, pillar fire,
            /// sconces, the player's light) is cut in this many steps instead of <see cref="Bands"/>,
            /// so its pool has no hard ring at each step (the mock's finding). Never dithered. A
            /// light that MEANS something (a fire pit's heat, the spire, a Rift, a release) keeps
            /// the hard steps.
            /// </summary>
            public const int SoftBands = 12;

            /// <summary>
            /// THE PLAYER'S LIGHT (the user's pick, round dress1 - reversing the 2026-10-22 call that
            /// the player carries none): a small soft pool round the character in the arena, so
            /// they are never lost in the darker room. Not in the hub.
            /// </summary>
            public const float PlayerRadius = 2.4f, PlayerIntensity = 0.6f;
            public static readonly UnityEngine.Color PlayerColor = new(1f, 0.95f, 0.86f);
            public static readonly UnityEngine.Color ShadeColor = new(0.02f, 0.03f, 0.07f);

            public const float FirePitReach = 1.8f, FireEmberIntensity = 0.35f;
            public static readonly UnityEngine.Color FireColor = new(1f, 0.55f, 0.22f);

            public const float SpireRadius = 2.8f;
            public const float RiftRadius = 3.6f, RiftIntensity = 0.85f;
            public static readonly UnityEngine.Color RiftColor = new(0.75f, 0.85f, 1f);

            public const float ReleaseRadius = 4.5f, ReleaseSeconds = 0.7f;

            /// <summary>A window's patch lights out to this multiple of its own size.</summary>
            public const float WindowRadiusFromPatch = 1.6f, WindowIntensity = 0.9f;

            /// <summary>Sconces on the north face, mirrored either side of the door at these x.</summary>
            public static readonly float[] SconceXs = { 4.5f, 9.5f };
            public const float SconceDoorClearance = 2.5f, SconceHeightOnFace = 0.45f;
            public const float SconceRadius = 3.2f, SconceIntensity = 0.85f, SconceFlicker = 0.18f, SconceFps = 7f;
            public static readonly UnityEngine.Color SconceColor = new(1f, 0.66f, 0.32f);
        }

        /// <summary>Biomes (Art/Biomes): visual only, chosen in stretches apart from the bosses.</summary>
        public static class Biomes
        {
            /// <summary>Floors of the Tower a run always opens with, then stretches of each place.</summary>
            public const int FirstStretchMin = 3, FirstStretchMax = 5;
            public const int StretchMin = 3, StretchMax = 7;

            /// <summary>The forest is a little darker than the tower at the same depth, its shadow green.</summary>
            public const float ForestDarker = 0.08f;
            public static readonly UnityEngine.Color ForestShade = new(0.015f, 0.045f, 0.035f);

            /// <summary>Gaps in the canopy: pale pools of daylight on the forest floor.</summary>
            public const int ForestShaftsMin = 3, ForestShaftsMax = 6;
            public const float ForestShaftRadiusMin = 1.4f, ForestShaftRadiusMax = 2.6f, ForestShaftIntensity = 0.85f;
            public static readonly UnityEngine.Color ForestShaftColor = new(0.95f, 1f, 0.78f);

            /// <summary>The Sky Ruin is open to the sky: its darkness a share of the tower's at that depth.</summary>
            public const float SkyDarkness = 0.35f;
            public static readonly UnityEngine.Color SkyShade = new(0.06f, 0.08f, 0.16f);

            /// <summary>The Salt Flats glare: a quarter of the tower's darkness, its shadow rose.</summary>
            public const float SaltDarkness = 0.25f;
            public static readonly UnityEngine.Color SaltShade = new(0.16f, 0.09f, 0.14f);

            /// <summary>How many places the run's stretches draw from - the first ones in
            /// BiomeKind. The CAVES and the SNOWY PEAKS (appended 2026-11-01) joined on the user's
            /// sign-off, round places2 (2026-12-19).</summary>
            public const int InRotation = 6;

            /// <summary>The caves: the darkest place, lit by its crystals.</summary>
            public const float CavesDarker = 0.14f;
            public static readonly UnityEngine.Color CavesShade = new(0.01f, 0.02f, 0.04f);

            /// <summary>The peaks: open to a cold sky.</summary>
            public const float PeaksDarkness = 0.4f;
            public static readonly UnityEngine.Color PeaksShade = new(0.08f, 0.11f, 0.22f);

            public const int FireflyCount = 14;
            public const float FireflyRadius = 0.9f, FireflyIntensity = 0.75f;
            public static readonly UnityEngine.Color FireflyColor = new(1f, 0.95f, 0.55f);
        }

        /// <summary>Set dressing (Art.Biomes.Decor): a picture only, per floor.</summary>
        public static class Decor
        {
            /// <summary>
            /// CLUSTERS with a clear middle (the user's pick, round dress1, 2026-12-19; Art.Biomes.Decor.Dress).
            /// Anchors every <see cref="EdgeStep"/> along the north wall's foot (<see cref="NorthIn"/> below
            /// it), down the sides (<see cref="SideIn"/> in from the lip) and along the south lip; a
            /// <see cref="ClusterShare"/> of them take a group of ClusterMin..Max pieces (the first
            /// standing, then <see cref="StandingShare"/> standing), spread ReachMin..Max from the anchor
            /// (x1.3 across, x0.8 deep). Pieces keep StandingGap / FlatGap apart. Nothing in the middle
            /// <see cref="ClearMiddle"/> of each half-extent but at a column's foot, where a
            /// <see cref="ColumnClusterChance"/> of the field's columns (not the edge pillars, which
            /// the side anchors already gather round) gather ColumnClusterMin..Max. A
            /// <see cref="ClusterLightChance"/> of the groups gather round a lit heart.
            /// </summary>
            public const float EdgeStep = 3.4f, NorthIn = 0.7f, SideIn = 0.7f, SouthIn = 0.6f;
            public const float ClusterShare = 0.55f, StandingShare = 0.3f, ReachMin = 0.35f, ReachMax = 1.3f;
            public const int ClusterMin = 3, ClusterMax = 5, ColumnClusterMin = 1, ColumnClusterMax = 3;
            public const float StandingGap = 0.55f, FlatGap = 0.38f, ClearMiddle = 0.42f;
            public const float ColumnClusterChance = 0.35f, ClusterLightChance = 0.35f;
            /// <summary>Kept this far from the transmutation circle's centre.</summary>
            public const float CircleClear = 2.2f;
            public const float CobwebChance = 0.6f, CobwebInset = 0.02f;
            public const float CandleRadius = 1.7f, CandleIntensity = 0.8f;
            /// <summary>The Tower kit's tripod brazier (round dress2): a fire's light, smaller than a pillar's.</summary>
            public const float TripodRadius = 3f, TripodIntensity = 0.9f;   // the mock's pools (round dress1)
            public static readonly UnityEngine.Color CandleColor = new(1f, 0.72f, 0.38f);
            /// <summary>The long pieces (a log, a capital, a nest, a ribcage, the prayer poles) keep this far apart.</summary>
            public const float WideGap = 1.15f;
            /// <summary>The other places' lit hearts (round kits1, the mock's pools): the forest's glowing caps
            /// (teal) and lantern (the candles' warm), the sky ruin's cold beacon, the salt's crystal lamp.</summary>
            public const float CapsRadius = 2.6f, CapsIntensity = 0.8f, LanternRadius = 2.4f, LanternIntensity = 0.8f;
            public const float BeaconRadius = 2.8f, BeaconIntensity = 0.85f, LampRadius = 2.6f, LampIntensity = 0.8f;
            public static readonly UnityEngine.Color CapsColor = new(0.42f, 0.95f, 0.78f);
            public static readonly UnityEngine.Color BeaconColor = new(0.62f, 0.82f, 1f);
            public static readonly UnityEngine.Color LampColor = new(1f, 0.72f, 0.82f);
            /// <summary>The caves' split geode (teal) and the peaks' campfire (round places1).</summary>
            public const float GeodeRadius = 2.8f, GeodeIntensity = 0.85f, CampfireRadius = 2.8f, CampfireIntensity = 0.9f;
            public static readonly UnityEngine.Color GeodeColor = new(0.45f, 0.95f, 0.86f);
            public static readonly UnityEngine.Color CampfireColor = new(1f, 0.66f, 0.32f);
        }

        /// <summary>
        /// FLOOR REGIONS (Hazards.FloorRegions, the user's picks round dress2 2026-12-19): Hades lays
        /// a room in regions, ours was one tile wall to wall. Laid over the floor in the stone
        /// places (not the forest): a round INLAY (at the Large column, else the widest open spot),
        /// a key-pattern BORDER along the foot of the north wall, a slab PATH from the north door.
        /// Pictures only, at the floor's density.
        /// </summary>
        /// <summary>
        /// TALL PIECES AT THE EDGES (Hazards.EdgePieces; the user's pick, round dress1, 2026-12-19):
        /// permanent whole pillars flush against the side lips, a row every <see cref="SideStep"/>
        /// from <see cref="SideFrom"/> above the south lip to <see cref="SideTo"/> below the north
        /// wall, each side rolling <see cref="SideChance"/>; and the north wall's corners
        /// (<see cref="CornerIn"/> from the side) rolling <see cref="CornerChance"/>. Medium
        /// <see cref="MediumShare"/> of the time, else Small. <see cref="Gap"/> clear between any two
        /// columns (a body passes), <see cref="Keep"/> from the spire, the circle and the arrival.
        /// </summary>
        /// <summary>
        /// HAZARDS THAT WAKE WITH THE WAVE (Hazards.Waking; the user's pick, round dress1,
        /// 2026-12-19). A floor with a wave starts calm: its fire and spike pits asleep, its weather
        /// waiting. <see cref="FirstShare"/> of the pits wake once <see cref="FirstAt"/> of the wave's
        /// cost is killed, the rest at <see cref="SecondAt"/>, and the weather with the first. A
        /// woken pit comes up over <see cref="RiseSeconds"/>; a fire flares (<see cref="FlareReach"/>
        /// past its edge, <see cref="FlareSeconds"/>).
        /// </summary>
        public static class Waking
        {
            public const bool Enabled = true;
            public const float FirstAt = 0.2f, SecondAt = 0.5f, FirstShare = 0.5f;
            public const float RiseSeconds = 0.6f, FlareReach = 2.2f, FlareSeconds = 0.8f, WakeVolume = 0.9f;
        }

        public static class EdgePieces
        {
            public const bool Enabled = true;
            public const float SideFrom = 1.4f, SideTo = 1.2f, SideStep = 3.1f, SideChance = 0.6f, Jitter = 0.8f;
            public const float CornerIn = 1.3f, CornerChance = 0.7f, MediumShare = 0.45f;
            public const float Flush = 0.06f, Gap = 1.1f, Keep = 3f;
        }

        public static class Regions
        {
            public const bool Enabled = true;
            /// <summary>The inlay's radius (world units), and the clear ground it wants round it.</summary>
            public const float InlayRadius = 2.5f, InlayClear = 0.15f;
            /// <summary>Chance a room without a Large column still gets an inlay in open floor.</summary>
            public const float InlayOpenChance = 0.6f;
            /// <summary>Keep this far from the spire and the transmutation circle.</summary>
            public const float InlayAvoid = 3.2f;
            /// <summary>The border's offset below the north wall's foot, and its chunk (a whole number of key repeats).</summary>
            public const float BorderInset = 0.2f;
            public const int BorderChunkTexels = 72, BorderTexels = 14;
            /// <summary>The slab path: width, how far it runs south from the door.</summary>
            public const float PathWidth = 1.8f, PathLength = 4f;
        }

        /// <summary>
        /// The NIGREDO (Art.Biomes.Nigredo): the last quarter of a run, laid over whatever biome it
        /// is in - the loop's seams showing near the top, where the work was already finished.
        /// Strength 0 at <see cref="StartShare"/> of the run's final floor, 1 on the final floor.
        /// A picture only.
        /// </summary>
        /// <summary>Background life (Art.Biomes.Wildlife) - a picture only, nothing here touches play.</summary>
        public static class Wildlife
        {
            public const bool Enabled = true;
            /// <summary>Nothing runs out until the floor has been open this long.</summary>
            public const float FirstAfter = 2.5f;
            /// <summary>No runner starts or passes this close to the player; one this close bolts.</summary>
            public const float SpawnClearance = 3f, FleeRadius = 2.2f;

            public const int Rats = 2;
            public const float RatSpeed = 2.6f, RatBolt = 2.4f, RatWallInset = 0.35f;
            public static readonly UnityEngine.Vector2 RatGap = new(5f, 14f), BatGap = new(16f, 34f), LizardGap = new(8f, 18f), FishGap = new(6f, 15f);
            public const float BatSpeed = 4.5f, LizardSpeed = 3.2f;
            public const float FishJumpHeight = 0.45f, FishJumpLength = 0.7f, FishJumpSeconds = 0.55f;

            public const int DustMotes = 18, Leaves = 9, Moths = 6, Birds = 4, Feathers = 4, SaltStreaks = 7, Glints = 8;
            /// <summary>The caves: bats and spores glowing the crystals' teal; the peaks: snow falling and birds.</summary>
            public const int CaveBats = 2, Spores = 14, Snowflakes = 26, PeakBirds = 3;
            public static readonly UnityEngine.Color SporeColor = new(0.55f, 1f, 0.92f, 0.85f);
            /// <summary>A moth only circles a light at least this wide (a fire pit, the spire - not a firefly).</summary>
            public const float MothLampRadius = 1.5f;
            public const float SaltStreakAlpha = 0.4f;
            /// <summary>How high the birds wheel over their shadows, and where the shadow falls (the light is up and left).</summary>
            public const float BirdHeight = 2.4f, BirdShadowAlpha = 0.3f;
            public static readonly UnityEngine.Vector2 BirdShadowOffset = new(0.5f, -0.4f);
        }

        public static class Nigredo
        {
            public const float StartShare = 0.75f;
            /// <summary>The room's darkness climbs to this (from at least Start), drawn toward Shade.
            /// The overlay blends in LINEAR colour, so these read lighter than they sound: 0.80 is
            /// about half the visible brightness gone, 0.93 about seven tenths (the approved mock-up
            /// blended plainly, and looked that dark at 0.72-0.90).</summary>
            public const float DarknessStart = 0.80f, DarknessMax = 0.93f;
            public static readonly UnityEngine.Color Shade = new(0.04f, 0.0f, 0.012f);
            /// <summary>Tears in the north boundary: count, and the largest's width in texels.</summary>
            public const int TearsMin = 1, TearsMax = 5;
            public const float TearLightRadius = 1.6f, TearLightIntensity = 0.55f;
            public static readonly UnityEngine.Color TearLight = new(0.75f, 0.85f, 1f);
            /// <summary>The Stone's red behind the largest tear: radius and strength, weakest to strongest.</summary>
            public const float StoneRadiusMin = 1.4f, StoneRadiusMax = 4.4f, StoneIntensityMin = 0.45f, StoneIntensityMax = 0.95f;
            public static readonly UnityEngine.Color StoneColor = new(0.80f, 0.10f, 0.12f);
            /// <summary>Crystal clusters standing in the room, each a light.</summary>
            public const int CrystalsMin = 1, CrystalsMax = 5;
            public const float CrystalRadius = 1.3f, CrystalIntensity = 0.55f, CrystalPulse = 0.06f, CrystalPulseSeconds = 3.2f;
            public static readonly UnityEngine.Color CrystalColor = new(0.86f, 0.16f, 0.19f);
            /// <summary>Cinders: rising behind the bodies, falling like snow in front. Counts at full strength.</summary>
            public const int BackCinders = 90, FrontFlakes = 32;
            /// <summary>How much of their colour the red lights cast over their pools (Glow.Wash) -
            /// enough to read as red light, short of a haze.</summary>
            public const float StoneWash = 0.22f, CrystalWash = 0.18f, TearWash = 0f;   // the tears clear the dark; a blue wash read as fog
            /// <summary>A creature's own crystals wash it less: its colours carry its tells.</summary>
            public const float CreatureWash = 0.09f;
            /// <summary>A creature carrying the Stone's shards is a light: radius and strength by the
            /// shards' size (1-3) - the pack coming out of the dark as red lights.</summary>
            public static readonly float[] CreatureLightRadius = { 0f, 0.8f, 1.0f, 1.2f };
            public static readonly float[] CreatureLightIntensity = { 0f, 0.4f, 0.48f, 0.56f };
        }

        /// <summary>Marks the fight leaves (Combat.FightMarks): scorch, ichor, cracks, chips - kept
        /// until the floor ends. A picture only.</summary>
        public static class FightMarks
        {
            /// <summary>No texel of marks goes past this - the floor always shows through.</summary>
            public const float MaxAlpha = 0.9f;
            /// <summary>Marks lie on the ground: their height against their width.</summary>
            public const float GroundSquash = 0.7f;
            /// <summary>A scorch against the blast's own radius, and its largest.</summary>
            public const float ScorchScale = 0.8f, ScorchMaxRadius = 2.2f;
            public const float CrackMaxSize = 1.6f;
            /// <summary>A death's pool and a heavy blow's spatter, world units; drops flung from each.</summary>
            public const float PoolRadius = 0.34f, SpatterRadius = 0.12f;
            public const int DeathDrops = 9, SpatterDrops = 5;
            /// <summary>A Watcher's stone chips.</summary>
            public const float ChipCount = 10f, ChipSpread = 0.45f;

            public static readonly UnityEngine.Color SootCore = new(0.06f, 0.05f, 0.05f, 0.86f);
            public static readonly UnityEngine.Color SootMid = new(0.11f, 0.08f, 0.06f, 0.68f);
            public static readonly UnityEngine.Color SootEdge = new(0.15f, 0.11f, 0.08f, 0.45f);
            public static readonly UnityEngine.Color Ash = new(0.50f, 0.47f, 0.43f, 0.55f);
            public static readonly UnityEngine.Color CrackDark = new(0.13f, 0.11f, 0.09f, 0.85f);
            public static readonly UnityEngine.Color CrackLip = new(1f, 0.94f, 0.84f, 0.25f);
            public static readonly UnityEngine.Color Chip = new(0.34f, 0.32f, 0.30f, 1f);
            public static readonly UnityEngine.Color ChipLit = new(0.52f, 0.50f, 0.47f, 1f);
            public static readonly UnityEngine.Color ChipShadow = new(0.08f, 0.07f, 0.06f, 0.6f);

            // Ichor by kind - creatures, none of it red.
            public static readonly UnityEngine.Color IchorBrute = new(0.20f, 0.17f, 0.11f, 0.88f);     // grave tar
            public static readonly UnityEngine.Color IchorStinger = new(0.42f, 0.20f, 0.05f, 0.88f);   // cinder
            public static readonly UnityEngine.Color IchorEye = new(0.22f, 0.24f, 0.36f, 0.88f);       // storm slate
            public static readonly UnityEngine.Color IchorHound = new(0.14f, 0.16f, 0.19f, 0.88f);     // grey-black
            public static readonly UnityEngine.Color IchorLion = new(0.22f, 0.40f, 0.10f, 0.88f);      // green
            public static readonly UnityEngine.Color IchorBell = new(0.12f, 0.26f, 0.30f, 0.88f);      // brine
            public static readonly UnityEngine.Color IchorSalamander = new(0.50f, 0.27f, 0.04f, 0.88f); // amber
            public static readonly UnityEngine.Color IchorMaelstrom = new(0.10f, 0.30f, 0.32f, 0.70f);  // drowned water, thinner
        }

        /// <summary>
        /// Enemies UNAWARE until they notice the player (EnemyController's Idle partial) - the floor's
        /// first wave only. A gameplay dial as well as atmosphere: an unaware body can be struck first.
        /// </summary>
        public static class Idle
        {
            public const bool Enabled = true;
            /// <summary>Notices the player within this with a clear line, or within NoticeClose at all.</summary>
            public const float NoticeRadius = 5.5f, NoticeClose = 2.2f;
            /// <summary>Longest a body stays unaware - a floor never stalls on a pack that never looked up.</summary>
            public const float MaxSecondsMin = 4f, MaxSecondsMax = 7f;
            /// <summary>A packmate this near wakes too, a beat later.</summary>
            public const float SpreadRadius = 4f, SpreadDelayMin = 0.15f, SpreadDelayMax = 0.4f;
            /// <summary>The wake-up beat in which it still does nothing - the "!" is read before the rush.</summary>
            public const float StartleSeconds = 0.3f, MarkSeconds = 0.9f;
            /// <summary>The idle wander: a share of its walking speed, within this of where it stood.</summary>
            public const float WanderSpeed = 0.3f, WanderRadius = 1.6f, PauseMin = 0.8f, PauseMax = 2.4f;
        }

        public static class Camera
        {
            /// <summary>
            /// Half the visible height in world units - the orthographic size.
            ///
            /// 4.8 (the user's pick, round dress1, 2026-12-19). The scene (Arena.unity's
            /// GameBootstrap.CameraSize) had held 4.8 all along and overrides this default, and the
            /// snap had no rung that lands 4.8 at 1080p, so it fell back to the raw size: the game
            /// already showed 4.8 at the commonest heights while this constant said 3.6. The two
            /// now agree, and the snap has a rung for the arena figures' density (112.5 a unit,
            /// PixelPerfectZoom.SizeFor), on which 4.8 is exact at 1080p and 4K.
            /// </summary>
            public const float Size = 4.8f;

            /// <summary>How tightly the camera holds the player. Higher is more locked; it eases as 1 - e^(-Follow*dt).</summary>
            public const float Follow = 12f;

            /// <summary>
            /// How much closer the ARENA is framed on a phone (GameBootstrap.ArenaViewSize): the
            /// view's half-height divided by this. 1.2 takes the character from ~11.7% of the
            /// screen's short side to ~14% - measured against a clear pixel game at ~17%, and held
            /// short of it because this game's crowd needs the room an idle battler's five heroes
            /// do not.
            /// </summary>
            public const float PhoneZoom = 1.2f;
        }

        /// <summary>The room. Walls sit at these half-extents; ground and camera pan extend past them.</summary>
        public static class Arena
        {
            /// <summary>Half the arena width in world units (wall to centre).</summary>
            public const float HalfWidth = 12f;

            /// <summary>Half the arena height in world units (wall to centre).</summary>
            public const float HalfHeight = 7f;

            /// <summary>Ground drawn beyond the walls, so the camera can still centre the player in a corner.</summary>
            public const float FloorMargin = 9f;
        }

        /// <summary>
        /// The HUB - the menu you walk around instead of clicking.
        ///
        /// Laid out in world units against a FIXED camera at the origin, so every number here is
        /// really "where on screen". At Camera.Size 4.8 the view is 4.8 half-height by roughly
        /// 8.5 half-width on 16:9, and the room is sized to sit just inside that: the whole room
        /// is visible at once, which is the entire point of a room used as a menu. HubRoom
        /// narrows HalfWidth at runtime on a taller aspect so the side doors can never be cropped.
        /// </summary>
        /// <summary>
        /// The transmutation circle, arena and hub (the user's picks off the circle mock, 2026-11-01):
        /// today's two grooves with the title's sigil inside, at the CHARACTER's density, the glyphs
        /// drawn rather than blown-up bitmaps; contacts light the rim a third at a time and draw the
        /// Tree of Life over the sigil (left pillar, right, middle); transmuting, a ring of light
        /// gathers in from the rim to the tree, taking the light from what it passes.
        /// </summary>
        public static class Circle
        {
            /// <summary>Texels a unit: armour and weapons at 75 under the arena's 4/3 visual scale -
            /// the character's on screen (TexelFx.Body x 2).</summary>
            public const float Ppu = 56.25f;
            /// <summary>The inner groove's radius, a share of the outer.</summary>
            public const float InnerShare = 0.74f;
            public const int OuterGroove = 3, InnerGroove = 2, SigilGroove = 2, TreeStroke = 2;
            /// <summary>A glyph's half-size, in units, and its stroke's half-width in texels.</summary>
            public const float GlyphHalf = 0.17f, GlyphStroke = 0.62f;
            /// <summary>The glyphs' pulse while the player is in it (radians a second; a third apart).</summary>
            public const float BeatSpeed = 2.2f;
            /// <summary>How long a contact's newest glyph shows white, and a pillar takes to draw in.</summary>
            public const float FlashSeconds = 1f / 3f, TreeDrawSeconds = 0.6f;
            /// <summary>Transmuting: the ring of light's trip from the rim to the centre, its width (a
            /// share of the radius), the tree's white flare and its settling to <see cref="FlareFloor"/>.</summary>
            public const float WaveSeconds = 0.55f, WaveBand = 0.16f, FlareWhite = 0.12f, FlareSettle = 0.33f, FlareFloor = 0.35f;
            /// <summary>When the spent circle starts to burn down, and how long that takes.</summary>
            public const float BurnAt = 1f, BurnSeconds = 0.6f;
            /// <summary>The hub's pulse when the circle is used: one gathering, as long as the arena's.</summary>
            public const float HubPulseSeconds = 1f;
        }

        /// <summary>
        /// The title screen's RIFT FLAKES (the user's picks off the rift mock, 2026-11-01): sparse
        /// texel flakes in the rift's white, cyan and violet with some of the sigil's gold, rising from
        /// the bottom centre past the mark, a faint cyan light below. Behind the choices.
        /// </summary>
        public static class Title
        {
            /// <summary>The privacy page on the service (web/service/privacy), linked from the bottom line.</summary>
            public const string PrivacyPath = "/privacy/";
            /// <summary>The bottom line: the gap before PRIVACY, its underline's drop below the text's
            /// middle, and how far its tap area reaches past the word (canvas units).</summary>
            public const float PrivacyGap = 18f, PrivacyUnderline = 11f, PrivacyPad = 18f;

            /// <summary>The SUPPORT corner plate (UI/SupportCard): its size and its inset from the top
            /// right (canvas units).</summary>
            public const float SupportW = 260f, SupportH = 60f, SupportInset = 36f;

            /// <summary>The flakes' texel grid across the screen (a texel ~1/320 of the width).</summary>
            public const int FlakeTexelsAcross = 320;
            public const int Flakes = 40;
            /// <summary>Where they rise from: the spread either side of the centre, a share of the width.</summary>
            public const float Spread = 0.17f;
            /// <summary>How high they rise before they are gone (a share of the height, the least of it).</summary>
            public const float Reach = 0.78f, ReachMin = 0.55f;
            /// <summary>Rise speed, a share of the height a second.</summary>
            public const float SpeedMin = 0.035f, SpeedMax = 0.085f;
            /// <summary>Sway either side, in texels; its rate in radians a second.</summary>
            public const float SwayMin = 2f, SwayMax = 8f, SwayRateMin = 0.4f, SwayRateMax = 1.3f;
            /// <summary>Shimmer rate, radians a second.</summary>
            public const float TwinkleMin = 3f, TwinkleMax = 10f;
            /// <summary>A choice taken: the flakes rush up, the rush dying away at this rate a second.</summary>
            public const float GustBoost = 2.5f, GustDecay = 0.9f;
            /// <summary>The light below: its width and height (shares of the screen) and strongest alpha.</summary>
            public const float GlowWidth = 0.5f, GlowHeight = 0.42f, GlowAlpha = 0.5f, GlowBreath = 1.3f;
        }

        public static class Hub
        {
            /// <summary>Distance from centre to each side wall. Doors are mounted on these.</summary>
            public const float HalfWidth = 8f;
            /// <summary>Half the width the hub's camera must always show: the room as drawn reaches
            /// +-8.23 (its walls past HalfWidth), plus a sliver of the dark round it.</summary>
            public const float ViewHalfWidth = 8.4f;

            /// <summary>How dark the hub is where no light reaches (the user's pick, group 6 - "light
            /// dimness"): enough that the forge, the candles and the door each light their own pool.</summary>
            public const float Dimness = 0.25f;

            /// <summary>Where the walkable floor stops and the gallery wall begins.</summary>
            public const float FloorTop = 3.05f;

            /// <summary>The bottom of the walkable floor.</summary>
            public const float FloorBottom = -4f;

            /// <summary>
            /// Height of the north wall's FACE - the band above the floor that the frames hang on.
            /// Top-down rooms cheat this band into view (Stardew, Hades and everything like them
            /// do the same); without it there is no surface to hang anything on, because a wall
            /// seen from directly above is a line.
            /// </summary>
            public const float GalleryHeight = 2.1f;

            /// <summary>Thickness of the side and south walls.</summary>
            public const float WallThickness = 0.5f;

            /// <summary>The avatar's own CircleCollider2D radius - how close its centre can ever
            /// get to a wall it's colliding with. Named rather than left as a literal in
            /// BuildAvatar because HubRoom's own wall-placement legality checks need the exact
            /// same number: a placement margin any looser than this carves out a strip of floor
            /// the avatar can stand on but can never place anything from, and any tighter never
            /// actually gets used.</summary>
            public const float AvatarRadius = 0.42f;

            /// <summary>Hub walk speed as a fraction of the combat speed. Deliberately under it -
            /// there is nothing to dodge here, and a menu that skids is annoying to aim at a door.</summary>
            public const float WalkSpeedFraction = 0.965f;

            /// <summary>Walk speed in the hub. DERIVED from Player.MoveSpeed, never set on its own -
            /// the character walking at one pace in the hub and another in the arena breaks
            /// continuity. Retune the combat speed and this follows.</summary>
            public const float WalkSpeed = Player.MoveSpeed * WalkSpeedFraction;

            /// <summary>
            /// The single door's height, and the wall it sits on.
            ///
            /// Was two doors per side wall, one per element. Replaced by one door carrying all
            /// four elemental marks and a wall-mounted button that selects between them - see
            /// SigilDoor and WallButton. The east wall is left fully solid on purpose: it is
            /// where the loft goes next, and a door cut into a wall the loft needs to back onto
            /// would need reopening the moment that lands.
            /// </summary>
            /// <summary>
            /// The door is on the NORTH wall, which is the only wall in the room with a drawn
            /// face (the gallery band) - and a face is what the sketch needs, since it draws a
            /// pair of stone doors seen straight on. On a side wall there is no face to draw on,
            /// so "sigils on the door" degrades into a stripe of marks running along a line;
            /// that is exactly what the first implementation did.
            ///
            /// x is west of the loft, which owns the north wall from (HalfWidth - LoftWidth)
            /// eastward. The button sits close beside the door on the RIGHT, so the two read as
            /// one fixture - a gate and its switch - rather than a doorway with a control panel
            /// on the far side of the room. Both still carry Priority 10, so the two do compete
            /// for focus in the gap between them, but that is just proximity working normally:
            /// standing at either one's own anchor is always closer to it than to the other
            /// (door anchor is 0 from itself, 1.35 from the button's; button anchor is 0 from
            /// itself, 1.35 from the door's - well outside its own 1.1 radius), so each is
            /// reachable on its own regardless of where the boundary between them falls.
            /// </summary>
            public const float DoorX = -3.0f;
            public const float ButtonX = DoorX + 1.35f;

            /// <summary>
            /// Half the width of the door fixture, along the wall.
            ///
            /// Set from the sketch's own PROPORTIONS rather than picked: the drawn doors are
            /// roughly 350 across by 660 tall, so the pair is about 0.53 as wide as it is high,
            /// and the four marks come out near-square stacked down them. Built landscape (1.7
            /// wide against 1.35 high) the same marks are squat and the slit between the slabs
            /// reads as a wide band rather than two doors standing ajar.
            /// </summary>
            public const float DoorHalfWidth = 0.45f;

            /// <summary>
            /// How far up the gallery band the doors stand.
            ///
            /// The band was raised from 1.5 to make room for this: four marks have to stack down
            /// the doors, and the mark's size is whatever a quarter of the height allows. At 1.42
            /// they came out 0.29 on a 0.9-wide door - a third of the width, against the sketch's
            /// own 43% - and small marks are exactly what floats rather than reads as carving.
            /// </summary>
            public const float DoorHeight = 1.95f;

            /// <summary>
            /// The sigil door swings open like FRENCH DOORS (the user's call, 2026-11-02, mock "Stake D"):
            /// each leaf hinged on its outer edge, swinging toward the room this far. A leaf at angle t
            /// is cos t as wide and its free edge drops by w * sin t * <see cref="DoorSwingDrop"/> - the
            /// approved mock's look under the camera's tilt (tan of CameraTiltDegrees).
            /// </summary>
            public const float DoorSwingDegrees = 70f;
            /// <summary>Shut to open, the mock's pace - stone is heavy.</summary>
            public const float DoorSwingSeconds = 1.6f;
            public static float DoorSwingDrop => UnityEngine.Mathf.Tan(CameraTiltDegrees * UnityEngine.Mathf.Deg2Rad);

            /// <summary>The leaves are STONE SLABS this thick (the user's pick S2, 2026-11-03): an open leaf
            /// shows its free edge and its top (Hub.DoorSlabs). The hub door and the arena's alike.</summary>
            public const float DoorSlabThickness = 0.09f;
            /// <summary>The sealed letter on the table (Hub/GridTable): one rise and fall of its glint.</summary>
            public const float LetterGlintSeconds = 1.6f;
            /// <summary>The leaves' faces under the room's upper-left light (L2): the left leaf turns toward
            /// it, the right away - multiples of the stone.</summary>
            public const float DoorLeafLit = 1.16f;
            public const float DoorLeafShade = 0.80f;

            /// <summary>
            /// How close the character must be for a door to offer itself.
            ///
            /// Was 2.2, which is generous for a door and too generous for a room with furniture
            /// in it: doors outrank everything on focus priority, so a 2.2 radius reached across
            /// the couch and made its end seat impossible to select. The anchor already sits 1.15
            /// units out from the wall, so this still covers standing anywhere in a doorway.
            /// </summary>
            public const float DoorPromptRadius = 1.9f;

            /// <summary>
            /// How much open floor the door reserves for OTHER placements to stay clear of -
            /// deliberately much smaller than DoorPromptRadius. That number has to stay generous
            /// so the door is easy to walk up to and always wins focus over nearby furniture; used
            /// as-is for clearance too, it reserved a stretch of floor the door's own art never
            /// touches, well past its interact anchor (already 1.15 units out from the wall).
            /// Comparable to what any other single fixture asks for (crate 1.15, forge 1.05).
            /// </summary>
            public const float DoorClearanceRadius = 0.9f;

            /// <summary>World size of the element sigil mounted above each doorway.</summary>
            public const float SigilSize = 0.66f;

            /// <summary>
            /// Pitch of the HUB camera, degrees around local X. Every other room in the project -
            /// the arena included - stays strict top-down; this is hub-only, applied when entering
            /// (see GameBootstrap.ShowHubAsync) and cleared when leaving (GameBootstrap.HideHub).
            ///
            /// The floor plane needs no changes for this to read as an angled view: an orthographic
            /// camera tilted by theta shows a flat plane compressed by cos(theta) in screen-space
            /// height, which is exactly the isometric floor look, for free. What is NOT free is
            /// everything meant to stand upright - walls, furniture, the avatar - which is a flat
            /// XY quad exactly like the floor and would be squashed by the same cos(theta) unless
            /// something counters it. HubRoom's Upright() wraps each of those in a child transform
            /// rotated by -CameraTiltDegrees around its own anchor, which does not move the anchor
            /// (a rotation around a point at zero local offset does not translate it) - so physics,
            /// HubInteractable radii and DepthSorted's y-read all stay exactly as they were for a
            /// flat camera, and only the SPRITES rotate to face the tilted camera dead-on. This is
            /// what makes the tilt cheap: it is a per-object billboard computed once, not every
            /// frame, because the camera itself never moves while the hub is up.
            /// </summary>
            public const float CameraTiltDegrees = 32f;

            // ---- showcase art: Frame, either standing as an easel or mounted on the wall ----

            /// <summary>Inner (art) size of a WALL-mounted frame. Square, because most collection
            /// art is. An easel-mode Frame uses Hub.Frame.ArtHeight instead - see its own note on
            /// why a standing piece is height-locked rather than fit-to-square.</summary>
            public const float FrameSize = 0.98f;

            /// <summary>
            /// Radius of the transmutation circle at the centre of the room. Doubles as the
            /// distance you have to be INSIDE for it to offer itself, so it is big enough to
            /// stand in comfortably and small enough not to claim the whole floor.
            /// </summary>
            public const float CircleRadius = 1.85f;

            /// <summary>
            /// The loft: a raised-look platform in the NE corner, backed by the north gallery
            /// wall and the east wall - the corner both already share, cleared of doors for
            /// exactly this. Same-plane cheat, like the gallery band itself: no real elevation
            /// yet, and the constants below describe a footprint on the existing floor, not a
            /// height. See HubRoom.BuildLoft for what real occlusion would actually cost.
            /// </summary>
            public const float LoftWidth = 5f;

            /// <summary>Where the loft's open (south) edge sits. Everything above this, out to
            /// the east wall, is the platform.</summary>
            public const float LoftY0 = 0.5f;

            /// <summary>Width of the stair gap cut into the loft's south riser - the one way in.</summary>
            public const float LoftStairGapWidth = 1.4f;

            /// <summary>
            /// Clearance radius per movable fixture, for the room editor's own legality check -
            /// the same role <c>Hub.Frame.Radius</c> plays for showcase pieces, just sized to
            /// each fixture's real footprint instead of one constant for everything. A couch
            /// dropped a frame's radius from a wall would visually collide; these are measured
            /// against what each piece actually draws, not guessed.
            /// </summary>
            /// <summary>
            /// The armoury doorway on the north wall, measured in from the EAST wall so it lands
            /// on the loft at any aspect - where the couch stood before it went in the crate, and
            /// in the gap between the two wall-hung frames in the room it was placed against.
            /// Not movable: it is an opening in the wall, like the sigil door.
            /// </summary>
            public const float ArmouryDoorFromEast = 2.7f;

            public const float CouchFootprint = 1.85f;
            public const float TerminalFootprint = 1.0f;
            public const float TableFootprint = 0.9f;
            public const float CrateFootprint = 0.65f;
            public const float CircleFootprint = CircleRadius;
            public const float BoothFootprint = 0.9f;
            public const float ForgeFootprint = 0.85f;
            public const float ShrineFootprint = 0.7f;
            public const float RackFootprint = 0.95f;
            public const float StandFootprint = 0.6f;
        }

        /// <summary>
        /// Enemy baseline. EnemyFactory applies these, scaling HP and damage by
        /// (1 + (wave - 1) * WaveScalePerWave). Elites are the loot-bearing enemy in the full
        /// design; here they are just bigger, tougher, and hit harder.
        /// </summary>
        /// <summary>
        /// The armoury - a room of its own off the hub, holding every weapon design on one wall.
        ///
        /// It exists to show weapons at MENU density (300 texels per unit), which the hub cannot:
        /// the hub camera gives a world unit about 150 screen pixels at 1080p. So this room owns
        /// its zoom instead, set so a menu texel lands on a whole number of screen pixels at any
        /// resolution (see ViewHalfHeight), and it is strict top-down - the hub's tilt squashes
        /// every sprite's height by cos(32 deg), which no pixel ratio survives.
        /// </summary>
        public static class Armoury
        {
            /// <summary>Where the room is built, far enough along X that nothing in the hub can
            /// see or reach it. Along X rather than Y so depth sorting (which reads y) is unchanged.</summary>
            public const float OriginX = 80f;

            /// <summary>The zoom the room is FRAMED at - half-height in world units. The real
            /// value snaps to a whole number of screen pixels per menu texel (ViewHalfHeight), which
            /// at 1080p is exactly this.</summary>
            public const float TargetHalfHeight = 1.8f;

            /// <summary>Menu art's density - DemoGear.MenuPpu. What the zoom is snapped against.</summary>
            public const float MenuPpu = 300f;

            /// <summary>Walkable floor, from the south wall up to the foot of the weapon wall.</summary>
            public const float FloorHeight = 1.7f;

            /// <summary>The wall face the weapons hang on - the same top-down cheat as the hub's
            /// gallery band. Tall enough for a greatsword (0.99) in a bay with margin.</summary>
            public const float WallHeight = 1.65f;

            public const float WallThickness = 0.25f;

            /// <summary>Centre-to-centre between bays. A pair of discs is 0.60 across.</summary>
            public const float BayPitch = 0.9f;
            public const float BayWidth = 0.78f;
            public const float BayHeight = 1.32f;

            /// <summary>Extra space between one weapon class and the next along the wall.</summary>
            public const float ClassGap = 0.7f;

            /// <summary>Open wall at the west end for the doorway back to the hub.</summary>
            public const float EntranceWidth = 2.0f;

            public const float DoorHalfWidth = 0.42f;
            public const float DoorHeight = 1.35f;

            /// <summary>
            /// The nearest half-height to <see cref="TargetHalfHeight"/> that puts a WHOLE number
            /// of screen pixels on a menu texel: <c>H / (2k * MenuPpu)</c> for integer k >= 1.
            /// 1.8 at 1080p (k 1), 2.4 at 1440p (k 1), 1.8 at 2160p (k 2), 1.2 at 720p (k 1 - the
            /// only way to show menu art at all on a screen that small).
            /// </summary>
            public static float ViewHalfHeight(int screenHeight)
            {
                if (screenHeight < 2) return TargetHalfHeight;
                int k = System.Math.Max(1, (int)System.Math.Round(screenHeight / (2f * TargetHalfHeight * MenuPpu)));
                return screenHeight / (2f * k * MenuPpu);
            }
        }

        public static class Enemy
        {
            /// <summary>Bomb enemy starting HP, before per-wave scaling.</summary>
            public const float BombHp = 130f;

            /// <summary>Elite enemy starting HP, before per-wave scaling.</summary>
            public const float ChaserHp = 200f;

            /// <summary>
            /// The Chaser's wind-up before it swings.
            ///
            /// It had none - it simply dealt damage the frame its cooldown expired - which made it
            /// the other enemy with nothing to interrupt. Short, because a chaser that telegraphs
            /// slowly stops being pressure; long enough that the swing is a thing that happens
            /// rather than a state change. Raised 0.35 -> 0.42 with the reach (the user's call,
            /// 2026-10-22): a longer swing needs a longer read.
            /// </summary>
            public const float ChaserTelegraphDuration = 0.42f;

            /// <summary>
            /// The beat after a Chaser swings - AND after a flinched one does not.
            ///
            /// IT RECOVERS IN PLACE RATHER THAN BACKING OFF, which is where it differs from every
            /// other kind, and the reason is what a chaser is FOR. The shared idea is that a
            /// denied enemy and a successful one read as the same beat, so the player learns one
            /// shape; the CONTENT of that beat still belongs to the kind. A chaser that gave
            /// ground after every landed hit would stop being the thing that presses you, and the
            /// crowd would stop being a positioning problem.
            ///
            /// It is also the OPENING (the user's call, 2026-11-20, raised 0.45 -> 0.8: "slightly too fast"):
            /// dodge a swing, step back in and land your chain, then read the next wind-up and step out -
            /// the clean way, slower; or stay in and trade a hit to kill it sooner. The cooldown runs only
            /// after this, so the whole cycle is this + AttackInterval + the wind-up (~2.6 s early, ~2.2 s deep).
            /// </summary>
            public const float ChaserRecoverSeconds = 0.8f;

            /// <summary>How long the Grave Brute's STRIKE frame (and the riposte's backhand) holds
            /// after the hit lands, before the planted recovery pose - see Enemies.ChaserVisual.</summary>
            public const float ChaserStrikeFrameSeconds = 0.15f;

            /// <summary>The share of the telegraph, counted back from the hit, that shows the
            /// COCKED frame (the tell) rather than the raise - the old stage cycle's Full step.</summary>
            public const float ChaserCockedShare = 0.3f;

            /// <summary>World units walked per frame of the Chaser's four-frame walk, so its feet
            /// keep pace with its real speed (0.3 at 1.47 u/s is ~0.2 s a frame).</summary>
            /// <summary>Seconds per standing pose of the walkers' idle breath (0, 1, 2, 1), and the
            /// Gale Hound's pant - quicker.</summary>
            public const float IdleBreathSeconds = 0.32f;
            public const float IdlePantSeconds = 0.14f;
            public const float ChaserStrideFrameUnits = 0.3f;

            /// <summary>
            /// How much of a knockback an ELITE keeps. 0 is a normal body, 1 is immovable.
            ///
            /// Elites flinch exactly like anything else - denying an attack works on them - but
            /// shoving them around does not. That split was written down when Elite became a tier
            /// and then never implemented: ResistsDisplacement existed and nothing consulted it,
            /// so an elite was as easy to push as a common enemy.
            /// </summary>
            /// <summary>
            /// THE ELITE TIER'S EXTRA ATTACK PATTERNS, one per kind - see Enemies.ElitePattern.
            ///
            /// Each turns that kind's OWN kit up rather than handing out one shared bonus: an
            /// elite Ranged and an elite Bomb are not the same enemy at different strengths. They
            /// land on a fixed cadence rather than a roll, because an elite whose big move is
            /// random is one the player cannot read - and reading it is the entire point of a
            /// telegraph.
            /// </summary>
            public const float RiposteDelay = 0.28f;
            public const float RiposteDamageMul = 1.35f;

            /// <summary>Bolts in an elite Ranged's volley, and the total spread across them.</summary>
            public const int VolleyBolts = 3;
            public const float VolleySpreadDegrees = 26f;

            /// <summary>Delayed shards an elite Bomb leaves where it stood.</summary>
            public const int ClusterShards = 3;
            public const float ClusterDelay = 0.75f;
            public const float ClusterRadius = 1.5f;
            public const float ClusterDamageFraction = 0.5f;
            public const float ClusterScatter = 1.6f;

            /// <summary>How long an elite Turret's beam overcharges, and by how much.</summary>
            public const float OverchargeSeconds = 1.6f;
            public const float OverchargeDamageMul = 2.2f;

            // ---- the elite Turret's MIRE: a second move, on top of Overcharge ----
            //
            // A shell lobbed like a Mortar's (MortarShell, the same flight and the same parry),
            // that lands as a wide patch of slowing ground (Hazards.MireField) rather than a
            // blast. No damage. LOBBED, so it needs no line of sight: it is the turret's answer to
            // a player hiding from the beam behind a column - and it holds a player where the
            // beam can reach. Read off the Elite bool, not EnemyDef.Elite, which stays Overcharge.

            /// <summary>Seconds between lobs, counted while the turret is not reeling. The
            /// cooldown is SPENT AT THE WIND-UP, so a flinch denies a lob without refunding it.</summary>
            public const float MireInterval = 7f;

            /// <summary>The tell before a lob - the window a Medium or Heavy finisher denies.</summary>
            public const float MireWindup = 0.6f;

            /// <summary>The patch's radius. Twice and more the Mortar's blast (1.1) - a slow is a
            /// cost to route around, so it has to cover enough ground to need routing around.</summary>
            public const float MireRadius = 2.4f;

            /// <summary>How long the patch lies on the floor.</summary>
            public const float MireSeconds = 5f;

            /// <summary>The player's speed inside an ordinary patch. Near sand's 0.51 on purpose:
            /// the same "this ground is expensive" read, arriving where the turret wants it.</summary>
            public const float MirePlayerSpeedMul = 0.55f;

            /// <summary>An enemy's speed inside a patch a parry TURNED - the deflected shell lands
            /// blue and the ground it leaves bogs down their side instead.</summary>
            public const float MireEnemySpeedMul = 0.5f;

            /// <summary>HP and damage both scale by this much per wave past the first. 0.12 = +12%/wave.</summary>
            /// <summary>
            /// LEGACY, and superseded by Enemies.FloorDifficulty - kept only because a stray
            /// reader elsewhere would silently get 1.0 if it vanished. Nothing in the spawn path
            /// uses it any more; the curve lives in FloorDifficulty, which is the one place that
            /// answers "how hard is floor N".
            /// </summary>
            public const float WaveScalePerWave = 0.12f;

            // ---- the floor difficulty curve: see Enemies.FloorDifficulty for the reasoning ----

            /// <summary>Health per floor. Down from the old 0.12 - that value was most of what made
            /// deep floors long rather than hard.</summary>
            public const float HpPerFloor = 0.09f;

            /// <summary>Damage per floor. Slightly steeper than health, so a deep enemy threatens
            /// more than it endures.</summary>
            public const float DamagePerFloor = 0.10f;

            /// <summary>
            /// THE EARLY FLOORS HIT SOFTER (the user's call, 2026-11-03, with the base health raise):
            /// every enemy hit x<see cref="EarlyDamageMul"/> through FLOOR <see cref="EarlyDamageThrough"/>,
            /// easing back to x1 by floor <see cref="EarlyDamageFullAt"/> - so a good player in Bronze
            /// reaches the floor-10 boss (Assay.ShowcaseClimb), and the deep floors are untouched.
            /// FloorDifficulty.Damage applies it; armour wear and the telemetry's blow size read the
            /// same curve, so a "Chaser-sized blow" stays the floor's own.
            /// </summary>
            public const float EarlyDamageMul = 0.75f;
            public const int EarlyDamageThrough = 10;
            public const int EarlyDamageFullAt = 20;

            /// <summary>An enemy body's linearDamping on dry ground, re-solved on water as the
            /// player's is (see Tuning.Player.BodyDamping).</summary>
            public const float BodyDamping = 4f;

            /// <summary>Move speed per floor - the axis that did not exist at all. Capped at twice
            /// base, which keeps every enemy slower than the player: disengaging must stay
            /// possible, so the gap CLOSES rather than being erased.</summary>
            public const float SpeedPerFloor = 0.011f;
            public const float SpeedMaxMultiplier = 2.0f;

            /// <summary>Telegraphs shrink with depth, floored well above zero - a telegraph that
            /// shrinks toward nothing stops being one, and an unreactable attack is damage on a
            /// timer rather than difficulty.</summary>
            public const float TelegraphShrinkPerFloor = 0.005f;
            public const float TelegraphMinMultiplier = 0.75f;   // was 0.55 - see AttackTokens

            /// <summary>
            /// An ABSOLUTE floor on any telegraph, whatever the multiplier works out to.
            ///
            /// The multiplier alone is not enough, and the Chaser is why: its wind-up is the
            /// shortest in the game at 0.35s (deliberately, so a melee presser stays pressure), and
            /// 45% off that is 0.19s. Human reaction time is around 0.25s, so at depth its swing
            /// would have become literally unreactable - the exact "damage on a timer" this curve's
            /// own notes warn against, arrived at by applying a rule that is correct for the long
            /// telegraphs to the one short one.
            ///
            /// A proportional rule needs an absolute backstop whenever the things it scales differ
            /// by more than the rule's own range.
            /// </summary>
            public const float TelegraphMinSeconds = 0.24f;

            /// <summary>Attack cadence tightens with depth, same shape and the same floor.</summary>
            public const float CadencePerFloor = 0.005f;
            public const float CadenceMinMultiplier = 0.55f;

            // How MANY enemies a floor fields, and how many at once, is Tuning.Waves' - a budget of
            // effective HP and an on-screen cap of pressure, both in Enemies.WaveComposer.

            /// <summary>Bomb enemy chase speed, world units per second (before the jitter below).
            /// Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float BombMoveSpeed = 1.82f * Player.EnemyPace;

            /// <summary>Per-enemy random spread added to BombMoveSpeed, so a pack does not move as one blob.</summary>
            public const float BombMoveSpeedJitterMin = -0.21f;
            public const float BombMoveSpeedJitterMax = 0.28f;

            /// <summary>Elite chase speed - slower than a bomb, so you can kite it into the pack.
            /// Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float ChaserMoveSpeed = 1.47f * Player.EnemyPace;

            /// <summary>
            /// Bomb explosion damage, before per-wave scaling. Meaningfully harder than the old
            /// flat contact hit it replaces (8) - a telegraphed, avoidable attack should hurt more
            /// than a free poke, or there is no reason to ever bother dodging it.
            /// </summary>
            public const float BombDamage = 20f;

            /// <summary>Elite contact damage, before per-wave scaling.</summary>
            public const float ChaserDamage = 15f;

            /// <summary>
            /// Bomb trigger/blast radius, world units - ONE circle serves both jobs: crossing it
            /// inward arms the telegraph, and it is also the area that takes damage when the
            /// timer runs out. Bigger than the old melee contact range (1.15) on purpose - a
            /// radius you are meant to flee needs room to actually flee across, where a melee
            /// range never did.
            /// </summary>
            public const float BombAttackRange = 2.0f;

            /// <summary>
            /// Seconds the blast is telegraphed before it goes off - long enough that a player
            /// who is watching and reacts immediately clears the circle with room to spare, short
            /// enough that someone mid-fight and not looking doesn't get a free pass. Commits once
            /// started, like the ranged bolt's own telegraph: only the target dying cancels it,
            /// not merely leaving the circle.
            /// </summary>
            public const float BombTelegraphDuration = 0.8f;

            /// <summary>A Heart KILLED (not run out of arming) goes off this long after, its ring
            /// filling on the floor (the user's call, 2026-11-12 - it used to go off on the frame it
            /// died). An arming cut short keeps its own remaining time instead.</summary>
            public const float BombDeathFuseSeconds = 0.5f;
            /// <summary>The blast's ring fills from both ends - out from the heart, in from the edge - meeting halfway
            /// (a circle's outer band is far bigger than its middle). The death fuse STARTS AGAIN from empty, whatever the
            /// arming had reached (the user's picks 2026-11-20, mock UR8MF7MKmfCamVdgX6mGp3).</summary>
            public const float BombTellMeet = 0.5f;

            /// <summary>
            /// How long a DENIED bomb backs off before it may arm again, and how fast.
            ///
            /// A completed explosion does not survive to need a post-attack beat, so this exists
            /// only for the flinched case - and it has to exist, because without it a denied bomb
            /// simply re-arms on the spot and the interrupt buys nothing at all. Backing off is
            /// what converts the flinch into the space the player paid a finisher for.
            /// </summary>
            public const float BombRecoverSeconds = 1.1f;
            /// <summary>Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float BombRetreatSpeed = 2.1f * Player.EnemyPace;

            // ---- the Brimstone Heart's fireball sweep (the user's design, 2026-10-18) ----
            //
            // Above BombCriticalFraction of its health the Bomb no longer walks in to explode: it
            // fights at arm's length, throwing fireballs straight out of itself, swept one after
            // another across a fan toward the player. Close in they come thick; further back the
            // gaps open and there is time to see the sweep coming. Under the fraction it stops
            // fighting and rushes in to self-destruct as it always did (arming within
            // BombAttackRange for BombTelegraphDuration) - but a sweep already started finishes.

            /// <summary>Health share under which the Bomb abandons the sweep for the self-destruct
            /// rush (the user's 20%).</summary>
            public const float BombCriticalFraction = 0.2f;
            /// <summary>The wind-up before a sweep (the heart swelling), before floor scaling -
            /// scaled with depth the way every telegraph is, floored at TelegraphMinSeconds.</summary>
            public const float BombSweepWindup = 0.7f;
            /// <summary>Fireballs in a sweep, and the seconds between them (the reference's pace).</summary>
            public const int BombFireballs = 5;
            public const float BombFireballEvery = 0.16f;
            /// <summary>The fan the sweep covers, degrees, centred on the player at the sweep's
            /// start; each fireball flies down the middle of its share of it.</summary>
            public const float BombSweepDegrees = 80f;
            /// <summary>Fireball speed (steady, the user's 4 u/s), reach, and radius (0.2 - 0.4
            /// across, the size the mock-up showed).</summary>
            public const float BombFireballSpeed = 4f;
            public const float BombFireballReach = 3.5f;
            public const float BombFireballRadius = 0.2f;
            /// <summary>A fireball's damage as a share of the Bomb's own (its blast).</summary>
            public const float BombFireballDamageFraction = 0.5f;
            /// <summary>How long it gutters after the last fireball leaves - the window to close in.</summary>
            public const float BombSpentSeconds = 0.8f;
            /// <summary>The band it fights from: closer than Min it backs off, past Max it comes in,
            /// and it starts a sweep from anywhere inside Trigger it can see the player.</summary>
            public const float BombFightRangeMin = 2.2f;
            public const float BombFightRangeMax = 3.0f;
            public const float BombSweepTriggerRange = 3.3f;

            /// <summary>
            /// THE CROSS SHOT (the user's design, 2026-11-20, the Heart Cross Shot mock
            /// https://claude.ai/artifact/TJvY1feNWf5gE76WkcHtnB): past the sweep's trigger and within
            /// BombCrossRange, the heart swells (the sweep's wind-up) and throws one fireball at the
            /// player's spot. Where it lands - or on the first wall or body it meets - it BURSTS into
            /// arms (north, south, east, west) that fly on until a wall stops them. One hit per throw:
            /// the fireball and its arms share it. Bands add to it (Tuning.EnemyBands.HeartCross*).
            /// </summary>
            public const float BombCrossRange = 7f;
            public const float BombCrossCooldown = 3.5f;
            public const float BombCrossSpeed = 5f;
            public const float BombCrossRadius = 0.32f;
            /// <summary>The thrown fireball's damage, as a share of the Heart's blast (a sweep fireball's).</summary>
            public const float BombCrossDamageFraction = 0.5f;
            /// <summary>The arms: speed, hit radius, drawn size (of the fireball's art), the longest they
            /// fly (they stop at a wall long before), and their damage share - four arms, or eight.</summary>
            public const float BombCrossArmSpeed = 6f;
            public const float BombCrossArmRadius = 0.16f;
            public const float BombCrossArmScale = 0.6f;
            public const float BombCrossArmLife = 4f;
            public const float BombCrossArmDamage4 = 0.35f;
            public const float BombCrossArmDamage8 = 0.25f;
            /// <summary>The floor's cross where it will burst: its arms this long (world), filling as it flies.</summary>
            public const float BombCrossTellArm = 1f;
            /// <summary>How long the heart gutters after a cross shot (a sweep's is BombSpentSeconds).</summary>
            public const float BombCrossSpentSeconds = 0.4f;
            /// <summary>Seconds the THROW frame (the heart's pulse) holds after each fireball.</summary>
            public const float BombThrowFrameSeconds = 0.08f;
            /// <summary>Seconds a frame of the hover (and the critical flicker) holds - it bobs in
            /// place, so its cycle is timed, not paced by distance.</summary>
            public const float BombDriftFrameSeconds = 0.13f;

            /// <summary>How close a Chaser must be to start its swing and to land it, world units.
            /// 1.5 -> 1.75 (the user's call, 2026-10-22).</summary>
            public const float ChaserAttackRange = 1.75f;

            /// <summary>Seconds between an enemy's attacks. Shared by bombs and elites.</summary>
            public const float AttackInterval = 1.3f;

            /// <summary>Visual + collider diameter of a bomb enemy, world units.</summary>
            public const float BombSize = 0.72f;

            /// <summary>
            /// Progress (0..1) past which a stage-cycling body (Bomb arming, Turret charging)
            /// shows its FULL stage rather than its MID one. Shared by every kind that uses
            /// EnemyStageCycle's four-frame shape (Idle/Mid/Full/Cooling), since it is the same
            /// two-step bucketing of the same 0..1 signal whatever is driving it - see
            /// EnemyStageCycle. One step rather than a continuous blend because the art is baked
            /// frames, not a shader.
            /// </summary>
            public const float StageFullThreshold = 0.7f;

            /// <summary>Visual + collider diameter of an elite, world units.</summary>
            public const float ChaserSize = 1.15f;

            /// <summary>
            /// Enemies are shoved by ORDINARY hits - the bombs in a chain.
            ///
            /// OFF. Knocked back on every hit, a crowd slid around under the player's swings -
            /// weightless, and worse, a chain of hits kept landing where the target used to be.
            /// With them planted, the swing animation carries the impact instead of the physics.
            ///
            /// FINISHERS are unaffected by this and always throw enemies, via
            /// DamageInfo.Displaces. That split is the point: the payoff swing is the one that
            /// visibly moves the fight.
            /// </summary>
            public const bool TakesKnockback = false;

            /// <summary>
            /// Enemy bodies block the player's movement.
            ///
            /// OFF for bombs and elites. Solid enemies are the other half of what makes a crowd
            /// feel gummy: walking into a pack stops you dead, and being surrounded becomes a
            /// physics problem rather than a positioning one. They still collide with EACH OTHER,
            /// so a pack spreads out instead of stacking into a single point.
            ///
            /// Decided per enemy in EnemyFactory, not globally, because a boss will want to be
            /// solid.
            /// </summary>
            public const bool BlocksPlayer = false;

            /// <summary>
            /// Impulse an enemy's attack applies to the PLAYER.
            ///
            /// ZERO for bombs and elites. Being shoved every time something touches you takes
            /// control away at exactly the moment you are trying to leave, and in a crowd the
            /// shoves compound into being pinballed between bodies. A boss is expected to set
            /// its own - see EnemyController.AttackKnockback.
            /// </summary>
            public const float AttackKnockback = 0f;

            // ---- Ranged (the kiter) ----
            //
            // The second archetype: it never closes to melee range on its own. Where a bomb is a
            // wall of HP you walk through, this one pays for its reach with fragility - it dies
            // fast if you reach it, and punishes you with a telegraphed bolt if you don't.

            /// <summary>Ranged enemy starting HP, before per-wave scaling. Well under a bomb's.</summary>
            public const float RangedHp = 90f;

            /// <summary>Ranged enemy repositioning speed, world units per second.
            /// Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float RangedMoveSpeed = 1.61f * Player.EnemyPace;

            /// <summary>Ranged enemy bolt damage, before per-wave scaling.</summary>
            public const float RangedDamage = 7f;

            /// <summary>Visual + collider diameter of a ranged enemy, world units. Smaller than a bomb - it reads as the fragile one.</summary>
            public const float RangedSize = 0.62f;

            /// <summary>
            /// The band a ranged enemy tries to hold. Closer than the min and it backs away;
            /// farther than the max (also its cast range) and it closes in; inside the band it
            /// holds and strafes rather than standing dead still.
            /// </summary>
            public const float RangedPreferredMinRange = 4.5f;
            public const float RangedPreferredMaxRange = 7.5f;

            /// <summary>
            /// Seconds the aim is telegraphed before the bolt fires. This is the player's dodge
            /// window - the aim direction is frozen for its entire length, never re-aimed.
            /// </summary>
            public const float RangedTelegraphDuration = 0.6f;

            /// <summary>World width of the telegraph beam, world units.</summary>
            public const float RangedTelegraphWidth = 0.16f;

            /// <summary>Seconds between shots, counted from when a bolt fires.</summary>
            public const float RangedAttackInterval = 1.8f;

            /// <summary>Bolt flight speed, world units per second.</summary>
            public const float RangedProjectileSpeed = 9f;

            /// <summary>Bolt lifetime before it despawns even if it never reaches anything.</summary>
            public const float RangedProjectileLifetime = 3f;

            /// <summary>Fraction of MoveSpeed spent circling the player while holding inside the band.</summary>
            public const float RangedStrafeSpeedFraction = 0.5f;

            /// <summary>
            /// How long it backs off after firing, and how fast.
            ///
            /// ORDINARY BEHAVIOUR, NOT A FLINCH RESPONSE. The Ranged enemy had no reposition at
            /// all - it fired and then stood on cooldown - so there was no post-attack beat for a
            /// denied one to route into. Giving it the kite as its NORMAL habit is what lets a
            /// flinch mean "it lost its shot and gave up ground early" rather than being a bespoke
            /// reaction nothing else in its repertoire matches.
            /// </summary>
            public const float RangedKiteSeconds = 0.85f;
            /// <summary>Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float RangedKiteSpeed = 2.38f * Player.EnemyPace;

            /// <summary>How long the Cinder Stinger's recoil frame holds after a bolt leaves - see
            /// Enemies.RangedVisual.</summary>
            public const float RangedFireFrameSeconds = 0.12f;

            /// <summary>World units per frame of its four-frame scuttle (~0.12 s a frame at
            /// RangedMoveSpeed), and per stride of its two-frame backing-off.</summary>
            public const float RangedStrideFrameUnits = 0.2f;
            public const float RangedKiteStrideUnits = 0.3f;

            // ---- Mortar (the lobber) ----
            //
            // Ranged's opposite temperament: it never closes in, it RUNS. Where Ranged holds a
            // band and strafes, a Mortar spends its whole life backing away from the player and
            // stops only for a moment to lob a shell at where they stood. The shell is not a bolt
            // to sidestep but a patch of ground to leave - it lands, counts down, and goes off -
            // so the threat is the player's own recent path, not a line across the room.

            public const float MortarHp = 75f;

            /// <summary>Retreat speed. Under the player's own, so chasing one down always works -
            /// it just costs the ground the shells are landing on.</summary>
            public const float MortarMoveSpeed = 1.9f * Player.EnemyPace;

            /// <summary>The shell's blast damage, before per-wave scaling.</summary>
            public const float MortarDamage = 9f;

            public const float MortarSize = 0.66f;

            /// <summary>Closer than this and it runs; farther and it drifts sideways, keeping its
            /// distance rather than closing it.</summary>
            public const float MortarFleeRange = 6f;

            /// <summary>Its reach - it only walks TOWARD the player when farther than this.</summary>
            public const float MortarRange = 10f;

            /// <summary>Planted wind-up before a lob. Short - the real dodge window is the fuse on
            /// the ground, not this - but long enough that a finisher has something to deny.</summary>
            public const float MortarTelegraphDuration = 0.45f;

            /// <summary>Seconds between lobs, counted from when a shell leaves.</summary>
            public const float MortarAttackInterval = 2.6f;

            /// <summary>Its recover beat after a lob: backing off, like Ranged's kite.</summary>
            public const float MortarRecoverSeconds = 0.6f;

            /// <summary>Fraction of MoveSpeed spent drifting sideways when not being pressed.</summary>
            public const float MortarDriftSpeedFraction = 0.4f;

            /// <summary>Shell flight: ground speed, clamped to a time range so a point-blank lob
            /// still visibly arcs and a cross-room one doesn't hang in the air forever.</summary>
            public const float MortarShellSpeed = 8f;
            public const float MortarShellMinFlight = 0.55f;
            public const float MortarShellMaxFlight = 1.1f;

            /// <summary>Apex height of the arc, as a fraction of the lob's ground distance, plus
            /// a floor so a short lob still reads as thrown rather than slid.</summary>
            public const float MortarShellApexPerUnit = 0.3f;
            public const float MortarShellMinApex = 1.2f;

            /// <summary>
            /// The fuse on the ground: three groups of red blinks - one, two, three - and then
            /// the blast. A pattern rather than a steady glow or a faster-and-faster flicker
            /// because it COUNTS: a player learns "third group means now" after one shell, and
            /// a count reads at a glance where a rate has to be watched.
            /// </summary>
            public const float MortarBlinkOn = 0.12f;
            /// <summary>Dark between two blinks of the SAME group.</summary>
            public const float MortarBlinkGap = 0.09f;
            /// <summary>Dark between groups - clearly longer than a blink gap, or the groups run
            /// together into six even flashes and the count is lost.</summary>
            public const float MortarGroupGap = 0.32f;

            /// <summary>Blast radius. Small - it is a patch to step out of, not a zone.</summary>
            public const float MortarBlastRadius = 1.1f;

            /// <summary>
            /// Parrying a shell IN FLIGHT: how close its DRAWN position (in the air, not its
            /// ground point) must be to the player - the player swats what they can see.
            /// A deflected shell hops back this far toward the side it came from, over this
            /// long, at this apex, then runs the same fuse in blue against enemies instead.
            /// "A bit", not all the way home: the reward is turning a threat into a trap the
            /// player places, not a guaranteed kill on the mortar.
            /// </summary>
            public const float MortarParryReach = 1.0f;
            public const float MortarDeflectDistance = 2.5f;
            public const float MortarDeflectFlight = 0.45f;
            public const float MortarDeflectApex = 0.8f;

            // ---- the elite: a barrage ----

            /// <summary>
            /// An elite lobs this many shells from one wind-up, this far apart, each aimed at the
            /// player's position at its OWN moment - moving leaves a trail of fuses behind.
            /// Every shell is deflectable on its own. At base tuning a parry turns one per volley
            /// - the window (0.2s) is under the spacing and Parry Stance's cooldown (2.5s) is over
            /// the volley's 1s - but a build with enough cooldown reduction to parry again inside
            /// the volley has EARNED the second deflection. Keep the spacing over the parry window,
            /// or one parry starts turning two shells for free.
            /// </summary>
            public const int MortarBarrageShells = 3;
            public const float MortarBarrageSpacing = 0.5f;

            // ---- the flame: the answer to being rushed ----

            /// <summary>
            /// The mortar's only close-range move, and it never goes LOOKING for it: the flame
            /// fires only when the player has come within this range. Then 15s before it will
            /// again - one rush gets answered, and the fight after that is back to the lob.
            /// The cooldown is spent at the WIND-UP, so a flinch that denies it still costs it.
            /// </summary>
            public const float MortarFlameTriggerRange = 2.4f;
            public const float MortarFlameCooldown = 15f;
            public const float MortarFlameWindup = 0.7f;   // was 0.4 - the cone on the floor needs time to read (2026-11-12)
            public const float MortarFlameSeconds = 2f;
            public const float MortarFlameRange = 3f;
            public const float MortarFlameHalfAngle = 28f;
            /// <summary>The flame's cone fills from both ends - out from the jaws, in from the far edge - meeting this
            /// share of the way out as it ignites, then stays lit while it burns (the user's picks 2026-11-20, mock
            /// UR8MF7MKmfCamVdgX6mGp3: the Brute's tell language).</summary>
            public const float MortarFlameTellMeet = 0.65f;
            /// <summary>How long a landing blow's flash takes to fade off a floor tell (BlastTell).</summary>
            public const float TellFlashSeconds = 0.22f;

            // The flame does NOT turn (the user's call, 2026-10-25): it holds the line it was aimed
            // along when the wind-up began, and the player escapes by stepping out of the side.

            /// <summary>Damage per second as a multiple of the shell's damage, dealt in ticks.
            /// Standing in the whole 2s costs about two shells.</summary>
            public const float MortarFlameDpsMul = 1f;
            public const float MortarFlameTickSeconds = 0.2f;

            // ---- Armor: a shield-style absorb pool in front of HP ----
            //
            // BASIC is the default state of any enemy kind (see EnemyKind's own note) - it starts
            // with none and grows one bar every ArmorGrowthFloors floors. ELITE starts with a full
            // extra HP's worth from floor 1 and grows at the same rate on top of that. Both are
            // sized off the enemy's own (post-wave-scaling) max HP, not a flat number, so armor
            // stays meaningful relative to a body that is also getting tankier every wave.

            /// <summary>How many floors between each Basic/Elite armor bar grant.</summary>
            public const int ArmorGrowthFloors = 20;

            /// <summary>One armor bar's absorb capacity, as a fraction of the enemy's own max HP.</summary>
            public const float ArmorBarFraction = 0.5f;

            /// <summary>
            /// Elite's baseline armor from floor 1, as a fraction of its own max HP - before any
            /// of the per-floor growth every kind gets on top. 1.0 = a full extra HP bar's worth
            /// of absorb before real health starts taking hits at all.
            /// </summary>
            public const float EliteArmorFraction = 1.0f;

            // ---- the ELITE TIER ----
            //
            // Elite is a TIER, not a kind. It layers on top of whichever archetype was rolled, so
            // an elite Ranged and an elite Dasher are both expressible - which they were not while
            // Elite occupied its own EnemyKind slot and quietly served as the plain melee enemy.
            //
            // What it grants is deliberately NOT just bigger numbers:
            //
            //   FLINCHES NORMALLY. An elite is interrupted by Medium and Heavy exactly as anything
            //   else is. Denying a player the one tool that answers a wind-up would make elites
            //   read as unfair rather than tough.
            //
            //   RESISTS DISPLACEMENT. Pull, push and knockback do not move it. So Heavy still
            //   stops an elite's attack, it just does not shove it - the interrupt survives, the
            //   repositioning does not, and Undertow cannot gather elites into a pile.
            //
            //   GETS A SECOND ATTACK PATTERN, on top of whatever its kind already does.

            /// <summary>Elite HP as a multiple of its kind's own baseline.</summary>
            public const float EliteHpMul = 2.0f;

            /// <summary>Elite damage as a multiple of its kind's own baseline.</summary>
            public const float EliteDamageMul = 1.4f;

            /// <summary>Elite draw scale, so the tier reads before it is in range to matter.</summary>
            public const float EliteSizeMul = 1.2f;

            // ---- Turret (the stationary beam) ----
            //
            // The third archetype, and the odd one out: it never moves and never picks a spot -
            // EnemyFactory drops it anywhere on the floor, edges included. Where Bomb and Ranged
            // both commit to a telegraphed, dodgeable attack, Turret trades that off entirely -
            // its beam is neither telegraphed nor dodgeable by distance, only by line of sight, so
            // it has to hit far softer per second than anything the player can see coming.

            /// <summary>Turret starting HP, before per-wave scaling. Dies fast once you reach it - it can never retreat or juke.</summary>
            public const float TurretHp = 105f;

            /// <summary>Visual + collider diameter of a turret, world units. Bigger than Ranged - it has to read as a target from across the arena.</summary>
            public const float TurretSize = 0.85f;

            /// <summary>
            /// Effectively unlimited - deliberately larger than the arena's own diagonal
            /// (2 * sqrt(12^2 + 7^2) =~ 27.8 at the default half-extents) so distance is never
            /// what stops the beam. Only <see cref="EnemyController.HasLineOfSight"/> does.
            /// </summary>
            public const float TurretRange = 40f;

            /// <summary>
            /// Beam damage per second, before per-wave scaling. Deliberately under Ranged's
            /// effective DPS (7 dmg / 1.8s =~ 3.9) even though Turret's beam cannot be dodged by
            /// moving away - the only counterplay is breaking line of sight or killing it, so the
            /// per-second cost has to stay low enough that both of those read as optional rather
            /// than mandatory.
            /// </summary>
            public const float TurretDamagePerSecond = 3f;

            /// <summary>
            /// Seconds between beam ticks. Matches the burn/bleed tick cadence in StatusEffects
            /// on purpose - the player already reads that rhythm as "steady damage over time".
            /// </summary>
            public const float TurretTickInterval = 0.5f;

            /// <summary>
            /// How long the beam spins up before it engages.
            ///
            /// The Turret had no telegraph at all - the beam was simply on whenever line of sight
            /// held - which made it the one enemy with nothing to interrupt. A flinch has to have
            /// something to deny, and a continuous effect denies nothing.
            /// </summary>
            public const float TurretChargeDuration = 0.7f;

            /// <summary>How long a denied Turret is off the air. It cannot gain space by moving,
            /// so its "reposition" is the beam having to spin up again from cold.</summary>
            public const float TurretRecoverSeconds = 1.4f;

            /// <summary>World width of the beam's visual, world units.</summary>
            public const float TurretBeamWidth = 0.12f;

            /// <summary>
            /// THE BEAM CHASES (the user's call, 2026-11-02): it is no longer welded to the player.
            /// Its end is a point that follows them at this fraction of Player.MoveSpeed, so a
            /// player on the move kites it and one who stops is caught - a constant threat, never
            /// a free tick. Above EyeSlowMul's slowed pace would trap a slowed player: keep it under.
            /// </summary>
            public const float TurretTrackFraction = 0.75f;
            public const float TurretTrackSpeed = Player.MoveSpeed * TurretTrackFraction;

            /// <summary>How near the beam's line (eye to its end) a body has to be for a tick to land.</summary>
            public const float TurretBeamHitRadius = 0.35f;

            /// <summary>
            /// THE SAFE ZONE (the user's report, 2026-10-22: fireballs swept them on arrival). No
            /// body spawns within this of the player - the first wave round the entry, and every
            /// one that trickles in later round wherever they stand. Overrides any smaller per-kind
            /// minimum below.
            /// </summary>
            public const float SafeSpawnRadius = 6f;
            /// <summary>Seconds after the floor's first body arrives in which nothing STARTS an
            /// attack (bodies still move) - the player is never hit before they could act.</summary>
            public const float EntryGraceSeconds = 1.5f;

            /// <summary>
            /// Minimum distance from the player a Turret is allowed to spawn, world units. It can
            /// land anywhere else on the floor, but "anywhere" still excludes appearing already
            /// mid-beam on someone who hasn't moved yet.
            /// </summary>
            public const float TurretMinPlayerDistance = 3.5f;

            // ---- Dasher (the hit-and-run striker) ----
            //
            // The fourth archetype, and the first that is dangerous up close on its own terms
            // rather than by walking into you (Bomb) or standing there swinging (Elite). It pays
            // for a blinding dash with fragility and total commitment either side of it: two tells
            // you can read, a frozen-line charge that whiffs if you stepped off it, then standing
            // spent where it stopped, then a retreat that buys it nothing but distance.

            /// <summary>Dasher starting HP, before per-wave scaling - the low end of the roster, on purpose.</summary>
            public const float DasherHp = 75f;

            /// <summary>Visual + collider diameter of a Dasher, world units. Small and quick-reading.</summary>
            public const float DasherSize = 0.58f;

            /// <summary>Normal chase speed, before it commits to a charge.
            /// Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float DasherApproachSpeed = 1.96f * Player.EnemyPace;

            /// <summary>Retreat speed after the attack (landed or missed).
            /// Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.</summary>
            public const float DasherEvadeSpeed = 3.15f * Player.EnemyPace;

            // THE ATTACK IS AN L (the user's reference clip, 2026-10-18): a short dash SIDEWAYS
            // that lines it up with the player, a beat braced, then a dash straight THROUGH where
            // the player stood - one bite as it passes - and it stands spent where it stopped.
            // Both dashes hurt anything they pass through (the user's call). It replaced a charge
            // that stopped for a 3-5 hit combo.

            /// <summary>Distance at which an approaching Dasher stops and begins its attack.</summary>
            public const float DasherEngageRange = 3.2f;

            /// <summary>
            /// The line-up dash ends level with the player on whichever axis it is already further
            /// along, this far out (clamped to the band) - the reference's brute stayed about two
            /// units to the player's side.
            /// </summary>
            public const float DasherLineUpMin = 2f;
            public const float DasherLineUpMax = 3f;

            /// <summary>A line-up shorter than this is skipped: it is already lined up, and goes
            /// straight to the charge's tell.</summary>
            public const float DasherLineUpSkip = 0.5f;

            /// <summary>The line-up's tell as a share of the charge's (0.3 s of 0.5 at base, the
            /// reference's wind-up), floored at TelegraphMinSeconds.</summary>
            public const float DasherLineUpTellShare = 0.6f;

            /// <summary>Seconds it stands braced after the line-up, before the charge's tell.</summary>
            public const float DasherBracedSeconds = 0.35f;

            /// <summary>Speed of both dashes. The reference measures about this; the old rush was 7.</summary>
            public const float DasherDashSpeed = 15f;

            /// <summary>How far past the frozen point the charge carries - it goes THROUGH you.</summary>
            public const float DasherRushPast = 1.5f;

            /// <summary>Backstop on either dash, in case its end is never reached.</summary>
            public const float DasherDashMaxSeconds = 0.6f;

            /// <summary>
            /// Seconds the charge's tell holds. The end point is frozen the MOMENT this starts - the
            /// player gets the whole window watching a committed, known line. Kept at 0.5 against
            /// the reference's 0.3: at 15 u/s this is the one that has to be stepped off.
            /// </summary>
            public const float DasherTelegraphDuration = 0.5f;

            /// <summary>The bite a dash lands on whatever it passes through, once per dash, before
            /// per-wave scaling: the old combo's average (4 hits of 6).</summary>
            public const float DasherBiteDamage = 24f;

            /// <summary>A dash bites a body whose centre its own centre passes within this of.</summary>
            public const float DasherBiteReach = 0.6f;

            /// <summary>Seconds it stands spent where the charge ended, hit or miss - the window to
            /// punish it. Then the retreat.</summary>
            public const float DasherSpentSeconds = 0.8f;

            /// <summary>Visual: the Bite frame's hold after a bite lands, and the lope's distance
            /// per frame.</summary>
            public const float DasherBiteFrameSeconds = 0.12f;
            public const float DasherStrideFrameUnits = 0.25f;

            /// <summary>Visual: how long a dash's wind lies on the floor after the dash ends.</summary>
            public const float DasherTrailFadeSeconds = 0.7f;

            /// <summary>Seconds spent retreating before the Dasher is willing to approach again.</summary>
            public const float DasherEvadeDuration = 0.9f;

            // ---- Gargoyle (the hazard watcher) ----
            //
            // The first of a planned trio of HAZARD enemies. The family rule: they do not damage
            // the player themselves - the elite's landing slam is the one exception, see below -
            // and instead control the fight by controlling the PLAYER. A basic Gargoyle is a
            // STATIONARY perch, placed anywhere on the floor like a Turret rather than walked in
            // from the edge: it never chases and never swings, and it never carries armor (see
            // EnemyDef.NeverArmored), so it is fought through raw HP alone. Its whole threat is
            // charging for something combat never otherwise costs - standing still is free
            // everywhere else in this game.
            //
            // SIGHT-GATED, NOT PROXIMITY-GATED - the one rule that sets this family apart from
            // every other kind's telegraph. Bomb/Ranged/Chaser/Dasher all commit the moment a
            // telegraph starts and only the target's death cancels it early; a Gargoyle's eyes
            // have to keep seeing you, so losing line of sight mid-glow cancels it outright (see
            // EnemyController.UpdateGargoyle). "After they see the player" is the trigger, so
            // losing sight has to be able to un-trigger it - that is the family's identity, not a
            // shortcut taken building it.

            /// <summary>High, deliberately - well above Chaser's 185, since nothing about this
            /// kind threatens you into disengaging. The HP pool is the whole cost of ignoring it.</summary>
            public const float GargoyleHp = 260f;

            /// <summary>Visual + collider diameter, world units - the biggest body in the roster,
            /// so a perched Gargoyle reads as monumental rather than merely large.</summary>
            public const float GargoyleSize = 1.3f;

            /// <summary>How long the eyes glow before the root lands. The one number the brief
            /// named directly.</summary>
            public const float GargoyleTelegraphDuration = 3f;

            /// <summary>
            /// Effectively unlimited, the same reasoning as TurretRange: a stationary watcher's
            /// reach is bounded by what it can SEE, not by distance. Shared by the basic's
            /// root-eligibility check and the elite's flight trigger - both ask "do I currently
            /// see them", never "are they close enough".
            /// </summary>
            public const float GargoyleSightRange = 40f;

            /// <summary>How long the player is rooted once a glow completes - basic or elite
            /// alike, since the elite's version differing only in radius and damage is what makes
            /// it a wider slam rather than a second, unrelated effect.</summary>
            public const float GargoylePetrifySeconds = 2f;

            /// <summary>After a Watcher's root ends, the player cannot be rooted again for this long,
            /// and no root extends one already holding (StatusEffects.TryRoot) - two Watchers could
            /// root a player back to back (the user's call, 2026-10-25).</summary>
            public const float GargoyleRootGraceSeconds = 1f;

            /// <summary>Cooldown before a basic Gargoyle may glow again, after landing a root OR
            /// being flinched out of one.</summary>
            public const float GargoyleRecoverSeconds = 2f;

            /// <summary>Minimum distance from the player a Gargoyle is allowed to spawn - placed
            /// like a Turret, not walked in from the edge, so it needs the same "not already
            /// active on someone who has not moved yet" floor as TurretMinPlayerDistance.</summary>
            public const float GargoyleMinPlayerDistance = 4f;

            // ---- the elite: a mobile slam instead of a stationary gaze ----
            //
            // ONLY THE ELITE FLIES, AND ONLY THE ELITE DEALS DAMAGE. Every cycle - not just its
            // first sighting - it leaves its perch, flies to wherever it last saw the player,
            // lands, glows, and slams an AoE root before settling and repeating. This is
            // ElitePattern.Descent, and it is the one elite pattern in the game NOT gated by
            // ElitePatternDue/EliteEvery: every activation is the pattern, not merely every so
            // often, because a Gargoyle with the tier is a genuinely different fight throughout,
            // not a stronger version of the same one.
            //
            // GargoyleDamage IS READ ONLY BY THE ELITE'S LANDING SLAM. The basic's root never
            // calls Health.Take at all, so - unlike every other kind, where EliteDamageMul simply
            // scales a baseline every tier already uses - the basic living at "zero damage" is
            // not expressed as zero in this field. It is expressed by the basic never spending it.

            /// <summary>The elite's landing-slam damage, before EliteDamageMul and floor scaling
            /// - both already apply here through the same pipeline every other kind uses.</summary>
            public const float GargoyleDamage = 18f;

            /// <summary>Radius of the elite's landing slam, world units - meaningfully wider than
            /// the basic's implied point-target root, since this is the pattern's whole point.</summary>
            public const float GargoyleAoeRadius = 2.2f;
            /// <summary>The slam's ring fills from both ends, meeting this share of the way out as it lands; it
            /// replaced the creeping cracks (the user's picks 2026-11-20, mock UR8MF7MKmfCamVdgX6mGp3).</summary>
            public const float GargoyleTellMeet = 0.65f;

            /// <summary>
            /// Flight speed during the elite's swoop - a flat constant read directly rather than
            /// through the ordinary MoveSpeed/FloorDifficulty.Speed pipeline, the same choice
            /// DasherDashSpeed already makes and for the same reason: the target is frozen the
            /// moment the flight commits, so the player dodges by moving BEFORE that moment, not
            /// by outrunning the flight once it is under way. Deliberately fast.
            ///
            /// Cut 30% alongside every other enemy speed and the player's own - see Player.MoveSpeed.
            /// </summary>
            public const float GargoyleFlySpeed = 6.3f * Player.EnemyPace;

            /// <summary>Safety backstop on the flight itself, sized against the worst case - a
            /// swoop across the full arena diagonal (~27.8 units) at GargoyleFlySpeed, with
            /// headroom - in case the frozen point is somehow never reached.</summary>
            public const float GargoyleFlyMaxSeconds = 4f;

            /// <summary>Cooldown before the elite may swoop again, after its slam lands OR it is
            /// flinched out of a flight or a glow.</summary>
            public const float GargoyleEliteRecoverSeconds = 1.5f;

            // ---- Booster (the second hazard: the Green Lion) ----
            //
            // NEVER ATTACKS THE PLAYER, AT ALL - not even the AoE exception Gargoyle's elite
            // carries. Stationary, like Gargoyle's basic form, and never armored (see
            // EnemyDef.NeverArmored) for the same reason: it is fought through raw HP, and being
            // able to flinch its channel is the only counterplay this family ever offers.
            //
            // ITS THREAT IS ENTIRELY INDIRECT (redesigned 2026-10-19, the user's calls): it draws
            // breath for its telegraph and ROARS at the ally it picked - within BoosterPickRadius,
            // in sight, NON-ELITES FIRST, then the biggest wave budget, then the nearest (never
            // another Booster, never a Gargoyle - see EnemyController.FindBoosterCandidate). A
            // basic ally gains its OWN kind's elite attack pattern, with no stat change; an elite
            // ally (picked only when no basic is in reach) has its attacks come round faster
            // (BoosterEliteTempo, BoosterEliteTelegraphMul). Either way the buff is PERMANENT ON
            // THE TARGET - killing the lion afterwards does not undo it - and the lion lies spent
            // until that ally dies. The boosted ally carries green motes rising off it.
            //
            // THE ELITE roars two allies to power at once and keeps two (BoosterEliteSlots),
            // roaring again when one dies. Read straight off the Elite bool, as Bubbles' elite is.

            /// <summary>Lowish, on purpose - this is a priority-kill support unit, not a tank.
            /// Letting it survive is what costs a fight, not clearing it.</summary>
            public const float BoosterHp = 70f;

            /// <summary>Visual + collider diameter, world units.</summary>
            public const float BoosterSize = 1.2f;

            /// <summary>How long the statue channels before the buff lands on its chosen ally.</summary>
            public const float BoosterTelegraphDuration = 2.5f;

            /// <summary>How far from the lion an ally may be to be picked (the user's call,
            /// 2026-10-19, chosen against the floor drawn to scale - 7 is the lion's half of the
            /// room, not all of it). Sight-gated as well. Read off EnemyDef.AttackRange too.</summary>
            public const float BoosterPickRadius = 7f;

            /// <summary>Boosted allies an ELITE lion keeps at once (a basic keeps one).</summary>
            public const int BoosterEliteSlots = 2;

            /// <summary>Cooldown before the statue may cast again - after a successful cast fails
            /// to find a live target (rare), or after its current ally finally dies.</summary>
            public const float BoosterRecoverSeconds = 2.5f;

            /// <summary>Minimum distance from the player a Booster is allowed to spawn - placed
            /// like a Turret or a Gargoyle, not walked in from the edge.</summary>
            public const float BoosterMinPlayerDistance = 4f;

            /// <summary>An ELITE ally's boost, since its kind's attack pattern is already its own:
            /// its attack cooldowns run this many times as fast (EnemyController.AttackTempo).</summary>
            public const float BoosterEliteTempo = 1.35f;

            /// <summary>An ELITE ally's boost: its wind-ups (TelegraphDuration) are this long,
            /// never under TelegraphMinSeconds.</summary>
            public const float BoosterEliteTelegraphMul = 0.8f;

            /// <summary>Chance a floor's Booster comes as an ELITE, rolled from its own seed so the
            /// rest of the wave's draw is untouched.</summary>
            public const float BoosterEliteChance = 0.25f;

            /// <summary>
            /// THE ACCOUNT-PROGRESSION GATE. CharacterProfile.BestFloor is the deepest floor this
            /// character has EVER reached, across every run - already exactly "how far has this
            /// player proven they can go", so it is reused rather than inventing a second
            /// experience stat. Below this, the Booster never spawns at all: a brand-new account's
            /// early floors stay exactly as tuned, and this curveball is reserved for a player who
            /// has already shown they can handle deeper water finding the early floors of a fresh
            /// run trivial.
            /// </summary>
            public const int BoosterUnlockBestFloor = 40;

            /// <summary>The other half of "earlier rounds": even an eligible account stops seeing
            /// it past this floor, since deep floors already have plenty going on without it.</summary>
            public const int BoosterMaxFloor = 15;

            /// <summary>Chance an ELIGIBLE floor actually rolls a Booster, the same "does this
            /// feature appear at all" shape Hazards.ColumnsFloorChance already uses - always
            /// appearing on every early floor would make it predictable furniture rather than a
            /// curveball.</summary>
            public const float BoosterFloorChance = 0.35f;

            // ---- Bubbles (the third hazard: the Drowned Bell) ----
            //
            // The last of the trio, and structurally Booster's twin: stationary, never armored,
            // never attacks the player, channels for a bit before doing something to a chosen
            // ally rather than to you. What it grants is different in kind rather than in
            // degree - not an attack pattern or a damage bump, but IMMUNITY: a bubbled enemy
            // takes nothing at all, from anything, until a WEAPON ART breaks it (see
            // EnemyController.ApplyBubble and DamageInfo.IsFinisher). Redesigned 2026-10-19 (the
            // user's calls): it shields the unbubbled enemy NEAREST THE PLAYER that it can see,
            // other than itself; bubbles never stack; its elite bubbles itself as well. Ordinary INTRODUCTION rules
            // rather than Booster's account-progression gate - nothing about this mechanic was
            // asked to be reserved for veteran accounts, so it follows Gargoyle's own shape
            // instead: unlocked by FLOOR depth alone, scaling in the same way.

            /// <summary>Lowish, on purpose, the same reasoning as BoosterHp - this is a
            /// priority-kill support unit, and an active bubble is disruptive enough on its own
            /// that a long fight to reach the statue would compound it rather than balance it.</summary>
            public const float BubblesHp = 65f;

            /// <summary>Visual + collider diameter, world units.</summary>
            public const float BubblesSize = 1.2f;

            /// <summary>How long the statue channels before the bubble lands on its chosen ally -
            /// the same duration as Booster's own cast, per the brief's own "just like the
            /// others".</summary>
            public const float BubblesTelegraphDuration = 2.5f;

            /// <summary>Read off EnemyDef.AttackRange only - the pick has NO range limit (the user's
            /// call): it is the enemy nearest the player, sight-gated.</summary>
            public const float BubblesCastRange = 40f;

            /// <summary>Cooldown before the statue may cast again - after a successful cast fails
            /// to find a live target (rare), after its current bubble POPS, or after its bubbled
            /// ally dies some other way.</summary>
            public const float BubblesRecoverSeconds = 2.5f;

            /// <summary>Minimum distance from the player a Bubbles is allowed to spawn - placed
            /// like the rest of this family, not walked in from the edge.</summary>
            public const float BubblesMinPlayerDistance = 4f;

            /// <summary>First floor a Bubbles can appear - one floor later than Gargoyle's own,
            /// since it is the more advanced mechanic of the two sight-gated statues to face
            /// first.</summary>
            public const int BubblesFromFloor = 6;

            /// <summary>First floor a Mortar can appear - after Ranged and Dasher, so the player
            /// has met "something shoots at you" and "something runs from you" apart before
            /// meeting the thing that does both.</summary>
            public const int MortarFromFloor = 4;

            // ---- the elite: a more resilient bubble, not a different one ----
            //
            // UNLIKE its two siblings, Bubbles DOES carry an elite tier - it is in
            // WaveComposer.EliteKinds and draws the floor's elite share like any ordinary kind. What
            // the tier grants is read directly off the Elite bool in ResolveBubbles rather than
            // declared as an EnemyDef.Elite pattern, because there is no distinct extra ACTION to
            // name: a basic and an elite Bubbles perform the identical channel-then-bubble cycle,
            // and the only difference is how many finishers the result takes to break - the same
            // "read Elite directly, no ElitePattern needed" shape Gargoyle's own Elite check uses
            // for its fly-vs-stand fork, just here it is a number rather than a mechanism.

            /// <summary>Walls on an elite's bubble: a Light or Medium weapon art breaks one, a Heavy
            /// breaks the whole bubble at once (the user's call). The elite blows two - one on an
            /// ally and one on itself - and nothing stacks.</summary>
            public const int BubblesEliteCharges = 2;

            // ---- Maelstrom (the diver; the user's design 2026-11-20, mock AeFpbH6KKevKh6F9F6bURn) ----
            //
            // A figure of water that DIVES into the floor, follows the player beneath it as a ripple
            // (untouchable down there, never out of sight), marks a ring UNDER them and bursts up in a
            // whirlpool that hits everything inside it - then stands surfaced, open to hits, before it
            // drains away again. The whirlpool is drawn, never a pull: enemies never move the player.

            public const float MaelstromHp = 120f;
            public const float MaelstromSize = 0.9f;
            /// <summary>The whirlpool's blow, before the floor's scaling.</summary>
            public const float MaelstromDamage = 11f;
            /// <summary>The whirlpool's radius (the ring on the floor is this, drawn), and an elite's.</summary>
            public const float MaelstromRadius = 1.5f;
            public const float MaelstromEliteRadius = 1.9f;
            /// <summary>The ring's wind-up from band 1 (band 0 x MaelstromTellBandZeroMul), before the
            /// floor's scaling - the read is the ring under your feet.</summary>
            public const float MaelstromTelegraphDuration = 0.9f;
            public const float MaelstromTellBandZeroMul = 1.22f;
            /// <summary>Seconds draining into the floor, and pouring back up as it erupts.</summary>
            public const float MaelstromDiveSeconds = 0.45f;
            public const float MaelstromRiseSeconds = 0.5f;
            /// <summary>Surfaced after the whirlpool - the window to hit it (band 4: the short one).</summary>
            public const float MaelstromUpSeconds = 1.4f;
            public const float MaelstromUpSecondsBand4 = 1.0f;
            /// <summary>Its speed beneath the floor (band 4: the fast one), before the floor's speed scaling.</summary>
            public const float MaelstromTravelSpeed = 3.2f * Player.EnemyPace;
            public const float MaelstromTravelSpeedBand4 = 4.2f * Player.EnemyPace;
            /// <summary>Under the floor it marks the ring once this close, or after this long chasing.</summary>
            public const float MaelstromMarkRange = 0.6f;
            public const float MaelstromChaseSeconds = 3f;
            /// <summary>Waiting for an attack turn beneath the floor, it circles at this distance.</summary>
            public const float MaelstromWaitRange = 2.2f;
            /// <summary>Seconds surfaced between its first arrival (or a whirlpool) and its next dive.</summary>
            public const float MaelstromAttackInterval = 1.6f;
            /// <summary>The ring the whirlpool's knockback pushes out with.</summary>
            public const float MaelstromKnockback = 2.5f;
            /// <summary>The SECOND eruption (band 3 and elites): this long after the first, under where
            /// the player stands then, this big, at this share of the blow.</summary>
            public const float MaelstromSecondDelay = 0.6f;
            public const float MaelstromSecondRadius = 1.0f;
            public const float MaelstromSecondDamageFraction = 0.6f;
            /// <summary>Band 2: the whirlpool leaves wading water (Hazards.WaterPit - it soaks) this big for this long.</summary>
            public const float MaelstromPoolSize = 2.2f;
            public const float MaelstromPoolSeconds = 3f;
            /// <summary>Band 1: the ring follows the player until this long before it erupts, then locks.</summary>
            public const float MaelstromRingLockSeconds = 0.35f;
            public const int MaelstromFromFloor = 6;
        }

        /// <summary>
        /// ENEMY BANDS (Core.RunFormat.EnemyBand, Enemies/EnemyController.Bands.cs; the user's
        /// go-ahead 2026-10-25). The Short Descent - the players' run - steps a band after EVERY
        /// MINI-BOSS (10 / 20 / 30 / 40): five bands of ten floors, about one heat tier each, so
        /// something new arrives every ~12 minutes. Classic (internal) at the same DEPTH: 20/40/60/80.
        ///
        ///   band 0  floors  1-10  every kind as authored - the place to learn them
        ///   band 1  floors 11-20  THEY AIM: leading shots, the Stinger's missile, the Brute's lunge
        ///   band 2  floors 21-30  NEW MOVES: one per kind
        ///   band 3  floors 31-40  VETERANS: every basic carries its elite's move
        ///   band 4  floors 41-49  THE STRONGEST: each kind's sharpest form (50 is the final avatar)
        ///
        /// A behaviour that arrives with depth reads its FromBand here and EnemyController.Band,
        /// never the floor. Elites take every band's behaviours too.
        /// </summary>
        public static class EnemyBands
        {
            /// <summary>The floors AFTER which each band begins.</summary>
            public static readonly int[] ShortEdges = { 10, 20, 30, 40 };
            public static readonly int[] ClassicEdges = { 20, 40, 60, 80 };

            /// <summary>Mini-bosses in the Short Descent (RunFormat.BossBand, the user's calls): through
            /// this floor a boss fights at the enemy band; after it, the enemy band +1, or +2 (once a run)
            /// at BossBandTwoChance, never above ShortBossCapBelowTop; from ShortBossTopFrom always the
            /// top band. The avatar floors band their own way.</summary>
            public const int ShortBossPlainThrough = 10;
            public const int ShortBossTopFrom = 40;
            public const int ShortBossCapBelowTop = 3;
            public const float BossBandTwoChance = 0.5f;

            // ---- the Wreathe (the user's picks, group 5) - each ADDS to the bands before it ----

            /// <summary>Band 1: its voice LEADS the player (Tuning.Boss.VoiceLeadMax).</summary>
            public const int WreatheLeadFromBand = 1;
            /// <summary>Band 2: one note of each phrase is SILENT - sung unseen, only a faint ring at
            /// the slice for anyone who cannot hear it. It sends no voice on that note.</summary>
            public const int WreatheSilentFromBand = 2;
            /// <summary>Band 3: some phrases are answered BACKWARDS - its hood turned away through the
            /// breath is the tell, every time.</summary>
            public const int WreatheBackwardsFromBand = 3;
            public const float WreatheBackwardsChance = 0.5f;
            /// <summary>Band 4: the call at the faster tempo (Tuning.Boss.CallNoteSecondsFast).</summary>
            public const int WreatheFastCallFromBand = 4;

            /// <summary>Medusa (the user's picks, group 5): from band 1 she breaks the pillar the
            /// player hides behind (it was a random one); from 2 her crown spits VENOM through the
            /// tell; from 3 stones fall DURING the tell too; from 4 she LOOKS TWICE a cycle.</summary>
            public const int MedusaBreaksYoursFromBand = 1;
            public const int MedusaVenomFromBand = 2;
            public const int MedusaTellDebrisFromBand = 3;
            public const int MedusaLooksTwiceFromBand = 4;

            /// <summary>Viriditas (the user's pick, "the grove fights back"): from band 1 it stomps
            /// 1 to 4 times at random; from 2 sap spreads to three times its size; from 3 beetles
            /// crawl out of each broken tree; from 4 the Bloom comes every cycle, enraged or not.</summary>
            public const int ViriditasRandomStompsFromBand = 1;
            public const int ViriditasThickSapFromBand = 2;
            public const int ViriditasAddsFromBand = 3;
            public const int ViriditasBloomAlwaysFromBand = 4;

            /// <summary>Mercurius (the user's pick, "tide first"): from band 1 a ring of tide in every
            /// pattern, to parry; from 2 the recovery is a second shorter; from 3 it may switch to
            /// another sequence at a regroup; from 4 two tides a pattern.</summary>
            public const int MercuriusTideFromBand = 1;
            public const int MercuriusShortRecoveryFromBand = 2;
            public const int MercuriusSwitchFromBand = 3;
            public const int MercuriusTwoTidesFromBand = 4;

            /// <summary>Icarus (the user's pick, "the dance"): from band 1 strings a blow longer; from 2 the
            /// dance (three dives, closing in); from 3 the well pulls harder and he FANS in every pause; from 4
            /// the dance twice as often and a fan mid-string once a string.</summary>
            public const int IcarusLongerStringsFromBand = 1;
            public const int IcarusDanceFromBand = 2;
            public const int IcarusFanFromBand = 3;
            public const int IcarusHarderWellFromBand = 3;
            public const int IcarusDanceTwiceFromBand = 4;
            public const int IcarusFanMidStringFromBand = 4;

            /// <summary>Fortuna, by band 0..4 (the user's calls, 2026-11-02; the numbers mine). Cups in the shell
            /// game; its swaps; how far they wander (band 2 on, round the arena); the last-second switch (band 3
            /// on); the wheel's balls and whether it reverses; a cheat's chance a game; how often the TELL
            /// changes (0 never, 1 each deal, 2 also when caught, 3 every other cheat, 4 every cheat); FAKE tells
            /// (band 4); the enrage's armour damage and SPEED (her whole fight); the bikini at the top bands.</summary>
            public static readonly int[] FortunaCups = { 3, 4, 4, 4, 5 };
            public static readonly int[] FortunaSwaps = { 5, 6, 7, 8, 9 };
            public static readonly float[] FortunaSwapSpeed = { 1f, 1.1f, 1.2f, 1.3f, 1.45f };
            public const int FortunaWanderFromBand = 2, FortunaSwitchFromBand = 3, FortunaHouseFromBand = 2;
            public static readonly int[] FortunaBalls = { 1, 1, 1, 2, 2 };
            public const int FortunaReverseFromBand = 2;
            public static readonly float[] FortunaCheatChance = { 0.25f, 0.35f, 0.45f, 0.55f, 0.65f };
            public static readonly int[] FortunaTellShuffle = { 0, 1, 2, 3, 4 };
            public const int FortunaFakesFromBand = 4;
            public const float FortunaFakeChance = 0.35f;
            public static readonly float[] FortunaEnragedSpeed = { 1f, 1.1f, 1.2f, 1.35f, 1.5f };
            /// <summary>Band 1 on she throws a spread mid-shuffle.</summary>
            public const int FortunaThrowsWhileShufflingFromBand = 1;

            // ---- band 1: they aim (leading shots and the missile: Tuning.EnemyAi) ----

            /// <summary>The Brute's swing STEPS IN: it starts its tell from this much further out and
            /// lunges the gap over <see cref="BruteLungeSeconds"/> as it swings.</summary>
            public const int BruteLungeFromBand = 1;
            public const float BruteLungeReach = 0.8f;
            public const float BruteLungeSeconds = 0.12f;

            /// <summary>Below BruteLungeFromBand the swing still STEPS IN, this far (the user's call,
            /// 2026-11-09, with the basic's root shifted to a slow): a player walking off a Brute's
            /// tell has to clear its reach plus this. The band-1 lunge is the long version.</summary>
            public const float BruteStepReach = 0.45f;

            /// <summary>Band 0 (and Dross, which fights as band 0): the Brute's wind-up this many times as long
            /// (the user's call, 2026-11-19: melee was punished for even closing in to swing).</summary>
            public const float BruteTellBandZeroMul = 1.25f;

            /// <summary>The Brute's swing covers a CONE, drawn on the floor through the wind-up (the user's
            /// design, 2026-11-20; mock 63aV8dvHryYHutgPKGCKad): this many degrees either side of its aim, out
            /// to its whole reach, step-in included. The aim LOCKS where the player stood at the growl (the
            /// user's pick; BruteConeTurnRate, degrees a second, would turn it toward them instead), so a
            /// step to the side gets out where backing off used to be the only way. Two fills close on each
            /// other - out from the body, in from the far edge - meeting BruteConeMeet of the way out as the
            /// blow lands; then the cone flashes for BruteConeFlashSeconds. The user's picks: 90° wide,
            /// locked, meeting two thirds out.</summary>
            public const float BruteConeHalfAngle = 45f;
            public const float BruteConeTurnRate = 0f;
            public const float BruteConeMeet = 0.65f;
            public const float BruteConeFlashSeconds = 0.22f;

            /// <summary>A lunge stops this far short of the player (fraction of the Brute's plain
            /// reach) - it closes the gap, it never carries the body through them.</summary>
            public const float BruteLungeStopShare = 0.5f;

            // ---- band 2: new moves ----

            /// <summary>The Heart's sweep takes any of the four patterns (there and back too) - an
            /// elite's, until here.</summary>
            public const int HeartPatternsFromBand = 2;
            /// <summary>The cross shot by band (Tuning.Enemy.BombCross*, the user's ladder 2026-11-20): from 1 it
            /// LEADS the throw; from 2 eight arms (the diagonals too); from 3 two throws HeartCrossThrowGap apart,
            /// a cross then a diagonal X; from 4 an arm stopped by a wall bursts once more into a small cross.
            /// The cooldown stretches from 3 and again at 4.</summary>
            public const int HeartCrossLeadFromBand = 1;
            public const int HeartCrossEightFromBand = 2;
            public const int HeartCrossTwoThrowsFromBand = 3;
            public const int HeartCrossReboundFromBand = 4;
            public const float HeartCrossThrowGap = 0.45f;
            public const float HeartCrossCooldownBand3 = 4.2f;
            public const float HeartCrossCooldownBand4 = 4.5f;
            public const float HeartCrossReboundDamage = 0.15f;
            public const float HeartCrossReboundSpeed = 4.5f;
            public const float HeartCrossReboundReach = 1.2f;

            /// <summary>The Maelstrom by band (Tuning.Enemy.Maelstrom*, the user's ladder 2026-11-20): from 1
            /// the ring FOLLOWS the player until MaelstromRingLockSeconds before it erupts; from 2 the
            /// whirlpool leaves wading water; from 3 (veterans: the elite's move) a second, smaller eruption
            /// under where they stepped; from 4 it travels faster and stands surfaced for less.</summary>
            public const int MaelstromFollowFromBand = 1;
            public const int MaelstromPoolFromBand = 2;
            public const int MaelstromSecondFromBand = 3;
            public const int MaelstromFastFromBand = 4;
            /// <summary>The Watcher COMMITS: in the last <see cref="WatcherCommitSeconds"/> of its
            /// tell (its eyes fully lit), breaking its sight no longer saves you - the root lands. Its
            /// reach is its sight (40 units), so a wider root meant nothing (measured 2026-10-25).</summary>
            public const int WatcherCommitFromBand = 2;
            public const float WatcherCommitSeconds = 0.6f;
            /// <summary>The Tempest Eye's beam spins up faster.</summary>
            public const int EyeQuickFromBand = 2;
            public const float EyeChargeMul = 0.7f;
            /// <summary>The Hound's dashes leave a WAKE: small slowing patches (the mire's) along the
            /// line, one every <see cref="HoundWakeEvery"/> units.</summary>
            public const int HoundWakeFromBand = 2;
            public const float HoundWakeEvery = 1.2f;
            public const float HoundWakeRadius = 0.7f;
            public const float HoundWakeSeconds = 2.5f;
            /// <summary>The Green Lion's roar also heals the ally this share of its health.</summary>
            public const int LionHealFromBand = 2;
            public const float LionHealFraction = 0.25f;
            /// <summary>The Drowned Bell's bubble has one more wall.</summary>
            public const int BellWallFromBand = 2;
            /// <summary>The Salamander's shells BOUNCE once - a second, smaller hop along the same line
            /// after the first blast, its own ring drawn as it lands.</summary>
            public const int ShellBounceFromBand = 2;
            public const float ShellBounceDistance = 2.2f;

            // ---- band 3: veterans ----

            /// <summary>Every BASIC carries its elite's move - Brute riposte, Stinger volley, Heart
            /// cluster, Eye mire lob and overcharge, Hound redouble, Salamander barrage, Lion's two
            /// roars, Bell's own bubble - at <see cref="VeteranEveryMul"/> times the elite's interval
            /// where the move has one. The Watcher can't fly (its basic body stands on a plinth), so
            /// a veteran SLAMS WHERE IT STANDS: a player within GargoyleAoeRadius as its tell ends
            /// takes its Damage with the root, the ring cracked round it through the tell (the user's
            /// call). A longer root (x1.5, tried first) held a standing player rooted 60-70% of the
            /// time.</summary>
            public const int VeteranFromBand = 3;
            public const int VeteranEveryMul = 2;

            // ---- band 4: the strongest ----

            /// <summary>A Brute that cannot reach a kiting player THROWS RUBBLE: from
            /// <see cref="RubbleMinBeyondReach"/> past its reach to <see cref="RubbleMaxRange"/>, on its
            /// own cooldown, after a grey line tell, frozen like the Stinger's.</summary>
            public const int BruteRubbleFromBand = 4;
            public const float RubbleMinBeyondReach = 1.5f;
            public const float RubbleMaxRange = 7f;
            public const float RubbleCooldown = 5f;
            public const float RubbleTellSeconds = 0.6f;
            public const float RubbleSpeed = 7f;
            public const float RubbleDamageMul = 0.8f;
            public const float RubbleHitRadius = 0.3f;
            /// <summary>The Stinger's missile SPLITS in two at half its reach, each half turning in
            /// from its own side.</summary>
            public const int MissileSplitFromBand = 4;
            public const float MissileSplitDegrees = 35f;
            /// <summary>The Heart's self-destruct rush starts from this share of its health (20%).</summary>
            public const int HeartRushFromBand = 4;
            public const float HeartRushFraction = 0.3f;
            /// <summary>The Eye's beam SLOWS the player while it holds them.</summary>
            public const int EyeSlowFromBand = 4;
            public const float EyeSlowMul = 0.8f;
            /// <summary>The Hound's charge runs this much further past the player.</summary>
            public const int HoundLongDashFromBand = 4;
            public const float HoundRushPastMul = 2f;
            /// <summary>The Watcher's root also EXPOSES: more damage taken while rooted.</summary>
            public const int WatcherExposeFromBand = 4;
            public const float WatcherExposeVulnerability = 1.15f;
            /// <summary>A roared ally also moves faster (capped below the player like any rush).</summary>
            public const int LionSpeedFromBand = 4;
            public const float LionSpeedMul = 1.2f;
            /// <summary>The Bell recovers faster between bubbles.</summary>
            public const int BellQuickFromBand = 4;
            public const float BellRecoverMul = 0.6f;
            /// <summary>The Salamander's flame reaches further.</summary>
            public const int FlameReachFromBand = 4;
            public const float FlameReachMul = 1.3f;
        }

        /// <summary>
        /// ATTACK TURNS (Enemies/EnemyController.Tokens.cs, 2026-10-25): a pack takes turns. An
        /// enemy needs a TURN from ONE SHARED POOL to START a tell and gives it back as its blow
        /// resolves (plus <see cref="HoldAfterSeconds"/>), on a flinch, a clash, or its death. Shared
        /// across every attacker - the Brute's swing and rubble, the Hound's dash, the Stinger's shot
        /// and missile, the Salamander's lob and barrage, the Brimstone Heart's sweep - because a wave
        /// is ~7 bodies over 8 kinds: what overlaps is a swing, a bolt, a lob and a sweep at once, not
        /// six of one kind (measured over the Short Descent's waves, 2026-10-25). Exempt: the Turret's
        /// beam, the Watcher, the Green Lion, the Drowned Bell, the Salamander's flame (it answers a
        /// rush) and the Heart's self-destruct (its death throes). An elite costs <see cref="EliteCost"/>.
        ///
        /// Deep floors are made dangerous by MORE TOKENS (more blows in the air at once, each still
        /// readable) rather than by shorter tells - so the tell's floor multiplier was raised to
        /// 0.75 with this (Enemy.TelegraphMinMultiplier).
        /// </summary>
        public static class AttackTokens
        {
            public const bool Enabled = true;

            /// <summary>Turns in the shared pool by ENEMY BAND (Core.RunFormat.EnemyBand, 0-4).</summary>
            public static readonly int[] Turns = { 2, 3, 3, 4, 4 };

            /// <summary>What an elite's turn takes from its pool. An elite always gets a turn when
            /// its pool is EMPTY, whatever the pool's size.</summary>
            public const int EliteCost = 2;

            /// <summary>A Dross's turn takes HALF a turn: four of them share two (Tuning.Dross).
            /// Counted in halves (EnemyController.TokenCost).</summary>
            public const float DrossCost = 0.5f;

            /// <summary>Held this long after the blow resolves, so the next tell in the pool cannot
            /// start on the frame this one lands.</summary>
            public const float HoldAfterSeconds = 0.25f;

            /// <summary>The least time between two tells STARTING, of any kind, even with turns free -
            /// a pack that came into reach together never winds up on the same frame.</summary>
            public const float StaggerSeconds = 0.2f;

            /// <summary>Backstop: a token held this long is given back whatever happened (a path
            /// that forgot to release it never starves the pool for the rest of the floor).</summary>
            public const float MaxHoldSeconds = 4f;
        }

        /// <summary>
        /// Enemies that READ THE PLAYER (2026-10-25), and the Stinger's two new shots. Every check
        /// is made at the moment a decision is made (a tell starting, a step chosen), never per
        /// frame against a moving read.
        /// </summary>
        public static class EnemyAi
        {
            // ---- leading aim: the Stinger and the Salamander ----

            /// <summary>From ENEMY BAND <see cref="LeadFromBand"/> (band 0 aims plainly), an ordinary
            /// Stinger or Salamander leads every Nth shot - aimed at where the player WILL be if they
            /// keep moving as they are when the tell starts. An elite leads every shot. The tell's line
            /// is drawn along the led aim, so it still never lies.</summary>
            public const int LeadEvery = 3;
            public const int LeadFromBand = 1;
            /// <summary>How far ahead a lead may reach, world units (a dash read as a sprint would
            /// throw it across the room).</summary>
            public const float LeadMaxDistance = 3f;
            /// <summary>Player speed below which there is nothing to lead (standing still).</summary>
            public const float LeadMinSpeed = 0.4f;
            /// <summary>A led tell's line is drawn in this colour instead of the bolt's orange - the
            /// player learns which shots are aimed ahead of them.</summary>
            public static readonly UnityEngine.Color LeadTellColor = new(1f, 0.92f, 0.45f);

            // ---- the Stinger's homing missile ----

            /// <summary>The missile appears from this ENEMY BAND (0 = from the first floor the
            /// Stinger walks, 1 = after the first band boss).</summary>
            public const int MissileFromBand = 1;
            /// <summary>
            /// The missile is the Stinger's DEFENCE (the user's call): fired when the player comes
            /// within <see cref="MissileTriggerRange"/>, on its own cooldown, to drive them back -
            /// then it kites and its first bolt is ready <see cref="MissileFollowUpSeconds"/> after.
            /// Inside its kiting band (RangedPreferredMinRange 4.5) and well inside the reach, so it
            /// always has room to land.
            /// </summary>
            public const float MissileTriggerRange = 3.5f;
            public const float MissileCooldown = 6f;
            public const float MissileFollowUpSeconds = 1.0f;
            /// <summary>World units of flight before it bursts on its own (the user's numbers).</summary>
            public const float MissileReach = 5f, MissileReachElite = 7f;
            /// <summary>Slow, so it can be outwalked (the player walks 4.6) - and turns slowly, so a
            /// sharp sidestep lets it overshoot.</summary>
            public const float MissileSpeed = 2.6f;
            public const float MissileTurnDegPerSec = 110f;
            /// <summary>Contact radius against the player, and what its blast does there - the ONLY
            /// thing it hurts (cut, it bursts harmlessly; it never hurts enemies).</summary>
            public const float MissileHitRadius = 0.3f;
            public const float MissileDamageMul = 1.3f;
            /// <summary>The missile's tell: the sting swells for this long (no line - it homes).</summary>
            public const float MissileTellSeconds = 0.7f;

            // ---- reacting to the player ----

            /// <summary>A Stinger in reach that sees the player's weapon-art bar open: if its next
            /// shot is this close (cooldown seconds left), it starts its tell NOW, punishing the
            /// commitment; otherwise it backs off for <see cref="BarKiteSeconds"/>.</summary>
            public const float BarPunishWithin = 0.9f;
            public const float BarKiteSeconds = 0.5f;

            /// <summary>Brutes and Hounds HURRY toward a player who cannot walk away - petrified,
            /// stone, or slowed under this move multiplier - at this speed multiplier.</summary>
            public const float HurrySpeedMul = 1.35f;
            public const float HurryWhenSlowerThan = 0.75f;

            /// <summary>A Brimstone Heart in its self-destruct rush runs at where the player is GOING,
            /// this many seconds ahead, capped at <see cref="BombCutOffMax"/> units.</summary>
            public const float BombCutOffSeconds = 0.8f;
            public const float BombCutOffMax = 2.5f;

            // ---- the weapon art: respected while loaded, punished once spent (the user's call) ----
            // The RUSHERS - Brutes and Hounds - only.

            /// <summary>While the player holds a BANKED art: a Brute without a turn hangs this far
            /// past its reach (circling, giving ground if closer), and a rusher asking for a turn finds
            /// <see cref="LoadedTokenCut"/> fewer (never under one) - fewer come in at once.</summary>
            public const float StandoffMargin = 1.0f;
            public const float StandoffBackOffFraction = 0.5f;
            public const float StandoffCircleFraction = 0.3f;

            // ---- THE BRUTE STALKS (the user's design, 2026-11-15, mock-up
            // https://claude.ai/artifact/TDzR6yBMBKae4hh6NBpw3X): a full-sized Brute (normal or
            // elite - never a Dross, which keeps the old rush) holds the STANDOFF by default, not
            // only while an art is loaded; while it waits it HERDS - takes the side of the player
            // with the most open floor, away from its pack - and comes in only on its turn. Crowd it
            // and it SHOVES: a low tell, then its shoulder drives the player back out of reach.

            public const bool BruteStalks = true;
            /// <summary>How often a stalking Brute picks its side again.</summary>
            public const float HerdRepickSeconds = 0.5f;
            /// <summary>How much a Brute prefers the side it is already on (against flip-flopping).</summary>
            public const float HerdStickiness = 0.35f;
            /// <summary>The player inside this of a stalking Brute is crowding it: it shoves.</summary>
            public const float ShoveRange = 1.0f;
            /// <summary>The shove's tell - LOW, where the overhead's (0.35 s) is tall.</summary>
            public const float ShoveTellSeconds = 0.25f;
            public const float ShoveDamageMul = 0.5f;
            /// <summary>How far the shove drives the player, and over how long (a scripted slide, as
            /// a dash is; it stops at a chasm's lip).</summary>
            public const float ShoveDistance = 1.5f, ShoveSeconds = 0.16f;
            /// <summary>How far past ShoveRange a shove still connects as it lands.</summary>
            public const float ShoveReachSlack = 0.45f;
            public const int LoadedTokenCut = 1;

            /// <summary>For this long after an art is DONE (PlayerController.ArtEndedAt), rushers
            /// within <see cref="PunishRadius"/> come in: their swing is ready at once, they move at
            /// <see cref="PunishSpeedMul"/>, and a rusher asking for a turn finds
            /// <see cref="PunishBonusTokens"/> more.</summary>
            public const float PunishSeconds = 1.2f;
            public const float PunishRadius = 6f;
            public const float PunishSpeedMul = 1.4f;
            public const int PunishBonusTokens = 1;

            /// <summary>A rush or hurry never takes a body past this share of the player's base walk
            /// (Player.MoveSpeed) - disengaging stays possible. Bodies already faster keep their speed.</summary>
            public const float RushSpeedCap = 0.9f;
        }

        /// <summary>
        /// DESIGNED GROUPS in a wave (Enemies.WaveGroups, the user's go-ahead 2026-10-25): some floors
        /// draw a named pairing of kinds that make each other dangerous, bought from the floor's pool
        /// like any body and arriving TOGETHER at the head of the queue. Names are code only - never
        /// shown to a player. The rest of the pool fills at random as ever.
        /// </summary>
        public static class WaveGroups
        {
            /// <summary>No groups before this ENEMY BAND - the first band teaches kinds one at a time.</summary>
            public const int FromBand = 1;
            /// <summary>The share of eligible floors that draw a group.</summary>
            public const float Chance = 0.3f;
            /// <summary>A group may spend at most this share of the floor's pool, so it has company. A
            /// group's elite stands in for the every-third-floor guaranteed one.</summary>
            public const float MaxPoolShare = 0.75f;
            /// <summary>How far round the group's arrival point its members are placed.</summary>
            public const float Spread = 1.4f;
        }

        /// <summary>
        /// DROSS, the lesser tier (the user's design, 2026-11-15, from the mock-up at
        /// https://claude.ai/artifact/TDzR6yBMBKae4hh6NBpw3X): the same kinds smaller, weaker and in
        /// PACKS, so a room fills the way a Hades room does without a new creature to learn. The tier
        /// mirrors the elite: an elite is bigger, has more parts and burns brighter; a Dross is
        /// smaller, has fewer parts and is one dull verdigris (its tells keep the kind's own colour).
        /// It has only its kind's BASE move - no band move, veteran move or affix. Code-only name.
        /// </summary>
        public static class Dross
        {
            /// <summary>The kinds with a lesser form. The rest are an effect more than a body (beam,
            /// root, bubble, roar, shell) - a smaller one is no easier to deal with.</summary>
            public static readonly Convergence.Enemies.EnemyKind[] Kinds =
            {
                Convergence.Enemies.EnemyKind.Chaser, Convergence.Enemies.EnemyKind.Ranged,
                Convergence.Enemies.EnemyKind.Bomb, Convergence.Enemies.EnemyKind.Dasher,
            };
            /// <summary>Re-drawn on the grid at this size (the elite's is 1.2).</summary>
            public const float SizeMul = 0.75f;
            public const float HpMul = 0.2f;
            public const float DamageMul = 0.4f;
            /// <summary>Of its kind's pressure on the on-screen cap: four weigh about one full body.</summary>
            public const float PressureMul = 0.3f;
            /// <summary>No packs before this floor.</summary>
            public const int FromFloor = 3;
            public const int PackMin = 3, PackMax = 5;
            /// <summary>The chance of a first and a second pack, from FromFloor to RampedByFloor.</summary>
            public const float FirstPackChanceFrom = 0.45f, FirstPackChanceTo = 0.85f;
            public const float SecondPackChanceFrom = 0f, SecondPackChanceTo = 0.5f;
            public const int RampedByFloor = 40;
            /// <summary>Packs spend at most this share of the floor's pool, so they have company.</summary>
            public const float MaxPoolShare = 0.4f;
            /// <summary>A Dross kill pays this share of a kill's XP - a fifth of a body, so packs add
            /// bodies to a run without adding a run's worth of XP.</summary>
            public const float XpShare = 0.2f;
        }

        /// <summary>
        /// ELITE MODIFIERS that ride any kind (Enemies.EliteAffix, the user's go-ahead 2026-10-25):
        /// rolled in the composer per elite from <see cref="FromBand"/>, at most one each. Every one
        /// SHOWS itself - a bubble, rising embers, falling drips - and none is named on screen.
        /// </summary>
        public static class EliteAffixes
        {
            public const int FromBand = 2;
            /// <summary>The chance an elite carries one, by enemy band.</summary>
            public static readonly float[] Chance = { 0f, 0f, 0.35f, 0.5f, 0.65f };
            /// <summary>An affixed elite's pressure on the on-screen cap, as a multiple of its own.</summary>
            public const float PressureMul = 1.2f;

            /// <summary>WARDED: arrives inside a Drowned Bell's bubble of this many walls (a weapon
            /// art breaks one, a Heavy all).</summary>
            public const int WardCharges = 1;

            /// <summary>CINDERED: sheds a patch of burning ground every CinderEvery units it walks,
            /// hurting only the player, CinderDamageMul of its own blow a second.</summary>
            public const float CinderEvery = 1.3f;
            public const float CinderRadius = 0.45f;
            public const float CinderSeconds = 3f;
            public const float CinderDamageMul = 0.35f;
            /// <summary>The patch only burns after this long - it lands as a warning.</summary>
            public const float CinderArmSeconds = 0.5f;

            /// <summary>MIRED: falls into a mire (the Eye's slow, its own radius and length).</summary>
            public const float MireRadiusMul = 1f;
        }

        /// <summary>
        /// How enemies get AROUND the room - Enemies.NavField (the route), EnemyController's
        /// steering section (the last few metres) and Enemies.EnemySurround (where a melee pack
        /// stands). None of this changes what an enemy does once it arrives.
        /// </summary>
        public static class Steering
        {
            // ---- the nav grid ----

            /// <summary>World size of one nav cell. 0.5 puts ~1300 cells on the 24x14 arena - a
            /// full Dijkstra over them is a fraction of a millisecond.</summary>
            public const float CellSize = 0.5f;

            /// <summary>How far a cell's CENTRE must sit from any solid static collider (wall,
            /// column, spire) to count as standable. Roughly the largest ordinary enemy's radius;
            /// physics still owns the real contact, this only keeps routes from hugging corners.</summary>
            public const float Clearance = 0.4f;

            /// <summary>Seconds between route recomputes. The player moves ~0.5u in this.</summary>
            public const float RouteInterval = 0.15f;

            /// <summary>Seconds between obstacle re-scans, as a backstop - a broken column and a
            /// new floor mark the grid dirty straight away.</summary>
            public const float ObstacleInterval = 1.0f;

            /// <summary>Cells of the route followed ahead when looking for the farthest one still
            /// in a straight line, so a route reads as one curve rather than grid steps.</summary>
            public const int RouteLookaheadCells = 12;

            // ---- what each pit costs a route, as EXTRA cost per unit crossed (0 = plain floor) ----

            /// <summary>Sand roughly halves speed, so crossing it takes about twice as long - a
            /// little over that so a pack prefers the floor when the detour is short.</summary>
            public const float SandRouteCost = 1.5f;

            /// <summary>Spikes hurt anything walking across them; enemies go round unless the
            /// detour is long.</summary>
            public const float SpikeRouteCost = 6f;

            /// <summary>Water does not slow or hurt, but a pack loses its footing in it; a short
            /// detour is preferred, a long one is not.</summary>
            public const float WaterRouteCost = 0.6f;

            /// <summary>Fire at FULL heat. Scaled by the heat it WILL have shortly (see
            /// FireRouteLookahead), so a pack does not walk in just before it flares.</summary>
            public const float FireRouteCost = 14f;

            /// <summary>Seconds ahead a route reads a fire pit's heat - the larger of now and then.</summary>
            public const float FireRouteLookahead = 1.5f;

            /// <summary>Extra cost above which a cell breaks a straight-line shortcut, so a route
            /// that went round a pit is not undone by cutting across it.</summary>
            public const float ShortcutCostLimit = 0.75f;

            // ---- what pits do to enemies standing in them ----
            //
            // A FRACTION OF THE ENEMY'S MAX HP, not the player's flat per-second numbers: enemy HP
            // climbs with depth and the player's pit damage is sized for a player, so a flat number
            // would be lethal on floor 1 and invisible by floor 30.

            /// <summary>Fraction of max HP per second in a fire pit at full heat.</summary>
            public const float FireEnemyHpPerSecond = 0.08f;

            /// <summary>Fraction of max HP per second while MOVING across spikes.</summary>
            public const float SpikeEnemyHpPerSecond = 0.06f;

            /// <summary>Seconds between pit damage ticks on an enemy.</summary>
            public const float PitEnemyTickInterval = 0.5f;

            // ---- local steering ----

            /// <summary>How far ahead a candidate direction is checked for walls, columns and pits.</summary>
            public const float Lookahead = 1.6f;

            /// <summary>A direction with less free floor than this ahead is not taken at all.</summary>
            public const float MinFree = 0.45f;

            /// <summary>How hard a direction is penalised for running toward an obstacle it can
            /// still reach (1 - free/Lookahead, times this).</summary>
            public const float WallWeight = 0.6f;

            /// <summary>Penalty per unit of pit route cost met along a candidate direction.</summary>
            public const float PitWeight = 0.12f;

            /// <summary>Gap between two enemies' edges inside which they steer apart.</summary>
            public const float SeparationGap = 0.35f;

            /// <summary>How hard a neighbour inside the gap pushes a direction's score down.</summary>
            public const float SeparationWeight = 0.8f;

            /// <summary>Fleeing: weight on open floor ahead, so a retreat runs toward space
            /// instead of into the nearest corner.</summary>
            public const float FleeOpenness = 0.9f;

            /// <summary>Fleeing: directions passing closer than this to the player are penalised,
            /// so a cornered kiter breaks out along the wall rather than through the player.</summary>
            public const float FleePlayerBuffer = 1.6f;

            // ---- variety (no two walk the same line) ----

            /// <summary>Range of each enemy's weave, degrees either side of its route.</summary>
            public const float WeaveDegreesMin = 10f, WeaveDegreesMax = 28f;

            /// <summary>Range of each enemy's weave rate, cycles per second.</summary>
            public const float WeaveHzMin = 0.2f, WeaveHzMax = 0.45f;

            /// <summary>The weave fades to nothing inside this distance of the player - the last
            /// steps of an approach are straight, or a swing lands from an odd angle.</summary>
            public const float WeaveFadeNear = 2.5f, WeaveFadeFar = 6f;

            /// <summary>Range of each enemy's turn rate (the velocity lerp per physics step; 0.2 was
            /// the old fixed value).</summary>
            public const float TurnRateMin = 0.14f, TurnRateMax = 0.26f;

            // ---- the surround ----

            /// <summary>Melee enemies within this distance of the player are given a side to stand on.</summary>
            public const float SurroundRadius = 7f;

            /// <summary>Seconds between slot assignments.</summary>
            public const float SurroundInterval = 0.25f;

            /// <summary>Widest gap between two neighbouring slots, degrees.</summary>
            public const float SlotSpacingMaxDegrees = 55f;

            /// <summary>The widest arc a pack spreads over, degrees. UNDER 360 ON PURPOSE: a pack
            /// always leaves a way out on the side away from where it came in - surrounded with no
            /// exit is a death sentence, not a positioning problem.</summary>
            public const float SurroundMaxArcDegrees = 240f;

            /// <summary>Where on its engage range a slot sits (1 = right at the edge of it).</summary>
            public const float SlotRadiusFraction = 0.85f;

            // ---- stuck ----

            /// <summary>Seconds per stuck sample; less than StuckMinTravel moved in one, while
            /// trying to move, counts as stuck.</summary>
            public const float StuckSampleSeconds = 1.0f;
            public const float StuckMinTravel = 0.25f;

            /// <summary>Seconds spent pushing a random open way out once stuck.</summary>
            public const float UnstickSeconds = 0.6f;

            /// <summary>Seconds stuck before an enemy that the route cannot reach at ALL (walled
            /// into a pocket, or inside geometry) is moved to the nearest reachable floor.</summary>
            public const float RelocateAfterSeconds = 5f;

            /// <summary>Seconds stuck before it is logged for StuckWatch-style reporting.</summary>
            public const float ReportAfterSeconds = 10f;

            // ---- the Dasher meets a column ----

            /// <summary>Seconds a Dasher reels after its rush hits something solid.</summary>
            public const float DasherWallStunSeconds = 1.4f;

            /// <summary>Seconds after a slam during which a Dasher only charges with a CLEAR line
            /// to the player, walking round otherwise. Without it, standing behind a column held one
            /// off forever - bait it once, then it is wary for a while.</summary>
            public const float DasherShySeconds = 8f;
        }

        /// <summary>
        /// Room shapes (Hazards.RoomShape): interior walls carving the arena rectangle into a
        /// plaza, a hall, three chambers... on ordinary combat floors. Seeded per floor.
        /// </summary>
        /// <summary>
        /// The arena's SCENERY (Art.Scenery): every floor rolls its own masonry and stone for the
        /// floor and the boundary walls, and from <see cref="EveningFrom"/> the north wall may
        /// carry WINDOWS whose light says how high the climb is - evening, dawn, noon, and floor
        /// 100's crimson. Purely visual: nothing reads it.
        /// </summary>
        public static class Scenery
        {
            /// <summary>Chance a floor in a daylight band has windows. Floor 100 always does.</summary>
            public const float WindowChance = 0.45f;

            /// <summary>The bands: 1-25 none, 26-50 a dark evening glow, 51-75 dawn, 76-99 high
            /// noon, 100 crimson.</summary>
            public const int EveningFrom = 26, DawnFrom = 51, NoonFrom = 76, CrimsonFloor = 100;

            /// <summary>Chance the boundary walls are the floor's own stone rather than another.</summary>
            public const float WallMatchesFloorChance = 0.5f;

            /// <summary>Chance a floor scatters a second stone through its masonry, and how much.</summary>
            public const float AccentChance = 0.45f, AccentMin = 0.06f, AccentMax = 0.22f;

            /// <summary>The north wall's drawn face (world units, from its inner face up) - the one
            /// wall the 3/4 camera sees the side of, and so the one that can hold a window.</summary>
            public const float FaceHeight = 2.2f;

            /// <summary>The capstones above the north face, and the visible top of the other three
            /// walls, before the dark beyond.</summary>
            public const float CapHeight = 0.45f, TopBand = 0.9f;

            /// <summary>Half the containing walls' thickness: the walls are centred on the arena's
            /// half extents, so their inner faces stand this far inside.</summary>
            public const float WallInset = 0.3f;

            /// <summary>Keep windows clear of the exit door, which stands at the north wall's middle.</summary>
            public const float DoorClearance = 1.6f;
        }

        /// <summary>The floor's exit, cut into the north wall (the user's call, 2026-11-01): walked
        /// through, never pressed. The labyrinth keeps its door on the floor (its own maze).</summary>
        public static class Door
        {
            /// <summary>Half the opening the north wall's collider leaves while a door in it stands
            /// open - wider than the leaves' parting, so a body never snags on a jamb.</summary>
            public const float GapHalfWidth = 0.5f;

            /// <summary>How far past the face's foot the player must walk before the floor changes:
            /// into the doorway, not merely up to it.</summary>
            public const float WalkInDepth = 0.3f;
        }

        /// <summary>Open edges (Core.Arena): the room ends at a lip over the place's void, held
        /// by a barrier that only bodies feel (the user's call, 2026-11-01).</summary>
        public static class Edge
        {
            /// <summary>How far past an open edge a shot flies before it is gone - out over the
            /// void and off the screen's near half, never stopping at the lip.</summary>
            public const float ShotReach = 6f;
        }

        /// <summary>Foreground framing past the open edges (Art.Biomes.Foreground).</summary>
        public static class Foreground
        {
            /// <summary>Its depth against the room's 1: nearer the camera, so it sweeps past.</summary>
            public const float Depth = 1.35f;

            /// <summary>How far past the south lip and the side lips the shapes stand (units), and
            /// how far apart along them.</summary>
            public const float SouthOut = 2.6f, SideOut = 2.8f, Spacing = 4.2f;

            /// <summary>
            /// BIGGER FOREGROUND (the user's pick, round dress1, 2026-12-19): each shape drawn at this
            /// scale - near the camera, so bigger and coarser than the room, as Hades frames its
            /// rooms - the side rows moved <see cref="Out"/> further IN, so they crop the frame's
            /// sides (the mock's x2 and 0.6), the south row <see cref="SouthDrop"/> further down: at
            /// the mock's 0.6 the doubled shapes reached up to the arrival point's feet and filled
            /// half the frame there. The thinning over a body (Behind) still holds it off the fight.
            /// </summary>
            public const float Scale = 2f, Out = 0.6f, SouthDrop = 1.6f;

            /// <summary>A shape with a body behind it thins to this, over this long.</summary>
            public const float Behind = 0.3f, FadeSeconds = 0.25f;
        }

        /// <summary>The ground drawn in the room's own shape (Art.Biomes.Ground) and the void
        /// under it, on floors with open edges.</summary>
        public static class Ground
        {
            /// <summary>The ground takes the tiled floor's order; the void lies under everything.</summary>
            public const int Order = -10, VoidOrder = -16;

            /// <summary>
            /// THE GROUND A STEP DOWN IN VALUE (the user's pick, round dress1, 2026-12-19): Hades keeps
            /// its floors dark and calm so the figures, the props and the light separate from them.
            /// A multiply on the ground's picture (the whole painted room, lip, faces and tiers) and
            /// on the floor regions laid over it - never on pits, platforms or any tell. Per place:
            /// the open, bright places (sky, salt, peaks) come down less. The mock's values for the
            /// Tower and the forest (0.58, 0.62), a touch lighter after the tells were checked on them.
            /// </summary>
            public const float ValueTower = 0.62f, ValueForest = 0.66f, ValueSky = 0.74f,
                               ValueSalt = 0.72f, ValueCaves = 0.66f, ValuePeaks = 0.76f;

            /// <summary>Texture reach past the floor's sides and south edge (units): room for the
            /// cliff face and for water to deepen before the void plane takes over.</summary>
            public const float Pad = 2.4f;

            /// <summary>Texture reach above the north face's foot (units) - the side water runs on
            /// up past the wall's ends; the face and its cap draw over the middle.</summary>
            public const float TopReach = 3.2f;

            /// <summary>How far the void plane runs past the arena (units) - the camera can centre a
            /// player at the edge, and parallax layers sit over it.</summary>
            public const float VoidMargin = 16f;

            /// <summary>The blur radius (floor texels) that rounds the cells' corners, and the level
            /// the blurred mask must keep. Both ways: a convex corner gives way, a concave one fills
            /// in - by well under a body's radius (0.42 = 16 texels), so the barrier never stands
            /// visibly off the drawn lip and no reachable floor is drawn as void.</summary>
            public const int RoundTexels = 11;
            public const float RoundThreshold = 0.5f;

            /// <summary>A drop's cliff face under a south-facing lip, in floor texels.</summary>
            public const int FaceTexels = 26;

            /// <summary>Over how many texels water deepens from the shallows to deep.</summary>
            public const float ShallowTexels = 90f;

            /// <summary>The edge's dark (Lighting.LightField): how far in from the lip it starts and
            /// how far out over the void it is whole, in floor texels.</summary>
            public const float EdgeInside = 14f, EdgeOutside = 80f;

            /// <summary>Fog over the drops (Art.Biomes.EdgeFog): how many puffs, how far out over
            /// the void they lie (floor texels), how far they drift (units) and how slowly.</summary>
            public const int FogPuffs = 10;
            public const float FogNear = 8f, FogFar = 48f, FogDrift = 0.7f, FogSeconds = 23f;

            /// <summary>The caves' crystals at the lip: how many, and each one's light radius.</summary>
            public const int CaveCrystals = 9;
            public const float CrystalLight = 2.8f;

            /// <summary>The tower's shaft, far below the lip.</summary>
            public static readonly UnityEngine.Color ShaftDark = new(0.035f, 0.03f, 0.045f);
        }

        public static class Rooms
        {
            /// <summary>Floors before this are always the open rectangle - the basics are learned
            /// in a plain room before the room starts arguing with them.</summary>
            public const int FromFloor = 4;

            /// <summary>Chance a floor from <see cref="FromFloor"/> is shaped. Open stays the single
            /// most common shape (40% against ~8.6% for each of seven), but most floors have one.</summary>
            public const float ShapedChance = 0.6f;

            /// <summary>
            /// ROOMS THAT GROW WITHIN A PLACE (the user's pick, round dress1, 2026-12-19; from the Hades
            /// thread: small rooms early in a biome, larger later, matching the fights). The first
            /// floor of a place's stretch loses <see cref="GrowTrimMax"/> cell columns on the west and
            /// on the east (they become lip over the void), the last loses none, the floors between
            /// in step. West and east only: the arrival point is on the south lip and the door in the
            /// north wall. Never a platform, tiered or dais room (their layouts span the width), nor
            /// one whose landmark would be cut; a trim that breaks the room's own rules is dropped.
            /// </summary>
            public const bool Grow = true;
            public const int GrowTrimMax = 3;

            /// <summary>A cracked segment's health PER CELL - a four-cell run is about a Large
            /// column's 50, so breaking a shortcut costs what breaking the biggest pillar does.</summary>
            public const float CrackedHpPerCell = 12f;

            /// <summary>The visible south face of a wall block, as a fraction of its cell - the
            /// part of the block that reads as HEIGHT from the 3/4 camera.</summary>
            public const float FaceFraction = 0.42f;

            // ---- composed rooms (Hazards/RoomShape.Compose.cs) ----

            /// <summary>Of the SHAPED floors, the share that are composed (a boundary and stamps)
            /// rather than one of the ten authored shapes.</summary>
            public const float ComposedShare = 0.6f;
            /// <summary>Compositions tried per floor before it falls back to the open room.</summary>
            public const int ComposeTries = 12;
            /// <summary>A composed room's chance of a generated chasm, and how many of those are the
            /// large kind (the user's call: more chasms, and more large ones).</summary>
            public const float ComposedChasmChance = 0.8f, LargeChasmShare = 0.5f;
            /// <summary>Stamps laid per composed room (each may bring its mirrored twin).</summary>
            public const int StampsMin = 2, StampsMax = 4;

            /// <summary>A composed room's chance of a landmark (a set piece bigger than a cell) and of
            /// a raised dais before the door.</summary>
            public const float LandmarkChance = 0.5f, DaisChance = 0.35f;

            /// <summary>The dais's face below its front edge (units): its height, and the depth of
            /// the barrier along it.</summary>
            public const float DaisFace = 0.45f;
            /// <summary>Chance a stamp is laid with its east-west twin - symmetry is most of what
            /// makes a composed room read as designed.</summary>
            public const float MirroredPairChance = 0.55f;
        }

        /// <summary>
        /// TIERS (Hazards/TierLayouts, the user's calls 2026-11-13 on the floor-height mock): ground
        /// at more than one height in one room - Terraces, a Sunken court, Overlook ledges, and
        /// the dais as the smallest of them. One flat play plane, as the dais always was: a face is
        /// drawn under each raised edge and a BARRIER holds bodies along it; shots and sight pass
        /// over. Bodies climb by the stairs alone; a LEAP carries the player over a face.
        /// </summary>
        public static class Tiers
        {
            /// <summary>Of the SHAPED floors, the share that are tiered rooms (rolled before
            /// composed/authored).</summary>
            public const float TieredShare = 0.3f;

            /// <summary>The face under a raised edge (units): its height, and the depth of the
            /// barrier along it - the dais's own.</summary>
            public const float Face = Rooms.DaisFace;
            /// <summary>The barrier's depth along a side or a north-facing edge (no face drawn).</summary>
            public const float SideBarrier = 0.16f;

            /// <summary>How much lighter each tier above the ground draws, and how much darker a
            /// sunken one does (the ground texture's tile, shaded).</summary>
            public const float ShadeUp = 0.11f, ShadeDown = -0.2f;
            /// <summary>The lit arris along a raised edge and the shade cast on the lower side.</summary>
            public const float EdgeLight = 0.15f, EdgeShade = -0.13f;

            /// <summary>A hit that would throw an enemy over a face drops it to the tier below
            /// (the user's call): the glide's length, and the stagger it lands with.</summary>
            public const float DropGlideSeconds = 0.22f, DropStaggerSeconds = 1.2f;
            /// <summary>How far past the face the dropped body lands (keeps it off the barrier).</summary>
            public const float DropClear = 0.35f;

            /// <summary>The sword's jump art landing on a LOWER tier than it left (the user's call):
            /// its landing's damage times this.</summary>
            public const float LeapDropDamageMul = 1.3f;

            /// <summary>The bar of light across a sealed gate's stairs (the barrier's violet).</summary>
            public static readonly UnityEngine.Color GateSeal = new(0.78f, 0.66f, 1f);
        }

        /// <summary>
        /// PLATFORM FLOORS (Core.GameBootstrap's rounds, Hazards.RoomShape.Platforms; the user's
        /// calls 2026-11-13): a floor whose wave pool is more than <see cref="MinFills"/> fills of
        /// the pressure cap may split it into ROUNDS, each fought on its own ground - a Bridge, a
        /// Lift or Gates, drawn evenly. Never a boss, puzzle or Rift floor.
        /// </summary>
        public static class Platforms
        {
            /// <summary>The pool against the live pressure cap that makes a floor eligible.</summary>
            public const float MinFills = 1.5f;
            /// <summary>Of the eligible floors, the share that are platform floors.</summary>
            public const float Chance = 0.35f;
            /// <summary>Rounds a platform floor splits its wave into.</summary>
            public const int Rounds = 2;

            /// <summary>The bridge rising, a row at a time, and the beat before round two arrives.</summary>
            public const float BridgeRowSeconds = 0.45f, BridgeSettleSeconds = 0.35f;
            /// <summary>The lift's descent: how long, how far the world rises past it (units at
            /// depth 1), and the dip to dark as it docks.</summary>
            public const float LiftSeconds = 1.8f, LiftRise = 9f, LiftDipSeconds = 0.22f;
            /// <summary>The lift's shudder as it goes (camera kick, units) and its frame's bronze.</summary>
            public const float LiftShake = 0.06f;
            public static readonly UnityEngine.Color LiftRim = new(0.55f, 0.44f, 0.27f);
            /// <summary>The gates' seal fading as they open.</summary>
            public const float GateOpenSeconds = 0.6f;
        }

        /// <summary>
        /// RARE THINGS IN THE DISTANCE (Art.Biomes.FarSights; the user's calls 2026-11-13): set
        /// pieces out in the void, rolled per floor from the place's pool.
        /// </summary>
        public static class FarSights
        {
            /// <summary>Floors with none, and with two (the rest have one).</summary>
            public const double NoneShare = 0.3, TwoShare = 0.2;
            /// <summary>The draw's weights by rarity, no repeats on a floor.</summary>
            public const float WeightCommon = 6f, WeightRare = 3f, WeightVeryRare = 1f;
            /// <summary>The far places' pieces (Tower, Sky) drift at this depth; the water places'
            /// stand on the water's plane.</summary>
            public const float Depth = 0.55f;
            /// <summary>Texels per mock unit, and each piece's canvas (texels).</summary>
            public const int Scale = 2, CanvasW = 200, CanvasH = 270;
        }

        /// <summary>Chasms (`~` in a room shape): void nothing stands on. See EnemyController.TickChasm
        /// and PlayerController's edge.</summary>
        public static class Chasm
        {
            /// <summary>How long after a hit MOVED an enemy it may still fall - a Heavy finisher's
            /// shove takes a few physics steps to carry a body over the lip. An enemy found over
            /// the void outside this is put back on the floor instead.</summary>
            public const float ShoveGrace = 0.6f;

            /// <summary>How far past the lip a body's centre must be to fall. A toe over the edge
            /// is not a fall - for the enemy, or for a player whose dash ended short.</summary>
            public const float FallInset = 0.18f;

            /// <summary>How far a displacing hit can THROW a body into a chasm along its own
            /// direction: knockback x this, clamped. Heavy finishers' knockbacks run 3-11, so the
            /// reach runs ~0.6-1.8 - stand them near the lip, then swing them over it.</summary>
            public const float ThrowReachPerKnockback = 0.16f;
            public const float ThrowReachMin = 0.6f;
            public const float ThrowReachMax = 2.0f;

            /// <summary>The glide over the lip before the fall.</summary>
            public const float ThrowSeconds = 0.14f;

            /// <summary>A body going down a DROP (Enemies.ChasmFall.Drop): this long from the lip
            /// to the kill, falling DropDepth down the screen under gravity's ease (the near lip
            /// swallows it on the way), carried DropCarry further along its throw, tumbling up to
            /// DropSpinDegrees the way it was thrown, receding to DropShrink of its size and going
            /// dark. DropGrit crumbs of the lip fall with it.</summary>
            public const float DropSeconds = 0.65f, DropDepth = 1.3f, DropCarry = 0.3f;
            public const float DropShrink = 0.55f, DropSpinDegrees = 75f;
            public const int DropGrit = 6;
            public const float DropGritGravity = 6f;

            /// <summary>A body going under a LAKE (Enemies.ChasmFall.Sink): this long from the
            /// splash to the kill - plunging SinkPlunge, bobbing back up SinkBob, then sinking
            /// until its top is under. The waterline sits SinkWaterline above its feet; it
            /// wobbles up to SinkWobbleDegrees and darkens, wet (ChasmFall.Wet).</summary>
            public const float SinkSeconds = 1.0f, SinkPlunge = 0.22f, SinkBob = 0.09f;
            public const float SinkWaterline = 0.06f, SinkWobbleDegrees = 6f;

            /// <summary>Where the player's walk stops: the body's centre this far from the void.</summary>
            public const float EdgeMargin = 0.12f;

            /// <summary>A dash or leap ending over the void within this of standing ground is
            /// put back on the lip, not dropped - a lunge that overshoots by a hand is not a
            /// mistake worth a fall.</summary>
            public const float Forgiveness = 0.55f;

            /// <summary>What a fall costs the player: a fraction of max HP, through mitigation (a
            /// MECHANIC hit, like the bosses' - Tuning.Boss's rule), and a return to the last
            /// ground they stood on.</summary>
            public const float PlayerFallFraction = 0.15f;

            /// <summary>Chance a floor's chasms are a LAKE rather than a drop (RoomShape.Lake) -
            /// the same void by every rule, drawn as deep water. Rolled per floor from its seed.</summary>
            public const float LakeChance = 0.5f;

            /// <summary>The lake's surface: a ring somewhere on open water every this many seconds
            /// (a still lake reads as a blue floor), and the size each grows to.</summary>
            public const float LakeRippleIntervalMin = 0.5f, LakeRippleIntervalMax = 1.4f;
            public const float LakeRippleSize = 0.55f, LakeRippleSeconds = 1.3f;
        }

        /// <summary>
        /// Arena room-layout hazards: columns, the force fields strung between them, and the three
        /// floor pits (fire, sand, spike). Placed procedurally per floor by HazardBuilder - every
        /// count/span/chance here is what that generation rolls against.
        /// </summary>
        public static class Hazards
        {
            // ---- Columns ----

            /// <summary>World radius of each column size tier.</summary>
            public const float ColumnRadiusSmall = 0.45f;
            public const float ColumnRadiusMedium = 0.7f;
            public const float ColumnRadiusLarge = 1.05f;

            /// <summary>
            /// HP of a CRACKED column at each size tier - small breaks fastest, large slowest.
            /// Non-cracked columns never get a Health component at all, so these never apply to
            /// them.
            /// </summary>
            public const float ColumnHpSmall = 12f;
            public const float ColumnHpMedium = 26f;
            public const float ColumnHpLarge = 50f;

            /// <summary>
            /// Chance a floor has ANY columns (and by extension any force fields, which only ever
            /// anchor to columns) at all - rolled once, before any size/count logic below runs.
            /// A room that's sometimes just open floor is worth more than the grid always being
            /// there in some quantity.
            /// </summary>
            public const float ColumnsFloorChance = 0.75f;

            /// <summary>At most one Large column per floor, and only ever near arena center.</summary>
            public const int MaxLargeColumns = 1;
            /// <summary>Chance a floor rolls its one Large column at all, before it scales with floor.</summary>
            public const float LargeColumnBaseChance = 0.5f;

            public const int MaxMediumColumns = 4;
            public const int MaxSmallColumns = 8;

            /// <summary>Chance any given column placed (any size) rolls Cracked rather than permanent.</summary>
            public const float ColumnCrackedChance = 0.6f;

            /// <summary>
            /// How a column is drawn (Hazards.ColumnArt, the user's call 2026-10-21): each rolls TALL
            /// (a whole fluted drum) at this chance, else BROKEN (snapped off near the player's height).
            /// Picture only - the footprint and every rule are the same either way.
            /// </summary>
            public const float ColumnTallChance = 0.5f;

            /// <summary>Drawn height of a tall column at each size, in world units (the player is ~1.2).</summary>
            public const float ColumnTallSmall = 1.6f, ColumnTallMedium = 1.95f, ColumnTallLarge = 2.3f;

            /// <summary>Drawn height of a broken column at each size; a cracked one is this much of it.</summary>
            public const float ColumnBrokenSmall = 0.95f, ColumnBrokenMedium = 1.15f, ColumnBrokenLarge = 1.35f;
            public const float ColumnBrokenCrackedHeight = 0.68f;

            /// <summary>
            /// The pillars after Hades (ColumnArt.Hades, the user's picks 2026-12-19): each stone column
            /// rolls ELYSIUM (the place's pale stone, fluted) at this chance, else RESTYLE (its dark
            /// stone, a gold key band). A tall one rolls FIRE in a bowl on its cap - not every column,
            /// the user's call - lighting a pool round its foot; any column may roll a RING of paving.
            /// Pictures only; all hashed from Column.LookSeed, never UnityEngine.Random.
            /// </summary>
            public const float ColumnElysiumChance = 0.5f;
            public const float ColumnFireChance = 0.35f;
            public const float ColumnRingChance = 0.5f;
            public const float ColumnFireLight = 3.2f, ColumnFireIntensity = 0.9f, ColumnFireFlicker = 0.15f;
            public static readonly UnityEngine.Color ColumnFireColor = new(1f, 0.62f, 0.3f);
            /// <summary>Frames a second the bowl's flame cycles through.</summary>
            public const float ColumnFlameFps = 8f;

            /// <summary>
            /// A standing column covers what is behind it: while the player's body is behind its
            /// shaft it fades to this alpha, over this many (unscaled) seconds each way. An enemy
            /// behind it fades it less, to the second alpha: enough to see the body, not to hide the column.
            /// </summary>
            public const float ColumnBehindAlpha = 0.7f;
            public const float ColumnEnemyBehindAlpha = 0.82f;
            public const float ColumnFadeSeconds = 0.15f;

            /// <summary>
            /// Columns snap to a lattice at this spacing rather than landing freely - a room reads
            /// as built rather than scattered, and it removes the need for a separate clearance
            /// check between two columns entirely (any two distinct points are already this far
            /// apart). Chosen so adjacent points - orthogonal AND diagonal - still fall inside
            /// ForceFieldMinSpan/MaxSpan below without retuning either: 2.5 apart orthogonally,
            /// 3.54 diagonally, both inside [2, 6]; two steps orthogonally (5.0) still fits, two
            /// diagonally (7.07) correctly falls outside it.
            /// </summary>
            public const float ColumnGridSpacing = 2.5f;

            /// <summary>How close to the arena's own walls a grid point may sit.</summary>
            public const float ColumnGridWallMargin = 1.4f;

            /// <summary>Minimum clearance between a hazard and the player. Also what lava (still
            /// freely placed, not on the column grid) keeps from every column.</summary>
            public const float HazardClearance = 1.6f;

            // ---- Force fields ----

            /// <summary>A field only forms between two columns whose distance falls in this span -
            /// too close and it's redundant with the columns' own bodies, too far and it stops
            /// reading as "strung between" them.</summary>
            public const float ForceFieldMinSpan = 2f;
            public const float ForceFieldMaxSpan = 6f;

            /// <summary>Rolled independently for every eligible pair - STRAIGHT and NEIGHBOURING
            /// (HazardBuilder). 0.6, up from 0.35 when diagonal and skip-over pairs were eligible
            /// too: simulated, it keeps ~2.2 fields a floor from floor 10 (~0.8 on the sparse early
            /// floors), with a column carrying two or more fields on ~45% of floors.</summary>
            public const float ForceFieldChancePerEligiblePair = 0.6f;
            /// <summary>4, up from 3 (the user's call) once a column could carry a field in each
            /// direction: simulated, ~2.8 fields a floor from floor 10 and a column carrying two
            /// or more on ~60% of floors (3 gave ~2.2 and ~45%).</summary>
            public const int MaxForceFieldsPerFloor = 4;

            /// <summary>Chance a placed field is the flip-capable kind rather than fixed-color.</summary>
            public const float ForceFieldFlipChance = 0.4f;
            /// <summary>Seconds between color flips on a flip-capable field.</summary>
            public const float ForceFieldFlipInterval = 5f;

            public const float ForceFieldWidth = 0.3f;

            /// <summary>
            /// The field's CURTAIN (Hazards.ForceField, the user's call 2026-10-21): it stands this
            /// share of the shorter anchor's drawn height (or the fallback beside authored column
            /// art, which has none). Picture only - the barrier is the collider on the ground.
            /// </summary>
            public const float ForceFieldCurtainShare = 0.88f;
            public const float ForceFieldCurtainFallback = 1f;

            /// <summary>The curtain's shimmer: redraws a second, the sweeping band's speed (texels a
            /// second), and how fast the flickering lines drift through it (texels a second).</summary>
            public const float ForceFieldShimmerFps = 15f;
            public const float ForceFieldSweepSpeed = 30f;
            public const float ForceFieldLineDrift = 3f;

            // ---- Floor pits: shared geometry ----
            //
            // Pits lie on the ROOM's own cells (Hazards.PitPieces), shaped and rounded
            // (Hazards.PitShape); columns stay on their lattice and keep clear by their rim.

            /// <summary>How far a pit's cells are rounded (units): blurred twice by this and cut at
            /// half, so corners round off and inside corners fill by the same radius.</summary>
            public const float PitRoundRadius = 0.45f;

            /// <summary>How far a pit's drawn edge wanders either side of the true curve (units) -
            /// a hand's edge rather than a ruled one. Kept well under the stand inset.</summary>
            public const float PitEdgeWobble = 0.06f;

            /// <summary>How far edge water's field runs on past the room's edge (units), so it never
            /// closes there - no lip, no recess wall where it meets the lake.</summary>
            public const float PitSpillReach = 1.5f;

            /// <summary>How much of the lake past the edge an edge-water pit draws (units): the
            /// drop-off line and the lake's own colour over the ground's bank, so the two read as
            /// one water.</summary>
            public const float PitShelfDrawn = 0.35f;

            /// <summary>
            /// Extra clearance, on top of ColumnRadiusLarge, that a lattice point must have from a
            /// pit's edge to still be usable for a column. A large column is 1.05 across the
            /// radius against a 2.5 grid spacing, so a column merely OUTSIDE a pit can still
            /// overhang most of its own body into it - the exclusion has to be measured from the
            /// column's rim, not its centre.
            /// </summary>
            public const float PitColumnMargin = 0.25f;

            /// <summary>
            /// How far inside its own footprint the player must be to count as standing in a pit.
            /// A hazard that fires on the outermost texel of its art reads as having a bigger
            /// hitbox than it is drawn with - the same complaint the swept-capsule rewrite records
            /// against the old attack cone.
            /// </summary>
            public const float PitStandInset = 0.2f;

            /// <summary>Depth of the recess's far wall - how deep the hole reads, not how deep it is.</summary>
            public const float PitWallDepth = 0.34f;
            /// <summary>The bare broken-stone hairline along a pit's top edge.</summary>
            public const float PitLipThickness = 0.06f;

            // ---- Floor pits: the pieces (Hazards.PitPieces; the user's calls, 2026-11-18) ----

            /// <summary>A floor's pit budget in room cells (square units), rolled between these -
            /// today's layouts were 25 square units however they were cut.</summary>
            public const int PitCellsMin = 20, PitCellsMax = 30;
            /// <summary>A piece that would overshoot the budget by more than this is passed over.</summary>
            public const int PitOvershoot = 8;
            /// <summary>Draws per floor before the pieces give up on the budget.</summary>
            public const int PitTries = 16;
            /// <summary>Spots one piece tries before it is passed over.</summary>
            public const int PitSpotTries = 6;
            /// <summary>Chance a free shape is laid with its east-west twin at the mirrored spot.</summary>
            public const float PitTwinChance = 0.3f;
            /// <summary>Edge water (inlet, creek, the ford) against a free shape's weight, on a floor
            /// where it may be laid at all - water rolled and the place's void is water.</summary>
            public const float EdgeWaterWeight = 3f;
            /// <summary>Pieces a pitted floor lays on average (measured, PitPieces.Measure) - what
            /// <see cref="Convergence.Hazards.HazardBuilder.PitKindChance"/> prices a mixed floor by.</summary>
            public const float PitPiecesPerFloor = 2.5f;

            /// <summary>Chance the CHASM STONES are laid on a floor whose wave is mostly ranged.</summary>
            public const float StonesChance = 0.5f;
            /// <summary>"Mostly ranged": Ranged, Turret and Mortar hold more than this share of the
            /// wave's effective HP (Enemies.Wave.RangedShare).</summary>
            public const float StonesRangedShare = 0.5f;

            /// <summary>
            /// Chance a floor has any pits at all, rolled before size or kind - the same "a room
            /// that is sometimes just open floor" argument ColumnsFloorChance makes.
            /// </summary>
            public const float PitsFloorChance = 0.7f;

            /// <summary>
            /// The floor from which pit KINDS may mix on one board. Below it a floor's pits are
            /// all one kind; at and above it each pit rolls its own, so fire, sand and spikes can
            /// share a room. Set to the first avatar boss, so the change is something the player
            /// walks out of a milestone fight into rather than a number that quietly ticks over.
            /// </summary>
            public const int PitMixedKindsFromFloor = 25;

            // ---- Fire pit ----

            /// <summary>
            /// Full engage-to-engage cycle, rolled PER PIT between these. Damage and every layer of
            /// the art ride the pit's one clock. Was one shared 6s: with a shared period only the
            /// start offsets differed, so the gaps between pits never changed and a floor of fire
            /// played one fixed pattern on loop. Rolled lengths drift in and out of step instead.
            /// The short end still leaves a lull a small pit can be crossed in.
            /// </summary>
            public const float FireCycleSecondsMin = 4.5f, FireCycleSecondsMax = 8.5f;

            /// <summary>Share of each pit's cycle spent above half heat (burning rather than
            /// ashing), rolled per pit - a fire that burns long and rests short reads as a
            /// different hazard from one that flashes and dies. Kept near the middle so neither
            /// half is too short to read.</summary>
            public const float FireBurnShareMin = 0.38f, FireBurnShareMax = 0.62f;
            /// <summary>Damage per second at full engagement - 0 whenever no flames show (below FireTongueThreshold).</summary>
            public const float FireMaxDamagePerSecond = 9f;
            /// <summary>Tick cadence, matching the Turret beam / StatusEffects burn-bleed rhythm.</summary>
            public const float FireTickInterval = 0.5f;

            /// <summary>
            /// Below this heat there are no flames at all, only ash and coals - and NO DAMAGE. The gap is what
            /// gives the cycle a readable "safe to cross" half rather than a continuous dimming.
            /// </summary>
            public const float FireTongueThreshold = 0.22f;

            /// <summary>Flame density, so a large pit is a bigger FIRE and not the same fire spread thin.</summary>
            public const float FireTonguesPerSquareUnit = 1.1f;
            public const int FireMinTongues = 4;
            public const int FireMaxTongues = 22;

            public const float FireTongueWidthMin = 0.28f;
            public const float FireTongueWidthMax = 0.5f;

            // ---- Sand pit ----

            /// <summary>
            /// Movement multiplier while standing in sand. Two thirds is a real cost without ever
            /// approaching the enemy walk speeds (2.1-2.6 against a slowed 4.3) - sand must make
            /// retreating expensive, never make it impossible, or it stops being a positioning
            /// problem and becomes a trap that kills you for stepping in it.
            ///
            /// Deepened from 0.66 to 0.51 (a further 15 points). At MoveSpeed 4.1 that is ~2.1 in
            /// sand - now level with the faster enemy walk speeds, so sand is where a pack catches up.
            /// </summary>
            public const float SandSpeedMultiplier = 0.51f;

            // ---- Spike pit ----

            /// <summary>Damage per second while moving inside the bed. Zero while stationary.</summary>
            public const float SpikeDamagePerSecond = 11f;
            public const float SpikeTickInterval = 0.4f;

            /// <summary>
            /// Speed below which the player counts as stopped. Measured in world units per second
            /// off real displacement, so it has to clear the residue a blended stop leaves behind
            /// (PlayerController lerps velocity rather than zeroing it) without being so high that
            /// creeping across the bed is free.
            /// </summary>
            public const float SpikeMovementThreshold = 0.35f;

            /// <summary>Nominal spacing of the jittered lattice the jacks are scattered on.</summary>
            public const float SpikeJackSpacing = 0.62f;
            /// <summary>Fraction of lattice cells deliberately left empty, so the bed is strewn rather than a grate.</summary>
            public const float SpikeJackSkipChance = 0.22f;
            public const float SpikeJackSizeMin = 0.26f;
            public const float SpikeJackSizeMax = 0.42f;

            // ---- Water pit ----

            /// <summary>
            /// GRIP: the most of the gap between the body's velocity and the one it is asking for
            /// that a single physics step may close while standing in water (dry ground closes
            /// 0.55 of it walking, 0.25 stopping - PlayerController). The lowest grip under a body
            /// wins, the same "ground cannot be layered" rule as speed.
            ///
            /// 0.05 at the 50Hz step: let go at full walking speed and the body carries on about a
            /// unit (measured ~1.1 further than on dry ground) - half a Small puddle - and
            /// reversing takes most of a second. TOP speed is untouched (measured 3.03 dry, 2.93
            /// still converging on water): the body's damping is re-solved to keep it
            /// (FloorPits.DampingFor). Water does not slow you, it stops you steering.
            /// </summary>
            public const float WaterGrip = 0.05f;

            /// <summary>
            /// SOAKED: standing in water, the player takes WaterSoakDamageTaken more damage from
            /// EVERYTHING, held while they stand in it and for WaterSoakSeconds after they leave.
            /// Outside the mitigation floor (Art.Gear.StatCurves.Incoming), like being caught
            /// exposed - a state of the fight, so armour does not buy it away. Water's other price
            /// is the slide; this one follows the player out of the puddle and into the pack.
            /// Enemies are not soaked by it (Water's own Soak is the element's debuff, not ground's).
            /// </summary>
            public const float WaterSoakDamageTaken = 0.25f;
            public const float WaterSoakSeconds = 3f;

            /// <summary>Body speed (u/s) above which wading throws up a ripple at the feet, and
            /// the seconds between them - the "you are sliding" readout.</summary>
            public const float WaterWakeSpeed = 0.6f;
            public const float WaterWakeInterval = 0.16f;

            /// <summary>Seconds between the still surface's own ripples, rolled per ripple.</summary>
            public const float WaterRippleIntervalMin = 0.5f, WaterRippleIntervalMax = 1.4f;
            /// <summary>Widest a ripple grows (world units across), and how long it takes. Shrunk
            /// near the rim so a ring never spills over the lip.</summary>
            public const float WaterRippleSize = 0.9f;
            public const float WaterRippleSeconds = 0.9f;

            /// <summary>The recess under water reads shallower than a dry pit's - it is a basin
            /// that filled, not a hole.</summary>
            public const float WaterRecessDepth = 0.55f;
            /// <summary>How much shallow water tints the floor under it - wading water shows the
            /// floor through it, so it never reads as a lake (a chasm).</summary>
            public const float WaterTint = 0.6f;
        }

        /// <summary>
        /// Tornadoes: funnels that form on open floor while a floor's wave is alive, wander for
        /// <see cref="SpinSeconds"/> hurting a player standing in them, then die away. See
        /// Hazards/Tornado.cs.
        /// </summary>
        public static class Tornado
        {
            /// <summary>First floor a storm can roll. Never a boss or puzzle floor (the caller's say,
            /// as for the spire). How OFTEN is not a number here: an eligible floor storms exactly as
            /// often as it holds any one pit kind (HazardBuilder.PitKindChance), so Air's hazard -
            /// and the Sylph boon that answers it - turns up as much as Fire's, Earth's and Water's.</summary>
            public const int FromFloor = 5;

            /// <summary>Most funnels alive at once: one, then two from TwoFrom, three from ThreeFrom.</summary>
            public const int TwoFrom = 20;
            public const int ThreeFrom = 45;

            /// <summary>Seconds from the room being built to the first funnel - the wave arrives
            /// first, so the player meets the room before its weather.</summary>
            public const float FirstFormMin = 3f, FirstFormMax = 5f;
            /// <summary>Seconds between one funnel forming and the next, rolled each time.</summary>
            public const float FormIntervalMin = 4f, FormIntervalMax = 7.5f;

            /// <summary>
            /// The three phases. FORMING is the telegraph: dust and a ring on the ground where it
            /// will stand, harmless and still. SPINNING is the set lifetime, hurting and moving.
            /// DISSIPATING is harmless again, so the last frame of a fading funnel never ticks.
            /// </summary>
            public const float FormSeconds = 1.3f;
            public const float SpinSeconds = 8f;
            public const float DissipateSeconds = 0.9f;

            /// <summary>The damaging radius at the funnel's foot. The ring on the ground is drawn
            /// exactly on it - what hurts is what is drawn.</summary>
            public const float Radius = 0.6f;

            /// <summary>Damage per second inside, scaled by FloorDifficulty.Damage like the
            /// spire's lines - a roaming hazard keeps pace with the enemies it roams among.</summary>
            public const float DamagePerSecond = 8f;
            public const float TickInterval = 0.4f;

            /// <summary>
            /// Drift speed (u/s). Under every enemy's walk and well under the player's 3.1, so a
            /// funnel is always something you step round, never something that runs you down.
            /// </summary>
            public const float Speed = 1.25f;
            /// <summary>Peak wander turn rate (deg/s). Two incommensurate sines, so the path
            /// curls, loops and straightens rather than zig-zagging on a beat.</summary>
            public const float WanderDegreesPerSecond = 75f;

            /// <summary>How far from the player a funnel may form, and from another funnel.</summary>
            public const float FormPlayerClearance = 3.2f;
            public const float FormSpacing = 2.5f;

            /// <summary>Funnel height and top width (world units). The foot is narrow; the
            /// funnel widens as it rises.</summary>
            public const float Height = 2.1f;
            public const float TopWidth = 1.9f;
            /// <summary>Degrees per second the streaks circle the funnel.</summary>
            public const float SpinDegreesPerSecond = 520f;
        }

        /// <summary>
        /// THE PHIAL (the user's calls, 2026-11-03): the run's healing, carried and drunk - heals
        /// are meant to be scarce. Every character holds a Bronze phial; Silver and Gold are forged
        /// from boxes of their tier (ForgeScreen's PHIAL tab). Full at the run's start; each boss floor's
        /// clear puts ONE charge back, and so can the floor reward's restore ring - only with a
        /// charge missing, and not again for CardCooldownFloors after it is taken. Drinking roots the
        /// player for DrinkSeconds with no attack, art, release or defensive; a blow before the gulp
        /// (GulpSeconds) spills the charge. Sized against the showcase climb (BALANCE.md "The next
        /// pass"): a Bronze phial's 90% twice over is ~20% of max health a floor to floor 10.
        /// Tiers by index: 0 Bronze, 1 Silver, 2 Gold (CharacterProfile.PhialTier).
        /// </summary>
        public static class Phial
        {
            /// <summary>Three drinks at every tier (the user's call, 2026-11-08; was 4/5/6 - Bronze took a
            /// 4th with the floor-10 tuning, 2026-11-03). Forging a better phial now adds heal, not drinks.</summary>
            public static readonly int[] Charges = { 3, 3, 3 };
            public static readonly float[] HealFraction = { 0.30f, 0.35f, 0.40f };
            /// <summary>Boxes of the phial's own tier its forging costs (Silver, Gold).</summary>
            public const int CraftBoxes = 3;
            public const float DrinkSeconds = 0.9f;
            public const float GulpSeconds = 0.45f;
            /// <summary>Floors after the restore ring's charge is taken before it is offered again.</summary>
            public const int CardCooldownFloors = 2;

            public static int Clamp(int tier) => UnityEngine.Mathf.Clamp(tier, 0, Charges.Length - 1);
            public static int ChargesFor(int tier) => Charges[Clamp(tier)];
            public static float HealFor(int tier) => HealFraction[Clamp(tier)];
            public static Art.Gear.LootTier TierOf(int tier) => Clamp(tier) switch
            {
                0 => Art.Gear.LootTier.Bronze,
                1 => Art.Gear.LootTier.Silver,
                _ => Art.Gear.LootTier.Gold,
            };
        }

        /// <summary>
        /// Spires: a capture point that pays ONE boon for the rest of the floor (or, for Heal and
        /// Repair, once on the spot). See Hazards/Spire.cs.
        /// </summary>
        public static class Spire
        {
            // ---- When one appears ----

            /// <summary>Chance an eligible floor has a spire. Semi-rare: about one floor in five.
            /// Never on a boss or puzzle floor, and never more than one.</summary>
            public const float FloorChance = 0.2f;
            /// <summary>First floor a spire can appear - floor 1 is the introduction to the wave.</summary>
            public const int FromFloor = 2;

            // ---- The capture ----

            /// <summary>Radius of the capture ring - the player's body must be inside it.</summary>
            public const float CaptureRadius = 2.1f;
            /// <summary>Seconds of standing in the ring to capture it.</summary>
            public const float CaptureSeconds = 7f;
            /// <summary>Progress lost per second OUTSIDE the ring, as a fraction of the capture
            /// rate - 1 drains exactly as fast as it fills. Drains rather than resets: stepping
            /// out to dodge costs the time spent out, not the whole attempt. Enemies never pause
            /// it; they make standing there expensive instead.</summary>
            public const float DecayRate = 1f;
            /// <summary>Seconds for the spire to rise out of / sink into the floor.</summary>
            public const float SinkSeconds = 1.6f;
            /// <summary>Share of the floor's enemies that must be dead before the spire rises
            /// (at least one kill). Rising mid-fight is what makes it a floor EVENT rather than
            /// a fixture: the capture happens with most of the pack still on the floor.</summary>
            public const float RiseAtDefeatedFraction = 0.10f;

            /// <summary>The obelisk itself: solid, and blocks sight like a column.</summary>
            public const float BodyRadius = 0.42f;
            public const float BodyHeight = 1.9f;
            /// <summary>Clearance from the player's spawn and the doors to the RING. Pits are not
            /// avoided - a spire may stand in one.</summary>
            public const float Clearance = 1.4f;

            // ---- The boons ----

            public const float HealFraction = 0.35f;        // of max health, at capture
            public const float RepairFraction = 0.35f;      // of armour condition, at capture
            // The floor-long boons, in RUN-LAYER POINTS: added like a ledger entry and bent through
            // the same Vessel (RunModifiers), so a spire tops a run up and never past what the run
            // may hold. Haste and Swiftness were multipliers on top of the ledger - compounding with
            // it - until the stat core gave every run source one unit.
            public const float DamagePoints = 30f;          // Iron: a share of the base hit, as the ledger's damage boon
            public const float AttackSpeedPoints = 25f;     // Quicksilver
            public const float MoveSpeedPoints = 20f;       // Silver
            public const float CritChance = 0.15f;          // Gold: into the one crit pool (StatCurves.Crit)
            public const float DamageTakenMul = 0.75f;      // Tin: mitigation, inside the one floor (StatCurves.Incoming)

            // ---- Challenge: rotating damage lines ----

            /// <summary>Chance a spire carries lines, rising with depth.</summary>
            public const float LinesBaseChance = 0.35f;
            public const float LinesChancePerFloor = 0.01f;
            public const float LinesMaxChance = 0.85f;
            /// <summary>Line count by depth: 1, then 2 from LinesTwoFrom, 3 from LinesThreeFrom.</summary>
            public const int LinesTwoFrom = 15;
            public const int LinesThreeFrom = 40;
            /// <summary>Sweep speed (deg/s), rising with depth to the max. Slow enough to step over
            /// at the base speed; the danger is a second line arriving while you're stepping.</summary>
            public const float LinesBaseSpeed = 38f;
            public const float LinesSpeedPerFloor = 0.6f;
            public const float LinesMaxSpeed = 85f;
            /// <summary>Half-width of a line's damaging band, world units.</summary>
            public const float LineHalfWidth = 0.22f;
            /// <summary>Damage per hit (scaled by FloorDifficulty.Damage), and the gap before the
            /// same line can hit again - a line sweeping over a stationary player hits once.</summary>
            public const float LineDamage = 9f;
            public const float LineHitCooldown = 0.6f;

            // ---- Challenge: the range bubble ----

            /// <summary>Chance a spire carries a bubble. From BubbleFromFloor only.</summary>
            public const int BubbleFromFloor = 6;
            public const float BubbleBaseChance = 0.3f;
            public const float BubbleChancePerFloor = 0.005f;
            public const float BubbleMaxChance = 0.6f;
        }

        /// <summary>
        /// DIMINISHING RETURNS - see Art.Gear.StatCurves for the shape and docs/balance for why.
        ///
        /// Two layers, each with its own thresholds, multiplied together: the CHARACTER (gear and
        /// the board) and the RUN (the ledger and a spire's floor boon). A stat is linear up to its
        /// KNEE - so ordinary play reads the printed number exactly - then bends toward its CAP.
        /// The run layer's thresholds are the VESSEL: they grow with the element's mastery level, so
        /// boons cannot carry an unlevelled character past what gear and the board give.
        ///
        /// All in percentage points. A knee at or above its cap means no curve at all.
        /// </summary>
        public static class Stats
        {
            // ---- the character layer: knee, cap ----
            public const float DamageKnee = 80f, DamageCap = 200f;
            public const float AttackSpeedKnee = 50f, AttackSpeedCap = 120f;
            public const float MoveSpeedKnee = 30f, MoveSpeedCap = 60f;   // was 20 / 40: raised 2026-11-18 so a built character's feet keep up with its +120% swings
            public const float CritDamageKnee = 60f, CritDamageCap = 150f;
            public const float WeaponArtKnee = 60f, WeaponArtCap = 150f;
            public const float RangeKnee = 25f, RangeCap = 50f;
            public const float AreaKnee = 40f, AreaCap = 80f;
            public const float ElementGrowthKnee = 50f, ElementGrowthCap = 120f;
            // Elemental Power reaches further than the rest (2026-10-12): it is the one stat an
            // Elementalist's releases are made of, and at 80 a Max Elementalist's (100) was already
            // bent. Its gear scale was left alone, so it takes MORE gear to fill (GearRoller.KindScale).
            public const float ElementalPowerKnee = 120f, ElementalPowerCap = 240f;
            public const float MaxHpKnee = 60f, MaxHpCap = 150f;

            // ---- the run layer (the Vessel at full mastery): knee, cap ----
            public const float RunDamageKnee = 50f, RunDamageCap = 100f;
            public const float RunAttackSpeedKnee = 30f, RunAttackSpeedCap = 60f;
            public const float RunMoveSpeedKnee = 15f, RunMoveSpeedCap = 30f;
            public const float RunWeaponArtKnee = 50f, RunWeaponArtCap = 100f;
            // The exchange rebuild (2026-10-05) put every stat the ledger touches under the Vessel,
            // so no boon escapes it by naming a stat it did not cover.
            public const float RunCritDamageKnee = 40f, RunCritDamageCap = 80f;
            public const float RunElementalPowerKnee = 40f, RunElementalPowerCap = 80f;
            public const float RunElementGrowthKnee = 30f, RunElementGrowthCap = 60f;
            public const float RunAreaKnee = 25f, RunAreaCap = 50f;
            public const float RunRangeKnee = 15f, RunRangeCap = 30f;
            public const float RunMaxHpKnee = 25f, RunMaxHpCap = 50f;

            /// <summary>The Vessel at mastery level 0, as a share of its full size: an unlevelled
            /// character's boons saturate at half the thresholds a capped one's do. It grows
            /// linearly to full at Mastery.LevelCap.</summary>
            public const float VesselAtLevelZero = 0.35f;

            /// <summary>
            /// Crit chance is ONE pool - base, element, gear, ledger, the perfect streak - with ONE cap
            /// for every element. An element only reaches it sooner. Chance past the cap is not lost:
            /// each whole 1.0 of it adds this much to the crit multiplier, so a player who prefers a
            /// little less chance and more damage, or overshoots, never wastes a point.
            /// </summary>
            public const float CritChanceCap = 0.60f;
            public const float CritOverflowToDamage = 1.5f;

            /// <summary>Lifesteal from every source, as one pool, never above this fraction.</summary>
            public const float LifestealCap = 0.12f;

            /// <summary>
            /// The most lifesteal may heal per second, as a share of max health. Deep down, uncapped
            /// lifesteal healed up to 98% of max health a second (2026-10-05 baseline), so a fight was
            /// a one-shot or nothing; capped, it tops you up between hits instead.
            /// </summary>
            public const float LifestealHealPerSecond = 0.025f;

            /// <summary>The least share of a hit that always gets through stat-based mitigation
            /// (armour condition, Resilience, Graze/Brace, the element, the ledger) - stacked
            /// defence makes you sturdy, never untouchable.</summary>
            public const float IncomingFloor = 0.35f;
        }

        /// <summary>
        /// THE FOUR ELEMENTS, in one place for the game and the balance model alike.
        ///
        /// HEAD STARTS, NOT CEILINGS. An element's passives are stat POINTS that join the
        /// character's own (gear and the board) before the character curve bends them - see
        /// Art.Gear.StatCurves. An element reaches a threshold sooner than another, never higher; a
        /// penalty (Earth's slower swings) means needing more gear for the same cap, not a lower one.
        ///
        /// RELEASES SCALE WITH THE PLAYER. Release damage is in HIT UNITS - multiples of the player's
        /// own basic hit (PlayerController.HitUnit) - and then Elemental Power on top, so gear, the
        /// board and depth carry a release forward the way they carry a swing. Their radii grow with
        /// Area (StatKind.AoeRadius), like every other area attack.
        /// </summary>
        ///
        /// CALIBRATED 2026-10-12 by Balance.Assay.CalibrateElements, on WORTH - sqrt(damage x
        /// survival), the crowd counted (docs/balance/2026-10-12-calibration.md): the worst build's
        /// spread across the four elements 41% -> 9%, with Tuning.Player.HpEarth/HpAir and Earth's
        /// reductions searched alongside. Inside ranges that keep each element itself - Earth the
        /// toughest and clearly slower, Air light, fast and the most fragile, Water's release its
        /// whole identity (it sits at 5.9 s, over the 3-5 s band, by the user's call). Re-run it
        /// after any change to gear, the board or the curves, and copy what it finds back here.
        public static class Elements
        {
            /// <summary>
            /// THE METER A LANDED SWING FILLS (2026-11-05, the user's call): the same for Fire and
            /// Water - a share of a full meter, once per swing or throw however many bodies it
            /// catches, ranged hits included. Each then has its own bonus and its own way to lose it:
            /// Water doubles on soaked and a miss costs it; Fire also fills on a hit taken or parried
            /// and drains whenever nothing is filling it.
            /// </summary>
            public const float MeterPerSwing = 0.09f;

            /// <summary>Fire: heat, filled by fighting - hits landed, taken and parried - and drained
            /// whenever nothing fills it. Shown and read as five whole stacks.</summary>
            public static class Fire
            {
                public const int MaxStacks = 5;

                /// <summary>A hit taken or parried fills what a landed swing does, at most once in
                /// this many seconds, so a swarm cannot fill it in a moment.</summary>
                public const float HitTakenEvery = 0.5f;

                /// <summary>Seconds with nothing filling heat before it drains - only the gap between
                /// swings; kiting drains it.</summary>
                public const float DrainAfter = 1.5f;

                /// <summary>Stacks of heat drained a second once it drains.</summary>
                public const float DrainStacksPerSecond = 1f;

                /// <summary>Damage points per stack held - the ladder's steady head start.</summary>
                public const float StackDamagePoints = 5f;

                /// <summary>Rung 1, FUEL: a swing landing on a BURNING enemy banks this many stacks
                /// instead of one - Fire's mirror of Water's soaked enemies filling its meter twice.</summary>
                public const int FuelStacks = 2;

                /// <summary>Rung 2: attack speed points while at least two stacks are held.</summary>
                public const float HastePoints = 15f;

                /// <summary>Rung 3, STOKE: heat drains this many times slower while three or more stacks are held.</summary>
                public const float StokeDrainDiv = 2f;

                /// <summary>Rung 4: a landed hit splashes this share of itself onto one more nearby enemy.</summary>
                public const float SplashFraction = 0.25f;
                public const float SplashRadius = 2.2f;

                // ---- ERUPT, the first release: burning ground around the player ----
                public const int EruptPools = 7;
                public const float EruptSpread = 5.5f;
                public const float PoolRadius = 1.15f;
                public const float PoolSeconds = 5f;
                public const float PoolHitUnitsPerSecond = 6f;

                // ---- IGNITE, the second release: a window in which every landed hit burns ----
                public const float IgniteSeconds = 8f;
                /// <summary>Each hit inside the window burns for this share of itself per second,
                /// merged by MAX with the burn already on the target (StatusEffects.ApplyBurn).</summary>
                public const float IgniteBurnFraction = 0.24f;
                /// <summary>How long a burn lit inside the window keeps burning after its last refresh.</summary>
                public const float IgniteBurnSeconds = 2f;
            }

            /// <summary>Water: a tiered meter built by landing hits - soak, surge, burst.</summary>
            public static class Water
            {
                /// <summary>A standing head start - everything else Water has is its release.</summary>
                public const float DamagePoints = 15f;
                public const float GainPerHit = MeterPerSwing;
                public const float SoakedGainMultiplier = 2f;
                /// <summary>A miss (a swing that meets nothing, an arrow that strikes nothing) costs a
                /// quarter of a tier, at most once in MissEvery seconds - a volley is one miss.</summary>
                public const float MissCost = 1f / 12f;
                public const float MissEvery = 0.4f;
                public const float Radius = 4.4f;

                /// <summary>Attack speed points while a surge runs.</summary>
                public const float SurgePoints = 45f;
                public const float SurgeSecondsTier2 = 6f;
                public const float SurgeSecondsTier3 = 9f;

                public const float SoakSeconds = 4f;
                public const float SoakVulnerability = 1.35f;

                /// <summary>The tier-3 burst on everything it catches. Burst is the crowd's kind
                /// (RELEASES.md "Single target and the crowd"), so since 2026-11-05 nothing is shared:
                /// BurstSplitFalloff 0 hands every body the whole of it (it was a pool split n^0.8).</summary>
                public const float BurstHitUnits = 7f;
                public const float BurstSplitFalloff = 0f;
                public const float BurstKnockback = 6f;
            }

            /// <summary>Earth: a stillness meter - stand to charge, quake to spend.</summary>
            public static class Earth
            {
                public const float DamagePoints = 30f;
                public const float AttackSpeedPoints = -15f;
                public const float StillDamageReduction = 0.15f, MovingDamageReduction = 0.05f;
                public const float StillPoise = 0.9f, MovingPoise = 0.55f;

                public const float ChargeSeconds = 5f;
                public const float MovingDecaySeconds = 2f;
                public const float AftershockPerSeconds = 1.5f;
                public const float Radius = 4.8f;

                /// <summary>One shock: this plus PerCharge times the charge spent, in hit units.</summary>
                public const float ShockHitUnits = 1.5f;
                public const float ShockHitUnitsPerCharge = 2.65f;
                public const float ShockKnockback = 7f;
                public const float StaggerSeconds = 2.5f;
            }

            /// <summary>Air: momentum built by moving, Accuracy by an unbroken streak.</summary>
            public static class Air
            {
                public const float DamagePoints = -45f;
                public const float AttackSpeedPoints = 0f;
                public const float AttackSpeedPointsPerMomentum = 70f;
                public const float MoveSpeedPointsPerMomentum = 35f;
                /// <summary>Crit damage points - Air's crits land harder than anyone else's from the
                /// start.</summary>
                public const float CritDamagePoints = 12.5f;

                public const float BaseCrit = 0.15f;
                /// <summary>Accuracy points a hit in the streak adds (2026-11-05, the user's call - it
                /// was 4% crit): at the cap, every hit lands at the top of its damage range. A miss
                /// resets the streak and costs no momentum.</summary>
                public const float AccuracyPerStreak = 12.5f;
                public const int StreakCap = 8;

                public const float MomentumPerSecond = 0.20f;
                public const float MomentumDecay = 0.06f;
                public const float MomentumDecayStill = 0.20f;
                public const float MomentumPerCrit = 0.10f;

                // ---- GUST, the first release: a timed self-buff ----
                public const float GustSeconds = 6f;
                public const float GustRangeBonus = 1.3f;
                public const float GustMoveSpeedPoints = 50f;
                public const float GustLifesteal = 0.15f;
                /// <summary>Damage points while the gust runs - its damage payoff, scaled by
                /// Elemental Power like every release's.</summary>
                public const float GustDamagePoints = 35f;

                // ---- SQUALL, the second release: vortices scattered around the player ----
                public const int VortexCount = 5;
                public const float VortexSpread = 4.5f;
                public const float VortexRadius = 1.3f;
                public const float VortexPullForce = 4f;
                public const float VortexNearHitUnitsPerSecond = 15.5f;
                public const float VortexFarHitUnitsPerSecond = 3f;
                public const float VortexSeconds = 3.2f;
            }
        }

        /// <summary>
        /// The cosmetic economy held PER CHARACTER in the database (the user's calls, 2026-10-25;
        /// MONETIZATION.md "The plan as of 2026-10-25"): dye CHARGES (a Diamond box breaks into
        /// <see cref="ChargesPerBox"/>), earned DYES (a count, never a token until withdrawn), POSES
        /// (untradeable, never duplicated) and the once-per-character MILESTONES. The SERVICE decides
        /// every one of them for a service player - its copy of these numbers is
        /// web/service/src/cosmetics.ts, keep the two in step; a LOCAL save rolls them here.
        /// </summary>
        /// <summary>
        /// BOOTH SHOTS - pictures from the portrait booth kept to hang in the hub's frames (the user's calls,
        /// 2026-11-13: the moment as taken, kept with the character on the service, twelve each).
        /// web/service/src/cosmetics.ts holds the service's copy - keep the two in step.
        /// </summary>
        public static class Booth
        {
            /// <summary>Shots a character keeps; one more asks which to replace.</summary>
            public const int ShotsKept = 12;
            /// <summary>The most one shot's PNG may weigh - the art's own pixel size is a few KB.</summary>
            public const int ShotMaxBytes = 96 * 1024;
        }

        /// <summary>
        /// QUARTZ (GEAR.md "Quartz"; the user's calls 2026-11-17, the numbers mine): off-chain boxes of
        /// single worn cosmetics. The service decides them (web/service/src/runFormat.ts - keep in step);
        /// these are what a LOCAL save rolls with. None in the showcase.
        /// </summary>
        public static class Quartz
        {
            /// <summary>A cleared floor's last enemy, by ENEMY BAND (RunFormat.EnemyBand): 0.5% to 1.5%.</summary>
            public static readonly float[] BandRates = { 0.005f, 0.0075f, 0.01f, 0.0125f, 0.015f };
            /// <summary>A rolled avatar's own box (Short: floor 25) - replaced the 1% pose roll.</summary>
            public const float AvatarChance = 0.10f;
            /// <summary>Every final-floor clear.</summary>
            public const float FinalChance = 0.20f;

            /// <summary>The Labyrinth's box: a maze in this ENEMY BAND (the last) holds it - or, with no
            /// Labyrinth forecast there, one in the band before. Half of them (MazeChance).</summary>
            public const int MazeBand = 4;
            public const float MazeChance = 0.5f;

            /// <summary>Whether this run rolls Quartz at all - never in the showcase.</summary>
            public static bool Rolls => !RunFormat.Showcase;

            public static float FloorChance(int floor)
                => Rolls ? BandRates[UnityEngine.Mathf.Clamp(RunFormat.EnemyBand(floor), 0, BandRates.Length - 1)] : 0f;
        }

        public static class Cosmetics
        {
            /// <summary>
            /// The poses EVERY character has at the portrait booth (the user's call, 2026-11-02: three
            /// to five, all can use) - on a picture and on the portrait NFT alike; the rest of
            /// PoseCatalog stays earned. Mine, from the booth's sheet of all ten: four that stand
            /// upright and differ in silhouette - the blade level, point down, upright, across the
            /// chest. Overhead, Hanging, Coil and Leap tilt the whole body; Planted leaves debris that
            /// never fades while the booth holds the pause.
            /// </summary>
            // + Shoulder Carry (2026-11-18): the greatsword's carry until the stances replaced it, so open to everyone rather than
            // rolled - nobody loses the look they had
            public static readonly string[] OpenPoses = { "pose.guard", "pose.vigil", "pose.salute", "pose.ready", "pose.shoulder" };

            /// <summary>Whether a character may stand in <paramref name="pose"/>: an open pose, or one it earned.</summary>
            public static bool MayPose(Chain.CharacterProfile profile, string pose)
                => !string.IsNullOrEmpty(pose)
                   && (System.Array.IndexOf(OpenPoses, pose) >= 0 || (profile?.Items != null && profile.Items.HasPose(pose)));

            /// <summary>A Diamond box broken for dye charges: one set's worth (7 pieces).</summary>
            public const int ChargesPerBox = 7;

            /// <summary>A RARE dye (Rare or Very Rare swatch) on top of a rolled avatar's boxes.</summary>
            public const float AvatarRareDyeChance = 0.03f;
            /// <summary>A rare dye INSTEAD of the Gold boxes on a later final-floor clear that week.</summary>
            public const float FinalLaterRareDyeChance = 0.04f;
            /// <summary>How a rare dye is drawn between the two rarities.</summary>
            public const int RareWeight = 3, VeryRareWeight = 1;

            /// <summary>A POSE per avatar kill - a rolled avatar and EVERY final-floor clear, flat, so
            /// poses track playtime. From the poses the character lacks; with all owned it pays Gold.</summary>
            public const float PoseChance = 0.01f;
            public const int PoseGoldMin = 2, PoseGoldMax = 3;

            /// <summary>
            /// The MILESTONES, once per character, by the floor first cleared - the Short Descent's
            /// first floor-25 clear (its first avatar) pays a Diamond box and a dye; its first 30, 40
            /// and 50 a dye each. Classic is at the same DEPTH (its floors count once, the Short
            /// Descent's twice): 50, 60, 80, 100 - my mapping, the plan was framed for the Short
            /// Descent alone. Dyes climb in rarity with the floor (<see cref="MilestoneDyeRarity"/>).
            /// </summary>
            public static readonly int[] ShortMilestoneFloors = { 25, 30, 40, 50 };
            public static readonly int[] ClassicMilestoneFloors = { 50, 60, 80, 100 };
            public static readonly Art.Gear.DyeRarity[] MilestoneDyeRarity =
                { Art.Gear.DyeRarity.Uncommon, Art.Gear.DyeRarity.Uncommon, Art.Gear.DyeRarity.Rare, Art.Gear.DyeRarity.VeryRare };
            public static int[] MilestoneFloors => RunFormat.Short ? ShortMilestoneFloors : ClassicMilestoneFloors;
            /// <summary>The milestone (index into the floors) that also pays the Diamond box.</summary>
            public const int MilestoneBoxIndex = 0;
        }

        /// <summary>
        /// Magnitudes for GearRoller's per-slot stat rolls. Diamond and Black Diamond roll nothing -
        /// both are cosmetic tiers (Black Diamond's power is its relic's finisher, not stats).
        /// </summary>
        public static class GearRoll
        {
            /// <summary>Guaranteed Armor points on every rollable piece, before tier scaling.</summary>
            public const float FloorArmorSilver = 4f;
            public const float FloorArmorGold = 8f;

            /// <summary>
            /// Guaranteed MaxHp points on every rollable ARMOUR piece, before tier scaling.
            ///
            /// Halved and more (3/6 to 1.25/2.5) on 2026-10-05: ten armour pieces on the Max player
            /// summed to 74 points, past Max HP's knee of 60 from the floor alone, so a piece rolled
            /// for health was mostly bent away. Now the floor gives the Max player about half the
            /// knee (31 points) and targeting health is what carries it the rest of the way.
            /// </summary>
            public const float FloorMaxHpSilver = 1.25f;
            public const float FloorMaxHpGold = 2.5f;

            /// <summary>The PRIMARY stat's fixed magnitude, before star scaling and the stat's own
            /// GearRoller.KindScale. A primary never rolls a range.</summary>
            public const float PoolStatSilver = 6f;
            public const float PoolStatGold = 12f;

            /// <summary>
            /// A WEAPON's primary against an armour piece's, for the same stat and tier. The weapon is
            /// the one slot every build fills and the only piece without the armour floor, so its
            /// primary carries more. Sub-stat ranges are the same on every slot.
            /// </summary>
            public const float WeaponPrimaryMul = 1.5f;

            /// <summary>
            /// What a Bronze piece is worth against the same Silver roll.
            ///
            /// Bronze is the floor tier the shallow floors pay, so it scales OFF Silver rather
            /// than carrying its own column - "a weaker Silver" is the whole idea, and it keeps
            /// GearRoller.TierScale's (silver, gold) shape intact at every call site.
            ///
            /// Bronze comes from the floor drop table and from Bronze boxes.
            /// </summary>
            public const float BronzeFraction = 0.5f;

            /// <summary>
            /// The star level a floor's GEAR drop comes in at (the user's calls, 2026-10-09, when
            /// the per-floor voucher was removed). Every star level is obtainable in every tier at
            /// every depth, but the odds CLIMB the deeper the floor is into that tier's band:
            /// `RunLoot.TierStartFloor` (Bronze 1, Silver 25, Gold 50) is the Min end, and
            /// `DropStarRampFloors` past it is the Max end, held from there on. So a Bronze drop on
            /// floor 80 is usually starred, a Gold one on floor 50 rarely. Rolled three, two, one;
            /// the rest is base.
            ///
            /// What it buys: a starred drop is the work of 2 / 4 / 8 matching base pieces, so the
            /// primary-stat lottery (1 in 5 to 1 in 20 for one exact MatchKey) wastes less of a run.
            /// Relics never roll stars (they carry no stats and never combine). A Gold three-star
            /// is the cap - it can't combine further - and Gold reaches its Max only at floor 100.
            /// </summary>
            public const float DropStarRampFloors = 50f;
            public const float DropOneStarMin = 0.10f, DropOneStarMax = 0.30f;
            public const float DropTwoStarMin = 0.01f, DropTwoStarMax = 0.10f;
            public const float DropThreeStarMin = 0.0005f, DropThreeStarMax = 0.005f;

            /// <summary>
            /// Chance any ENEMY drops a gear piece, PER BASIC CHASER IT IS WORTH - the Rift Box's
            /// measure (Tuning.Boss.RiftBoxDropChance), at four times its rate. Gear used to drop
            /// once per CLEARED FLOOR, so a full clear came home with ~100 pieces (the user's call,
            /// 2026-10-11: way too much). Now ordinary floors drop nothing on the clear; BOSS
            /// floors pay a guaranteed box (RunLoot.RollBossBox), and enemies drop gear at this
            /// rate. Off the composer's 1166 Chasers' worth a full clear: ~1.2 pieces by floor 25,
            /// ~3.9 by 50, ~6.9 by 75, ~9.3 at 100 - plus 12 boss boxes, ~21 things a full clear
            /// (the target was 20-25, boxes counted).
            /// </summary>
            public const float EnemyGearDropChance = 1f / 125f;

            /// <summary>
            /// The design-box drops (the user's calls, 2026-10-09). The avatar bosses at 25, 50 and
            /// 75 can each drop a Diamond box and a Black Diamond box, rolled separately, ON TOP of
            /// the floor's own loot.
            ///
            /// FLOOR 100's own box is the SERVICE's decision (Chain/FinalFloorReward; the service's
            /// copy of these numbers is web/service/src/finalFloor.ts - keep them in step): the
            /// FIRST floor-100 clear of the week per CHARACTER pays a Diamond box, a Black Diamond
            /// box 1% of the time instead - the weekly guarantee, turning at Sunday 00:00 UTC; every
            /// later clear that week pays Diamond 2%, Black Diamond 1%, otherwise 2-3 GOLD boxes
            /// (the user's calls, 2026-10-13). A guaranteed Diamond box EVERY clear cost the service
            /// more per heavy player than any price recovered - every design box opened mints a
            /// token the service pays for.
            /// </summary>
            public const float AvatarDiamondBoxChance = 0.02f;
            public const float AvatarBlackDiamondBoxChance = 0.005f;
            public const float FinalGuaranteedBlackDiamondChance = 0.01f;
            public const float FinalLaterDiamondChance = 0.02f;
            public const float FinalLaterBlackDiamondChance = 0.01f;
            public const int FinalGoldBoxesMin = 2, FinalGoldBoxesMax = 3;

            /// <summary>
            /// THE SHORT DESCENT's design-box rates (SHORT-DESCENT.md, "Diamond and Black Diamond"):
            /// held per HOUR to Classic's - a Short run is ~2.3 to a Classic one - and the final floor
            /// paying more than the avatar, or short runs to it would be the farm. The service's copy
            /// is web/service/src/runFormat.ts; these are what a LOCAL save rolls with.
            /// </summary>
            public const float ShortAvatarDiamondBoxChance = 0.01f;

            /// <summary>
            /// THE SHORT DESCENT's enemy drops (gear, Rift Boxes) held PER HOUR to Classic's
            /// (SHORT-DESCENT.md, "The economy"). Measured off the wave budget, 2026-10-20: a Classic
            /// run fights ~549 Chaser-equivalents in ~140 min (~3.9 a minute), a Short one ~241 in ~70
            /// (60 of clock and its menus, ~3.4) - so x1.15. Both run lengths are estimates; re-measure
            /// against timed runs.
            /// </summary>
            public const float ShortDropScale = 1.15f;
            public static float FormatDropScale => RunFormat.Short ? ShortDropScale : 1f;

            /// <summary>
            /// Enemy gear drops in ENEMY BAND 0 (RunFormat.EnemyBand) multiplied by this (the user's
            /// call, 2026-10-30): band 0 fights ~35 Chasers' worth, so at the base rate a run came out
            /// of it with ~0.3 pieces - nothing to wear before the first boss. x8 is ~2.6. Gear only,
            /// not Rift Boxes, and every later band keeps the base rate.
            /// </summary>
            public const float BandZeroGearDropScale = 8f;
            public const float ShortAvatarBlackDiamondBoxChance = 0.0025f;
            public const float ShortFinalLaterDiamondChance = 0.025f;
            public const float ShortFinalLaterBlackDiamondChance = 0.0075f;

            /// <summary>
            /// Forge box costs, in boxes of the tier being spent. Combining costs NO boxes - two
            /// pieces are the price - but PROMOTING (three stars into the next tier) also takes a
            /// RIFT BOX (`PromoteRiftBoxCost`). Boxes buy randomness or remove it: a random
            /// redemption, a re-roll of one sub-stat's value (the item's own tier), a re-roll of
            /// which stat that sub-stat is, or a targeted redemption, which costs the most because
            /// choosing the exact slot (and weapon class) is the thing being paid for. Targeted
            /// redemption is Bronze/Silver/Gold only - Diamond and Black Diamond boxes always open
            /// at random.
            /// </summary>
            public const int PromoteRiftBoxCost = 1;

            /// <summary>Rift Boxes it takes to insure a stake at the door: an insured stake comes
            /// home on death instead of being destroyed (no partner is paid).</summary>
            public const int StakeInsuranceRiftBoxCost = 1;

            public const int ForgeRandomRedeemBoxCost = 1;
            public const int ForgeRerollValueBoxCost = 1;
            public const int ForgeRerollStatBoxCost = 2;
            public const int ForgeTargetedRedeemBoxCost = 4;

            /// <summary>
            /// SALVAGE (the user's call, 2026-10-09): an unwanted Bronze/Silver/Gold piece breaks
            /// down into CALX of its own tier - one per base piece it is worth (2^stars: a three-star
            /// is eight base pieces combined), one for a relic - and this many calx make a box of
            /// that tier. 3 = a third of a box per base piece.
            ///
            /// Priced against the odds of a MATCH, not as a ratio: with targeted redemption at four
            /// boxes and a 1-in-5 primary, a third of a box per piece speeds up building one exact
            /// MatchKey ~1.6x on top of drops and boxes. Combining drops stays the main path. Must
            /// stay above 1 - a box opens into a base piece, so at 1 or below salvage-and-redeem
            /// would cost nothing.
            /// </summary>
            public const int CalxPerBox = 3;

            /// <summary>
            /// Star multipliers GearRoller.UpgradeScale applies to EVERY stat on a piece.
            /// Independent of LootTier (which stays pure RNG rarity). Keep ThreeStarScale below
            /// 1/BronzeFraction (and below Gold/Silver) so a promotion is never a downgrade.
            /// </summary>
            public const float OneStarScale = 1.15f;
            public const float TwoStarScale = 1.3f;
            public const float ThreeStarScale = 1.45f;

            /// <summary>
            /// A sub-stat's range as fractions of its tier's ARMOUR primary value. The top stays below
            /// 1 so a primary always beats a sub-stat of its own kind. A Gold piece can stack one stat
            /// four times (primary + three identical sub-stats) - GearRoller.KindScale sizes each
            /// stat so that piece, at three stars and mid-range rolls, is about half the stat's knee.
            /// Changing these re-values every stored roll: see GearRoller.TablesVersion.
            /// </summary>
            public const float SubStatMinFraction = 0.25f;
            public const float SubStatMaxFraction = 0.6f;
        }

        /// <summary>
        /// The chest's active defensive ability. All four share ParryWindowSeconds as an
        /// omnidirectional parry-eligible instant at the moment of activation; what follows it
        /// differs per ability - see PlayerController's own defensive-ability block.
        /// </summary>
        public static class Defense
        {
            /// <summary>
            /// Armour wear is weighted by how HARD the blow was: a hit of the floor's Chaser
            /// swing (ChaserDamage x FloorDifficulty.Damage) costs one ArmorWearPerHit, a 4.5
            /// damage fire-pit tick ~0.3 of one. A flat wear per EVENT made every damage-over-time
            /// tick (pits, spikes, a turret beam, a mortar's flame at 5 ticks a second) a full
            /// blow - one floor took armour to half. Measured on the RAW amount, before
            /// mitigation, so worn armour raising damage taken can't feed back into faster wear.
            /// </summary>
            public const float WearReferenceHit = Enemy.ChaserDamage;

            /// <summary>
            /// PROTECTION THAT WEARS (the user's call, 2026-11-03): an intact armour piece turns away
            /// this share of every hit, by its tier, and wear strips it away in step with its
            /// condition - a broken piece protects nothing (Durability.DamageTakenMultiplier). Eight
            /// armour slots, so a full set of one tier turns away eight times this: Bronze 24%,
            /// Silver 30%, Gold 36%. Diamond and Black Diamond protect as Gold. Inside the
            /// mitigation floor (Tuning.Stats.IncomingFloor) with Resilience, Graze and Brace.
            ///
            /// Replaced the old model, where armour protected NOTHING and only worn armour cost
            /// up to +50% damage taken - clean play kept a penalty away rather than earning cover.
            /// </summary>
            public const float ProtectionBronze = 0.03f;
            public const float ProtectionSilver = 0.0375f;
            public const float ProtectionGold = 0.045f;

            public static float ProtectionFor(Art.Gear.LootTier tier) => tier switch
            {
                Art.Gear.LootTier.Bronze => ProtectionBronze,
                Art.Gear.LootTier.Silver => ProtectionSilver,
                _ => ProtectionGold,
            };

            /// <summary>
            /// Condition one Chaser-sized blow takes from every armour piece, of its 100 (more with
            /// Armor - Durability.EffectiveMax). Raised from 1.4 with the protection model (the
            /// user: "armour may not wear fast enough"): twenty unplated blows break a set with no
            /// Armor, so a careless floor strips it and a clean one costs a fifth. Was a scene
            /// field on GameBootstrap.
            /// </summary>
            public const float ArmorWearPerHit = 5f;
            /// <summary>The most wear one blow can cost, in blows - a boss mechanic sized off
            /// max HP would otherwise strip a whole set in one read.</summary>
            public const float WearMaxBlows = 3f;

            /// <summary>
            /// PLATING (the user's call, 2026-10-20): each floor, armour takes this many Armour
            /// points' worth of blows per blow absorbed before it starts to WEAR - the character's
            /// Armour stat / this = Chaser-sized blows a floor that cost nothing. Before plating,
            /// Armour only grew the pool, the penalty began at the first point of wear, and
            /// condition fell off a cliff around floor 45 of a run (docs/balance/2026-10-20-exchange-review.md,
            /// EXCHANGE.md section 8). With ~99 Armour the strongest builds take ~20 of a floor's ~27
            /// modelled blows free. A gear threshold: a cost may lower it, no boon may raise it.
            /// </summary>
            public const float ArmorPerPlate = 5f;

            /// <summary>
            /// Shared across all four. This is Parry Stance's ENTIRE active duration - it has no
            /// benefit beyond the check itself, which is the trade for its much shorter cooldown.
            /// </summary>
            public const float ParryWindowSeconds = 0.2f;

            /// <summary>
            /// COMMITMENT (the user's call, 2026-11-03): no defensive while a weapon art is still
            /// coming - from its press until its strike. A press in that time is held this long and
            /// fires on the strike if it is still fresh, so a guard pressed a hair early is not
            /// lost; one pressed at the start of a long wind-up is (PlayerController.ArtCommitted).
            /// </summary>
            public const float GuardBufferSeconds = 0.2f;

            /// <summary>
            /// Also the i-frame window (Health.Immune - see ActivateDefensiveAbility) and the
            /// duration Dash() locks out steering for. Cut from 1s to 0.25s: at DashSpeed below,
            /// the OLD pair (14 u/s over 1s) covered more than half the 24-unit-wide arena and felt
            /// glacial doing it once the distance itself was fixed to a sane 3.6 units at 1s. A
            /// quick burst reads as a dash; the same 3.6 units spent over a full second reads as a
            /// slow glide. Distance is what DashSpeed * DashSeconds must keep equal to - see below.
            /// </summary>
            public const float DashSeconds = 0.25f;
            public const float DashCooldown = 5f;

            /// <summary>
            /// World units per second, so DashSpeed * DashSeconds is the total distance travelled
            /// (damping is suspended for the duration - see PlayerController.Dash) - currently
            /// 14.4 * 0.25 = 3.6 units, about four of the character's own body-heights (~0.9 each).
            /// If DashSeconds is retuned, this must move with it to keep that distance - the speed
            /// alone is not the tuning knob, the pair is.
            /// </summary>
            public const float DashSpeed = 14.4f;

            public const float BarrierSeconds = 2f;
            public const float BarrierCooldown = 5f;

            /// <summary>
            /// Cosine of the half-angle a hit must fall within, relative to facing, to count as
            /// "in front" for Barrier's block. 0.5 = 60 degrees either side, a 120-degree cone.
            ///
            /// The dome is drawn from this same number (see BarrierDome) rather than from a
            /// second one that looks about right - a shell covering more of the circle than the
            /// block does is a picture telling the player they are safe where they are not.
            /// </summary>
            public const float BarrierFrontDot = 0.5f;

            /// <summary>
            /// Radius of Barrier's dome, world units. The character is about 0.9 tall, so this
            /// clears the head with room rather than sitting on the silhouette.
            /// </summary>
            public const float BarrierDomeRadius = 1.15f;

            /// <summary>
            /// Edge length of one hex panel measured ON THE SHELL, in the dome's own angular
            /// units (radians of arc from the zenith) - not screen units, which is why the cells
            /// visibly foreshorten toward the rim without anything drawing them smaller there.
            /// </summary>
            public const float BarrierHexCell = 0.30f;

            /// <summary>Electric blue. Alpha is the lattice's peak; the panel interiors sit well under it.</summary>
            public static readonly UnityEngine.Color BarrierColor = new(0.30f, 0.72f, 1f, 0.90f);

            /// <summary>
            /// How much of the lattice still draws OUTSIDE the covered arc. Not zero: the dome is
            /// a shape, and a 120-degree crescent floating beside the player reads as a stray arc
            /// rather than as a shell with an open back. Faint enough that nobody mistakes the
            /// ghosted half for protection.
            /// </summary>
            public const float BarrierGhostAlpha = 0.14f;

            public const float BulwarkSeconds = 1f;
            public const float BulwarkCooldown = 5f;

            /// <summary>Flat multiplier while Bulwark is active - a straight reduction, not run through the points system, since this is a timed activation rather than a permanent gear stat.</summary>
            public const float BulwarkDamageMultiplier = 0.5f;

            public const float ParryStanceCooldown = 2.5f;

            // ---- the shared window's tell (see Player/GuardRing.cs) ----
            //
            // One ring, drawn for ALL FOUR abilities, because the window genuinely is the same
            // for all four. What each ability adds on top of it is what differs - and Parry
            // Stance adds nothing, which is not an oversight: it HAS nothing beyond the window,
            // and drawing it a passive it does not own would be the lie.

            /// <summary>Where the ring starts. Outside BarrierDomeRadius, so the two never sit on each other.</summary>
            public const float GuardRingStartRadius = 1.70f;

            /// <summary>
            /// Where it ends - the body, not zero. The ring arriving ON the character is what
            /// says the window shut; collapsing to a point would spend its last and most
            /// important frames as an unreadable dot.
            /// </summary>
            public const float GuardRingEndRadius = 0.32f;

            /// <summary>
            /// Alpha at full radius and at the body. It BRIGHTENS as it closes, which is both the
            /// right urgency and a necessary correction: the ring sprite's band is a fraction of
            /// its own radius, so shrinking it 5x thins it 5x, and a tell that fades out as it
            /// tightens would be faintest at the only instant worth reading.
            /// </summary>
            public const float GuardRingWideAlpha = 0.40f;
            public const float GuardRingTightAlpha = 1f;

            /// <summary>
            /// Silver. The window belongs to no one ability, so it carries no ability's colour -
            /// Barrier's blue, Dash's cyan and Bulwark's amber all read against this rather than
            /// competing with it.
            /// </summary>
            public static readonly UnityEngine.Color GuardRingColor = new(0.88f, 0.93f, 1f, 1f);

            // ---- Dash's after-images (see Player/DashTrail.cs) ----

            /// <summary>
            /// World units between dropped figures, measured along the distance ACTUALLY
            /// travelled rather than off a timer - a dash cut short by a wall leaves a short
            /// trail, which is the true picture. DashSpeed * DashSeconds is 3.6 units, so this
            /// spends three figures on a clean dash.
            /// </summary>
            public const float DashTrailSpacing = 1.15f;

            /// <summary>
            /// How long one figure lasts. Tied to DashSeconds deliberately: the last figure
            /// fading is the instant the i-frames end, so the trail's existence IS the immunity
            /// window rather than a decoration that outlives it.
            /// </summary>
            public const float DashTrailFadeSeconds = DashSeconds;

            /// <summary>Ceiling on figures built for the trail. Each is a whole rig - see ShadowEcho.</summary>
            public const int DashTrailMaxFigures = 4;

            /// <summary>Pale cyan: speed, and no mass. Applied to a SILHOUETTE, so it lands flat.</summary>
            public static readonly UnityEngine.Color DashTrailColor = new(0.62f, 0.93f, 1f, 0.55f);

            // ---- Bulwark's aura (see Player/BulwarkAura.cs) ----

            /// <summary>
            /// How far each silhouette swells past the character's own outline. Small: this is
            /// padding worn on the body, and a large swell stops reading as the character's own
            /// shape and starts reading as a second figure standing behind them.
            ///
            /// TWO layers, not one, and the pair is the whole effect. A single swelled copy comes
            /// out as a crisp gilded rim one or two texels thick - legible, but an EDGE, and an
            /// edge is what Bulwark specifically must not have: the ability softens damage rather
            /// than stopping it, and a hard closed outline draws a seal around a character that
            /// is still being hit through it. A wider, fainter copy under a tighter, stronger one
            /// gives the falloff that reads as padding instead.
            /// </summary>
            public const float BulwarkAuraSwell = 1.10f;
            public const float BulwarkAuraOuterSwell = 1.24f;

            /// <summary>The outer layer's share of the inner one's alpha at every moment, flare included.</summary>
            public const float BulwarkAuraOuterFraction = 0.45f;

            /// <summary>Warm brass - the far end from Barrier's electric blue, because the two abilities are opposites and must never be confused for one another.</summary>
            public static readonly UnityEngine.Color BulwarkAuraColor = new(1f, 0.74f, 0.32f, 1f);

            /// <summary>Resting alpha, and the peak of its breath.</summary>
            public const float BulwarkAuraAlpha = 0.34f;
            public const float BulwarkAuraBreath = 0.10f;

            /// <summary>
            /// What a hit landing THROUGH Bulwark flares the aura to, and how fast that decays.
            ///
            /// It flares and RECOVERS - it never depletes. Bulwark is a flat multiplier for its
            /// whole second, not a pool being spent, and an aura that thinned with each hit would
            /// be drawing a resource the ability does not have.
            /// </summary>
            public const float BulwarkAuraFlareAlpha = 0.85f;
            public const float BulwarkAuraFlareDecay = 4.5f;

            // ---- the parry's answer ----

            /// <summary>
            /// How hard the camera is shoved away from a parried attacker. Well under a hit's own
            /// kick: the parry already owns the frame through Hitstop, and two loud answers to
            /// the same instant read as one muddy one.
            /// </summary>
            public const float ParryCameraKick = 0.10f;

            /// <summary>
            /// The ring thrown OUTWARD on a successful parry. It expands where GuardRing
            /// contracts, and that opposition is the whole point: closing means it is coming,
            /// opening means it landed. Fast and brief - an answer, not a state.
            /// </summary>
            public const float ParryBurstRadius = 1.25f;
            public const float ParryBurstSeconds = 0.14f;

            /// <summary>
            /// THE PARRY COUNTER (the user's calls, 2026-11-18; Player.PlayerController.Counter): the weapon's
            /// own move at a basic's full damage, so it has no number of its own. When a blow names no attacker,
            /// the counter goes at the living enemy nearest it within this many units.
            /// </summary>
            public const float CounterFindRadius = 2.5f;
            /// <summary>The longest the discs' counter holds the next swing for its disc's catch (seconds) -
            /// a disc lost on a wall lands at once, so this only guards against one that never returns.</summary>
            public const float CounterCatchLimit = 3f;
            /// <summary>The parry guard (PlayerController.RaiseParryGuard) stays up this long past the parry
            /// window, so a guard that took nothing still reads before it drops (seconds).</summary>
            public const float GuardLingerSeconds = 0.1f;
        }

        /// <summary>
        /// Floating combat text for damage the PLAYER deals - see Combat/DamageNumbers.cs. Only
        /// player-driven damage spawns a number; hits the player takes, and enemy-on-enemy
        /// damage, stay silent, since this is feedback for the player's own offense.
        /// </summary>
        public static class DamageNumbers
        {
            /// <summary>POP AND HOLD (the user's pick, hit feedback round 1, 2026-12-07): a number pops in, barely rises
            /// (<see cref="RiseDistance"/> world units, eased out over <see cref="RiseSeconds"/>), holds at full strength
            /// until <see cref="HoldSeconds"/>, then fades out by <see cref="LifeSeconds"/>.</summary>
            public const float LifeSeconds = 0.95f, HoldSeconds = 0.7f;
            public const float RiseDistance = 0.25f, RiseSeconds = 0.25f;

            /// <summary>Horizontal scatter so two hits landing close together don't overlap exactly (a hash of the hit,
            /// never UnityEngine.Random).</summary>
            public const float Jitter = 0.25f;

            public const int FontSize = 30;
            public const int FinisherFontSize = 42;

            /// <summary>A crit's own font size, on top of whichever of the two above it would otherwise have used: gold
            /// and about twice a basic's (the user's pick, "white, crits gold").</summary>
            public const float CritSizeMul = 1.67f;

            /// <summary>Every number spawns oversized and eases back to 1x - the pop; a crit's is bigger and slower.</summary>
            public const float PopScale = 1.3f, PopSeconds = 0.08f;
            public const float CritPopScale = 1.6f, CritPopSeconds = 0.12f;

            /// <summary>White, a weapon art's a pale cream, a crit gold - each with a dark edge and a drop shadow so it
            /// reads on any floor (screen pixels).</summary>
            public static readonly UnityEngine.Color Color = new UnityEngine.Color(1f, 1f, 1f);
            public static readonly UnityEngine.Color FinisherColor = new UnityEngine.Color(1f, 0.949f, 0.839f);
            public static readonly UnityEngine.Color CritColor = new UnityEngine.Color(1f, 0.824f, 0.227f);
            public static readonly UnityEngine.Color EdgeColor = new UnityEngine.Color(0.071f, 0.059f, 0.063f);
            public const float Edge = 3f, Shadow = 4f;
        }

        /// <summary>
        /// What a hit from the player leaves at the body (the user's picks, hit feedback round 1, 2026-12-07): a
        /// four-pointed STAR at the point of contact (gold on a crit), white FLECKS thrown on along the blow (not on a
        /// thrown hit - those throw their element's chips already), and CUT LINES through the target on every hit -
        /// one on a basic, two on a weapon art. Never on a tick. Combat/ImpactMarks.cs.
        /// </summary>
        public static class ImpactMarks
        {
            /// <summary>The star's rays (body texels) and how long it shows.</summary>
            public const int StarRays = 6, CritStarRays = 9;
            public const float StarSeconds = 0.1f;
            /// <summary>The flecks: how many, their speed (texels a second), their spread (radians) and life.</summary>
            public const int Flecks = 6;
            public const float FleckSpeed = 34f, FleckSpread = 1.4f, FleckSeconds = 0.25f;
            /// <summary>The cut lines: half their length (world units), the gap between a weapon art's two, and how far
            /// from straight across the blow they lie (radians, alternating side by hit).</summary>
            public const float CutHalf = 0.62f, CutGap = 0.08f, CutTilt = 0.6f;
            /// <summary>The point of contact: this far from the body's middle toward the player (world units).</summary>
            public const float ContactInset = 0.2f;
        }

        /// <summary>
        /// A brief freeze on landing a hit, giving weight to an impact - see Combat/Hitstop.cs.
        /// </summary>
        /// <summary>
        /// Clashes: two attacks that meet cancel each other out (Combat.Clash, the user's calls,
        /// 2026-10-25). A Heavy weapon art beats an enemy's strike; a basic is spent on a shot it
        /// cuts, an art's carries on.
        /// </summary>
        public static class Clash
        {
            /// <summary>How long before an enemy's melee strike lands a player's attack reaching it
            /// clashes with it. Enemy blows land on one frame, so the window is cut from the END of
            /// the tell - the tell itself is the cue. Tight enough to be a read, not a mash.</summary>
            public const float WindowSeconds = 0.12f;

            /// <summary>The freeze on a melee clash - shorter than a parry's: the blows met, neither
            /// was turned.</summary>
            public const float HitstopSeconds = 0.08f;

            /// <summary>How far in front of the struck body the sparks fly, at most.</summary>
            public const float SparkInset = 0.35f;

            /// <summary>How far round a player's shot cuts an enemy shot, on top of the bolt's own
            /// hit radius.</summary>
            public const float ShotCutRadius = 0.12f;

            public const int SparksMelee = 9, SparksShot = 5;
            public const float SparkSeconds = 0.28f;
            public static readonly UnityEngine.Color Spark = new(1f, 0.86f, 0.45f, 1f);
        }

        public static class Hitstop
        {
            /// <summary>A finisher connecting, non-crit - Light through Heavy. Basics carry no
            /// hitstop of their own; landing every basic in a chain was stuttering the game.</summary>
            public const float FinisherSeconds = 0.1f;

            /// <summary>A finisher connecting AND critting, or a successful parry.</summary>
            public const float CritFinisherSeconds = 0.2f;

            /// <summary>A successful parry, whichever defensive ability triggered it.</summary>
            public const float ParrySeconds = 0.2f;

            /// <summary>
            /// THE PLAYER TAKING A HIT (the user's go-ahead, 2026-11-02; every blow, the user's call
            /// 2026-11-18 - it had needed <see cref="PlayerHitShare"/> 0.12 of max health, so it
            /// rarely fired): a freeze shorter than a clash's - taking a blow never weighs more than
            /// landing one - on any enemy blow, or the one that breaks the floor's last plate. Never
            /// a tick, a price or a hazard. At most one per <see cref="PlayerHitCooldown"/>
            /// (unscaled), so a crowd or a bullet hell does not stutter, and never over a freeze running.
            /// </summary>
            public const float PlayerHitSeconds = 0.055f;
            public const float PlayerHitShare = 0f;
            public const float PlayerHitCooldown = 0.6f;

            /// <summary>The camera's shove with it, along the blow (source to player), world units
            /// - between a finisher's kick and a crit's.</summary>
            public const float PlayerHitKick = 0.13f;
        }

        /// <summary>
        /// The camera's shove when the player lands a finisher. Gated on exactly what
        /// <see cref="Hitstop"/> is gated on, so the two are one beat rather than two: basics
        /// never kick (landing every basic in a chain would be a permanently unsteady camera, the
        /// same reason they carry no freeze), and the katana sequence's pre-cuts are suppressed
        /// together with their freeze so the move produces ONE kick rather than three.
        /// </summary>
        public static class CameraKick
        {
            /// <summary>How far the camera is shoved, world units. Against a 4.8 half-height view
            /// this is about 2% of the screen - felt rather than seen.</summary>
            public const float Distance = 0.10f;

            /// <summary>The same on a crit, matching Hitstop's own crit/non-crit split.</summary>
            public const float CritDistance = 0.17f;

            public const float Stiffness = 220f;
            public const float Damping = 16f;
        }

        /// <summary>
        /// The wave BUDGET - see Enemies.WaveComposer for the reasoning, and
        /// <c>WaveComposer.Simulate</c> for what these numbers produce.
        ///
        /// A floor is a pool of effective HP (health plus armor) priced against the player
        /// EXPECTED to be standing on it, and its enemies are bought from that pool at their real
        /// effective HP. Which enemies is random; how much killing the floor takes is not.
        /// </summary>
        public static class Waves
        {
            // ---- the length of a floor ----

            /// <summary>
            /// Seconds of DAMAGE a floor should take the expected player, at these floors, linear
            /// between them. Pure damage time - walking in, chasing and dodging come on top.
            ///
            /// Early floors are measured against the reference player (an unbuffed greatsword
            /// with the average ledger); deep floors against a BUILT one (see BuiltByFloor),
            /// because nobody else gets there. A built player on average boons takes about 1.8x
            /// these figures deep down; that gap is what stacking boons buys.
            /// </summary>
            public static readonly int[] TargetFloors = { 1, 10, 20, 40, 50, 75, 100 };
            public static readonly float[] TargetSeconds = { 16f, 30f, 30f, 35f, 40f, 60f, 75f };

            /// <summary>
            /// THE SHORT DESCENT's floor lengths (SHORT-DESCENT.md, "The 60-minute budget"), by its
            /// own FLOOR, not its depth: ~40 wave floors averaging ~25 s of damage time, so ~45 s
            /// fought with walking in and stragglers - a floor stays short while its depth (and so
            /// its enemies' health, damage and the player priced against it) doubles. A first pass,
            /// to tune against a timed run.
            /// </summary>
            public static readonly int[] ShortTargetFloors = { 1, 10, 25, 40, 50 };
            public static readonly float[] ShortTargetSeconds = { 15f, 22f, 28f, 32f, 35f };

            /// <summary>
            /// The expected player turns from the reference player into the BUILT one across these
            /// floors: a full board, three Gold three-star pieces plus a Gold three-star weapon,
            /// and boons stacked for damage (Player.PlayerPower). Survivorship, not optimism - a
            /// player without a build does not reach floor 40 to be measured.
            /// </summary>
            public const int BuiltFromFloor = 10;
            public const int BuiltByFloor = 40;

            /// <summary>
            /// The cheapest anything may be, as a fraction of a basic Chaser on the same floor.
            /// Without it a Bubbles (65 HP, never armoured) costs 0.09 Chasers at floor 100, a room
            /// fills with them, the body cap stops the buying early, and the floor comes up short
            /// by a third - the one thing the budget exists to prevent. Support kinds are not
            /// worth their HP anyway: a Bubbles grants immunity, a Booster buffs.
            /// </summary>
            public const float MinCostFraction = 0.4f;

            /// <summary>Most bodies one floor may field in total, whatever the pool says.</summary>
            public const int MaxBodies = 30;

            // ---- what is on screen at once ----

            /// <summary>
            /// The on-screen cap is PRESSURE, not bodies: how much is threatening the player per
            /// second. A swarm of cheap kinds fits a dozen at once; elites arrive two or three at
            /// a time. Early floors match the old body cap (3 + floor/2).
            /// </summary>
            public const float LivePressureBase = 3f;
            public const float LivePressurePerFloor = 0.5f;
            public const float LivePressureMax = 9f;

            /// <summary>Hard ceiling on live bodies, for readability and frame time.</summary>
            public const int MaxLiveBodies = 16;

            /// <summary>An elite's pressure as a multiple of its kind's.</summary>
            public const float ElitePressureMul = 2.5f;

            /// <summary>
            /// Each kind's PRESSURE: how much it threatens per second while alive, in Chasers.
            /// Hand-set, unlike cost - this is the one judgement the formula cannot make, and the
            /// place to tune by feel. HP says how LONG a kind takes; this says how DANGEROUS it is.
            /// </summary>
            public const float PressureChaser = 1.0f;
            public const float PressureBomb = 0.8f;
            public const float PressureRanged = 1.2f;
            public const float PressureTurret = 1.2f;
            public const float PressureDasher = 1.2f;
            public const float PressureGargoyle = 1.0f;
            public const float PressureBooster = 0.8f;
            public const float PressureBubbles = 0.6f;
            public const float PressureMortar = 1.5f;
            /// <summary>The Maelstrom: one blow a cycle, but under your feet and from out of reach.</summary>
            public const float PressureMaelstrom = 1.3f;

            // ---- when each kind first appears ----
            //
            // Moved here from GameBootstrap's serialized fields (same values) so the composer can
            // read them without a scene. Mortar and Bubbles keep their own in Tuning.Enemy.

            /// <summary>
            /// THE SHORT DESCENT'S INTRODUCTIONS (the user's call, 2026-10-25): by FLOOR, not depth -
            /// the attackers in the first band, one at a time with floors between to learn each; the
            /// kinds that make OTHERS dangerous (the Eye's beam, the Watcher's root, the Bell's bubble)
            /// in the second, once what they help is known. It used to be every kind by floor 8 (by
            /// depth, the ramp's floors 1-5 at Classic's own). Classic keeps the depth unlocks below.
            /// </summary>
            public const int ShortRangedFromFloor = 2;     // the Cinder Stinger
            public const int ShortBombFromFloor = 4;       // the Brimstone Heart
            public const int ShortDasherFromFloor = 6;     // the Gale Hound
            public const int ShortMortarFromFloor = 8;     // the Salamander
            public const int ShortTurretFromFloor = 12;    // the Tempest Eye
            public const int ShortGargoyleFromFloor = 14;  // the Watcher
            public const int ShortBubblesFromFloor = 17;   // the Drowned Bell
            /// <summary>The Maelstrom (2026-11-20): the first of band 1, so the ring under your feet is learnt before the Eye.</summary>
            public const int ShortMaelstromFromFloor = 11;
            /// <summary>The Green Lion (still gated on the account's best floor, Tuning.Enemy) rolls
            /// only on these Short floors - after the second band's kinds, up to the avatar.</summary>
            public const int ShortBoosterFromFloor = 18;
            public const int ShortBoosterToFloor = 25;

            public const int BombFromFloor = 2;
            public const int RangedFromFloor = 2;
            public const int DasherFromFloor = 3;
            public const int TurretFromFloor = 4;
            public const int GargoyleFromFloor = 5;

            // ---- what the room is made of ----

            /// <summary>
            /// Each floor scales every eligible kind's weight by exp(N(0, sigma)), so one room
            /// leans Mortar, the next is almost all Chasers - never the same recipe twice and
            /// never a template. 0.7 gives the heaviest kind about half the room at the 90th
            /// percentile.
            /// </summary>
            public const float KindWeightSigma = 0.7f;

            /// <summary>
            /// A kind DEBUTS as exactly one body on its unlock floor, then its weight ramps from
            /// DebutWeight to full over DebutRampFloors. Without it floor 2 can be eight Ranged on
            /// the floor the player meets Ranged for the first time.
            /// </summary>
            public const float DebutWeight = 0.3f;
            public const int DebutRampFloors = 8;

            /// <summary>
            /// The floor draws its own elite share, uniformly from zero up to this cap, which
            /// rises with depth. Elites are what depth escalates once the pool stops growing, and
            /// what an area-damage build cannot shortcut.
            /// </summary>
            public const float EliteShareBase = 0.15f;
            public const float EliteSharePerFloor = 0.005f;
            public const float EliteShareMax = 0.40f;

            /// <summary>At most this many elites through floor 5, and 2 through floor 15 - the
            /// introduction stays an introduction.</summary>
            public const int EliteCapEarly = 1;
            public const int EliteCapEarlyThrough = 5;
            public const int EliteCapMid = 2;
            public const int EliteCapMidThrough = 15;

            /// <summary>
            /// NO LONE ELITE through this FLOOR (the user's call, 2026-11-03 - both base-kit playtests
            /// died to one elite Chaser that had bought the whole floor): an elite there may cost at
            /// most <see cref="EarlyEliteMaxPoolShare"/> of the pool, and a floor's guaranteed elite
            /// that no kind can afford at that share is skipped rather than bought alone. Past it the
            /// old rule stands (the cheapest that fits, else any).
            /// </summary>
            public const int LoneEliteThroughFloor = 10;
            public const float EarlyEliteMaxPoolShare = 0.5f;
        }
    }
}
