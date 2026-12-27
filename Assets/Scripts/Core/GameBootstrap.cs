using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Convergence.Chain;
using Convergence.Combat;
using Convergence.Enemies;
using Convergence.Hazards;
using Convergence.Player;
using Convergence.UI;

namespace Convergence.Core
{
    /// <summary>
    /// The entire scene is this one component. Everything else - arena, player, enemies, UI -
    /// is constructed at runtime, so Arena.unity can be regenerated from the Unity CLI without
    /// carrying prefab or asset references.
    ///
    /// Scope note: this is the combat-only prototype. Floors, the death economy (bank out /
    /// false start / continue), checkpoint boxes and gear are designed in the-seed docs but
    /// deliberately not implemented here - the goal is proving the four elements feel distinct.
    /// The IProfileStore boundary is real though, and is written at run start and run end only.
    /// </summary>
    public partial class GameBootstrap : MonoBehaviour
    {
        enum State { Hub, Playing, RunOver }

        [Header("Arena")]
        // Half-extents rather than a radius: the arena is framed to a 16:9 viewport, so a
        // square room would either crop top/bottom or leave dead bands at the sides.
        // Framing is set by gear readability, not by how much arena fits on screen. At the old
        // size (camera 10.2) a ~1-unit character was 5% of screen height - about 4px per gear
        // slot on a 1080p display, which made the cosmetic tiers invisible. At 4.2 the character
        // is ~12% of height, comparable to Hades or Enter the Gungeon. The arena stays larger
        // than the view so the camera still pans.
        // Central values: Tuning.Arena / Tuning.Camera.
        public float HalfWidth = Tuning.Arena.HalfWidth;
        public float HalfHeight = Tuning.Arena.HalfHeight;
        [Tooltip("Half the visible height in world units. Trades the two things that pull against " +
                 "each other here: wider shows more of the fight, tighter keeps gear legible. " +
                 "4.2 = 15% of screen height (the pixel-art reference's framing), 4.8 = 12%, " +
                 "5.6 = 10.5%.")]
        public float CameraSize = Tuning.Camera.Size;

        /// <summary>DEV: use the phone's closer arena zoom on any device - to see it in the Editor.</summary>
        public static bool DevPhoneZoom;
        /// <summary>DEV: the next players built are immune (set from eval before DevStartRun, for
        /// looking at deep floors). Static, so entering Play mode resets it.</summary>
        public static bool DevImmune;

        /// <summary>
        /// The ARENA's zoom: <see cref="CameraSize"/>, brought in by Tuning.Camera.PhoneZoom on a
        /// phone. A phone's short side is small enough that the character read at a fraction of
        /// the size it does on a monitor (11.7% of the short side, against ~17% in the clear pixel
        /// game the user compared it with). The hub keeps its own framing; PixelPerfectZoom still
        /// snaps the result to a whole number of screen pixels per texel.
        /// </summary>
        float ArenaViewSize
            => CameraSize / (Application.isMobilePlatform || DevPhoneZoom ? Tuning.Camera.PhoneZoom : 1f);

        [Tooltip("How tightly the camera holds the player. Higher is more locked.")]
        public float CameraFollow = Tuning.Camera.Follow;

        [Tooltip("Ground drawn beyond the walls. The camera keeps the player centered even at the " +
                 "arena edge, so there has to be floor out there or it pans onto empty space.")]
        public float FloorMargin = Tuning.Arena.FloorMargin;

        /// <summary>Blows this floor's PLATING still absorbs before armour wears (Tuning.Defense.ArmorPerPlate) -
        /// refilled at every floor's start, a replayed floor included. Serialized: a domain reload
        /// must not refill it mid-floor.</summary>
        [SerializeField] float _plating;
        public float PlatingLeft => _plating;
        /// <summary>The floor from which the restore ring may offer a phial charge again (Tuning.Phial).</summary>
        [SerializeField] int _phialCardFrom;
        public float PlatingPerFloor => _player != null
            ? Mathf.Max(0f, _player.Stats.Armor / Tuning.Defense.ArmorPerPlate - Modifiers.Current.PlatingLost) : 0f;   // Rust

        [Header("Durability")]
        [Tooltip("UNUSED while weapon degradation is off - nothing wears weapons and nothing " +
                 "reads their condition. Kept for the sharpness mechanic this may become.")]
        public float WeaponWearPerHit = 0.22f;
        [Tooltip("Fraction of max durability the repair reward restores.")]
        public float RepairFraction = 0.45f;

        [Header("Mastery")]
        [Tooltip("Element mastery XP earned for each floor cleared. Accrues during the run and " +
                 "is banked at the run-end checkpoint - a false start forfeits it.")]
        public int MasteryXpPerFloor = 45;

        [Header("Experience")]
        [Tooltip("XP each kill is worth.")]
        public int XpPerKill = 10;

        [Header("Floors")]
        [Tooltip("Every Nth floor guarantees one elite, paid for out of the wave's pool. When each " +
                 "kind first appears is Tuning.Waves' - see Enemies.WaveComposer.")]
        public int EliteEveryNFloors = 3;

        State _state = State.Hub;
        /// <summary>DEV (the perf-test build's report, Core/PerfTest): the floor and whether a run is on.</summary>
        public int DevFloor => _floor;
        public string DevState => _state.ToString();

        /// <summary>
        /// The stores are INTERFACE-typed, which Unity cannot serialize - so a domain reload
        /// (editing a script while playing) drops them to null while _profile, a plain
        /// [Serializable] class, is restored intact. The bootstrap then sat permanently
        /// half-initialised: every StartRun was rejected by its own "before init finished" guard
        /// and the only symptom was a warning that pointed at start-up rather than at a reload.
        ///
        /// Both implementations are stateless, so re-creating one costs nothing and is always
        /// safe. Accessed through the properties below, never the fields.
        /// </summary>
        IProfileStore _storeField;
        IProfileStore _store => _storeField ??= StoreFactory.Profiles();

        CharacterProfile _profile;

        /// <summary>
        /// The player, as opposed to the character they are currently playing. Owns the room.
        /// Loaded once at start-up and NOT reloaded when characters are switched - that is the
        /// whole point of it being account-level.
        /// </summary>
        IAccountStore _accountsField;
        IAccountStore _accounts => _accountsField ??= StoreFactory.Accounts();

        AccountProfile _account;
        string _runId;
        float _runStartTime;

        /// <summary>Floor 100's box, asked of the store (ClaimFinalFloor) and not yet credited -
        /// EndRun settles one still outstanding before the run's loot is banked.</summary>
        System.Threading.Tasks.Task<FinalFloorReward?> _finalAsk;

        /// <summary>The RUN CLOCK and its heat (Core.RunClock) - a component on this object.</summary>
        Core.RunClock Clock
        {
            get
            {
                if (_clockComponent != null) return _clockComponent;
                _clockComponent = GetComponent<Core.RunClock>();
                if (_clockComponent == null) _clockComponent = gameObject.AddComponent<Core.RunClock>();
                return _clockComponent;
            }
        }
        Core.RunClock _clockComponent;

        /// <summary>The week whose guaranteed floor-100 box this run took, or 0 - rides the run
        /// summary to the profile (ProfileRules.RunEnd).</summary>
        int _runGuaranteeWeek;

        /// <summary>An avatar's boxes, asked of the store (ClaimAvatarBoxes) and not yet credited,
        /// and the floor they are for - EndRun settles one still outstanding, as floor 100's.</summary>
        System.Threading.Tasks.Task<AvatarBoxes?> _avatarAsk;
        int _avatarAskFloor;

        Transform _arenaRoot, _enemyRoot, _hazardRoot;

        /// <summary>What lasts until the floor ends and no longer: the hazard root, emptied as each
        /// floor builds. A boss's remains (Medusa's rubble) go here - the boss itself is gone.</summary>
        public static Transform FloorRoot { get; private set; }
        PlayerController _player;
        StuckWatch _stuckWatch;
        Hud _hud;
        Canvas _canvas;
        Canvas _touchCanvas;
        UI.TouchControls _touchControls;
        /// <summary>The run whose showcase Blue Rift has opened - the "rift" hint's moment.</summary>
        int _riftHintRun = -1;
        Camera _cam;
        UI.ScreenFade _fade;

        /// <summary>
        /// The main menu, as a walkable room. Null while a run is live - it is torn down on
        /// entering a door and rebuilt on returning, so nothing from the menu can outlive it.
        /// </summary>
        Hub.HubRoom _hub;

        /// <summary>
        /// Every saved character EXCEPT the one being played, refreshed whenever the hub is
        /// built. Held rather than re-read on demand because the couch renders a full paper-doll
        /// per seat and must not be doing file IO to decide what to draw.
        /// </summary>
        List<CharacterProfile> _roster = new();   // not readonly - see the domain-reload note
        public UI.CharacterScreen CharacterScreen { get; private set; }
        public UI.FloorRewardScreen FloorRewardScreen { get; private set; }
        public UI.MasteryScreen MasteryScreen { get; private set; }
        public UI.TransmutationScreen TransmutationScreen { get; private set; }
        public UI.ShowcasePicker ShowcasePicker { get; private set; }
        public UI.ForgeScreen ForgeScreen { get; private set; }
        public UI.ManualScreen ManualScreen { get; private set; }
        public UI.GearDisplayScreen GearDisplayScreen { get; private set; }
        public UI.RiftScreen RiftScreen { get; private set; }
        public UI.StakeScreen StakeScreen { get; private set; }
        public UI.MetalChoiceScreen MetalChoice { get; private set; }
        public UI.BoothScreen BoothScreen { get; private set; }
        public UI.PauseScreen PauseScreen { get; private set; }
        public UI.SettingsScreen SettingsScreen { get; private set; }
        public UI.ControlsScreen ControlsScreen { get; private set; }
        public UI.HudSettingsScreen HudSettingsScreen { get; private set; }
        public UI.InventoryScreen InventoryScreen { get; private set; }
        public UI.ExchangeScreen ExchangeScreen { get; private set; }
        public UI.TransmuteScreen TransmuteScreen { get; private set; }
        public UI.TxScreen TxScreen { get; private set; }
        public UI.ConfirmDialog ConfirmDialog { get; private set; }
        /// <summary>
        /// The four element boards. Element-scoped: every Get asks about the board for the
        /// element being played, because a board is only active for its own element.
        /// </summary>
        public Progression.BoardState Mastery { get; private set; }
        readonly ElementType[] _order = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air };

        int _floor;
        // Not readonly: a domain reload cannot restore a readonly field, and this one emptying
        // mid-run would read as "floor cleared" and hand out a reward for an unfinished floor.
        List<EnemyController> _alive = new();

        /// <summary>
        /// A floor's enemies still waiting for room - the on-screen cap is pressure, see
        /// NextSpawnFits. Rebuilt fresh every floor and drained by both the
        /// initial trickle-in and HookDeath's Died handler, so a domain reload emptying it mid-
        /// floor is the same "wave rebuilds anyway" story _alive already tells; non-readonly for
        /// the same reason.
        /// </summary>
        Queue<PendingSpawn> _spawnQueue = new();

        /// <summary>One enemy still queued for the current floor: which kind, whether it rolled
        /// elite, and where to place it (evaluated at actual spawn time, not when queued, so a
        /// late trickle-in still reads the player's CURRENT position).</summary>
        readonly struct PendingSpawn
        {
            public readonly EnemyKind Kind;
            public readonly bool Elite;
            public readonly EliteAffix Affix;
            public readonly bool Dross;
            public readonly Func<Vector2> Position;
            public PendingSpawn(EnemyKind kind, bool elite, Func<Vector2> position, EliteAffix affix = EliteAffix.None,
                                bool dross = false)
            {
                Kind = kind;
                Elite = elite;
                Affix = affix;
                Dross = dross;
                Position = position;
            }
        }

        /// <summary>
        /// The boss holding the current floor, or null. A plain component reference, so it
        /// survives a domain reload the way an interface field would not.
        ///
        /// It is deliberately NOT in _alive: that list is EnemyController and the floor-clear
        /// check counts it, and a boss is neither an enemy archetype nor something a wave
        /// spawner should be able to add to. The floor asks about both separately.
        /// </summary>
        Bosses.Boss _boss;

        /// <summary>What this run is carrying, and what it has already got out. Rebuilt per run;
        /// nothing in it reaches the profile until a Rift or floor 100 banks it.</summary>
        readonly Rifts.RunLoot _loot = new();

        /// <summary>The Rift standing open on this floor, or null. Like the boss it is not in
        /// _alive and holds the floor on its own.</summary>
        Rifts.Rift _rift;

        /// <summary>
        /// A Red Rift's guard once the player has broken its seal, and whether they have. Kept
        /// apart from _alive: a guard called AFTER the floor clears must not hold the floor, and
        /// the Rift opens on these bodies alone. Non-readonly and null-guarded - a domain reload
        /// can hand a collection back empty (see CLAUDE.md, Domain reload traps).
        /// </summary>
        List<Health> _redGuard = new();
        bool _redSummoned;
        bool _spawning;
        bool _rewardTaken;

        /// <summary>What each floor is - see Rifts.FloorPlanner. One per run, seeded at run start.</summary>
        Rifts.FloorPlanner _planner;
        Rifts.FloorPlan _plan;

        /// <summary>When this floor's first wave arrived (scaled time), or -1 - the clear is timed
        /// from here for the Collapsing Rift's clock.</summary>
        float _fightStart = -1f;

        /// <summary>Whether this run has cleared its stake's gate floor. Run state, reset at run
        /// start; the stake itself lives on the profile.</summary>
        bool _stakeGateCleared;

        /// <summary>What the stake came to, for the run-over screen. Null with no stake.</summary>
        string _stakeLine;

        /// <summary>
        /// A floor transition is in flight - from the moment the door is reached until the new
        /// floor is built and the screen is back.
        ///
        /// This exists because _activeDoor and _spawning BOTH go quiet in the middle of a
        /// transition and neither covers the gap between them. The door's callback clears
        /// _activeDoor before it starts FloorTransition, and _spawning is not set until
        /// NextFloor runs, which is on the far side of a 0.45s fade. For those frames the
        /// floor-clear branch in Update saw an empty room with no door in it and started a
        /// SECOND NextFloor of its own - so the floor advanced twice, floor 2 was skipped
        /// outright, and two waves spawned into one room.
        ///
        /// It was invisible until the black-screen deadlock above it was fixed: both coroutines
        /// simply hung, so the skip never got as far as being drawn. Worth knowing that one bug
        /// was sitting on top of the other, if a third ever turns up here.
        /// </summary>
        bool _transitioning;
        System.Action<Combat.Health> _onPlayerDied;

        /// <summary>
        /// Element mastery earned this run, unbanked. Held here rather than written straight to
        /// the profile so a false start can throw it away - giving up current progression for
        /// another attempt to go deeper is the whole point of that mechanic.
        /// </summary>
        int _pendingMastery;

        /// <summary>The part of <see cref="_pendingMastery"/> from XP reward cards - the run-end
        /// screen's breakdown only (RunSnapshot.CardMastery).</summary>
        int _cardMastery;

        /// <summary>
        /// Calx taken from floor reward cards this run - CARRIED, like unsecured loot: banked by
        /// EndRun on an extraction, dropped on a death.
        /// </summary>
        int _runCalx;

        /// <summary>Calx the cards have paid this run, against the depth allowance
        /// (CalxAllowanceLeft). Separate from _runCalx so nothing that ever spends or clears
        /// carried calx re-opens it.</summary>
        int _runCalxTaken;

        /// <summary>One calx per Tuning.FloorRewards.FloorsPerCalx floors cleared, less what the
        /// cards already paid. _floor is the floor whose reward is being offered - cleared.</summary>
        int CalxAllowanceLeft()
            => Mathf.Max(0, _floor / Tuning.FloorRewards.FloorsPerCalx - _runCalxTaken);

        /// <summary>
        /// Bumped by every teardown. Async continuations and coroutines capture it and bail if it
        /// has moved on - a run that has already ended must never mutate the one that replaced it.
        /// </summary>
        int _runToken;

        /// <summary>
        /// The run's equivalent-exchange ledger. Run-scoped: these are what you agreed to on the way
        /// down, and they die with the run. Written into the run's snapshot (continuation, below)
        /// so a run carried on in another session keeps them - never into the character.
        /// </summary>
        public Exchange.RunModifiers Modifiers { get; } = new();

        // ------------------------------------------------------------------ continuation (fields)
        // A run survives a closed tab and can be left to come back to - see the "continuation"
        // section further down, and CONTINUATION.md.

        /// <summary>The run in flight's store. Interface-typed, so a lazy property for the reason
        /// _store is one (a domain reload nulls the field).</summary>
        IRunStore _runsField;
        IRunStore _runs => _runsField ??= StoreFactory.Runs();

        /// <summary>Sends the live run's writes in order. Rebuilt after a domain reload.</summary>
        RunKeeper _keeperField;
        RunKeeper _keeper => _keeperField ??= NewKeeper();

        /// <summary>The session playing this run - every run write names it (one live session per run).</summary>
        string _runSession;

        /// <summary>The live run's latest snapshot - what a resume would rebuild. Null outside a run,
        /// and from the moment a run starts ending.</summary>
        RunSnapshot _runSave;

        /// <summary>In the hub: the run this character left, waiting to be resumed or ended. Null when
        /// none waits.</summary>
        SuspendedRun _waiting;

        /// <summary>The run store could not be asked about this character - not the same as no run.
        /// A stake is not forfeited on it, and nothing is offered at the gate.</summary>
        bool _waitingUnknown;

        /// <summary>Bodies spawned from this floor's wave - each one's RollIndex, the stream its drops
        /// are rolled from (Rifts.RunRolls). A kill outside the numbered ones falls back on
        /// _floorKills.</summary>
        int _floorSpawns, _floorKills;

        /// <summary>A Red Rift's guard is numbered from here, clear of the wave - summoned whenever
        /// the player chooses, it must not shift the wave's numbers.</summary>
        const int RedGuardRollBase = 10000, LooseRollBase = 20000;

        /// <summary>The boss's health a resume carries into its floor, in eighths down
        /// (RunSnapshot.BossEighthsDown): read from the waiting run, recorded by the floor-start
        /// snapshot, then handed to the boss as it spawns (_bossStartDown).</summary>
        int _resumeBossDown, _bossStartDown;

        /// <summary>The boss's eighths the last heartbeat told the store.</summary>
        int _beatBossDown;

        /// <summary>A clock left running (the Labyrinth's, a Collapsing Rift's) - seconds spent, a
        /// Collapsing Rift already run out, the Labyrinth's position: read from the waiting run,
        /// recorded by the floor-start snapshot, then handed to this floor (_floor*).</summary>
        float _resumeClockSpent, _floorClockSpent;
        bool _resumeRiftCollapsed, _floorRiftCollapsed, _resumePlaced, _floorPlaced;
        Vector2 _resumePos, _floorPos;

        /// <summary>The running clock's full length, and the reorientation seconds a resume granted
        /// on it - added back when the time spent is reported, so it is granted once, not per quit.</summary>
        float _clockFull, _clockCredit;

        /// <summary>Curator rerolls spent on the reward now showing.</summary>
        int _rewardRerolls;

        /// <summary>This floor's puzzle was given up or failed (its adjacent room is the floor now);
        /// <see cref="_resumeGivenUp"/> is the same answer read from a snapshot, for NextFloor.</summary>
        bool _puzzleGivenUp, _resumeGivenUp;

        /// <summary>The captured spire's boon riding the ledger (Hazards.SpireBoon as an int), or -1 -
        /// SetFloorBoon takes a delegate, which a snapshot cannot hold.</summary>
        int _floorBoon = -1;

        /// <summary>The profile's boxes as the run's banked pools began - what RunLoot.Restore rebases
        /// a resumed run's pools against.</summary>
        int _runStartRiftBoxes;

        /// <summary>Rift Boxes the hub's inventory will bring into the next run (UI.InventoryScreen).
        /// Chosen afresh for each run - they are at risk once in, so a count never carries over.</summary>
        int _riftBoxesToBring;

        /// <summary>The floor the run's last Rift Box dropped on, 0 for none - the showcase's
        /// guarantee reads it (RiftBoxOwed). Run state: snapshotted.</summary>
        int _lastRiftBoxFloor;
        LootBoxes _runStartBoxes = new();

        /// <summary>What the last heartbeat (or snapshot) said, and when - a beat goes only when
        /// these have moved, at most every Tuning.Continuation.BeatSeconds.</summary>
        float _beatHealth = -1f, _beatWear = -1f, _beatAt;

        async void Start()
        {
            Application.targetFrameRate = 120;

            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
                _cam = camGo.GetComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.orthographicSize = CameraSize;

            // Holds the zoom on a whole number of screen pixels per art texel. Added here rather
            // than in the scene so a rebuilt Arena.unity cannot lose it; see PixelPerfectZoom for
            // why URP's PixelPerfectCamera cannot express a 37.5 ppu project.
            var snap = _cam.GetComponent<PixelPerfectZoom>() ?? _cam.gameObject.AddComponent<PixelPerfectZoom>();
            snap.TargetSize = CameraSize;
            _cam.transform.position = new Vector3(0, 0, -10);
            _cam.backgroundColor = new Color(0.055f, 0.06f, 0.078f);
            _cam.clearFlags = CameraClearFlags.SolidColor;

            Physics2D.gravity = Vector2.zero;

            // Every wave is priced against simulated ledger curves (Player.PlayerPower), built on
            // first use - about half a second. Built here, under the load, rather than as the first
            // floor's enemies are due.
            Enemies.WaveComposer.Pool(1);

            _canvas = UiKit.CreateCanvas("UI", 10);
            _canvas.transform.SetParent(transform, false);

            // DEV: the format the toggle last chose (Tuning.Testing.FormatToggle). The Short Descent
            // is the default; only an internal build that chose Classic plays it.
            // 0 the Short Descent, 1 Classic, 2 the showcase. Outside a dev build the SERVICE names the
            // showcase (/status, read again before each run - see StartRun).
            int devFormat = DevFormatEnabled ? PlayerPrefs.GetInt(DevFormatPref, 0) : 0;
            RunFormat.Current = devFormat == 1 ? RunFormatId.Classic : devFormat == 2 ? RunFormatId.Showcase : RunFormatId.ShortDescent;

            _fade = UI.ScreenFade.Build(transform);

            _stuckWatch = gameObject.AddComponent<StuckWatch>();
            CharacterScreen = gameObject.AddComponent<UI.CharacterScreen>();
            CharacterScreen.Init(() => _profile, ToggleHelmHidden,
                                 () => _state == State.Playing ? Modifiers : null,
                                 () => _player, () => ReorderOpen, ScreenCharacter);
            // The run sheet's header: where the run stands.
            CharacterScreen.RunLine = () =>
            {
                int t = Mathf.FloorToInt(Clock.Seconds);
                string weapon = _player != null ? Art.Gear.WeaponClasses.Name(_player.Weapon) : "";
                return $"FLOOR {_floor} / {RunFormat.EndFloor}        TIME {t / 60}:{t % 60:00}        "
                     + $"{ScreenElement().ToString().ToUpperInvariant()}  -  {weapon.ToUpperInvariant()}";
            };
            // Its second line: the armour, the plating and what a blow costs, and what the run has earned - off the
            // run's screen since the minimal HUD (the user's picks, 2026-12-20).
            CharacterScreen.ArmourLine = () =>
            {
                if (_player == null || _profile == null) return "";
                float armour = _profile.Wear.Condition01(_profile.Gear, Art.Gear.SlotKind.Armor, _player.Stats.Armor);
                int plates = Mathf.CeilToInt(_plating - 0.001f), full = Mathf.CeilToInt(PlatingPerFloor - 0.001f);
                string plating = full > 0 ? $"        PLATING {Mathf.Max(0, plates)}/{full}" : "";
                string xp = _pendingMastery > 0 ? $"        +{_pendingMastery} MASTERY XP" : "";
                return $"ARMOR {Mathf.RoundToInt(armour * 100f)}%{plating}        DMG TAKEN x{_player.IncomingReadout:0.00}"
                     + $"        KILLS {_player.Kills}{xp}";
            };
            FloorRewardScreen = gameObject.AddComponent<UI.FloorRewardScreen>();
            MasteryScreen = gameObject.AddComponent<UI.MasteryScreen>();
            TransmutationScreen = gameObject.AddComponent<UI.TransmutationScreen>();
            TransmutationScreen.Init(() => _profile, Equip, ToggleHelmHidden, SaveLook);
            ShowcasePicker = gameObject.AddComponent<UI.ShowcasePicker>();
            ForgeScreen = gameObject.AddComponent<UI.ForgeScreen>();
            ManualScreen = gameObject.AddComponent<UI.ManualScreen>();
            GearDisplayScreen = gameObject.AddComponent<UI.GearDisplayScreen>();
            RiftScreen = gameObject.AddComponent<UI.RiftScreen>();
            StakeScreen = gameObject.AddComponent<UI.StakeScreen>();
            MetalChoice = gameObject.AddComponent<UI.MetalChoiceScreen>();
            BoothScreen = gameObject.AddComponent<UI.BoothScreen>();
            BoothScreen.Init(() => _profile, TakePortraitIn, BeginConnectWallet);
            PauseScreen = gameObject.AddComponent<UI.PauseScreen>();
            SettingsScreen = gameObject.AddComponent<UI.SettingsScreen>();
            ControlsScreen = gameObject.AddComponent<UI.ControlsScreen>();
            HudSettingsScreen = gameObject.AddComponent<UI.HudSettingsScreen>();
            InventoryScreen = gameObject.AddComponent<UI.InventoryScreen>();
            ExchangeScreen = gameObject.AddComponent<UI.ExchangeScreen>();
            TransmuteScreen = gameObject.AddComponent<UI.TransmuteScreen>();
            TxScreen = gameObject.AddComponent<UI.TxScreen>();

            // Placeholder art until a wallet or backend implements IShowcaseSource. Assigning a
            // real source here is the entire switchover; nothing else knows where art came from.
            //
            // The real source is a MonoBehaviour (it runs a fetch coroutine), so it needs a
            // GameObject; DemoShowcase overrides it for testing without a wallet, exactly as
            // before. WalletInventory.Changed covers a wallet connecting, disconnecting or its
            // holdings changing - every Frame is registered with Showcase directly (see its own
            // header), so a picture finishing its async fetch after the frame that wants it was
            // already built repaints through the same Showcase.Refresh() the source calls itself.
            if (Tuning.Testing.DemoShowcase && Hub.Showcase.Wallet == null)
                Hub.Showcase.Wallet = new Hub.DevShowcaseSource(8);
            else if (Hub.Showcase.Wallet == null)
                Hub.Showcase.Wallet = gameObject.AddComponent<Hub.WalletShowcaseSource>();
            WalletInventory.Changed += Hub.Showcase.Refresh;
            // The booth's kept pictures hang in frames too (Chain.BoothShots) - read before the room, and
            // again when a wallet signs in or out, since whose they are follows the identity.
            await BoothShots.LoadAsync();
            WalletInventory.Changed += ReloadBoothShots;

            // Editor testing only - see WalletInventory.RefreshFromServiceAsync's own note. Awaited
            // here rather than fired and forgotten, so the crate and gallery already show the real
            // holdings the first time the hub itself is built rather than popping in a frame later.
            if (Application.isEditor && !Tuning.Testing.DemoShowcase && !string.IsNullOrEmpty(Tuning.Testing.DemoWalletAddress))
                await WalletInventory.RefreshFromServiceAsync(
                    Tuning.Testing.DemoWalletServiceUrl, Tuning.Testing.DemoWalletAddress);

            ConfirmDialog = gameObject.AddComponent<UI.ConfirmDialog>();
            // "Reconnecting" through an outage, and what the service has paused (Chain/Service).
            gameObject.AddComponent<UI.ServiceBanner>();
            Chain.Service.ServiceClient.Outdated -= OfferReload;
            Chain.Service.ServiceClient.Outdated += OfferReload;

            // The on-screen controls get their OWN canvas at a lower sort order than the screens,
            // so a modal always draws over them - and they are hidden while one is open anyway,
            // which is belt and braces on a thing that must never sit on top of a decision. The one
            // exception is a dismissible modal's BACK: TouchControls lifts the canvas over the
            // screens while that is all it shows, or an opaque screen hid its only way out.
            _touchCanvas = UiKit.CreateCanvas("touch", 8);
            _touchCanvas.transform.SetParent(transform, false);
            _touchControls = UI.TouchControls.Build(_touchCanvas.transform);

            // First-run hints: a callout that pauses, each once per character (UI/FirstRunHints).
            UI.FirstRunHints.Build(transform);
            UI.FirstRunHints.Profile = () => _profile;

            // Its own canvas ABOVE the screens (10), not below like the touch overlay - a gamepad
            // cursor has to keep working while a modal is open, since that is exactly when it is
            // navigating one, where the touch stick is deliberately hidden the whole time instead.
            var padCanvas = UiKit.CreateCanvas("gamepad-cursor", 20);
            padCanvas.transform.SetParent(transform, false);
            UI.GamepadCursor.Build(padCanvas.transform);

            // The ability button reads live only when pressing it would do something. A lambda
            // rather than a field for the same reason DamageDealtMultiplier is one: the player
            // does not exist yet, and is rebuilt every run.
            //
            // Also lit while a thrown blade is airborne - the same button recalls it then, and a
            // dimmed button would read as "nothing to press" at exactly the moment there is.
            Controls.ReleaseReady = () =>
                _player != null && (
                    (_player.Blade != null && _player.Blade.Airborne)
                    || (_player.Resource != null && _player.Resource.CanFireAny));

            // The ability button shows the carried spell's sign while Alchemy is on (the user, 2026-12-18).
            Controls.CarriedMetal = () =>
                Tuning.Alchemy.On && _player != null && _player.Resource != null && _player.Resource.Arsenal != null
                    ? _player.Resource.Arsenal.Spell : (MetalKind?)null;

            // The minimal HUD's "becoming pressable" pings: the release at full, the phial while health is low.
            Controls.ReleaseFull = () => _player != null && _player.Resource != null
                                         && _player.Resource.CanFireAny && _player.Resource.Fill01 >= 0.999f;
            Controls.PhialUrgent = () => _player != null && _player.Health != null && _player.Phial != null
                                         && _player.Phial.Charges > 0 && _player.Health.Max > 0f
                                         && _player.Health.Current / _player.Health.Max < 0.3f;

            // Same wiring, for the chest's defensive ability (GUARD).
            Controls.GuardReady = () => _player != null && _player.DefenseReady;

            // Whether a drag on the touch ATTACK button aims a weapon art right now - never while the art has its own
            // button (the combat depth prototype), where ATTACK's hold is the heavy and the ART button aims.
            Controls.ArtAimable = () => _player != null && !_player.DepthActive && _player.ArtAimPossible;
            Controls.ArtOnButton = () => _player != null && _player.DepthActive;
            Controls.ArtReady = () => _player != null && _player.DepthActive && _player.ArtBanked;
            Controls.ArtProgress01 = () => _player != null && _player.DepthActive && _player.NextArtCost > 0f
                ? Mathf.Clamp01(_player.ArtMeter / _player.NextArtCost) : 1f;
            Controls.ArtButtonAimable = () => _player != null && _player.DepthActive && _player.ArtAimPossible;
            Controls.ArtIcon = () => _player != null && _player.ActiveMoveset != null
                ? Combat.Glyphs.Get(_player.ActiveMoveset.FinisherGlyph) : null;

            // The rings on those same buttons - how long, where the flags above only say whether.
            // Each one hands back a number somebody else already owns; none of them keeps a
            // clock of its own, for the reason GuardRing is written the way it is.
            Controls.AttackProgress01 = () => _player != null ? _player.AttackCooldown01 : 0f;
            Controls.GuardProgress01 = () => _player != null ? _player.DefenseCooldown01 : 0f;
            // Full while a thrown blade is out, matching ReleaseReady above: the button recalls
            // it then, and a ring drawing the (spent) meter would read as "not yet" at exactly
            // the moment the press is most available.
            Controls.ReleaseProgress01 = () =>
                _player == null ? 0f
                : _player.Blade != null && _player.Blade.Airborne ? 1f
                : _player.Resource != null ? _player.Resource.Fill01 : 0f;

            // THE TITLE (UI.TitleScreen): who is playing is settled before anything loads, so the
            // hub opens on the right characters. A wallet signed in on an earlier visit comes back
            // QUIETLY - no popup - and is offered to continue.
            string resumed = await ChooseAtTitleAsync();
            if (!string.IsNullOrEmpty(resumed) &&
                await Chain.Service.ServiceIdentity.AttachWalletAsync(resumed, SessionFor(resumed))
                    == Chain.Service.ServiceIdentity.Graduation.Failed)
                resumed = "";

            // The showcase instance names its format before anything loads - what a character
            // holds there (GearOwnership.StartersHeld) and its kit depend on it.
            await Chain.Service.ServiceStatus.RefreshAsync(force: true);
            WireGearOwnership();

            _profile = await _store.LoadAsync(await _store.DefaultProfileIdAsync());

            // No wallet is connected, so the account is the local one. Connecting a wallet later
            // means loading by its address, and adopting this record if that address has none.
            _account = await _accounts.LoadAsync(string.IsNullOrEmpty(resumed) ? AccountProfile.LocalId : resumed);

            // Saved loadouts store the slot as an int, so any reshuffle of GearSlot re-points them
            // at the wrong slot. Prune anything whose item no longer belongs where it sits - after
            // the minted pieces are registered, or every one of them reads as unknown.
            RegisterMintedGear(_profile);
            DropUnheld(_profile);
            int dropped = _profile.Gear.DropStale();
            if (dropped > 0)
                Debug.Log($"[ProfileStore] dropped {dropped} loadout entries that no longer match their slot.");
            // A run left waiting carries its stake - looked up BEFORE the stake is judged stale.
            await LookUpWaitingRunAsync();
            await ForfeitStaleStake();
            Mastery = new Progression.BoardState(_profile.Mastery);
            Mastery.AlchemyLevels = new Progression.AlchemyState(_profile).Level;

            // A profile from an older board (the rebuild of 2026-10-05 changed every node id) has
            // its purchases dropped and their levels returned, with a note for the mastery screen;
            // then anything else no node answers to is pruned. Every read already ignores dead ids,
            // which is why they once went unnoticed - but the list only grows.
            if (Mastery.Migrate())
                Debug.Log($"[ProfileStore] mastery boards moved to version {Progression.MasteryBoard.Version}: " +
                          (string.IsNullOrEmpty(_profile.Mastery.BoardNotice) ? "nothing to return." : _profile.Mastery.BoardNotice));
            int staleNodes = Mastery.DropStale();
            if (staleNodes > 0)
                Debug.Log($"[ProfileStore] dropped {staleNodes} mastery entries the board no longer has.");
            MasteryScreen.Init(() => _profile);
            MasteryScreen.InitAlchemy(SaveAlchemy);
            bool seeded = EnsureKit(_profile);
            if (EnsureStarterGear(_profile) || seeded)
                await _store.UnlockAsync(_profile);
            await MigrateLegacyRoom();

            // A frame's identity used to be its content key, before it could be re-assigned - see
            // RoomLayout.NormalizeTrophyIds. Idempotent, so it costs nothing to always call.
            if (_account.Room.NormalizeTrophyIds() > 0)
                await _accounts.SaveAsync(_account);

            // A run that ended while its end was still being written (the tab closed on the run-over)
            // is settled now, as it ended - never offered again as a resume.
            await SettleEndedWaitingAsync();

            BuildArena();
            ShowHub();
        }

        /// <summary>
        /// The title's ways in (the user's calls, 2026-11-01 / 2026-11-04): continue as the identity this
        /// browser signed in with; play as this browser's guest - CONTINUE if it has played here, NEW
        /// GAME if not; CARDANO WALLET, one button that opens the wallets the browser has beneath it
        /// (none in the Editor or a native build); or ITCH.IO (Chain.Web.ItchSignIn - only where the
        /// service offers it, and it LEAVES the page: the game boots again with the token, picked up
        /// here first). Answers the identity to load - a wallet's address or <c>itch:&lt;id&gt;</c> - or ""
        /// for the guest. A sign-in that fails or is refused comes back to the choices.
        /// </summary>
        async System.Threading.Tasks.Task<string> ChooseAtTitleAsync()
        {
            bool web = StoreFactory.UsingService && Chain.Web.ChainWallet.Available;
            string status = "";
            if (web) await Chain.Web.ItchSignIn.RefreshAsync();

            // Back from itch.io's consent page with a token: trade it before anything else.
            string resumed = "";
            if (web)
            {
                var (itch, error) = await Chain.Web.ItchSignIn.FinishPendingAsync();
                resumed = itch;
                if (!string.IsNullOrEmpty(error)) status = $"itch.io sign-in failed: {error}";
            }
            if (web && string.IsNullOrEmpty(resumed)) resumed = await Chain.Web.ChainWallet.ResumeAsync();
            if (web && string.IsNullOrEmpty(resumed)) resumed = await Chain.Web.ItchSignIn.ResumeAsync();
            string[] wallets = web ? await Chain.Web.ChainWallet.ListAsync() : Array.Empty<string>();
            bool returning = !StoreFactory.UsingService || !string.IsNullOrEmpty(Chain.Service.ServiceIdentity.GuestToken);
            bool walletsOpen = false;   // a wallet that did not connect comes back to the list

            // Not `??`: a missing component comes back as Unity's fake null, which `??` keeps.
            var title = gameObject.GetComponent<UI.TitleScreen>();
            if (title == null) title = gameObject.AddComponent<UI.TitleScreen>();
            while (true)
            {
                var options = new List<UI.TitleScreen.Option>();
                var acts = new List<string>();   // "resume", "guest", "wallets", "itch", or a wallet's key
                if (!string.IsNullOrEmpty(resumed))
                {
                    options.Add(new UI.TitleScreen.Option("CONTINUE", "signed in as " + SignedInAs(resumed), true));
                    acts.Add("resume");
                    options.Add(new UI.TitleScreen.Option("PLAY AS A GUEST", "signs this browser out"));
                    acts.Add("guest");
                }
                else
                {
                    options.Add(new UI.TitleScreen.Option(returning ? "CONTINUE" : "NEW GAME",
                        returning ? "this browser's characters" : "no sign-in needed", true));
                    acts.Add("guest");
                    // The sign-ins side by side (the user's calls, 2026-11-04): ONE wallet button and itch.io.
                    // The wallets are only ever shown once CARDANO WALLET is tapped - the title swaps the
                    // choices for their list itself (UI.TitleScreen, pick C).
                    if (wallets.Length > 0)
                    {
                        options.Add(new UI.TitleScreen.Option("CARDANO WALLET",
                            $"{wallets.Length} found in this browser", side: true, opens: true));
                        acts.Add("wallets");
                    }
                    if (Chain.Web.ItchSignIn.Offered)
                    {
                        options.Add(new UI.TitleScreen.Option("ITCH.IO", "your itch account", side: true));
                        acts.Add("itch");
                    }
                    foreach (var w in wallets)
                    {
                        options.Add(new UI.TitleScreen.Option(Chain.Web.ChainWallet.Label(w),
                            w == Chain.Web.ChainWallet.AppWallet ? "Eternl, VESPR or another" : "", wallet: true));
                        acts.Add(w);
                    }
                }

                int pick = await title.ChooseAsync(_canvas.transform, options, status, walletsOpen);
                walletsOpen = false;
                string act = acts[Mathf.Clamp(pick, 0, acts.Count - 1)];
                if (act == "resume") break;
                if (act == "guest")
                {
                    if (!string.IsNullOrEmpty(resumed))
                    {
                        if (Chain.Web.ItchSignIn.IsItch(resumed)) await Chain.Web.ItchSignIn.SignOutAsync();
                        else await Chain.Web.ChainWallet.DisconnectAsync(false);
                        Chain.Service.ServiceIdentity.DetachWallet();
                        resumed = "";
                    }
                    break;
                }
                if (act == "itch")
                {
                    // The page is left for itch.io's consent page; the game boots again on return.
                    title.SetStatus("Opening itch.io - you'll come straight back here.", busy: true);
                    await Chain.Web.ItchSignIn.BeginAsync();
                    await System.Threading.Tasks.Task.Delay(8000);   // still here: the browser stayed put
                    status = "itch.io did not open. Try again, or play as a guest.";
                    continue;
                }

                // A wallet: say what its popup is about to ask before it asks - an unexplained
                // popup reads as something going wrong, a signature request as a payment.
                bool app = act == Chain.Web.ChainWallet.AppWallet;
                title.SetStatus(app ? "Finish in your wallet app - the steps are on screen." : $"Opening {act}...", busy: true);
                var address = await Chain.Web.ChainWallet.ConnectAsync(act, app ? null : step => title.SetStatus(step switch
                {
                    Chain.Web.ChainWallet.Step.Access => "Step 1 of 2: allow Equivalence in your wallet's window. It shares your address, nothing else.",
                    Chain.Web.ChainWallet.Step.Sign => "Step 2 of 2: sign the message in your wallet's window. It proves the address is yours - free, and not a transaction.",
                    _ => "",
                }, busy: true));
                if (!string.IsNullOrEmpty(address)) { resumed = address; break; }
                status = $"{(app ? "The wallet app" : act)} did not connect. Try again, or play as a guest.";
                walletsOpen = true;
            }
            title.Close();
            return resumed;
        }

        /// <summary>Who the title says is signed in - an itch.io name, or a wallet's shortened address.</summary>
        static string SignedInAs(string identity)
            => Chain.Web.ItchSignIn.IsItch(identity) ? Chain.Web.ItchSignIn.Name + " (itch.io)"
             : Chain.Web.ChainWallet.Short(identity);

        /// <summary>The session that proves <paramref name="identity"/> - an itch.io sign-in's or the wallet's.</summary>
        static string SessionFor(string identity)
            => Chain.Web.ItchSignIn.IsItch(identity) ? Chain.Web.ItchSignIn.Session : Chain.Web.ChainWallet.Session;

        // ---- what a player holds (GearOwnership; the user's call, 2026-10-31) ----

        /// <summary>DEV: play the Editor as an ordinary player - no gear made in development
        /// (GearOwnership.AuthoredHeld). A static, so a domain reload clears it.</summary>
        public static bool DevAsPlayer;

        /// <summary>The gear made in development is held in the Editor and by the TEST WALLET
        /// (Chain.TestWallet), proven - nobody else, on any instance.</summary>
        static bool DevGearHeld()
            => (Application.isEditor && !DevAsPlayer)
            || (Chain.Web.ChainWallet.Proven && Chain.TestWallet.Is(Chain.Web.ChainWallet.Address));

        void WireGearOwnership()
        {
            Art.Gear.GearOwnership.AuthoredHeld = DevGearHeld;
            Art.Gear.GearOwnership.HoldsInstance = id => _profile != null && _profile.MintedGear.Exists(r => r.InstanceId == id);
            Art.Gear.GearOwnership.HoldsQuartz = id => _profile?.Items != null && _profile.Items.OwnsQuartz(id);
            Art.Gear.GearOwnership.StartersHeld = () => !RunFormat.Showcase;
        }

        /// <summary>
        /// Takes off what the character no longer holds - a piece made in development worn by
        /// anyone but the test wallet, and a perception of one. A starter stays on (the showcase's
        /// kit replaces it). Before DropStale, which then settles the relic beside the weapon.
        /// </summary>
        void DropUnheld(CharacterProfile profile)
        {
            if (profile == null || DevGearHeld()) return;
            int n = 0;
            foreach (var loadout in new[] { profile.Gear, profile.Look.Transmog })
                foreach (var e in loadout.Equipped.ToArray())
                {
                    var item = Art.Gear.GearCatalog.Get(e.ItemId);
                    if (item == null || Art.Gear.GearOwnership.Held(item) ||
                        Array.IndexOf(Art.Gear.GearOwnership.Starters, e.ItemId) >= 0) continue;
                    loadout.Clear(e.Slot);
                    n++;
                }
            if (n > 0) Debug.Log($"[ProfileStore] took off {n} piece(s) made in development - the test wallet's only");
        }

        /// <summary>
        /// Seed a brand-new profile with a couple of silver pieces. Placeholder scaffolding for
        /// the real path: gear will arrive from checkpoint boxes and elite drops.
        /// </summary>
        static bool EnsureStarterGear(CharacterProfile profile)
        {
            // The perf-test build (Core/PerfTest) wears its test accessory in an empty accessory slot.
            bool perf = PerfTest.Build && string.IsNullOrEmpty(profile.Gear.Get(Art.Gear.GearSlot.Ring));
            if (perf) profile.Gear.Set(Art.Gear.GearSlot.Ring, PerfTest.Accessory);
            // WORN slots, not every entry: a new character already carries its default relic
            // (CharacterProfile.NewDefault), and counting it skipped the starters - new players
            // arrived with a pouch and nothing else.
            if (profile.Gear.WornCount() > (perf ? 1 : 0)) return perf;
            // The showcase holds no starters: its characters are given the kit (EnsureKit).
            if (RunFormat.Showcase) return perf;
            profile.Gear.Set(Art.Gear.GearSlot.Weapon, "silver_blade");
            profile.Gear.Set(Art.Gear.GearSlot.Torso, "silver_plate");
            return true;
        }

        /// <summary>
        /// Equip an item and checkpoint it. Gear is permanent and account-level, so this is a
        /// write point in its own right - not something a run boundary carries.
        /// </summary>
        public async void Equip(Art.Gear.GearSlot slot, string itemId)
        {
            // A run left waiting holds the character as it went in - its weapon class, ability and
            // stats are the run's. The hub's fixtures that equip refuse first (GuardWaitingRun); this
            // is the backstop.
            if (_state == State.Hub && _waiting != null)
            {
                Debug.LogWarning($"[Run] {slot} not changed - a run is waiting for this character");
                return;
            }
            // A worn slot is swapped, never emptied (the user's call, 2026-11-12): a bare look is a perception
            // (Appearance.Nothing). The pickers offer no empty cell on a worn slot; this is the backstop.
            if (string.IsNullOrEmpty(itemId) && !string.IsNullOrEmpty(_profile.Gear.Get(slot)))
            {
                Debug.LogWarning($"[Gear] {slot} not taken off - a worn slot can only be swapped");
                return;
            }
            _profile.Gear.Set(slot, itemId);
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Equip);

            // Changing the WEAPON can invalidate the relic beside it and any weapon disguise, both
            // of which are tied to the held class. Dropping the stale entry here rather than
            // leaving it to be refused at read time means the screen shows the truth immediately -
            // an empty socket, not one holding something that quietly does nothing.
            if (slot == Art.Gear.GearSlot.Weapon)
            {
                _profile.Gear.DropStale();
                var skin = Art.Gear.GearCatalog.Get(
                    _profile.Look.Transmog.Get(Art.Gear.GearSlot.Weapon));
                var held = Art.Gear.GearCatalog.Get(itemId);
                if (skin != null && held != null
                    && (skin.Class != held.Class || skin.TwoHanded != held.TwoHanded))
                    _profile.Look.Transmog.Clear(Art.Gear.GearSlot.Weapon);
            }

            RepaintLive();

            // Paint resets the weapon layer to the loadout's own base sprite, so a mid-run swap
            // back onto a Prism (skin or the item itself) needs its gem re-lit the same way the
            // heat cycle's own swap would need redoing here, if a weapon swap could ever revive a
            // mid-run heat stage - it can't, because heat only fires from the SOURCE item locked
            // at the door, but Prism's gem depends only on the run's element, which never changes,
            // so it is always safe to just re-apply it after any weapon-slot equip.
            // The discs' combined picture in flight follows the weapon AND its relic.
            if ((slot == Art.Gear.GearSlot.Weapon || slot == Art.Gear.GearSlot.Relic) && _player != null)
                _player.CombinedInFlight = RelicMatchesDrawn(_profile, Art.Gear.GearCatalog.Get(
                    _profile.Look.Resolve(_profile.Gear).Get(Art.Gear.GearSlot.Weapon)));

            if (slot == Art.Gear.GearSlot.Weapon && _player != null)
            {
                var shown = Art.Gear.GearCatalog.Get(
                    _profile.Look.Resolve(_profile.Gear).Get(Art.Gear.GearSlot.Weapon));
                // Prism's lit gem (or, swapped away from it, the glow hidden) - see Attunement.
                var element = _player.Resource != null ? _player.Resource.Element : Art.Gear.Attunement.Current;
                Art.Gear.CharacterRigFactory.ApplyAttunement(_player.Rig, shown, element);

                // Phantom's poof re-synced the same way - a plain bool read fresh from whatever
                // is drawn now, no glow object to hide, just the flag flipping either way.
                _player.PhantomFlicker = shown != null && shown.HasPhantomFlicker;
                _player.SheatheDrawn   = shown != null && shown.HasSheathAnimation;
                _player.GeminiHalves   = shown != null && shown.HasGeminiSplit ? shown.HalfBlades : null;
                if (_player.Split != null) _player.Split.Blades = shown?.SplitBlades;
                _player.CombinedFrames = shown?.CombinedFrames;          // Quintessence's overhead picture
                _player.ArrowSprite = Art.Gear.DemoGear.BowKit(shown).arrow;   // the drawn bow's arrow
                if (shown != null) _player.CombinedFrameSeconds = shown.IdleFrameSeconds;

                // Phantom's haze animation, same re-sync. RepaintLive (above) already reset the
                // weapon layer to the new item's own base sprite, so hiding the ticker here is
                // enough - nothing needs to restore a sprite the repaint didn't already fix.
                // Also the Pacemaker's bead (GearItem.IdleFrames), through the same ticker.
                var (flipbook, flipSeconds) = shown != null ? shown.WeaponFlipbook : (null, 0f);
                if (flipbook != null)
                {
                    _player.Rig?.SetWeaponSprite(flipbook[0]);
                    var hazeAnchor = _player.Rig?.WeaponAnchor;
                    if (hazeAnchor != null)
                        Art.Gear.PhantomHaze.Attach(hazeAnchor, _player.Rig, flipbook, flipSeconds)
                                            .SetShown(true);
                }
                else _player.Rig?.WeaponAnchor?.GetComponentInChildren<Art.Gear.PhantomHaze>(true)
                                              ?.SetShown(false);
            }

            if (CharacterScreen != null) CharacterScreen.Refresh();
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// An appearance edit: repaint whatever character is on screen, then checkpoint.
        ///
        /// The same write point as Equip, and for the same reason - the look is account-level and
        /// permanent, not run-scoped, and it is the half of the profile a token actually depicts.
        /// </summary>
        /// <summary>An Alchemy purchase (the mastery screen's tab): the board's totals take the new
        /// distillation's bonus, then checkpoint, as an equip does.</summary>
        public async void SaveAlchemy()
        {
            Mastery?.MarkDirty();
            await _store.UnlockAsync(_profile);
        }

        public async void SaveLook()
        {
            RepaintLive();
            if (CharacterScreen != null) CharacterScreen.Refresh();
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// Re-adds every item this profile has redeemed at the Forge back into GearCatalog. The
        /// catalog is a static, process-wide dictionary that only knows Resources/DemoGear on its
        /// own - a minted instance has to be re-registered every time the active profile changes,
        /// or its own Loadout entry would resolve to nothing the moment the catalog rebuilds.
        /// </summary>
        void RegisterMintedGear(CharacterProfile profile)
        {
            foreach (var record in profile.MintedGear)
            {
                // Rolls made against older gear tables move to the same place in the current
                // ranges FIRST - a backfilled sub-stat below is already current.
                GearForge.Migrate(record);
                // Anything minted before sub-stats existed gets its tier's worth rolled now.
                GearForge.EnsureSubStats(record);
                // A relic rolled before the standard looks existed drew nothing - it takes one now,
                // fixed to its id. Its name is left as it was.
                if (record.Slot == Art.Gear.GearSlot.Relic && string.IsNullOrEmpty(record.Design) &&
                    record.Tier is Art.Gear.LootTier.Bronze or Art.Gear.LootTier.Silver or Art.Gear.LootTier.Gold)
                    record.Design = Art.Gear.DemoGear.StandardRelicFor(Art.Gear.DemoGear.StableHash(record.InstanceId));
                Art.Gear.GearCatalog.Register(record.ToGearItem());
            }
        }

        /// <summary>
        /// A stake still on the profile at load is from a run that never reached its run-end
        /// checkpoint, so it is lost - see GearStake.ForfeitStale for why a crash counts.
        /// </summary>
        async System.Threading.Tasks.Task ForfeitStaleStake()
        {
            // UNLESS THE RUN IS WAITING: a run left to come back to (or one the run store could not
            // be asked about) still has its stake riding on it - it settles when that run ends.
            if (_waiting != null || _waitingUnknown) return;
            var (outcome, stake) = GearStake.ForfeitStale(_profile);
            if (stake == null) return;
            Debug.Log($"[Stake] {stake.DisplayName} ({stake.InstanceId}) was staked on a run that never " +
                      (outcome == GearStake.Outcome.Saved ? "ended - insured, kept." : "ended - destroyed."));
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// Spend a box of a given tier at the Forge for a RANDOM slot - the cheap, common path.
        /// Guarantees the box's own tier - see RollItem's fixed-tier overload.
        /// </summary>
        public async void RedeemForgeBoxRandom(Art.Gear.LootTier boxTier)
        {
            if (DesignDrops.IsDesignTier(boxTier) && StoreFactory.UsingChain)
            {
                await RedeemDesignOnChain(boxTier);
                return;
            }
            if (!TrySpendBoxes(boxTier, Tuning.GearRoll.ForgeRandomRedeemBoxCost)) return;

            // Diamond and Black Diamond are DESIGNS, drawn from every eligible piece of the tier
            // at once rather than slot-first - a slot with one design and a slot with ten are not
            // equally likely places for "any Diamond" to land.
            if (DesignDrops.IsDesignTier(boxTier))
            {
                await MintDesignBox(DesignDrops.Designs(boxTier), boxTier, Tuning.GearRoll.ForgeRandomRedeemBoxCost);
                return;
            }

            var slots = UI.ForgeScreen.RedeemableSlots;
            var slot = slots[UnityEngine.Random.Range(0, slots.Length)];
            await MintForgeBoxItem(slot, boxTier, Art.Gear.WeaponClasses.RandomAny());
        }

        /// <summary>
        /// Spend a box of a given tier at the Forge for a CHOSEN slot (and weapon class, if the
        /// slot is Weapon) - costs more than the random path because the player is paying to
        /// remove the randomness from which slot they get, not from what it rolls.
        ///
        /// Bronze/Silver/Gold only: Diamond and Black Diamond boxes always open at random (the
        /// user's call, 2026-10-09) - the Forge never offers them here, and this refuses them.
        /// </summary>
        public async void RedeemForgeBoxTargeted(
            Art.Gear.GearSlot slot, Art.Gear.LootTier boxTier,
            Art.Gear.WeaponClass weaponClass = Art.Gear.WeaponClass.Greatsword)
        {
            if (DesignDrops.IsDesignTier(boxTier)) return;
            if (!TrySpendBoxes(boxTier, Tuning.GearRoll.ForgeTargetedRedeemBoxCost)) return;
            await MintForgeBoxItem(slot, boxTier, weaponClass);
        }

        /// <summary>
        /// A design box opened against the SERVICE (the browser build): the boxes are tokens in the
        /// wallet, the server rolls the design, the player approves one transaction that burns the
        /// box and mints the design - see Chain.Web.ChainDesigns. Nothing is spent or rolled here;
        /// the records are built from what was minted, and the box count is re-read from the
        /// wallet. A refusal or a declined dialog leaves the profile as it was.
        /// TODO(forge UI): open 5-10 at once (the count is already supported) behind the opening
        /// animation, which plays whatever the chain is doing.
        /// </summary>
        async System.Threading.Tasks.Task RedeemDesignOnChain(Art.Gear.LootTier tier)
        {
            Chain.Web.ChainDesigns.Result result;
            try
            {
                result = await Chain.Web.ChainDesigns.OpenAsync(_profile.ProfileId, tier, 1);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Forge] {tier} box not opened: {e.Message}");
                await Chain.Web.ChainDesigns.SyncBalanceAsync(_profile);
                _hub?.RefreshForge();
                return;
            }

            foreach (var p in result.pieces)
            {
                // An item, or a whole armour SET (one token, every piece its own record).
                var design = DesignDrops.DesignById(p.design);
                if (design == null)
                {
                    // Minted on chain but unknown here - the service's design manifest is newer
                    // than this build. The token is in the wallet either way.
                    Debug.LogError($"[Forge] minted {p.design} ({p.unit}) - not in this build's catalog");
                    continue;
                }
                foreach (var record in DesignDrops.RecordsFor(design, p.instanceId, p.unit))
                {
                    _profile.MintedGear.Add(record);
                    Art.Gear.GearCatalog.Register(record.ToGearItem());
                    Debug.Log($"[Forge] minted {record.DisplayName} ({record.InstanceId}) -> {p.unit}");
                }
            }
            await Chain.Web.ChainDesigns.SyncBalanceAsync(_profile);

            if (CharacterScreen != null) CharacterScreen.Refresh();
            _hub?.FlashForge();
            _hub?.RefreshForge();
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// A Diamond / Black Diamond box's payout: one design from <paramref name="pool"/> - a whole
        /// armour set, or a piece plus its relic if it is a Black Diamond weapon (DesignDrops.Mint). The boxes are already
        /// spent; an empty pool - which the Forge never offers - hands them back.
        /// </summary>
        async System.Threading.Tasks.Task MintDesignBox(List<DesignDrops.Design> pool,
                                                         Art.Gear.LootTier tier, int spent)
        {
            var design = DesignDrops.Pick(pool, Guid.NewGuid().GetHashCode());
            if (design == null)
            {
                _profile.Boxes.Add(tier, spent);
                Debug.LogWarning($"[Forge] no {tier} design to redeem into - box refunded");
                return;
            }

            foreach (var record in DesignDrops.Mint(design, "BOX"))
            {
                _profile.MintedGear.Add(record);
                Art.Gear.GearCatalog.Register(record.ToGearItem());
                Debug.Log($"[Forge] box-redeemed {record.DisplayName} ({record.InstanceId})");
            }

            if (CharacterScreen != null) CharacterScreen.Refresh();
            _hub?.FlashForge();
            _hub?.RefreshForge();
            await _store.UnlockAsync(_profile);
        }

        async System.Threading.Tasks.Task MintForgeBoxItem(
            Art.Gear.GearSlot slot, Art.Gear.LootTier tier, Art.Gear.WeaponClass weaponClass)
        {
            // Never a piece without a picture (DemoGear.TierMakes / HasArt): a slot the tier doesn't make is swapped for a
            // random one it does; a bare roll is caught below.
            if (!Art.Gear.DemoGear.TierMakes(slot, tier))
            {
                var ok = System.Array.FindAll(UI.ForgeScreen.RedeemableSlots, s => Art.Gear.DemoGear.TierMakes(s, tier));
                slot = ok[UnityEngine.Random.Range(0, ok.Length)];
            }
            string instanceId = $"BOX-{slot}-{Guid.NewGuid():N}{Art.Gear.DemoGear.LookGen2}";   // a new drop: every set's look (TierLookFor)
            var (_, grants, primary, subs, ability, finisher) =
                Art.Gear.GearRoller.RollItem(slot, tier, instanceId.GetHashCode(), weaponClass);

            var record = new MintedGearRecord
            {
                InstanceId = instanceId,
                DisplayName = MintedGearRecord.NameFor(tier, slot, weaponClass),
                Slot = slot,
                Tier = tier,
                Grants = grants,
                PrimaryStat = primary,
                SubStats = subs,
                DefensiveAbility = ability,
                Finisher = finisher,
                Class = weaponClass,
                StatsVersion = Art.Gear.GearRoller.TablesVersion,
            };
            if (!Art.Gear.DemoGear.HasArt(record) && slot != Art.Gear.GearSlot.Torso)
            {
                // the boxes are already spent: a bare roll becomes a chest piece, never a blank item
                Debug.LogWarning($"[Forge] {slot} {tier} ({weaponClass}) has no picture - redeemed as a chest piece");
                await MintForgeBoxItem(Art.Gear.GearSlot.Torso, tier, weaponClass);
                return;
            }

            _profile.MintedGear.Add(record);
            Art.Gear.GearCatalog.Register(record.ToGearItem());

            Debug.Log($"[Forge] box-redeemed {record.DisplayName} ({instanceId})");

            if (CharacterScreen != null) CharacterScreen.Refresh();
            _hub?.FlashForge();
            _hub?.RefreshForge();
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// Drains boxes of the given tier - only that tier. Rift Boxes are never Forge currency
        /// for redeeming or re-rolling (the user's call, 2026-10-09; they once stood in for
        /// Silver): they secure loot at a Rift, promote a three-star piece, and insure a stake.
        /// </summary>
        bool TrySpendBoxes(Art.Gear.LootTier tier, int amount)
        {
            if (amount <= 0) return true;
            if (_profile.Boxes.Get(tier) >= amount)
            {
                _profile.Boxes.Add(tier, -amount);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Combine two owned, unequipped pieces that share a GearForge.MatchKey into one: the next
        /// star level, or - from three stars - the next tier at base. Costs no boxes; the two
        /// pieces are the price.
        ///
        /// Returns the new piece so the Forge can show what actually rolled. Everything random in
        /// it is drawn here, at commit, never at preview (see GearForge's own header).
        /// </summary>
        public MintedGearRecord CombineGear(string instanceIdA, string instanceIdB)
        {
            var a = _profile.MintedGear.Find(r => r.InstanceId == instanceIdA);
            var b = _profile.MintedGear.Find(r => r.InstanceId == instanceIdB);
            if (IsEquipped(instanceIdA) || IsEquipped(instanceIdB)) return null;
            var plan = GearForge.Plan(a, b);
            if (plan == null) return null;

            // PROMOTING TAKES A RIFT BOX (the user's call, 2026-10-09): three stars into the next
            // tier is the one combine that needs one. A plain star-up stays free.
            if (plan.Promotes)
            {
                if (_profile.RiftBoxes < Tuning.GearRoll.PromoteRiftBoxCost) return null;
                _profile.RiftBoxes -= Tuning.GearRoll.PromoteRiftBoxCost;
            }

            var record = GearForge.Execute(plan, new System.Random(Guid.NewGuid().GetHashCode()));
            _profile.MintedGear.Remove(a);
            _profile.MintedGear.Remove(b);
            _profile.MintedGear.Add(record);
            Art.Gear.GearCatalog.Register(record.ToGearItem());

            Debug.Log($"[Forge] combined into {record.DisplayName} level {record.UpgradeLevel} ({record.InstanceId})");
            AfterForgeChange();
            return record;
        }

        /// <summary>
        /// Re-roll one sub-stat of a piece, paid in boxes of the piece's OWN tier: one box for a
        /// new value, two to change which stat it is. The result can be worse - the player makes
        /// the gamble. Works on equipped pieces too (it changes the item in place, not its id).
        /// </summary>
        /// <summary>Forge a better phial (Tuning.Phial): boxes of its own tier, never a step down.
        /// True when it was forged.</summary>
        public bool CraftPhial(int tier)
        {
            tier = Tuning.Phial.Clamp(tier);
            if (_profile == null || tier <= _profile.PhialTier) return false;
            if (!TrySpendBoxes(Tuning.Phial.TierOf(tier), Tuning.Phial.CraftBoxes)) return false;
            _profile.PhialTier = tier;
            Debug.Log($"[Forge] phial forged: {Tuning.Phial.TierOf(tier)}");
            AfterForgeChange();
            return true;
        }

        public MintedGearRecord RerollSubStat(string instanceId, int index, bool changeStat)
        {
            var record = _profile.MintedGear.Find(r => r.InstanceId == instanceId);
            if (!GearForge.CanReroll(record, index)) return null;

            int cost = changeStat ? Tuning.GearRoll.ForgeRerollStatBoxCost : Tuning.GearRoll.ForgeRerollValueBoxCost;
            if (!TrySpendBoxes(record.Tier, cost)) return null;

            GearForge.Reroll(record, index, changeStat, new System.Random(Guid.NewGuid().GetHashCode()));
            Art.Gear.GearCatalog.Register(record.ToGearItem());

            Debug.Log($"[Forge] re-rolled sub-stat {index} of {record.DisplayName} ({instanceId})");
            AfterForgeChange();
            return record;
        }

        /// <summary>
        /// SALVAGE: break unwanted pieces into calx of their own tier (GearForge.CalxFor), every
        /// whole Tuning.GearRoll.CalxPerBox becoming a box. Skips anything equipped, staked or not
        /// salvageable rather than refusing the batch. Returns what came of it, for the Forge to
        /// show, or null if nothing was salvaged.
        /// </summary>
        public string SalvageGear(IReadOnlyList<string> instanceIds)
        {
            if (_profile == null || instanceIds == null) return null;

            var calx = new Dictionary<Art.Gear.LootTier, int>();
            int pieces = 0;
            foreach (var id in instanceIds)
            {
                var r = _profile.MintedGear.Find(x => x.InstanceId == id);
                if (!GearForge.Salvageable(r) || IsEquipped(id) || id == _profile.StakedInstanceId) continue;
                _profile.MintedGear.Remove(r);
                calx[r.Tier] = (calx.TryGetValue(r.Tier, out int n) ? n : 0) + GearForge.CalxFor(r);
                pieces++;
            }
            if (pieces == 0) return null;

            var parts = new List<string>();
            foreach (var (tier, n) in calx)
            {
                int boxes = GearForge.AddCalx(_profile, tier, n);
                parts.Add($"{tier} +{n} calx" + (boxes > 0 ? $" -> {boxes} box{(boxes == 1 ? "" : "es")}" : ""));
            }
            string note = $"{pieces} piece{(pieces == 1 ? "" : "s")} salvaged: {string.Join(",  ", parts)}";
            Debug.Log($"[Forge] {note}");
            AfterForgeChange();
            return note;
        }

        /// <summary>
        /// Burn the three pieces a fusion names and mint its weapon and relic. Returns the weapon,
        /// or null if refused (a piece missing, or equipped). No boxes: the three swords are the
        /// price, the same "the inputs are the cost" rule combining lives by.
        /// </summary>
        public MintedGearRecord FuseGear(string fusionId)
        {
            if (_profile == null) return null;
            var fusion = GearForge.FusionById(fusionId);
            if (!GearForge.CanFuse(fusion, _profile.MintedGear, IsEquipped)) return null;

            var burned = GearForge.FusionInputs(fusion, _profile.MintedGear, IsEquipped);
            var (weapon, relic) = GearForge.ExecuteFusion(fusion);

            foreach (var r in burned) _profile.MintedGear.Remove(r);
            _profile.MintedGear.Add(weapon);
            Art.Gear.GearCatalog.Register(weapon.ToGearItem());
            if (relic != null)                  // null for a set whose finisher is not built yet
            {
                _profile.MintedGear.Add(relic);
                Art.Gear.GearCatalog.Register(relic.ToGearItem());
            }

            Debug.Log($"[Forge] fused {string.Join(" + ", Array.ConvertAll(burned, r => r.DisplayName))} " +
                      $"into {weapon.DisplayName} ({weapon.InstanceId})" +
                      (relic != null ? $" and {relic.DisplayName}" : ""));
            AfterForgeChange();
            return weapon;
        }

        // ------------------------------------------------------------------ dev: forcing encounters

        /// <summary>
        /// DEV, ONE-SHOT: the floor the NEXT run starts on (the floors before it are skipped, paying
        /// nothing; the planner's counters start fresh). 0 = floor 1. Clamped to the format's last.
        /// A static, so a domain reload clears it - like the other DevForce switches.
        /// </summary>
        public static int DevStartFloor;

        /// <summary>
        /// DEV: start a run from `eval` (StartRun has overloads reflection cannot tell apart).
        /// Set Core.RunFormat.Current first to test a format - in Play mode, since entering it
        /// reloads the domain and resets statics:
        /// <c>Convergence.Core.RunFormat.Current = Convergence.Core.RunFormatId.ShortDescent;
        /// FindAnyObjectByType&lt;GameBootstrap&gt;().DevStartRun(ElementType.Fire, 10);</c>
        /// </summary>
        public bool DevStartRun(ElementType element, int startFloor = 0)
        {
            if (_state != State.Hub || !ReadyForRun("DevStartRun")) return false;
            DevStartFloor = startFloor;
            StartRun(element);
            return true;
        }

        /// <summary>
        /// DEV: abandon the floor being fought - its enemies, boss and door go, nothing is paid or
        /// cleared - and build <paramref name="floor"/> through the ordinary transition (so its
        /// snapshot, plan, hazards and wave are what that floor really gets). Refused while a
        /// screen or a transition is up. Returns whether it went.
        /// <c>FindAnyObjectByType&lt;GameBootstrap&gt;().DevJumpToFloor(25);</c>
        /// </summary>
        public bool DevJumpToFloor(int floor)
        {
            if (_state != State.Playing || _transitioning || _spawning) return false;
            if (FloorRewardScreen.IsOpen || (ExchangeScreen.IsOpen || ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen) || ConfirmDialog.IsOpen) return false;
            floor = Mathf.Clamp(floor, 1, Core.RunFormat.EndFloor);

            foreach (var e in _alive) if (e) Destroy(e.gameObject);
            _alive.Clear();
            _spawnQueue.Clear();
            DropRounds();
            Enemies.EnemyRegistry.Prune();
            if (_boss != null) { _boss.Cease(); Destroy(_boss.gameObject); _boss = null; }
            if (_activeDoor != null) { Destroy(_activeDoor.gameObject); _activeDoor = null; }

            Debug.Log($"[Dev] floor {_floor} abandoned - jumping to floor {floor}");
            _floor = floor - 1;          // NextFloor builds _floor + 1
            StartCoroutine(FloorTransition(null));
            return true;
        }

        /// <summary>
        /// DEV: every boss's KEY, for <see cref="DevFightBoss"/> - a NUMBER: its place in
        /// <see cref="Bosses.BossKind"/>, counted from 1 (1 = the first BossKind). READ OFF THE
        /// ENUM, so a new boss - its BossKind, APPENDED (the enum is append-only, so no key ever
        /// shifts), and its case in Boss.Spawn, which it needs anyway - has its key with nothing
        /// else to add or document.
        /// <c>unity command eval --code 'return Convergence.Core.GameBootstrap.DevBosses();'</c>
        /// </summary>
        public static string DevBosses()
        {
            var lines = new System.Text.StringBuilder();
            foreach (Bosses.BossKind kind in Enum.GetValues(typeof(Bosses.BossKind)))
                lines.AppendLine($"{(int)kind + 1,2}  {kind,-10} " +
                                 (kind == Bosses.BossKind.Wreathe ? "the avatars' stand-in; " : "") +
                                 (Rifts.FloorPlanner.InMiniBossPool(kind) ? "drawn for mini-boss floors" : "not drawn for any floor yet"));
            return lines.ToString();
        }

        /// <summary>
        /// DEV: fight the boss <paramref name="key"/> numbers (<see cref="DevBosses"/>) on a boss
        /// floor - <paramref name="floor"/>, or by default the run's next boss floor (from the hub,
        /// the first). From the hub it starts a run there (<see cref="DevStartRun"/>); mid-run it
        /// jumps there (<see cref="DevJumpToFloor"/>). The floor's depth sets the boss's strength,
        /// as ever. Uses the one-shot <see cref="Rifts.FloorPlanner.DevForceBoss"/>, so an avatar
        /// floor can be forced too. Returns what it did, or why not.
        /// <c>FindAnyObjectByType&lt;GameBootstrap&gt;().DevFightBoss(2, 20)</c> - Medusa on floor 20.
        /// </summary>
        public string DevFightBoss(int key, int floor = 0, ElementType element = ElementType.Fire)
        {
            var kind = (Bosses.BossKind)(key - 1);
            if (!Enum.IsDefined(typeof(Bosses.BossKind), kind))
                return $"no boss {key}. Keys:\n{DevBosses()}";

            if (floor <= 0)
            {
                int from = _state == State.Playing ? _floor + 1 : 1;
                for (floor = from; floor <= Core.RunFormat.EndFloor && !IsBossFloor(floor); floor++) { }
                if (floor > Core.RunFormat.EndFloor) return "no boss floor left in this run";
            }
            if (!IsBossFloor(floor))
                return $"floor {floor} is not a boss floor ({Core.RunFormat.WireName}: every {Tuning.Boss.RiftInterval}th, and the avatars)";

            Rifts.FloorPlanner.DevForceBoss = kind;
            bool went = _state == State.Hub ? DevStartRun(element, floor)
                      : _state == State.Playing && DevJumpToFloor(floor);
            if (!went)
            {
                Rifts.FloorPlanner.DevForceBoss = null;
                return $"refused - in state {_state} (a screen or a transition may be up)";
            }
            return $"{kind} on floor {floor} ({Core.RunFormat.WireName})";
        }

        /// <summary>
        /// DEV: mint an instance of an authored design straight into the profile, no box spent -
        /// the way to hand yourself the three Diamond parts to test the fusion from `eval`:
        /// <c>FindAnyObjectByType&lt;GameBootstrap&gt;().DevMintDesign("mercury_reactor")</c>.
        /// </summary>
        public MintedGearRecord DevMintDesign(string itemId)
        {
            var design = Art.Gear.GearCatalog.Get(itemId);
            if (_profile == null || design == null) return null;
            var record = DesignDrops.RecordFor(design, $"DEV-{design.Slot}-{Guid.NewGuid():N}");
            _profile.MintedGear.Add(record);
            Art.Gear.GearCatalog.Register(record.ToGearItem());
            AfterForgeChange();
            return record;
        }

        bool IsEquipped(string instanceId)
            => _profile != null && _profile.Gear.Equipped.Exists(e => e.ItemId == instanceId);

        /// <summary>The refresh-and-checkpoint tail every Forge write shares. Fire-and-forget
        /// save, so combine and re-roll can hand their result straight back to the screen.</summary>
        async void AfterForgeChange()
        {
            if (CharacterScreen != null) CharacterScreen.Refresh();
            _hub?.FlashForge();
            _hub?.RefreshForge();
            await _store.UnlockAsync(_profile);
        }

        // ---- the hub's themes (group 8): chosen at the crate ([R]), won as parcels ----

        bool _hubLookDirty;

        /// <summary>The themes this character may dress its hub in: the Cloister, and every one it owns.</summary>
        List<Hub.HubTheme> OwnedThemes()
        {
            var owned = new List<Hub.HubTheme> { Hub.HubTheme.Cloister };
            for (int i = 1; i < Hub.HubThemes.Count; i++)
            {
                var t = (Hub.HubTheme)i;
                if (Hub.HubThemes.Owned(_profile?.Items, t)) owned.Add(t);
            }
            return owned;
        }

        /// <summary>The hub's inventory: the character's boxes, and the Rift Boxes the next run
        /// brings (_riftBoxesToBring, spent at StartRun).</summary>
        void OpenHubInventory()
        {
            if (_hub == null || _profile == null || InventoryScreen.IsOpen) return;
            InventoryScreen.OpenHub(_canvas.transform, _profile,
                () => _riftBoxesToBring, n => _riftBoxesToBring = n, OpenHubThemes);
        }

        void OpenHubThemes()
        {
            if (_hub == null || _profile == null) return;
            _profile.Hub ??= new HubLook();
            UI.HubThemeScreen.Open(_canvas.transform, _profile.Hub, OwnedThemes(),
                (item, theme) => { _hubLookDirty = true; SaveHubLook(); },
                () =>
                {
                    // Back to the room - dressed anew behind it, if anything changed.
                    if (_hubLookDirty) { _hubLookDirty = false; ShowHub(); }
                });
        }

        /// <summary>The hub's dress is part of the character's save - written as a hub change is
        /// (the permanent-unlock checkpoint, like an equip).</summary>
        async void SaveHubLook()
        {
            try { await _store.UnlockAsync(_profile); }
            catch (Exception e) { Debug.LogWarning($"[Hub] saving the hub's themes failed: {e.Message}"); }
        }

        /// <summary>
        /// THE PARCEL on the crate (the user's pick): a theme won and not yet opened. Opening it names
        /// the theme and dresses the whole room in it to try - any piece can be changed back in the
        /// collection's HUB tab.
        /// </summary>
        void OpenParcel()
        {
            var look = _profile?.Hub;
            if (look?.Unopened == null || look.Unopened.Count == 0) return;
            var id = look.Unopened[0];
            look.Unopened.RemoveAt(0);
            if (Hub.HubThemes.TryParse(id, out var theme)) look.SetAll((int)theme);
            SaveHubLook();
            ShowHub();
            ConfirmDialog.ShowNotice(_canvas.transform, Hub.HubThemes.NameOf(theme).ToUpper(),
                "A new theme for your hub - its floor, its walls and every piece in it. The room is dressed in it now; " +
                "change any piece back at the crate - [ R ]  hub themes.", "OK", null);
        }

        static async void ReloadBoothShots() => await BoothShots.LoadAsync();

        /// <summary>Choose a placed Frame's art, wall-mounted or standing - the wallet's pieces
        /// grouped by policy. Picking one swaps what it shows without moving it; EMPTY empties it.</summary>
        void OpenCollectionForFrame(string frameId)
        {
            if (_hub == null) return;
            string current = _account.Room.Trophies.Find(t => t.Id == frameId)?.Key;
            ShowcasePicker.Open(_canvas.transform, Hub.Showcase.Source,
                key => _account.Room.Holds(key), current,
                key => _hub?.SetFrameArt(frameId, key));
        }

        /// <summary>
        /// A trophy was placed, moved or put away. Same write point as equipping: where things
        /// stand in the room is account-level and permanent, not run state.
        /// </summary>
        async void SaveRoom()
        {
            if (_account == null) return;
            await _accounts.SaveAsync(_account);
        }

        /// <summary>
        /// Carry a room saved on a CHARACTER (before the room became account-level) across to the
        /// account, once.
        ///
        /// Only runs when the account has no room of its own, so it can never overwrite an
        /// arrangement the player made after the move. The character copy is cleared either way,
        /// so a second character carrying its own stale layout cannot resurrect it later.
        /// </summary>
        async System.Threading.Tasks.Task MigrateLegacyRoom()
        {
            if (_account == null || _profile?.Room == null) return;
            if (_profile.Room.Trophies.Count == 0) return;

            if (_account.Room.Trophies.Count == 0)
            {
                _account.Room.Trophies.AddRange(_profile.Room.Trophies);
                await _accounts.SaveAsync(_account);
                Debug.Log($"[Convergence] migrated {_account.Room.Trophies.Count} trophies from " +
                          $"{_profile.ProfileId} to the account.");
            }

            _profile.Room.Trophies.Clear();
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// Point the account at a connected wallet.
        ///
        /// Three cases, and the distinction between the last two is the one that matters:
        ///   - the address already has a record  -> load it; two arrangements cannot be merged
        ///     automatically without silently discarding one
        ///   - no record, and we are UNCONNECTED -> adopt, so a player who decorated their room
        ///     before connecting a wallet keeps it
        ///   - no record, but we are already on a different wallet -> start that address fresh.
        ///     Adopting here would clone one wallet's room onto another.
        ///
        /// Nothing calls this yet: there is no wallet integration. It is the shape the call takes
        /// when there is one, and the hub is rebuilt afterwards because the room may have changed.
        /// </summary>
        public async void ConnectWallet(string walletAddress)
        {
            if (string.IsNullOrWhiteSpace(walletAddress)) return;
            if (StoreFactory.UsingService) { await GraduateOntoWalletAsync(walletAddress); return; }

            if (await _accounts.ExistsAsync(walletAddress))
            {
                _account = await _accounts.LoadAsync(walletAddress);
            }
            else if (_account.IsLocal)
            {
                // Only the UNCONNECTED record is ever adopted. Adopting whatever happened to be
                // loaded would mean connecting a second wallet cloned the first one's room onto
                // it - which is not "keeping what you arranged", it is handing one player's
                // arrangement to a different address.
                _account.Adopt(walletAddress);
                await _accounts.SaveAsync(_account);
            }
            else
            {
                _account = await _accounts.LoadAsync(walletAddress);
                await _accounts.SaveAsync(_account);
            }

            Debug.Log($"[Convergence] account is now {_account.AccountId}");
            if (_state == State.Hub) ShowHub();
        }

        /// <summary>
        /// The wallet chooser: every CIP-30 wallet the page can see, offered one at a time (a
        /// two-button dialog - "another wallet" moves to the next). Connecting signs a MESSAGE only.
        /// </summary>
        async void BeginConnectWallet()
        {
            if (ConfirmDialog == null || ConfirmDialog.IsOpen) return;
            var wallets = await Chain.Web.ChainWallet.ListAsync();
            if (wallets.Length == 0)
            {
                ConfirmDialog.Show(_canvas.transform, "NO WALLET FOUND",
                    "This browser has no Cardano wallet extension. Install one, then reload the page.",
                    "OK", "Close", null);
                return;
            }
            OfferWallet(wallets, 0);
        }

        void OfferWallet(string[] wallets, int i)
        {
            bool last = i == wallets.Length - 1;
            bool app = wallets[i] == Chain.Web.ChainWallet.AppWallet;
            ConfirmDialog.Show(_canvas.transform, $"CONNECT {Chain.Web.ChainWallet.Label(wallets[i])}?",
                (app
                    ? "Sign in from your wallet app (Eternl, VESPR or another): the game shows a code and a " +
                      "button that opens the app. Signing is free and is not a transaction - nothing moves. "
                    : "Your wallet asks twice: once to let Equivalence see your address, then to sign a message " +
                      "proving it is yours. Signing is free and is not a transaction - nothing moves. ") +
                "This browser remembers it afterwards. If the wallet has no characters of its own, this browser's " +
                "characters and room move onto it.",
                "Connect", last ? "Not now" : "Another wallet",
                async () =>
                {
                    var address = await Chain.Web.ChainWallet.ConnectAsync(wallets[i], app ? null : WalletStep);
                    if (!string.IsNullOrEmpty(address)) ConnectWallet(address);
                    _hub?.RefreshBooth();
                },
                last ? null : () => OfferWallet(wallets, i + 1));
        }

        /// <summary>What the wallet's popup is about to ask, said in the game first - an unexplained
        /// popup reads as something going wrong, and a signature request reads as a payment.</summary>
        void WalletStep(Chain.Web.ChainWallet.Step step)
        {
            if (ConfirmDialog == null) return;
            ConfirmDialog.Close();
            switch (step)
            {
                case Chain.Web.ChainWallet.Step.Access:
                    ConfirmDialog.ShowNotice(_canvas.transform, "STEP 1 OF 2",
                        "Allow Equivalence in your wallet's window. It shares your address, nothing else.", "OK");
                    break;
                case Chain.Web.ChainWallet.Step.Sign:
                    ConfirmDialog.ShowNotice(_canvas.transform, "STEP 2 OF 2",
                        "Sign the message in your wallet's window. It proves the address is yours - free, " +
                        "and not a transaction.", "OK");
                    break;
            }
        }

        /// <summary>The settings menu's WALLET entry: connect, or sign out of the one connected.
        /// Hub only - changing wallets mid-run would move the run's saves to another account.</summary>
        void OpenWalletMenu()
        {
            if (ConfirmDialog == null || ConfirmDialog.IsOpen) return;
            if (_state != State.Hub)
            {
                ConfirmDialog.ShowNotice(_canvas.transform, "WALLET", "Change wallets from the hub.", "OK",
                    OpenPauseMenu);
                return;
            }
            if (!Chain.Web.ChainWallet.Connected) { BeginConnectWallet(); return; }
            ConfirmDialog.ShowChoice(_canvas.transform, "WALLET",
                $"Signed in as {Chain.Web.ChainWallet.Short(Chain.Web.ChainWallet.Address)}. Disconnect signs " +
                "this browser out. Sign out everywhere also ends this wallet's sessions on every other device.",
                "Sign out everywhere", "Disconnect", "Cancel",
                () => DisconnectWallet(everywhere: true),
                () => DisconnectWallet(everywhere: false));
        }

        /// <summary>Back to this browser's guest: its characters and room, as they were left.</summary>
        async void DisconnectWallet(bool everywhere)
        {
            await Chain.Web.ChainWallet.DisconnectAsync(everywhere);
            Chain.Service.ServiceIdentity.DetachWallet();
            if (_state == State.Hub)
            {
                await BecomeAsync(await _store.DefaultProfileIdAsync(), force: true);
                _account = await _accounts.LoadAsync(AccountProfile.LocalId);
                ShowHub();
            }
            _hub?.RefreshBooth();
            ConfirmDialog?.ShowNotice(_canvas.transform, "SIGNED OUT",
                everywhere ? "This wallet is signed out on every device." : "This browser is signed out of the wallet.",
                "OK");
        }

        /// <summary>
        /// A proven wallet takes over this browser's saves (Chain/Service): the guest GRADUATES onto it
        /// when the wallet has no records of its own, and the hub reloads from the wallet either way.
        /// An unproven wallet changes nothing - the service writes only for a proof.
        /// </summary>
        async System.Threading.Tasks.Task GraduateOntoWalletAsync(string walletAddress)
        {
            if (!Chain.Web.ChainWallet.Proven || string.IsNullOrEmpty(Chain.Web.ChainWallet.Session))
            {
                Debug.LogWarning("[Convergence] wallet connected but not proven - saves stay with this browser's guest");
                return;
            }

            var result = await Chain.Service.ServiceIdentity.AttachWalletAsync(walletAddress, Chain.Web.ChainWallet.Session);
            if (result == Chain.Service.ServiceIdentity.Graduation.Failed)
            {
                ConfirmDialog?.Show(_canvas.transform, "SAVES NOT MOVED",
                    "The service could not move this browser's characters to the wallet. You are still playing " +
                    "them here; connect again to retry.", "OK", "Close", null);
                return;
            }

            bool same = result is Chain.Service.ServiceIdentity.Graduation.Moved
                               or Chain.Service.ServiceIdentity.Graduation.AlreadyMoved;
            if (_state == State.Hub)
            {
                await BecomeAsync(same ? _profile.ProfileId : await _store.DefaultProfileIdAsync(), force: true);
                _account = await _accounts.LoadAsync(walletAddress);
                ShowHub();
            }

            string body = result switch
            {
                Chain.Service.ServiceIdentity.Graduation.Moved =>
                    "Your characters and room now belong to this wallet.",
                Chain.Service.ServiceIdentity.Graduation.WalletHasRecords =>
                    "This wallet already has characters, so you are now playing them. The characters from " +
                    "this browser stay here, and come back if you disconnect.",
                _ => "You are now playing this wallet's characters.",
            };
            ConfirmDialog?.Show(_canvas.transform, "WALLET CONNECTED", body, "OK", "Close", null);
        }

        /// <summary>Same write point as Equip - a cosmetic preference, but still worth persisting.</summary>
        public async void ToggleHelmHidden()
        {
            _profile.HelmHidden = !_profile.HelmHidden;

            RepaintLive();

            if (CharacterScreen != null) CharacterScreen.Refresh();
            await _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// Repaint whatever character is on screen, and the shadow echoes with it.
        ///
        /// The echoes are pooled and painted ONCE when they are built, so without this a player
        /// who changed gear mid-run would keep throwing copies of themselves wearing the loadout
        /// they walked in with.
        /// </summary>
        void RepaintLive()
        {
            Art.Gear.CharacterRigFactory.Paint(LiveRig(), _profile);
            if (_player != null) _player.Echoes?.Repaint();
            if (_player != null) _player.Split?.Repaint();
        }

        /// <summary>
        /// The character currently on screen - the arena player during a run, the hub character
        /// between them.
        ///
        /// Gear is equipped from the loadout screen, which opens in BOTH places, so an equip made
        /// in the menu has to repaint the menu character. Reading only _player.Rig meant gear
        /// changed silently in the hub and only appeared once a run started.
        ///
        /// NOT written as _player?.Rig: a destroyed Unity object is "fake null", so ?. does not
        /// short-circuit on it and the caller would run against destroyed renderers. The rig's
        /// Transform is a real UnityEngine.Object, so != null uses Unity's own check.
        /// </summary>
        Art.Gear.ICharacterRig LiveRig()
        {
            if (_player != null) return _player.Rig;
            return _hub != null ? _hub.AvatarRig : null;
        }

        // ------------------------------------------------------------------ arena

        void BuildArena()
        {
            var root = new GameObject("Arena");
            root.transform.SetParent(transform, false);
            _arenaRoot = root.transform;

            var art = Art.GameArt.I;
            if (art.FloorSprite != null && art.TileFloor) BuildTiledFloor(art);
            else
            {
                var floor = new GameObject("Floor");
                floor.transform.SetParent(_arenaRoot, false);
                var fsr = floor.AddComponent<SpriteRenderer>();
                bool authored = art.FloorSprite != null;
                // No authored floor: the procedural BRICK floor (Art/FloorArt) - warm, mid-value,
                // low contrast, so what stands on it reads. It replaced a near-black square.
                fsr.sprite = authored ? art.FloorSprite : Art.FloorArt.Bricks;
                fsr.color = Color.white;
                fsr.sortingOrder = -10;

                // Oversized on purpose - see FloorMargin. The WALLS still sit at HalfWidth; this
                // is only ground for the camera to look at when it centres a player standing on
                // the boundary.
                float fw = (HalfWidth + FloorMargin) * 2f, fh = (HalfHeight + FloorMargin) * 2f;

                // The draw mode is decided ONCE, from what the sprite actually is. Setting Sliced
                // first and correcting it afterwards still assigned a nine-slice mode to a
                // procedural sprite for an instant, and Unity warns about that at assignment -
                // "Sprite Tiling might not appear correctly ... not generated with Full Rect".
                if (authored)
                {
                    fsr.drawMode = SpriteDrawMode.Sliced;
                    fsr.size = new Vector2(fw, fh);
                }
                else
                {
                    // TILED at the brick sprite's own density, so a brick is one size on screen
                    // however big the arena is (the sprite is FullRect for exactly this).
                    fsr.drawMode = SpriteDrawMode.Tiled;
                    fsr.tileMode = SpriteTileMode.Continuous;
                    fsr.size = new Vector2(fw, fh);
                }
            }

            // Grid lines, purely so movement reads. Authored floor art replaces them.
            //
            // This used to `return` here, which took the WALLS and Arena.HalfExtents with it -
            // turning on HideGrid, or dropping in a floor sprite, silently produced an arena with
            // no collision and stale published bounds.
            // The brick floor shows movement itself, so there is no longer a floor the grid is
            // drawn over - MakeLine is kept for the day the fallback goes back to a flat colour.
            bool flatFloor = false;
            if (flatFloor && !art.HideGrid && art.FloorSprite == null)
            {
                for (int x = -(int)HalfWidth; x <= (int)HalfWidth; x += 2)
                    MakeLine(new Vector3(x, 0, 0), new Vector3(0.03f, HalfHeight * 2f, 1f));
                for (int y = -(int)HalfHeight; y <= (int)HalfHeight; y += 2)
                    MakeLine(new Vector3(0, y, 0), new Vector3(HalfWidth * 2f, 0.03f, 1f));
            }

            // Publish the bounds for anything that has to keep a body inside them.
            Arena.HalfExtents = new Vector2(HalfWidth, HalfHeight);

            // Containing walls.
            float t = 0.6f;
            // The north wall leaves a doorway wherever an open door stands in it (NorthWall).
            NorthWall.Build(_arenaRoot, HalfHeight, HalfWidth + t * 0.5f, t);
            MakeWall(new Vector2(0, -HalfHeight), new Vector2(HalfWidth * 2f + t, t));
            MakeWall(new Vector2(-HalfWidth, 0), new Vector2(t, HalfHeight * 2f + t));
            MakeWall(new Vector2(HalfWidth, 0), new Vector2(t, HalfHeight * 2f + t));

            // The walls' tops, the north face and the dark beyond are drawn by the scenery, which
            // every floor re-rolls (DressArena); this is the look before the first floor.
            Art.Scenery.Dress(_arenaRoot, Art.Scenery.Default, new Vector2(HalfWidth, HalfHeight), FloorMargin);
        }

        /// <summary>
        /// The floor's scenery - masonry, stone, and past floor 25 the chance of windows and the
        /// time of day through them (Art.Scenery). Seeded per floor, so a restart meets the same
        /// rooms. Runs behind the floor transition's black screen, so the swap is never seen.
        /// </summary>
        void DressArena(int floor)
        {
            if (_arenaRoot == null) return;
            int seed = _planner != null ? _planner.SceneSeed(floor) : floor * 7919 + 1;
            // The BIOME first - everything built on this floor asks it (Art.Biomes.Biome).
            Art.Biomes.Biome.Set(Art.Biomes.Biome.For(_planner != null ? _planner.Seed : 0, floor));
            // The room's edge: a lip over the place's void on every ordinary floor (Arena's open
            // edges). A boss's floor keeps its walls - its arena is a set piece of its own.
            Arena.SetOpenEdges(!IsBossFloor(floor), Art.Biomes.Biome.EdgeIsWater);
            // The room tone follows the place; a boss floor lays a heartbeat over it.
            Convergence.Audio.Ambience.Set(Art.Biomes.Biome.Bed(floor), IsBossFloor(floor));
            Hazards.Column.LookSeed = seed;   // which columns stand whole and which are broken
            var theme = Art.Scenery.Roll(floor, seed);
            Art.Scenery.Dress(_arenaRoot, theme, new Vector2(HalfWidth, HalfHeight), FloorMargin);
            // The room's darkness: by depth today, by biome later. Windows let the day in.
            float dark = Art.Biomes.Biome.Darkness(Core.RunFormat.Depth(floor), IsBossFloor(floor));
            if (theme.Light != Art.Scenery.Daylight.None && theme.WindowPairs > 0) dark *= Tuning.Lighting.WindowFloorDarkness;
            // The NIGREDO over the last quarter, whatever the biome: darker, the boundary torn.
            Art.Biomes.Nigredo.Set(floor);
            Convergence.Audio.Ambience.SetNigredo(Art.Biomes.Nigredo.Strength);
            Convergence.Art.Lighting.LightField.SetPlace(Art.Biomes.Nigredo.Darkness(dark), Art.Biomes.Nigredo.Shade(Art.Biomes.Biome.Shade));
            Art.Biomes.Nigredo.Dress(_arenaRoot, new Vector2(HalfWidth, HalfHeight), seed);
            Art.Biomes.Arrival.Gate(_arenaRoot, new Vector2(HalfWidth, HalfHeight), seed);   // the way the player came in
            Art.Biomes.Wildlife.Dress(_arenaRoot, new Vector2(HalfWidth, HalfHeight), seed + 59);   // what lives here
            Combat.FightMarks.Begin(new Vector2(HalfWidth, HalfHeight));   // the last floor's marks are gone
            Debug.Log($"[Floor] {Art.Biomes.Biome.Current} | scenery {theme}");
        }

        /// <summary>Repeats one floor tile across the arena - the usual shape for authored 2D art.</summary>
        void BuildTiledFloor(Art.GameArt art)
        {
            var parent = new GameObject("Floor").transform;
            parent.SetParent(_arenaRoot, false);

            float step = Mathf.Max(0.25f, art.FloorTileSize);
            float native = art.FloorSprite.bounds.size.x;
            float scale = native > 0.0001f ? step / native : 1f;

            for (float x = -HalfWidth + step * 0.5f; x < HalfWidth; x += step)
            for (float y = -HalfHeight + step * 0.5f; y < HalfHeight; y += step)
            {
                var t = new GameObject("tile");
                t.transform.SetParent(parent, false);
                t.transform.localPosition = new Vector3(x, y, 0f);
                t.transform.localScale = Vector3.one * scale;
                var sr = t.AddComponent<SpriteRenderer>();
                sr.sprite = art.FloorSprite;
                sr.sortingOrder = -10;
            }
        }

        void MakeLine(Vector3 pos, Vector3 scale)
        {
            var go = new GameObject("grid");
            go.transform.SetParent(_arenaRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Spr.Square;
            sr.color = new Color(1f, 1f, 1f, 0.035f);
            sr.sortingOrder = -9;
        }

        void MakeWall(Vector2 pos, Vector2 size)
        {
            var go = new GameObject("wall");
            go.transform.SetParent(_arenaRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var wallArt = Art.GameArt.I.WallSprite;
            go.AddComponent<BoxCollider2D>();
            // No authored wall: Art.Scenery draws the boundary, and this is only the collider.
            if (wallArt == null) return;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = wallArt;
            sr.sortingOrder = -8;
        }
        
        // ------------------------------------------------------------------ hub (main menu)

        /// <summary>
        /// Show the menu. It is a ROOM, not a screen - see <see cref="Hub.HubRoom"/> for why.
        ///
        /// The arena is switched off rather than destroyed. It is built once at start-up and its
        /// floor sits at the same sorting order as the hub's, so leaving it on draws two rooms on
        /// top of each other; rebuilding it per run would instead make every door press pay for a
        /// full arena construction.
        /// </summary>
        async void ShowHub()
        {
            // Same guard as StartRun, for the same reason: async void drops exceptions into the
            // sync context, where a failure part-way through building the room shows up as an
            // empty scene and no message at all rather than as an error.
            try { await ShowHubAsync(); }
            catch (Exception e) { Debug.LogError($"[Convergence] ShowHub failed: {e}"); }
        }

        async System.Threading.Tasks.Task ShowHubAsync()
        {
            _state = State.Hub;
            _ = Chain.Service.ServiceStatus.RefreshAsync();   // the banner's paused features, in the background
            Convergence.Audio.Ambience.Set(Convergence.Audio.Bed.Hub);
            // Dim (the user's pick, group 6): every fixture's light pools in it, as the arena's do.
            Convergence.Art.Lighting.LightField.SetPlace(Tuning.Hub.Dimness, new Color(0.04f, 0.035f, 0.05f));
            Combat.FightMarks.Hide();
            Art.Biomes.Nigredo.Clear();
            Convergence.Audio.Ambience.SetNigredo(0f);

            // The roster is read before the room is built, because the couch is part of the room
            // and rebuilding it afterwards would pop characters into existence a frame late.
            await RefreshRoster();
            if (_state != State.Hub) return;   // a run started while the read was in flight

            if (_arenaRoot) _arenaRoot.gameObject.SetActive(false);
            SetHubCamera();

            if (_hub != null) { _hub.Teardown(); Destroy(_hub); }
            _hub = gameObject.AddComponent<Hub.HubRoom>();
            _hub.Build(transform, _canvas.transform, _cam, _profile, _order, _roster,
                       EnterGate,
                       () => { if (!GuardWaitingRun()) TransmutationScreen.Open(_canvas.transform, _profile.LastElement); },
                       () => { if (!GuardWaitingRun()) MasteryScreen.Open(_canvas.transform); },
                       SwitchCharacter,
                       NewCharacter,
                       OpenHubThemes,
                       OpenCollectionForFrame,
                       SaveRoom,
                       _account.Room,
                       () => TxScreen.Open(_canvas.transform),
                       TakePortrait,
                       () => OpenForge(),
                       OpenManual,
                       DressArmoury,
                       SaveLook);
            _hub.OnOpenParcel = OpenParcel;
            _hub.OnReadLetter = ReadLetter;
            _hub.OnOpenInventory = OpenHubInventory;
            // Open from the first frame if the player has already run today - no slide on arrival.
            _hub.HoldDoorOpen(_account != null && _account.RanToday, snap: true);
            // Stone for a new week until the selector wakes them (AccountProfile.SigilsWokenWeek).
            _hub.SetSigilsStone(_account != null && _account.SigilsAsleep());
            _hub.WakeSigils = () =>
            {
                if (_account == null || !_account.WakeSigils()) return false;
                _hub.SetSigilsStone(false);
                SaveRoom();
                return true;
            };
            // A run left waiting: the gate offers it back (AskWaitingRun).
            _hub.WaitingRun = () => _waiting?.Snapshot is { } s
                ? ($"floor {s.Floor}  -  {s.Element.ToString().ToLowerInvariant()}", s.Element)
                : null;
        }

        /// <summary>Opens the Forge, through the fixture's own interact key - always, since the DYE tab
        /// previews colours whatever is held. A new character's kit waits on its STARTING KIT tab;
        /// <paramref name="afterKit"/> (a run waiting on that choice) closes the Forge and goes on.</summary>
        void OpenForge(Action afterKit = null)
        {
            if (_profile == null) return;
            if (KitWaiting() && EnsureKit(_profile)) _ = _store.UnlockAsync(_profile);
            ForgeScreen.Open(_canvas.transform, new UI.ForgeScreen.Context
            {
                KitWaiting = KitWaiting,
                OnChooseKit = (cls, ability) =>
                {
                    ChooseShowcaseKit(cls, ability);
                    if (afterKit == null) return;
                    ForgeScreen.Close();
                    afterKit();
                },
                Boxes = _profile.Boxes,
                RiftBoxes = () => _profile.RiftBoxes,
                MintedGear = _profile.MintedGear,
                IsEquipped = IsEquipped,
                OnRedeemRandom = RedeemForgeBoxRandom,
                OnRedeemTargeted = RedeemForgeBoxTargeted,
                OnCombine = CombineGear,
                OnReroll = RerollSubStat,
                OnFuse = FuseGear,
                OnSalvage = SalvageGear,
                PhialTier = () => _profile.PhialTier,
                OnCraftPhial = CraftPhial,
                Calx = _profile.Calx,
                Items = () => _profile.Items,
                OnRecolour = RecolourAsync,
                OnBreakBox = BreakBoxForChargesAsync,
                BreakableBoxes = BreakableBoxes,
                OnWithdraw = StoreFactory.UsingChain ? WithdrawDyesAsync : null,
                QuartzBoxes = () => _profile?.Items?.QuartzBoxes ?? 0,
                OnOpenQuartz = OpenQuartzAsync,
            });
        }

        /// <summary>One Quartz box opened through the store (GEAR.md "Quartz") - the service rolls it for
        /// a service player. A piece joins the picker at once; a pose or hub room is the character's.</summary>
        async System.Threading.Tasks.Task<(string refusal, string opened)> OpenQuartzAsync()
        {
            if (_profile == null) return ("no character", null);
            var r = await _store.OpenQuartzAsync(_profile);
            if (r.refusal == null)
            {
                // A hub ROOM waits on the crate as a parcel too, to try every item in it (HUB.md).
                if (Hub.HubThemes.TryParse(r.opened, out _))
                {
                    _profile.Hub ??= new HubLook();
                    if (!_profile.Hub.Unopened.Contains(r.opened)) _profile.Hub.Unopened.Add(r.opened);
                }
                Debug.Log($"[Forge] quartz box opened: {r.opened}");
                if (CharacterScreen != null) CharacterScreen.Refresh();
                _hub?.RefreshForge();
            }
            return r;
        }

        /// <summary>Diamond boxes the character could break for dye charges now: box TOKENS in the
        /// wallet (burned by a transaction), else the boxes the store holds - the service's held
        /// ones, or the save's for a guest or a local save.</summary>
        int BreakableBoxes()
        {
            if (_profile == null) return 0;
            return _profile.Boxes.Diamond + (_profile.Items?.HeldDiamond ?? 0);
        }

        /// <summary>A recolour session, spent through the store; the character repainted on success.</summary>
        async System.Threading.Tasks.Task<string> RecolourAsync(List<PieceDye> changes)
        {
            if (_profile == null) return "no character";
            string refused = await _store.RecolourAsync(_profile, changes);
            if (refused == null)
            {
                RepaintLive();
                if (CharacterScreen != null) CharacterScreen.Refresh();
                Debug.Log($"[Forge] recolored {changes.Count} piece(s)");
            }
            return refused;
        }

        /// <summary>One Diamond box into dye charges. A box the service HOLDS (or a guest's, or a
        /// local save's) is a store call; a box TOKEN is burned by a transaction the player signs
        /// (Chain.Web.ChainDyes) - held ones go first, as they cost nothing on chain.</summary>
        async System.Threading.Tasks.Task<string> BreakBoxForChargesAsync()
        {
            if (_profile == null) return "no character";
            string refused;
            if (StoreFactory.UsingChain && (_profile.Items?.HeldDiamond ?? 0) <= 0)
            {
                refused = await Chain.Web.ChainDyes.BreakBoxesAsync(_profile.ProfileId, 1);
                if (refused == null)
                {
                    await Chain.Web.ChainDesigns.SyncBalanceAsync(_profile);
                    await _store.ItemsAsync(_profile);
                }
            }
            else refused = await _store.BreakBoxAsync(_profile);
            if (refused == null) _hub?.RefreshForge();
            return refused;
        }

        /// <summary>Earned dyes out of the database and into the wallet as tokens - a PFP holder only
        /// (nothing earned reaches a wallet without one). We pay the transaction.</summary>
        async System.Threading.Tasks.Task<string> WithdrawDyesAsync(string swatch, int count)
        {
            if (_profile == null) return "no character";
            string refused = await Chain.Web.ChainDyes.WithdrawAsync(_profile.ProfileId, swatch, count);
            if (refused == null) await _store.ItemsAsync(_profile);
            return refused;
        }

        /// <summary>Opens the Manual Shrine's book. Pure reading - no profile, no chain, nothing
        /// that can go stale.</summary>
        void OpenManual() => ManualScreen.Open(_canvas.transform);

        /// <summary>
        /// Opens the armoury picker for one of the two stands.
        ///
        /// Deliberately NOT the loadout screen. The armoury is cosmetic - it displays pieces the
        /// character is not carrying - so pointing it at the screen that changes what they ARE
        /// carrying would undo the entire distinction the two fixtures exist to draw.
        ///
        /// The pick writes through the room, and the room writes through SaveRoom, because what
        /// is on show is part of the ROOM rather than of the character: it is the account's hub,
        /// and it stays arranged the same way whichever character is being played.
        /// </summary>
        void DressArmoury(bool weapons)
        {
            if (_hub == null) return;
            if (weapons) GearDisplayScreen.OpenWeapons(_canvas.transform, _hub.RackShown, _hub.SetRackShown);
            else GearDisplayScreen.OpenArmour(_canvas.transform, _hub.StandShown, _hub.SetStandShown);
        }

        /// <summary>Re-read the saved characters, minus the one being played.</summary>
        async System.Threading.Tasks.Task RefreshRoster()
        {
            _roster.Clear();
            if (_profile == null) return;
            try
            {
                foreach (var p in await _store.ListAsync())
                    if (p.ProfileId != _profile.ProfileId) _roster.Add(p);
            }
            catch (Exception e)
            {
                // A roster that cannot be read is a couch with nobody on it, not a broken hub.
                Debug.LogWarning($"[Convergence] could not list characters: {e.Message}");
            }
        }

        /// <summary>
        /// Play as a different saved character.
        ///
        /// Only reachable from the hub, never mid-run: the loaded profile is what every stat,
        /// every checkpoint and the rig itself is read from, and swapping it underneath a live
        /// run would commit one character's kills against another's datum.
        /// </summary>
        /// <summary>
        /// The one place in the game that opens a wallet dialog for a transaction rather than a
        /// message. Everything else the chain writes is service-authored and silent; this is the
        /// player choosing to spend a fee, so it goes through the same ConfirmDialog every other
        /// irreversible choice in the hub uses, and it must not be reachable except by pressing
        /// the booth's own interact key - see PhotoBooth's and HubRoom.RefreshBooth's docs.
        /// </summary>
        void TakePortrait()
        {
            if (_hub == null || _profile == null || BoothScreen.IsOpen) return;
            // The booth (UI/BoothScreen): a pose, a picture, and - for a wallet that can write - the
            // portrait NFT, which comes back here as TakePortraitIn.
            BoothScreen.Open(_canvas.transform, _profile.LastElement);
        }

        /// <summary>The booth's portrait button: the pose chosen there (an open pose or an earned one,
        /// Tuning.Cosmetics.MayPose), held on the figure in the room while the question is asked.</summary>
        void TakePortraitIn(string pose)
        {
            if (_hub == null || _profile == null) return;
            if (!Chain.Web.ChainWallet.Connected) { BeginConnectWallet(); return; }
            _profile.Pose = Tuning.Cosmetics.MayPose(_profile, pose) ? pose : "";
            _hub?.AvatarRig?.HoldPose(Art.Gear.PoseCatalog.Get(_profile.Pose));
            ConfirmPortrait();
        }

        /// <summary>The portrait's question and take, once the pose is chosen. The booth's figure lets
        /// the pose go when it is answered.</summary>
        async void ConfirmPortrait()
        {
            string diff;
            try { diff = await Chain.Web.ChainPfp.DescribeAsync(_profile); }
            catch (Chain.Web.ChainException e) { diff = e.Message; }

            // A portrait already taken can also have its YEAR renewed here (the yearly charge).
            var status = await Chain.Web.ChainPfp.StatusAsync(_profile.ProfileId);
            bool night = Chain.Web.ChainPfp.AcceptsNight(status);
            if (status != null && status.taken)
            {
                diff += status.lapsed ? $"\nYour year ran out on {status.paidUntil?.Substring(0, 10)} - minting to your wallet is paused."
                                      : $"\nPaid until {status.paidUntil?.Substring(0, 10)}.";
                ConfirmDialog.ShowChoice(_canvas.transform, "Your portrait", diff, "Re-take",
                    $"Renew a year ({Chain.Web.PfpPrices.RenewAda} ADA)", "Not yet",
                    () => PayWith(night, Chain.Web.PfpPrices.RetakeAda, c => TakeNow(c, Chain.Web.PfpPrices.RetakeAda)),
                    () => PayWith(night, Chain.Web.PfpPrices.RenewAda, RenewPortrait),
                    () => _hub?.AvatarRig?.HoldPose(null));
                return;
            }
            ConfirmDialog.Show(_canvas.transform, "Take a portrait?", diff, "Take it", "Not yet",
                () => PayWith(night, Chain.Web.PfpPrices.MintAda, c => TakeNow(c, Chain.Web.PfpPrices.MintAda)), () => _hub?.AvatarRig?.HoldPose(null));
        }

        /// <summary>
        /// ADA or NIGHT, when the service accepts NIGHT (the user's call, 2026-11-07). NIGHT is the
        /// same ADA price at the market rate, quoted only as the transaction is built - the wallet's
        /// dialog shows the exact amount. ENTER takes ADA (the middle answer).
        /// </summary>
        void PayWith(bool night, int ada, Action<string> pay)
        {
            if (!night) { pay(Chain.Web.ChainPfp.Ada); return; }
            ConfirmDialog.ShowChoice(_canvas.transform, "Pay with",
                $"{ada} ADA, or the same in NIGHT at the market rate - your wallet shows the exact amount before you sign.",
                "NIGHT", $"{ada} ADA", "Back",
                () => pay(Chain.Web.ChainPfp.Night), () => pay(Chain.Web.ChainPfp.Ada),
                () => _hub?.AvatarRig?.HoldPose(null));
        }

        /// <summary>NIGHT could not be quoted right now (the service's guards) - offer ADA instead.</summary>
        void OfferAda(int ada, Action<string> pay)
            => ConfirmDialog.Show(_canvas.transform, "NIGHT unavailable",
                "NIGHT can't be priced right now. Pay in ADA instead?", $"Pay {ada} ADA", "Not now",
                () => pay(Chain.Web.ChainPfp.Ada), () => _hub?.AvatarRig?.HoldPose(null));

        async void RenewPortrait(string currency)
        {
            _hub?.AvatarRig?.HoldPose(null);
            try
            {
                var hash = await Chain.Web.ChainPfp.RenewAsync(_profile, currency);
                Debug.Log($"[Convergence] portrait renewed: {hash}");
                _hub?.FlashBooth();
            }
            catch (Chain.Web.ChainException e)
            {
                if (currency == Chain.Web.ChainPfp.Night && Chain.Web.ChainPfp.NightUnavailable(e))
                    OfferAda(Chain.Web.PfpPrices.RenewAda, RenewPortrait);
                Debug.LogWarning($"[Convergence] portrait not renewed: {e.Message}");
            }
            _hub?.RefreshBooth();
        }

        /// <summary>A take paid in <paramref name="currency"/>; <paramref name="ada"/> is its ADA price,
        /// offered instead if NIGHT cannot be quoted.</summary>
        async void TakeNow(string currency, int ada)
        {
            _hub?.AvatarRig?.HoldPose(null);
            try
            {
                var hash = await Chain.Web.ChainPfp.TakeAsync(_profile, currency);
                Debug.Log($"[Convergence] portrait taken: {hash}");
                _hub?.FlashBooth();
            }
            catch (Chain.Web.ChainException e)
            {
                if (currency == Chain.Web.ChainPfp.Night && Chain.Web.ChainPfp.NightUnavailable(e))
                    OfferAda(ada, c => TakeNow(c, ada));
                // A refused wallet dialog lands here too, and is not an error - the player
                // said no and nothing was spent. Logged rather than surfaced further; the
                // booth's own re-read is what the player actually sees on their next visit.
                Debug.LogWarning($"[Convergence] portrait not taken: {e.Message}");
            }
            _hub?.RefreshBooth();
        }

                async void SwitchCharacter(string profileId)
        {
            if (await BecomeAsync(profileId, force: false)) ShowHub();   // rebuilds the room, the standing character and the couch
        }

        /// <summary>
        /// Loads a character and makes it the one being played. <paramref name="force"/> reloads even
        /// the current one - after a wallet takes over the saves, the same id now reads from the wallet.
        /// </summary>
        async System.Threading.Tasks.Task<bool> BecomeAsync(string profileId, bool force)
        {
            if (_state != State.Hub) return false;
            if (string.IsNullOrEmpty(profileId) || (!force && profileId == _profile.ProfileId)) return false;

            try
            {
                var next = await _store.LoadAsync(profileId);
                if (_state != State.Hub) return false;   // a run started while the load was in flight

                _profile = next;
                RegisterMintedGear(_profile);
                DropUnheld(_profile);
                _profile.Gear.DropStale();
                await LookUpWaitingRunAsync();
                await ForfeitStaleStake();
                Mastery = new Progression.BoardState(_profile.Mastery);
            Mastery.AlchemyLevels = new Progression.AlchemyState(_profile).Level;
                bool seeded = EnsureKit(_profile);
                if (EnsureStarterGear(_profile) || seeded) await _store.UnlockAsync(_profile);
                await SettleEndedWaitingAsync();

                Debug.Log($"[Convergence] now playing {_profile.DisplayName} ({_profile.ProfileId})");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Convergence] could not switch to {profileId}: {e}");
                return false;
            }
        }

        /// <summary>
        /// Start a new character on an id the store hands out (IProfileStore.NewProfileId): the
        /// next free device slot locally, an id unique to the whole service on the service.
        ///
        /// Local slots are scanned rather than counted: deleting profile_local-dev-1 and then
        /// counting files would hand the next character an id that is already taken and silently
        /// overwrite somebody.
        /// </summary>
        async void NewCharacter()
        {
            if (_state != State.Hub) return;

            var taken = new HashSet<string> { _profile.ProfileId };
            foreach (var p in _roster) taken.Add(p.ProfileId);

            string id = _store.NewProfileId(taken);
            if (id == null) { Debug.LogWarning("[Convergence] no free character slot."); return; }

            try
            {
                var created = await _store.LoadAsync(id);   // absent id yields a fresh profile
                created.Name = $"Character {_roster.Count + 2}";
                EnsureKit(created);
                EnsureStarterGear(created);
                await _store.UnlockAsync(created);
                if (_state != State.Hub) return;

                Debug.Log($"[Convergence] created {created.DisplayName} ({id})");
                SwitchCharacter(id);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Convergence] could not create a character: {e}");
            }
        }

        // ---- the dev run-format toggle (Tuning.Testing.FormatToggle) ----

        // 1 = Classic. A new key (the old "dev.runFormat" meant 1 = Short), so a toggle left on
        // Classic from before the Short Descent became the default does not carry over.
        const string DevFormatPref = "dev.classicRun";
        Text _devFormatLabel;

        static bool DevFormatEnabled => Tuning.Testing.FormatToggle && (Application.isEditor || Debug.isDebugBuild);

        /// <summary>
        /// Flips the next run's format on F8 (remembered in PlayerPrefs, applied again at
        /// <see cref="Start"/>) and keeps the label on RunFormat.Current itself - never written
        /// every frame, because a resume sets the run's own format and then waits in the hub, and
        /// an eval may set it for a test. A domain reload mid-Play resets it to Classic; the label
        /// then says so. True when it took the frame's input.
        /// </summary>
        bool TickDevFormat()
        {
            if (!DevFormatEnabled || _canvas == null) return false;
            bool pressed = Controls.DevFormatTapped;
            if (pressed)
            {
                // Short -> Classic -> the showcase -> Short.
                RunFormat.Current = RunFormat.Showcase ? RunFormatId.ShortDescent
                                  : RunFormat.Short ? RunFormatId.Classic : RunFormatId.Showcase;
                PlayerPrefs.SetInt(DevFormatPref, RunFormat.Showcase ? 2 : RunFormat.Short ? 0 : 1);
                PlayerPrefs.Save();
            }

            if (_devFormatLabel == null)
            {
                var rt = UiKit.Rect(_canvas.transform, "DevFormat", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-420, -54), new Vector2(420, -14));
                _devFormatLabel = UiKit.Label(rt, "", 20, new Color(0.95f, 0.82f, 0.45f), TextAnchor.MiddleCenter);
                UiKit.Legible(_devFormatLabel);
            }
            _devFormatLabel.gameObject.SetActive(true);
            _devFormatLabel.text = RunFormat.Showcase
                ? $"NEXT RUN: SHOWCASE  ({RunFormat.EndFloor} floors, the Blue Rift out)   [ F8 ]"
                : RunFormat.Short
                ? "NEXT RUN: SHORT DESCENT  (50 floors, 60 min)   [ F8 ]"
                : "NEXT RUN: CLASSIC - INTERNAL  (100 floors)   [ F8 ]";
            return pressed;
        }

        void HideHub()
        {
            if (_hub == null) return;

            if (_devFormatLabel != null) _devFormatLabel.gameObject.SetActive(false);

            // Photograph the room BEFORE tearing it down - this is the only moment it exists and
            // is framed. What a Rift shows through its tear is this picture: the hub as the player
            // left it, which is the thing they are deciding whether to go back to.
            _hub.PoseForGlimpse();
            Rifts.HubGlimpse.Capture(_cam, _hub.GateFocus);

            _hub.Teardown();
            Destroy(_hub);
            _hub = null;

            // The arena and every other room stay strict top-down; only the hub tilts. Reset here
            // rather than leaving it to whatever comes next, because TrackCamera only ever writes
            // .position - a rotation left over from the hub would silently ride along into combat.
            if (_cam) _cam.transform.rotation = Quaternion.identity;

            // And the armoury's zoom, in case the hub was left from inside it - back to the
            // ARENA's, which is closer on a phone (ArenaViewSize).
            _armouryView = false;
            var zoom = _cam ? _cam.GetComponent<PixelPerfectZoom>() : null;
            if (zoom != null) zoom.TargetSize = ArenaViewSize;
        }

        /// <summary>
        /// Pitches the camera down by Tuning.Hub.CameraTiltDegrees, repositioned so it still looks
        /// at the room's own vertical centre. Orthographic, so the tilt costs no reframing beyond
        /// this: distance from the look-at point does not change apparent size the way it would
        /// under perspective, only the angle does.
        /// </summary>
        void SetHubCamera()
        {
            if (!_cam) return;
            float theta = Tuning.Hub.CameraTiltDegrees * Mathf.Deg2Rad;

            // Centre on what is DRAWN, not on the walkable floor. The room's picture runs from the
            // outside of the south wall up to the top of the gallery band, and the band is all
            // above FloorTop - so framing on the floor's own midpoint hangs the whole room high
            // and leaves a strip of dead space along the bottom of the screen.
            float top = Tuning.Hub.FloorTop + Tuning.Hub.GalleryHeight;
            float bottom = Tuning.Hub.FloorBottom - Tuning.Hub.WallThickness;
            float lookAtY = (top + bottom) * 0.5f;
            const float distance = 10f;

            // Back to the game's own zoom - the armoury is the one room that changes it.
            _armouryView = false;
            var zoom = _cam.GetComponent<PixelPerfectZoom>();
            if (zoom != null) zoom.TargetSize = HubViewSize;

            _cam.transform.rotation = Quaternion.Euler(Tuning.Hub.CameraTiltDegrees, 0f, 0f);
            _cam.transform.position = new Vector3(
                0f,
                lookAtY + Mathf.Sin(theta) * distance,
                -Mathf.Cos(theta) * distance);
        }

        void Update()
        {
            // Unconditional and first - Hitstop is what's driving Time.timeScale, so it has to
            // tick on unscaled time regardless of anything below being ready yet.
            Hitstop.Tick();
            CameraKick.Tick();
            // A run write that failed is tried again on its own clock - in any state, so the last
            // snapshot of a run being left still gets through.
            _keeperField?.Tick(Time.unscaledTime);

            // The disc pair comes off the back while a fight is on (the rig's DiscStance partial).
            if (_player != null) _player.Rig?.SetInCombat(FightOn());

            // This used to open with `if (kb == null) return;`. On a device with no keyboard -
            // which is every phone - that returned before the floor-clear check, the camera track
            // and every screen toggle, so the game came up, drew itself, and then did nothing at
            // all. It is the single worst line in the project for a touch build, and the symptom
            // (a run that never starts its first floor) points nowhere near input.
            //
            // Start() is async, so a frame can reach Update before these exist.
            // Every screen Update touches, checked here. Start() is async, so there are frames
            // where some of these exist and others do not - naming them individually is the only
            // version of this guard that stays correct when a new screen is added below the last
            // one listed, which is exactly how ShowcasePicker and ExchangeScreen started throwing
            // a NullReference once a frame on every launch.
            if (CharacterScreen == null || _profile == null || _canvas == null ||
                ConfirmDialog == null || TransmutationScreen == null ||
                ShowcasePicker == null || ExchangeScreen == null || TransmuteScreen == null || TxScreen == null ||
                MasteryScreen == null || FloorRewardScreen == null || ForgeScreen == null ||
                ManualScreen == null || GearDisplayScreen == null || RiftScreen == null ||
                StakeScreen == null ||
                PauseScreen == null || SettingsScreen == null || ControlsScreen == null ||
                HudSettingsScreen == null || InventoryScreen == null) return;

            // ONE owner for which buttons are on screen. The room could set this itself while
            // carrying a trophy, and did at first - but then two Updates were writing the same
            // field in an undefined order and the button set flickered between them every frame.
            // Ask the room what it is doing instead.
            bool screenOpen = MasteryScreen.IsOpen || ConfirmDialog.IsOpen || FloorRewardScreen.IsOpen
                      || TransmutationScreen.IsOpen || ShowcasePicker.IsOpen || UI.HubThemeScreen.IsOpen || (ExchangeScreen.IsOpen || ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen)
                      || TransmuteScreen.IsOpen
                      || TxScreen.IsOpen || CharacterScreen.IsOpen || ForgeScreen.IsOpen
                      || ManualScreen.IsOpen || GearDisplayScreen.IsOpen || RiftScreen.IsOpen || StakeScreen.IsOpen || UI.MetalChoiceScreen.IsOpen
                      || BoothScreen.IsOpen
                      || PauseScreen.IsOpen || SettingsScreen.IsOpen || ControlsScreen.IsOpen
                      || HudSettingsScreen.IsOpen
                      || InventoryScreen.IsOpen || UI.EndingScreen.IsOpen || UI.ShowcaseEndScreen.IsOpen || UI.RunEndScreen.IsOpen
                      || UI.FirstRunHints.IsOpen || UI.TitleScreen.IsOpen || UI.SupportCard.IsOpen;
            bool modal = screenOpen || (_hub != null && _hub.Blocking);

            // The sigil door stays open for the day once the player has run, and shuts on its own
            // at the daily reset (00:00 UTC) - even with the player standing in the room.
            // Likewise the week: its reset turns the sigils to stone until the selector wakes them.
            if (_state == State.Hub && _hub != null)
            {
                // A new character's kit (every format): its weapon and defensive wait at the forge,
                // which beckons until they are chosen.
                bool kitWaiting = KitWaiting();
                _hub.KitWaiting = kitWaiting;
                if (kitWaiting && !screenOpen && _hub.ForgeAt is Vector3 forge
                    && UI.FirstRunHints.Ready(-1, ignoreQuiet: true))
                    UI.FirstRunHints.Offer("showcase-forge", "FIRST, CHOOSE YOUR WEAPON AND DEFENSIVE AT THE FORGE",
                        UI.FirstRunHints.OnScreen(forge));
                // The first level (granted at a run's end): the grid, once back in the room.
                else if (!kitWaiting && !screenOpen && !UI.FirstRunHints.Seen("mastery") && _hub.TableAt is Vector3 table
                         && _profile != null && _profile.Mastery.Elements.Exists(m => m.Level > m.Spent)
                         && UI.FirstRunHints.Ready(-1, ignoreQuiet: true))
                    UI.FirstRunHints.Offer("mastery", "YOU GAINED A LEVEL  -  SPEND IT AT THE GRID",
                        UI.FirstRunHints.OnScreen(table));
                _hub.HoldDoorOpen(_account != null && _account.RanToday);
                _hub.SetSigilsStone(_account != null && _account.SigilsAsleep());
            }

            // A carry blocks the room like a modal, but it has its OWN button set - checked
            // first, or the Blocking half of `modal` swallowed it and PLACE never showed.
            bool placing = _state == State.Hub && !screenOpen && _hub != null && _hub.Placing;

            // A screen that must be ANSWERED gets no back button. Everything else does, and it
            // means exactly what Escape means there.
            bool dismissible = !(FloorRewardScreen.IsOpen && !FloorRewardScreen.CanDismiss)
                            && !(ExchangeScreen.IsOpen && !ExchangeScreen.CanDismiss)
                            && !(TransmuteScreen.IsOpen && !TransmuteScreen.CanDismiss);

            Controls.Screen =
                  placing ? Controls.Context.Placing
                : modal ? (dismissible ? Controls.Context.Modal : Controls.Context.Hidden)
                : _state == State.Playing ? Controls.Context.Arena
                : _state == State.Hub ? Controls.Context.Hub
                : Controls.Context.Hidden;

            // The mastery grid is a MAIN MENU screen. Spending mastery mid-run would let a player
            // pause a losing fight and buy their way out of it, and the board is meant to be read
            // between runs when planning what to play next - not during one.
            // [E] closes it as well as opening it, because the table is now the main way in and
            // a prop you walk up to and press E on should let go of E. [M] still works.
            if (_state == State.Hub && !(_hub != null && _hub.Blocking) &&
                // Not over another screen: LB is the mastery board's by default and a menu's page key
                // (Controls.PagePrevTapped), and it opened the board on top of the screen being paged.
                ((Controls.MasteryTapped && (!screenOpen || MasteryScreen.IsOpen)) ||
                 (MasteryScreen.IsOpen && (Controls.CancelTapped || Controls.InteractTapped))))
            {
                MasteryScreen.Toggle(_canvas.transform);
                return;
            }

            // Settings, from the hub only. BOTH directions go through GameBootstrap rather than
            // letting SettingsScreen close itself on Cancel: Escape drives both
            // Controls.SettingsTapped (open) and Controls.CancelTapped (close - shared by every
            // other screen), and script execution order between two independently-built
            // MonoBehaviours is undefined. That used to produce two symptoms from one cause -
            // opening Settings raced whatever screen was already open for the very keypress that
            // was meant to close IT (this ran first and returned, so e.g. CharacterScreen never
            // saw its own Escape), and closing Settings could immediately reopen it on the same
            // frame when SettingsScreen.Update happened to run before this block did, since by
            // then IsOpen already read false while SettingsTapped was still true. Gating the open
            // on `!modal` (so it never fires while anything else, Settings and Controls included,
            // is already up) and owning the close here removes both races.
            if (_state == State.Hub && !(_hub != null && _hub.Blocking))
            {
                if (SettingsScreen.IsOpen)
                {
                    if (Controls.CancelTapped) { SettingsScreen.Dismiss(); return; }
                }
                else if (!modal && Controls.SettingsTapped)
                {
                    OpenSettings();
                    return;
                }
            }
            // Mid-run, Settings is reached from the pause menu, and Escape hands back to it.
            else if (_state == State.Playing && SettingsScreen.IsOpen && Controls.CancelTapped)
            {
                SettingsScreen.Dismiss();
                return;
            }

            // Everything below drives the game itself, and a modal is by definition covering it.
            // Without this, a click meant for the mastery grid fell through to the element cards
            // underneath and started a run, and Esc aimed at a confirm prompt re-opened it.
            // The first deal of a character's first exchange gets the DEAL OVERVIEW, over the deals.
            if (_state == State.Playing && ExchangeScreen.IsOpen && !UI.FirstRunHints.Seen("deals")
                && UI.FirstRunHints.Ready(_floor, ignoreQuiet: true))
                OfferDealOverview();
            // The stake's first hint, over the door - the second run, the first time it is asked.
            if (_state == State.Hub && StakeScreen != null && StakeScreen.IsOpen && !UI.FirstRunHints.Seen("stake")
                && UI.FirstRunHints.Ready(-1, ignoreQuiet: true))
                UI.FirstRunHints.Offer("stake",
                    "RISK A WORN PIECE: CLEAR ITS FLOOR AND ESCAPE TO WIN A MATCHING ONE\n" +
                    (_profile != null && _profile.RiftBoxes > 0 ? "DIE AND IT IS LOST  -  A RIFT BOX INSURES IT" : "DIE AND IT IS LOST"),
                    StakeScreen.HintAnchor);

            if (UI.FirstRunHints.Blocking) return;
            if (MasteryScreen.IsOpen || ConfirmDialog.IsOpen || FloorRewardScreen.IsOpen ||
                TransmutationScreen.IsOpen || ShowcasePicker.IsOpen || UI.HubThemeScreen.IsOpen || (ExchangeScreen.IsOpen || ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen) ||
                TransmuteScreen.IsOpen ||
                TxScreen.IsOpen || ForgeScreen.IsOpen || ManualScreen.IsOpen ||
                GearDisplayScreen.IsOpen || RiftScreen.IsOpen || StakeScreen.IsOpen || UI.MetalChoiceScreen.IsOpen || BoothScreen.IsOpen ||
                PauseScreen.IsOpen || SettingsScreen.IsOpen || ControlsScreen.IsOpen ||
                HudSettingsScreen.IsOpen || InventoryScreen.IsOpen) return;

            // Loadout screen. From the HUB it opens on its own key. MID-RUN it opens on its own key
            // too (C, the GEAR pill - the Playing branch below) and from the pause menu's CHARACTER
            // ring; the key closes it, and closing hands back to whichever opened it (onClosed).
            if (_state == State.Hub)
            {
                bool toggle = Controls.LoadoutTapped
                           || (CharacterScreen.IsOpen && Controls.CancelTapped);
                if (toggle) { CharacterScreen.Toggle(_canvas.transform, ScreenElement()); return; }
            }
            else if (_state == State.Playing && CharacterScreen.IsOpen
                     && (Controls.LoadoutTapped || (!CharacterScreen.ReorderPanelUp
                                                    && Controls.CancelTapped)))
            {
                CharacterScreen.Close();
                return;
            }
            if (CharacterScreen.IsOpen) return;

            // Backstop: time stopped with nothing holding the pause is always a bug. Asking
            // GamePause rather than listing every screen means a new screen cannot be forgotten
            // here and silently strand the player in a frozen game. Hitstop is excluded - it
            // deliberately drives Time.timeScale without registering as a GamePause holder, and
            // Tick() (already run above) is what hands it back; this backstop firing mid-freeze
            // would resume time a frame after Hitstop just stopped it.
            if (Time.timeScale == 0f && !GamePause.IsPaused && !Hitstop.IsActive)
            {
                Debug.LogWarning("[Convergence] time was stopped with no screen holding it - resuming.");
                Time.timeScale = GamePause.BaseScale;
            }

            if (_state == State.Hub)
            {
                // The room drives itself; it owns the keyboard while its enlarged frame view is up.
                if (_hub != null && _hub.Blocking) return;

                if (TickDevFormat()) return;

                // The inventory key, as in a run - the crate's second button opens it too.
                if (Controls.InventoryTapped) { OpenHubInventory(); return; }

                // Number keys still work. Kept deliberately - walking to a door is the experience,
                // but a shortcut past it costs nothing and is what makes the menu testable from
                // the CLI without driving a character around.
                for (int i = 0; i < 4; i++)
                {
                    if (!Controls.DigitTapped(i)) continue;
                    // A run waiting is offered back first - the shortcut never starts over it.
                    if (_waiting != null) AskWaitingRun();
                    else StartRun(_order[i]);
                    return;
                }
            }
            else if (_state == State.Playing)
            {
                // Esc / Start open the paused radial menu (not the pad's B, which guards in a fight -
                // Controls.MenuTapped). The loadout sheet, the carried-loot screen and abandoning
                // the run are its points - abandoning is one option among them rather than a bare
                // keystroke. Returning here matters for the same reason it always did: the
                // floor-clear check below must not run on the frame a menu goes up.
                if (Controls.MenuTapped) { OpenPauseMenu(); return; }

                // C and the GEAR pill open the run's sheet straight away (the user's call,
                // 2026-11-18), and closing it goes back to the fight. Start sets this edge too, but
                // MenuTapped above has already taken it.
                if (Controls.LoadoutTapped)
                {
                    CharacterScreen.Open(_canvas.transform, ScreenElement());
                    return;
                }

                // Select (I) goes straight to the carried loot, and closing it returns to play
                // rather than to the pause menu it was never opened from.
                if (Controls.InventoryTapped && !InventoryScreen.IsOpen)
                {
                    OpenRunInventory(null);
                    return;
                }

                _alive.RemoveAll(e => e == null);
                _hud?.SetFloorInfo(_floor, _alive.Count, _player ? _player.Kills : 0, GroundGearCount());
                TickRunBeat();
                TickHints();

                // Practice-dummy mode holds the floor open forever: its target is never in
                // _alive, so without this the floor would read as cleared on the first frame and
                // the reward screen would land on top of the thing being studied.
                //
                // Floor 0 -> 1 still has to run, because this same branch is what starts the
                // FIRST floor - blocking it outright meant the dummy was never spawned at all.
                bool dummyHoldsFloor = Tuning.Testing.PracticeDummy && _floor > 0;

                // Telemetry only - never resolves anything. See StuckWatch for why a detector
                // exists alongside player reports rather than instead of them.
                // An open exit door is a floor waiting on the player's walk to it, not a stall.
                bool settled = !dummyHoldsFloor && !_spawning && _puzzle == null && _boss == null && !FloorRewardScreen.IsOpen
                               && !MasteryScreen.IsOpen && !ConfirmDialog.IsOpen && !(ExchangeScreen.IsOpen || ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen)
                               && _activeDoor == null;
                if (_stuckWatch != null)
                {
                    float fingerprint = _player != null && _player.Health != null ? _player.Health.Current : 0f;
                    foreach (var e in _alive)
                    {
                        if (e == null) continue;
                        var eh = e.GetComponent<Combat.Health>();
                        if (eh != null) fingerprint += eh.Current;
                    }
                    _stuckWatch.Tick(_alive.Count, settled, fingerprint);
                }

                if (_boss != null && _boss.Health != null && _boss.ShowsBar)
                {
                    _hud?.SetBoss(_boss.Health.Current / Mathf.Max(1f, _boss.Health.Max), _boss.DisplayName,
                                  _boss.PhaseLabel, _boss.Enraged, _boss.ReadsShut);
                    int parts = _boss.Parts;
                    _hud?.SetBossParts(parts);
                    for (int pi = 0; pi < parts; pi++) _hud?.SetBossPart(pi, _boss.PartName(pi), _boss.PartFillAt(pi));
                }
                else { _hud?.SetBoss(-1f, null, null, false, false); _hud?.SetBossParts(0); }

                // A BOSS HOLDS ITS FLOOR ON ITS OWN. It is not in _alive (see the field), so
                // without this the floor would read as cleared the instant the last minion died
                // and the reward screen would open over a fight still in progress.
                //
                // A Rift stands BESIDE the exit door rather than holding the floor: the door is
                // pushing on, the Rift is getting out. It is checked on its own, not in the chain
                // below - a Collapsing Rift exists DURING the fight, and inside that chain it
                // stopped the floor from ever clearing.
                // ASKED FOR, never walked into: a player who wants to keep going should be able to
                // cross the floor past an open tear without a screen stopping them.
                // Both offer the touch USE button while in reach (Controls.ArenaUse).
                if (_rift != null && _rift.Usable && _rift.PlayerInside && !RiftScreen.IsOpen)
                    Controls.OfferUse("THE RIFT");
                else if (_rift != null && _rift.Sealed && !_redSummoned && _plan.Rift == Rifts.RiftKind.Red
                         && _rift.PlayerNear) Controls.OfferUse("THE SEAL");
                if (_rift != null && _rift.Usable && _rift.PlayerInside && !RiftScreen.IsOpen
                    && Controls.InteractTapped) OpenRift();
                // A dormant Red Rift breaks open only on the player's word: [ E ] at the tear, then
                // a confirmation. Walking past it never starts anything.
                else if (_rift != null && _rift.Sealed && !_redSummoned && _plan.Rift == Rifts.RiftKind.Red
                         && _rift.PlayerNear && Controls.InteractTapped) AskBreakRedSeal();
                TryOpenRedRift();
                if (_rift != null && _rift.Unstable) _hud?.SetRiftTimer(_rift.Remaining);
                if (_puzzle != null) TickPuzzle();
                if (_spire != null) TickSpire();
                if (_circle != null) TickCircle();

                // _activeDoor == null is load-bearing: once the reward is taken, OpenFloorDoor
                // spawns a door and the walk-to-it callback is the ONLY thing allowed to advance
                // the floor from here on. Without this guard, _rewardTaken stays true and the
                // floor is neither a dummy nor a Rift floor, so this branch fell all the way
                // through to StartCoroutine(NextFloor()) on every single frame the player spent
                // walking toward the door it had just opened - firing once immediately (_spawning
                // blocks the rest of that frame, but not the next one after the extra floor's own
                // wave finished spawning) and then AGAIN, unconditionally, the moment the door was
                // actually reached. Two floors' worth of hazards and enemies for one door: the
                // room visibly re-rolls once when the stray call lands and again when the door's
                // own legitimate call does.
                // A puzzle floor never clears this way - it has no wave. Solving it calls
                // OfferFloorReward itself; giving up builds the adjacent room's fight, which does.
                // Nothing is built past the Short Descent's final floor: its clear opens the ending
                // (ShowEnding), with no door - and a cleared floor without one reads, to this check, as
                // a floor whose next should be built.
                // The Albedo picker too: a circle lit by the floor's LAST blow opens it in this same
                // frame (TickCircle, above), and the clear used to fade the circle out from under it.
                bool runComplete = Core.RunFormat.Short && _floor >= Rifts.RunLoot.FinalFloor && _rewardTaken;
                if (!dummyHoldsFloor && !runComplete && !_doorsDue && _boss == null && _activeDoor == null && _puzzle == null &&
                    !_transitioning && !_spawning && _alive.Count == 0 && _spawnQueue.Count == 0 &&
                    !FloorRewardScreen.IsOpen && !MasteryScreen.IsOpen && !TransmuteScreen.IsOpen &&
                    !ConfirmDialog.IsOpen && !(ExchangeScreen.IsOpen || ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen))
                {
                    // A platform floor's round is cleared with another to come: its ground opens.
                    if (TryNextRound()) { }
                    else if (_floor > 0 && !_rewardTaken) OfferFloorReward();
                    else StartCoroutine(NextFloor());
                }

            }
            // State.RunOver: UI/RunEndScreen takes its own input once it is up - EndRun awaits two
            // writes before building it, and nothing here may read a press in that gap.
        }

        /// <summary>
        /// The camera follows in LateUpdate, after everything that can move the player has moved
        /// it.
        ///
        /// It ran at the tail of the Playing branch in Update, which is one ordering bet stacked
        /// on another: that no other component's Update moves the player (nothing guarantees
        /// that - execution order between MonoBehaviours is unspecified unless declared), and
        /// that the branch is actually reached. It is not, on any frame taking one of the early
        /// returns above - opening the pause menu returns before it, so the camera simply held
        /// still for that frame. LateUpdate is the one place where the frame's movement is
        /// finished and nothing is left to race.
        ///
        /// CameraKick.Tick() still runs first: it is unconditional at the top of Update, so the
        /// offset this reads is the one already advanced this frame, exactly as when the call sat
        /// at the bottom of the same method. Only the WAIT changed, not the order.
        ///
        /// While paused the follow is a no-op rather than a special case - GamePause zeroes
        /// timeScale, deltaTime with it, and `1 - exp(0)` is 0, so the anchor stays where it is
        /// without this needing to know that a screen is open.
        /// </summary>
        void LateUpdate()
        {
            if (_state == State.Playing && _player && _cam) TrackCamera();
            else if (_state == State.Hub && _cam && _hub != null) UpdateHubCamera();
        }

        /// <summary>True while the camera is framing the armoury rather than the hub.</summary>
        bool _armouryView;

        /// <summary>
        /// The hub's camera is fixed; the armoury's follows the player along its wall, zoomed in
        /// to menu density and untilted - see Tuning.Armoury for why each. The room says where the
        /// player is; moving the camera stays here, with every other camera decision.
        /// </summary>
        void UpdateHubCamera()
        {
            bool want = _hub.InArmoury;
            if (want != _armouryView)
            {
                if (want)
                {
                    _armouryView = true;
                    _cam.transform.rotation = Quaternion.identity;
                    TrackArmouryCamera(snap: true);
                    return;
                }
                SetHubCamera();
            }
            if (_armouryView) TrackArmouryCamera(snap: false);
            else
            {
                // Every frame, like the armoury's, so a window resized or made fullscreen in the
                // hub reframes at once. PixelPerfectZoom only recomputes when this changes.
                var zoom = _cam.GetComponent<PixelPerfectZoom>();
                if (zoom != null) zoom.TargetSize = HubViewSize;
            }
        }

        /// <summary>The game's zoom, opened just enough that the whole room fits across a window
        /// narrower than 16:9 - a laptop's 16:10 fullscreen cut both walls off. Height-led like
        /// every other view, so a wide window is unchanged.</summary>
        float HubViewSize => Mathf.Max(CameraSize, Tuning.Hub.ViewHalfWidth / Mathf.Max(0.5f, _cam.aspect));

        void TrackArmouryCamera(bool snap)
        {
            // Every frame rather than once on entry, so a window resized while inside re-snaps.
            // PixelPerfectZoom only recomputes when this actually changes.
            var zoom = _cam.GetComponent<PixelPerfectZoom>();
            if (zoom != null) zoom.TargetSize = Tuning.Armoury.ViewHalfHeight(Screen.height);
            else _cam.orthographicSize = Tuning.Armoury.ViewHalfHeight(Screen.height);

            // Clamped to what is drawn, centred on any axis the room is smaller than the view.
            float hh = zoom != null ? zoom.TargetSize : _cam.orthographicSize;
            float hw = hh * _cam.aspect;
            var b = _hub.ArmouryBounds;
            var p = _hub.AvatarPosition;
            float x = b.width <= hw * 2f ? b.center.x : Mathf.Clamp(p.x, b.xMin + hw, b.xMax - hw);
            float y = b.height <= hh * 2f ? b.center.y : Mathf.Clamp(p.y, b.yMin + hh, b.yMax - hh);

            var target = new Vector3(x, y, -10f);
            _cam.transform.position = snap
                ? target
                : Vector3.Lerp(_cam.transform.position, target,
                               1f - Mathf.Exp(-Tuning.Camera.Follow * Time.unscaledDeltaTime));
        }

        /// <summary>
        /// Keep the player CENTRED, stopping at the arena walls.
        ///
        /// This used to track at half the player's displacement, which is a "lead the subject"
        /// framing borrowed from side-scrollers. In a twin-stick arena it means the character
        /// drifts toward the screen edge exactly when the fight gets dangerous - at the far wall
        /// they sat a full half-view off centre, with most of the screen showing the empty middle
        /// of the arena behind them and the thing they were walking into off-screen.
        /// </summary>
        void TrackCamera()
        {
            TrackCloseView();
            TrackHold();
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            // Clamped to the FLOOR, not the walls. Clamping to the walls meant the camera stopped
            // panning long before the player did - at the east wall they sat at 93% across the
            // screen with the empty middle of the arena filling the view behind them, and whatever
            // they were walking into off-screen entirely.
            float maxX = Mathf.Max(0f, HalfWidth + FloorMargin - halfW);
            float maxY = Mathf.Max(0f, HalfHeight + FloorMargin - halfH);

            var want = new Vector3(
                Mathf.Clamp(_player.transform.position.x, -maxX, maxX),
                Mathf.Clamp(_player.transform.position.y, -maxY, maxY),
                -10f);
            // A boss's cadence holds the room's centre (TrackHold eases the zoom with it).
            if (_held > 0f) want = Vector3.Lerp(want, new Vector3(0f, 0f, -10f), Mathf.SmoothStep(0f, 1f, _held));

            // The follow runs on the camera's UNKICKED position, recovered by subtracting exactly
            // what was added last frame. Lerping the kicked position toward the target instead
            // would feed the kick back into the follow, which both eats the shove (the follow
            // chases it away) and leaves a residue behind once it decays - the camera would end
            // every fight framed slightly off centre.
            //
            // Remembered rather than recomputed because CameraKick.Offset has already moved on by
            // the time this runs; the value that has to come back off is the one that went on.
            // A domain reload zeroes it and the camera is out by one kick for a single frame.
            var anchor = _cam.transform.position - _camKick;

            // Framerate-independent, and tight: a soft follow reads as the camera lagging behind
            // the player rather than carrying them.
            // Except while the close view pulls back out: the clamp widens faster than the follow
            // catches up, and the view swung out over the void past the walls.
            anchor = _viewEase >= 0f ? want : Vector3.Lerp(
                anchor, want, 1f - Mathf.Exp(-CameraFollow * Time.deltaTime));

            _camKick = CameraKick.Offset;
            _cam.transform.position = anchor + _camKick;
        }

        /// <summary>
        /// The camera offset written last frame - see TrackCamera. Not the kick's current value:
        /// this is what has to be subtracted back off to recover where the follow actually was.
        /// </summary>
        Vector3 _camKick;

        // ------------------------------------------------------------------ run lifecycle

        /// <summary>
        /// The sigil door. THE RUN START (settled with the user 2026-12-18, mock
        /// https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C): the metal first (MetalChoiceScreen, with Alchemy on),
        /// then the stake when there is one to ask (StakeScreen, its tablets inlaid with that metal) - a character
        /// wearing no stakeable piece walks straight through. ESC on the metals stays in the hub; ESC on the stake
        /// goes back to the metals. The number-key shortcut skips the stake and runs unstaked.
        ///
        /// A RUN LEFT WAITING comes first: the gate offers it back (resume, end it, or not now)
        /// and never starts a new run over it.
        /// </summary>
        void EnterGate(ElementType element)
        {
            if (_state != State.Hub || StakeScreen == null || StakeScreen.IsOpen || UI.MetalChoiceScreen.IsOpen) return;
            if (_waiting != null) { AskWaitingRun(); return; }
            // A kit not yet chosen at the forge is chosen first - nobody goes down unarmed, and the stake asks
            // about what is worn.
            if (KitWaiting()) { EnsureKit(_profile); AskKit(() => EnterGate(element)); return; }
            if (Tuning.Alchemy.On && _startMetal == null) { AskStartMetal(element, true, () => AskStake(element)); return; }
            AskStake(element);
        }

        /// <summary>The stake, after the metal: asked only of a character wearing something stakeable, never on its first run.</summary>
        void AskStake(ElementType element)
        {
            var candidates = GearStake.Candidates(_profile);
            // NOT ON A CHARACTER'S FIRST RUN (the user's call, 2026-11-02): a wager on gear the
            // player has never fought in is a question asked too early.
            if (candidates.Count == 0 || _profile.TotalRuns == 0) { StartRun(element); return; }
            StakeScreen.Open(_canvas.transform, candidates, _profile.RiftBoxes, _hub,
                _startMetal ?? Metals.Start, element,
                onChoose: (chosen, insured) => StartRun(element, chosen, insured),
                onCancel: Tuning.Alchemy.On
                    ? () => { _startMetal = null; AskStartMetal(element, false, () => AskStake(element)); }
                    : null);
        }

        void StartRun(ElementType element) => StartRun(element, null, false);

        async void StartRun(ElementType element, MintedGearRecord stake, bool insured)
        {
            // async void swallows exceptions into the sync context, where Unity reports them with
            // useless line numbers from the state machine. Catch here so failures are legible.
            try
            {
                // New runs PAUSED on the service (web/service/src/switches.ts): asked fresh, so a
                // run is never started only for its first save to be refused.
                await Chain.Service.ServiceStatus.RefreshAsync(force: true);
                // The showcase instance names its format (/status): every run there is a showcase run.
                if (Chain.Service.ServiceStatus.Format == "showcase") RunFormat.Current = RunFormatId.Showcase;
                if (Chain.Service.ServiceStatus.Runs != null)
                {
                    ConfirmDialog?.ShowNotice(_canvas.transform, "RUNS PAUSED", Chain.Service.ServiceStatus.Runs, "OK");
                    return;
                }
                // A kit not yet chosen at the forge is chosen here, before the run - nobody goes
                // down unarmed.
                if (KitWaiting())
                {
                    EnsureKit(_profile);
                    AskKit(() => StartRun(element, stake, insured));
                    return;
                }
                // ALCHEMY: the run's first metal is chosen from the kept offer of two before it starts.
                if (Tuning.Alchemy.On && _startMetal == null)
                {
                    AskStartMetal(element, true, () => StartRun(element, stake, insured));
                    return;
                }
                await StartRunAsync(element, stake, insured);
            }
            catch (Exception e) { Debug.LogError($"[Convergence] StartRun failed: {e}"); }
        }

        // ---- the showcase's kit (SHOWCASE.md, the user's call 2026-10-31) ----

        /// <summary>
        /// THE KIT (the user's call, 2026-11-01; SHOWCASE.md - every format since 2026-11-12, the showcase's numbers in
        /// Tuning.Showcase): a new character is given the whole kit AT CREATION - Bronze head, legs, boots and gloves, worn; a Bronze weapon of each
        /// class, a Bronze chest for each defensive, and a relic for each class (its mobility art),
        /// held in the inventory. The player is sent to the FORGE to choose a weapon and a defensive:
        /// those are equipped, with the relic of the weapon's class, and the rest stay in the
        /// inventory. A character given the earlier kit (a weapon chosen at its first run) has its
        /// KIT- pieces already and is left alone. Statted, never minted - the showcase writes
        /// nothing to the chain. True when it gave the kit (the caller saves).
        /// </summary>
        bool EnsureKit(CharacterProfile profile)
        {
            if (profile == null) return false;
            if (HasKit(profile)) return TopUpKit(profile);
            // Every format gives it to a NEW character (the user's call, 2026-11-12); the Short Descent never to one
            // that has played, which has its own gear - the showcase to anyone without it, as it always has.
            // The perf-test build (PerfTest) gives it to any character without it, so a test character made before
            // the kit reached every format is dressed too.
            if (!RunFormat.Showcase && !Unplayed(profile) && !PerfTest.Build) return false;

            void Give(Art.Gear.GearSlot slot, Art.Gear.WeaponClass cls, Art.Gear.DefensiveAbility? ability, bool wear)
                => GiveKitPiece(profile, slot, cls, ability, wear);

            foreach (var slot in Tuning.Showcase.KitArmour)
                if (slot != Art.Gear.GearSlot.Torso)
                    Give(slot, Art.Gear.WeaponClass.Greatsword, null, wear: string.IsNullOrEmpty(profile.Gear.Get(slot)));
            // a character with a weapon already is never asked at the forge: it wears the first chest (Dash)
            bool wearChest = !string.IsNullOrEmpty(profile.Gear.Get(Art.Gear.GearSlot.Weapon))
                             && string.IsNullOrEmpty(profile.Gear.Get(Art.Gear.GearSlot.Torso));
            foreach (Art.Gear.DefensiveAbility a in Enum.GetValues(typeof(Art.Gear.DefensiveAbility)))
            {
                Give(Art.Gear.GearSlot.Torso, Art.Gear.WeaponClass.Greatsword, a, wear: wearChest);
                wearChest = false;
            }
            foreach (var cls in ShowcaseClasses)
            {
                Give(Art.Gear.GearSlot.Weapon, cls, null, wear: false);
                string relicId = $"KIT-Relic-{Guid.NewGuid():N}";
                var relic = new MintedGearRecord
                {
                    InstanceId = relicId,
                    Slot = Art.Gear.GearSlot.Relic,
                    Tier = Tuning.Showcase.KitTier,
                    Finisher = Tuning.Showcase.KitRelicArt(cls),
                    Class = cls,
                    StatsVersion = Art.Gear.GearRoller.TablesVersion,
                };
                relic.WearStandardRelic(Art.Gear.DemoGear.StandardRelicFor(Art.Gear.DemoGear.StableHash(relicId)));
                profile.MintedGear.Add(relic);
                Art.Gear.GearCatalog.Register(relic.ToGearItem());
            }
            profile.Gear.DropStale();
            Debug.Log($"[Kit] given at creation to {profile.DisplayName}: armor worn, weapons, chests and relics held");
            return true;
        }

        /// <summary>
        /// A character given the kit before a slot joined it (the user's call, 2026-11-02: shoulders,
        /// back, belt and a scarf) is given the missing pieces - worn where the slot is empty, held
        /// otherwise. True when it gave any (the caller saves).
        /// </summary>
        static bool TopUpKit(CharacterProfile profile)
        {
            bool gave = false;
            foreach (var slot in Tuning.Showcase.KitArmour)
            {
                if (slot == Art.Gear.GearSlot.Torso) continue;   // the chests are one per defensive, given at creation
                if (profile.MintedGear.Exists(r => r.InstanceId.StartsWith($"KIT-{slot}-"))) continue;
                GiveKitPiece(profile, slot, Art.Gear.WeaponClass.Greatsword, null,
                             wear: string.IsNullOrEmpty(profile.Gear.Get(slot)));
                gave = true;
            }
            // A kit relic carries its class's kit art as it is now: one given before the greatsword's became
            // Impale (2026-11-08) still held the Grappling Hook.
            foreach (var relic in profile.MintedGear)
            {
                if (!relic.InstanceId.StartsWith("KIT-Relic-")) continue;
                string art = Tuning.Showcase.KitRelicArt(relic.Class);
                if (relic.Finisher == art) continue;
                Debug.Log($"[Kit] {profile.DisplayName}'s {relic.Class} relic: {relic.Finisher} -> {art}");
                relic.Finisher = art;
                Art.Gear.GearCatalog.Register(relic.ToGearItem());
                gave = true;
            }
            if (gave)
            {
                profile.Gear.DropStale();
                Debug.Log($"[Kit] topped up for {profile.DisplayName}: the slots added since it was given");
            }
            return gave;
        }

        /// <summary>One Bronze kit piece, rolled, registered and held (worn when <paramref name="wear"/>).</summary>
        static MintedGearRecord GiveKitPiece(CharacterProfile profile, Art.Gear.GearSlot slot, Art.Gear.WeaponClass cls,
                                             Art.Gear.DefensiveAbility? ability, bool wear)
        {
            string instanceId = $"KIT-{slot}-{Guid.NewGuid():N}";
            var (_, grants, primary, subs, rolled, finisher) =
                Art.Gear.GearRoller.RollItem(slot, Tuning.Showcase.KitTier, instanceId.GetHashCode(), cls);
            var record = new MintedGearRecord
            {
                InstanceId = instanceId,
                DisplayName = MintedGearRecord.NameFor(Tuning.Showcase.KitTier, slot, cls),
                Slot = slot,
                Tier = Tuning.Showcase.KitTier,
                Grants = grants,
                PrimaryStat = primary,
                SubStats = subs,
                DefensiveAbility = ability ?? rolled,
                Finisher = finisher,
                Class = cls,
                StatsVersion = Art.Gear.GearRoller.TablesVersion,
            };
            profile.MintedGear.Add(record);
            Art.Gear.GearCatalog.Register(record.ToGearItem());
            if (wear) profile.Gear.Set(slot, instanceId);
            return record;
        }

        /// <summary>
        /// DEV: dress the current character in a fresh showcase kit - Bronze in every kit armour slot,
        /// a Bronze chest keeping its defensive, a Bronze weapon of its class and a kit relic; the
        /// accessory and trinket emptied, the phial back to Bronze. For playing the floor-10 target
        /// (BALANCE.md "The next pass") on a geared character. Hub only; back the saves up first.
        /// <c>FindAnyObjectByType&lt;GameBootstrap&gt;().DevWearBronzeKit();</c>
        /// </summary>
        public string DevWearBronzeKit()
        {
            if (_state != State.Hub || _profile == null) return "not in the hub";
            var heldWeapon = Art.Gear.GearCatalog.Get(_profile.Gear.Get(Art.Gear.GearSlot.Weapon));
            var heldChest = Art.Gear.GearCatalog.Get(_profile.Gear.Get(Art.Gear.GearSlot.Torso));
            var cls = heldWeapon != null ? heldWeapon.Class : Art.Gear.WeaponClass.Greatsword;
            var ability = heldChest != null ? heldChest.DefensiveAbility : Art.Gear.DefensiveAbility.Dash;

            foreach (var slot in Tuning.Showcase.KitArmour)
                GiveKitPiece(_profile, slot, cls, slot == Art.Gear.GearSlot.Torso ? ability : null, wear: true);
            GiveKitPiece(_profile, Art.Gear.GearSlot.Weapon, cls, null, wear: true);
            string relicId = $"KIT-Relic-{Guid.NewGuid():N}";
            var relic = new MintedGearRecord
            {
                InstanceId = relicId,
                Slot = Art.Gear.GearSlot.Relic,
                Tier = Tuning.Showcase.KitTier,
                Finisher = Tuning.Showcase.KitRelicArt(cls),
                Class = cls,
                StatsVersion = Art.Gear.GearRoller.TablesVersion,
            };
            relic.WearStandardRelic(Art.Gear.DemoGear.StandardRelicFor(Art.Gear.DemoGear.StableHash(relicId)));
            _profile.MintedGear.Add(relic);
            Art.Gear.GearCatalog.Register(relic.ToGearItem());
            _profile.Gear.Set(Art.Gear.GearSlot.Relic, relicId);
            _profile.Gear.Clear(Art.Gear.GearSlot.Ring);
            _profile.Gear.Clear(Art.Gear.GearSlot.Trinket);
            _profile.PhialTier = 0;
            _profile.Gear.DropStale();
            RepaintLive();
            _ = _store.UnlockAsync(_profile);
            return $"Bronze kit worn: {cls}, {ability}";
        }

        static readonly Art.Gear.WeaponClass[] ShowcaseClasses =
            { Art.Gear.WeaponClass.Greatsword, Art.Gear.WeaponClass.Disc, Art.Gear.WeaponClass.Bow };

        /// <summary>The showcase character has a weapon in hand - chosen at the forge (or, for a
        /// character from before, at its first run).</summary>
        bool KitChosen()
            => _profile != null && !string.IsNullOrEmpty(_profile.Gear.Get(Art.Gear.GearSlot.Weapon));

        /// <summary>A weapon and defensive wait at the forge: the showcase's character without a weapon, or one given the
        /// kit in any format that has not chosen yet. The forge beckons, the hint points at it, and a run asks first.</summary>
        bool KitWaiting() => _profile != null && (RunFormat.Showcase || HasKit(_profile)) && !KitChosen();

        static bool HasKit(CharacterProfile profile) => profile.MintedGear.Exists(r => r.InstanceId.StartsWith("KIT-"));

        /// <summary>A character that has never played: nothing worn but the default relic, no gear, no runs, no levels.</summary>
        static bool Unplayed(CharacterProfile profile)
            => profile.Gear.WornCount() == 0 && profile.MintedGear.Count == 0 && profile.RecentRuns.Count == 0
               && profile.Level <= 1 && profile.Xp == 0;

        /// <summary>The forge's choice - its STARTING KIT tab: a weapon, then a defensive - then <paramref name="then"/>.</summary>
        void AskKit(Action then) => OpenForge(then);

        /// <summary>Equip the kit's weapon of <paramref name="cls"/>, its chest with
        /// <paramref name="ability"/> and the relic of the class; everything else stays held.</summary>
        void ChooseShowcaseKit(Art.Gear.WeaponClass cls, Art.Gear.DefensiveAbility ability)
        {
            var kit = _profile.MintedGear;
            var weapon = kit.Find(r => r.InstanceId.StartsWith("KIT-") && r.Slot == Art.Gear.GearSlot.Weapon && r.Class == cls);
            var chest = kit.Find(r => r.InstanceId.StartsWith("KIT-") && r.Slot == Art.Gear.GearSlot.Torso && r.DefensiveAbility == ability);
            var relic = kit.Find(r => r.InstanceId.StartsWith("KIT-") && r.Slot == Art.Gear.GearSlot.Relic && r.Class == cls);
            // A character from the earlier kit holds one weapon only: the class it asks for is given.
            weapon ??= GiveKitPiece(_profile, Art.Gear.GearSlot.Weapon, cls, null, wear: false);
            chest ??= GiveKitPiece(_profile, Art.Gear.GearSlot.Torso, cls, ability, wear: false);
            if (weapon != null) _profile.Gear.Set(Art.Gear.GearSlot.Weapon, weapon.InstanceId);
            if (chest != null) _profile.Gear.Set(Art.Gear.GearSlot.Torso, chest.InstanceId);
            if (relic != null) _profile.Gear.Set(Art.Gear.GearSlot.Relic, relic.InstanceId);
            _profile.Gear.DropStale();
            _profile.Look.Transmog.Clear(Art.Gear.GearSlot.Weapon);
            RepaintLive();
            if (CharacterScreen != null) CharacterScreen.Refresh();
            Debug.Log($"[Showcase] chose {cls} and {ability}");
            _ = _store.UnlockAsync(_profile);
        }

        /// <summary>
        /// THE SHOWCASE's ending (SHOWCASE.md): extracted through floor 10's Blue Rift - the closing
        /// card (Discord, support, what the full beta holds), then the run ends as an extraction.
        /// </summary>
        void ShowShowcaseEnding()
        {
            var end = GetComponent<UI.ShowcaseEndScreen>();
            if (end == null) end = gameObject.AddComponent<UI.ShowcaseEndScreen>();
            int token = _runToken;
            end.Show(_canvas.transform, Clock.Seconds, () =>
            {
                if (token == _runToken && _state == State.Playing) EndRun(survived: true);
            });
        }

        /// <summary>The service no longer talks to this build (ServiceClient.Outdated) - the page
        /// reloads into the new one. A run in progress is kept by the service and offered again.</summary>
        void OfferReload()
        {
            if (ConfirmDialog == null || _canvas == null) return;
            ConfirmDialog.Close();
            ConfirmDialog.ShowNotice(_canvas.transform, "THE GAME HAS BEEN UPDATED",
                "Reload to keep playing.", "Reload", () =>
                {
                    if (Chain.Web.WebChainBridge.Available) _ = Chain.Web.WebChainBridge.Call("reload");
                });
        }

        /// <summary>
        /// Everything a run (started or resumed) touches before its first await, checked by name -
        /// Start() is async, so nothing it creates is guaranteed to exist on the first frames, and
        /// async stack traces report useless line numbers and hide which field was null.
        /// </summary>
        bool ReadyForRun(string what)
        {
            string missing =
                _profile == null          ? "_profile"
              : _canvas == null           ? "_canvas"
              : MasteryScreen == null     ? "MasteryScreen"
              : ConfirmDialog == null     ? "ConfirmDialog"
              : FloorRewardScreen == null ? "FloorRewardScreen"
              : CharacterScreen == null   ? "CharacterScreen"
              : PauseScreen == null       ? "PauseScreen"
              : SettingsScreen == null    ? "SettingsScreen"
              : ControlsScreen == null    ? "ControlsScreen"
              : HudSettingsScreen == null ? "HudSettingsScreen"
              : InventoryScreen == null   ? "InventoryScreen"
              : Mastery == null           ? "Mastery"
              : null;
            if (missing == null) return true;
            Debug.LogWarning($"[Convergence] {what} before init finished ({missing} is null) - ignored.");
            return false;
        }

        /// <summary>
        /// Through the hub's door and into the dark: the fade, every hub screen closed, the room
        /// taken down. The same door beat FloorTransition plays between floors, at the one other
        /// threshold in the game that is actually a door: the hub's own sigil door.
        /// </summary>
        async System.Threading.Tasks.Task LeaveHubAsync()
        {
            // Grabbed BEFORE TeardownRun/HideHub, which destroy the hub avatar this rig belongs to -
            // by the time the screen is black beneath, that no longer matters.
            _hub?.AvatarRig?.SetFacingAway(true);
            await RunAsTask(_fade.FadeOut(DoorFadeSeconds));

            // Idempotent: starting a run while one is live would otherwise stack a second player
            // and a second HUD on top of the first.
            TeardownRun();
            if (MasteryScreen.IsOpen) MasteryScreen.Close();
            if (TransmutationScreen.IsOpen) TransmutationScreen.Close();
            if (ShowcasePicker.IsOpen) ShowcasePicker.Close();
            if (UI.HubThemeScreen.IsOpen) UI.HubThemeScreen.Close();
            if (ForgeScreen.IsOpen) ForgeScreen.Close();
            if (ManualScreen.IsOpen) ManualScreen.Close();
            if (GearDisplayScreen.IsOpen) GearDisplayScreen.Close();
            if (ExchangeScreen.IsOpen) ExchangeScreen.Close();
            if (ChoiceList.IsOpen) Choices.Close();
            if (UI.ReshapeScreen.IsOpen) ReshapeChoice.Close();
            if (TransmuteScreen.IsOpen) TransmuteScreen.Close();
            if (TxScreen.IsOpen) TxScreen.Close();
            if (StakeScreen.IsOpen) StakeScreen.Close();
            if (UI.MetalChoiceScreen.IsOpen) MetalChoice.Close();
            if (ConfirmDialog.IsOpen) ConfirmDialog.Close();
            if (PauseScreen.IsOpen) PauseScreen.Close();
            if (SettingsScreen.IsOpen) SettingsScreen.Close();
            if (ControlsScreen.IsOpen) ControlsScreen.Close();
            if (HudSettingsScreen.IsOpen) HudSettingsScreen.Close();
            if (InventoryScreen.IsOpen) InventoryScreen.Close();
            HideHub();
            if (_arenaRoot) _arenaRoot.gameObject.SetActive(true);
            GetComponent<UI.RunEndScreen>()?.Close();   // starting again from the run-over screen
        }

        async System.Threading.Tasks.Task StartRunAsync(ElementType element, MintedGearRecord stake, bool insured)
        {
            if (!ReadyForRun("StartRun")) return;
            _fade.Light(true);   // into the light (the run start, 2026-12-18); BuildUnderBlack's Clear puts the black back
            await LeaveHubAsync();

            int token = _runToken;
            _runId = Guid.NewGuid().ToString("N")[..8];
            _finalAsk = null;
            _avatarAsk = null;
            _milestoneAsks?.Clear();
            _runGuaranteeWeek = 0;
            _pendingMastery = 0;
            _cardMastery = 0;
            _runCalx = 0;
            _runCalxTaken = 0;
            _lastRiftBoxFloor = 0;
            _runStartTime = Time.time;
            Clock.Restore(0f);
            _floor = 0;
            if (PerfTest.StartFloor > 1 && DevStartFloor <= 1) DevStartFloor = PerfTest.StartFloor;   // the phone test page's ?floor=
            if (DevStartFloor > 1)
            {
                // DEV (DevStartFloor): the run opens on a later floor - NextFloor builds _floor + 1.
                _floor = Mathf.Min(DevStartFloor, Core.RunFormat.EndFloor) - 1;
                // The skipped floor is not a CLEARED one: the floor-start check reads "a floor with
                // its reward not taken" as a clear to pay, and would pay it.
                _rewardTaken = true;
                Debug.Log($"[Dev] this run starts on floor {_floor + 1}");
            }
            DevStartFloor = 0;
            // A LOCAL stand-in for the server's sticky run seed - the day the service issues
            // seeds, this is the one line that changes.
            _planner = new Rifts.FloorPlanner(Guid.NewGuid().GetHashCode());
            BeginRunAlchemy();
            BeginRunDoors();
            _alive.Clear();
            _spawnQueue.Clear();
            ResetRounds();
            _loot.Clear();

            // Spending is tracked on the run and written back at the checkpoint, so a run abandoned
            // mid-flight cannot half-spend the profile's count. The Rift Boxes are split below, once
            // the stake's insurance has taken its own.
            _loot.SetBankedTieredBoxes(_profile.Boxes);
            _runStartDiamondBoxes = _profile.Boxes.Diamond;
            _runStartBlackDiamondBoxes = _profile.Boxes.BlackDiamond;
            Modifiers.Clear();
            Exchange.LedgerMeter.RunStarted();
            Core.RunClock.TierShiftSeconds = 0f;
            // Whole armour for every run - wear is run state (ProfileRules clears it at both
            // checkpoints too; this is the copy the player is built from). A resume never comes
            // through here: it restores the snapshot's wear.
            _profile.Wear.Entries.Clear();
            _floorBoon = -1;
            _floorBoonFloorsLeft = 0;
            _phialCardFrom = 0;

            // The stake is placed BEFORE the run-start checkpoint so the datum carries it - see
            // CharacterProfile.StakedInstanceId. Placing overwrites; a superseded start's stake
            // is replaced by this one's rather than forfeited, since that run never began.
            _stakeGateCleared = false;
            _stakeLine = null;
            if (stake != null && GearStake.Place(_profile, stake, insured))
            {
                Debug.Log($"[Stake] {stake.DisplayName} +{stake.UpgradeLevel} staked, gate floor {_profile.StakeGateFloor}" +
                          (insured ? ", insured with a Rift Box" : ""));
            }
            else
            {
                _profile.StakedInstanceId = "";
                _profile.StakeGateFloor = 0;
                _profile.StakeInsured = false;
            }

            // The Rift Boxes chosen in the hub's inventory come in AT RISK and leave the profile at
            // this run-start checkpoint, so a run that never ends cannot hand them back; the rest
            // stay home, out of the run's reach, and Bank writes the whole count back at its end.
            int brought = Mathf.Clamp(_riftBoxesToBring, 0, _profile.RiftBoxes);
            _riftBoxesToBring = 0;
            _profile.RiftBoxes -= brought;
            _loot.StartBoxes(_profile.RiftBoxes, brought);

            // What the banked pools began as - a resume rebases them on the profile it finds.
            _runStartRiftBoxes = _profile.RiftBoxes;
            _runStartBoxes = CopyBoxes(_profile.Boxes);

            // A new run in flight: its own session, and nothing of the last one's writes.
            BeginRunSession();
            _runSave = null;
            _resumeGivenUp = false;

            // CHECKPOINT 1 of 2 - the only writes this prototype makes. (The run's own snapshots are
            // not checkpoints - see the continuation section.)
            await _store.BeginRunAsync(_profile, _runId, element);
            if (token != _runToken) return;   // superseded while the checkpoint was in flight

            BuildRunScene(element);
            NoteRunStart(element, resumed: false);
            var staked = GearStake.Staked(_profile);
            if (staked != null)
                _hud.Flash($"{staked.DisplayName} staked  -  clear floor {_profile.StakeGateFloor}, then extract");

            // Floor 1 is built under the black, as a resume's floor is - built after the fade-in, the
            // last run's room showed until NextFloor dressed this one.
            _state = State.Playing;
            StartCoroutine(BuildUnderBlack(NextFloor()));
        }

        static float BaseHp(ElementType element)
            => element == ElementType.Air ? Tuning.Player.HpAir
             : element == ElementType.Earth ? Tuning.Player.HpEarth
             : Tuning.Player.HpFireWater;

        /// <summary>Gear and the board summed into points, before the character curves bend them.
        /// The board speaks gear's language since the 2026-10-05 rebuild: its points join the
        /// loadout's here and are bent with them. Range's secondary reads as Pierce on a bow.</summary>
        Art.Gear.StatPercents RawCharacterStats(ElementType element)
        {
            var stats = _profile.Gear.TotalStats();
            stats.Add(Mastery.Points(element, WeaponClassOf(_profile)));
            return stats;
        }

        /// <summary>The loadout sheet's default read: the live player's block mid-run, or in the
        /// hub the block BuildPlayer would make for the screen's element.</summary>
        (Art.Gear.StatPercents Stats, float MaxHp) ScreenCharacter()
        {
            if (_player != null) return (_player.Stats, _player.Health != null ? _player.Health.Max : 0f);
            var e = ScreenElement();
            var s = Art.Gear.StatCurves.Character(RawCharacterStats(e));
            return (s, Art.Gear.StatPercents.Apply(BaseHp(e), s.MaxHp));
        }

        /// <summary>The run's telemetry begins (Chain/Service/Telemetry.cs) - started or resumed.</summary>
        void NoteRunStart(ElementType element, bool resumed, int floor = 1)
            => Chain.Service.Telemetry.BeginRun(_runId, _profile.ProfileId)
                .S("el", element.ToString())
                .S("wc", _player != null ? _player.Weapon.ToString() : "?")
                .B("new", _profile.TotalRuns == 0)
                .B("resumed", resumed)
                .I("f", floor)
                .Send();

        /// <summary>The run's roots, its player and HUD - the same for a run started and one resumed.</summary>
        void BuildRunScene(ElementType element)
        {
            _enemyRoot = new GameObject("Enemies").transform;
            _enemyRoot.SetParent(transform, false);

            _hazardRoot = new GameObject("Hazards").transform;
            _hazardRoot.SetParent(transform, false);
            FloorRoot = _hazardRoot;

            _player = BuildPlayer(element);

            // Held so teardown can unsubscribe it. An anonymous lambda could not be removed, and
            // a stale subscription is exactly how a dead run ends up ending the live one.
            _onPlayerDied = _ => EndRun(false);
            _player.Health.Died += _onPlayerDied;
            Chain.Service.Telemetry.WatchPlayer(_player.Health);

            _hud = gameObject.AddComponent<Hud>();
            _hud.SetWearSource(() => _profile.Wear.Condition01(_profile.Gear, Art.Gear.SlotKind.Armor, _player.Stats.Armor));
            _hud.SetEnemySource(() => _alive);
            _hud.SetOathSource(OathLine);
            // The button names show for a character's first runs (HudPrefs.NamesShown).
            HudPrefs.RunsPlayed = _profile != null ? _profile.TotalRuns : 0;
            _hud.Build(_player, _canvas.transform);
        }

        /// <summary>
        /// Bridges one of ScreenFade's coroutines into something StartRunAsync can await, without
        /// giving ScreenFade a second, duplicated implementation of the same fade just to satisfy
        /// an async caller - FloorTransition already runs the identical coroutine directly, being
        /// a coroutine itself. Only StartRunAsync needs this; nothing else in the class mixes the
        /// two styles.
        /// </summary>
        System.Threading.Tasks.Task RunAsTask(IEnumerator routine)
        {
            var tcs = new System.Threading.Tasks.TaskCompletionSource<bool>();
            StartCoroutine(Wrap());
            return tcs.Task;

            IEnumerator Wrap()
            {
                yield return routine;
                tcs.SetResult(true);
            }
        }

        /// <summary>
        /// The class of whatever is in the weapon slot, or the greatsword when the slot is empty -
        /// an unarmed run still has to pick a way of fighting.
        /// </summary>
        static Art.Gear.WeaponClass WeaponClassOf(CharacterProfile profile)
            => EquippedWeapon(profile)?.Class ?? Art.Gear.WeaponClass.Greatsword;

        static Art.Gear.GearItem EquippedWeapon(CharacterProfile profile)
            => Art.Gear.GearCatalog.Get(profile.Gear.Get(Art.Gear.GearSlot.Weapon));

        /// <summary>
        /// The chest's defensive ability, or Dash when the slot is empty - an unarmoured run
        /// still needs an answer, same reasoning WeaponClassOf falls back to the greatsword.
        /// </summary>
        static Art.Gear.DefensiveAbility DefensiveAbilityOf(CharacterProfile profile)
        {
            var torso = Art.Gear.GearCatalog.Get(profile.Gear.Get(Art.Gear.GearSlot.Torso));
            return torso?.DefensiveAbility ?? Art.Gear.DefensiveAbility.Dash;
        }

        /// <summary>
        /// The black-diamond weapon carried in the relic socket, if any.
        ///
        /// Read from `Gear`, never from the resolved visual loadout - a relic is not drawn and a
        /// disguise grants nothing, so the two must not meet.
        /// </summary>
        static Art.Gear.GearItem EquippedRelic(CharacterProfile profile)
            => Art.Gear.GearCatalog.Get(profile.Gear.Get(Art.Gear.GearSlot.Relic));

        /// <summary>
        /// Whether the DRAWN weapon's bespoke treatment is on: its own relic (the same signature
        /// art) is in the relic socket - the Black Diamond rule, cosmetic plus relic. Gates the
        /// discs' combined picture in flight (Combat.DiscPictures; the user's call, 2026-10-16).
        /// </summary>
        static bool RelicMatchesDrawn(CharacterProfile profile, Art.Gear.GearItem shown)
        {
            var relic = EquippedRelic(profile);
            return shown != null && relic != null && !string.IsNullOrEmpty(shown.SignatureFinisher)
                   && relic.SignatureFinisher == shown.SignatureFinisher;
        }

        /// <summary>
        /// The item whose signature finisher and heat cycle the run runs on: the weapon in hand if
        /// it has one, otherwise the relic in the socket.
        ///
        /// The HAND WINS when both could supply one. Wielding a black-diamond weapon already costs
        /// the weapon slot; letting a relic override what it grants would mean the socket quietly
        /// disabling the sword you chose to hold.
        /// </summary>
        /// <summary>
        /// What grants the run's signature finisher: THE RELIC, and only the relic.
        ///
        /// This used to check the wielded weapon first and fall back to the socket, on the
        /// reasoning that wielding a Black Diamond sword already costs the weapon slot so the
        /// socket should not override it. That was the pre-split model and it quietly broke the
        /// rule the whole tier rests on - "a player holding only the relic is mechanically
        /// identical to one holding both, so the cosmetic half can trade freely without anyone
        /// buying an advantage by owning it". While the sword granted the finisher, owning the
        /// sword WAS the advantage.
        ///
        /// So the split is now clean: the RELIC is the mechanic, the WEAPON is the picture. What
        /// the matching weapon still buys is the bespoke animation - see PlayerController's
        /// SheatheDrawn and the drawn-weapon gates on every other signature effect.
        /// </summary>
        static Art.Gear.GearItem FinisherSource(CharacterProfile profile)
        {
            var held = EquippedWeapon(profile);
            var relic = EquippedRelic(profile);
            return Art.Gear.GearSlots.Accepts(Art.Gear.GearSlot.Relic, relic, held) ? relic : null;
        }

        PlayerController BuildPlayer(ElementType element)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(transform, false);
            // Same arrival point every floor - see SouthSpawnPoint - so floor 1 does not read as
            // a different convention from the door-to-door transitions that follow it.
            go.transform.position = SouthSpawnPoint();

            // Every player-sourced DamageInfo carries this exact GameObject as its Source -
            // that's the identity DamageNumbers compares against to tell "you hit something"
            // from every other kind of damage in the game.
            DamageNumbers.SetPlayer(go);
            Hitstop.SetPlayer(go);
            CameraKick.SetPlayer(go);

            // The player is a humanoid paper-doll, not a flat sprite: gear has to be visible and
            // swappable per the economy design. An authored full-character prefab still wins.
            var rig = Art.Gear.CharacterRigFactory.Build(go, element, 10);
            rig.SetVisualScale(Tuning.Player.ArenaVisualScale);
            // A small soft light of their own (the user's pick, round dress1): never lost in the dark.
            var light = new GameObject("light");
            light.transform.SetParent(go.transform, false);
            Convergence.Art.Lighting.Glow.Attach(light, Tuning.Lighting.PlayerRadius, Tuning.Lighting.PlayerColor,
                                                 Tuning.Lighting.PlayerIntensity).Soft = true;


            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.42f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = Tuning.Player.BodyDamping;
            rb.freezeRotation = true;

            // Physics runs at 50Hz; the game renders at the display rate. Without this the body
            // is only written on a physics step, so at 120fps roughly three frames in five draw
            // the character at EXACTLY the position of the frame before - motion arrives in 20ms
            // jumps that do not divide evenly into the frame interval. That is judder, and it is
            // worst on the one thing the player is always looking at.
            //
            // It matters more here than smoothness alone: the finisher timing meter is a 75ms-a-
            // segment read standing beside the body, and it is computed in Update off an honest
            // clock - the body carrying it was the part being quantised.
            //
            // Interpolate, not Extrapolate: extrapolation guesses forward and overshoots on every
            // direction change, which in a twin-stick is most of the input. The cost is that the
            // DRAWN pose trails the physics pose by up to one step - so anything wanting physics
            // truth reads rb.position, not transform.position (see FixedUpdate and the
            // Physics2D.SyncTransforms note in CLAUDE.md).
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            float baseHp = BaseHp(element);
            var hp = go.AddComponent<Health>();
            Convergence.Audio.CombatSounds.AttachPlayer(hp);
            Hitstop.AttachPlayer(hp, info => Exchange.RunEffects.FromEnemy(info, go));   // a blow freezes
            if (DevImmune) hp.Immune = true;   // DEV: a test harness walks deep floors without dying

            // The stat block is built HERE, before Health, because max health needs it and the
            // controller does not exist yet. Gear and the grid, summed into percentage points over
            // the Tuning.Player baselines; mastery is authored in fractions (0.05 = +5%) so it is
            // converted at this single boundary rather than by re-authoring every node.
            var stats = RawCharacterStats(element);

            // The CHARACTER layer bent through its diminishing returns, once, here - so every
            // reader of the stat block gets the effective value (Art.Gear.StatCurves). The meter's
            // growth is bent further down instead, after the board's meter node joins it.
            var raw = stats;
            stats = Art.Gear.StatCurves.Character(raw);

            // The RUN layer's thresholds - the Vessel - are sized by this element's mastery level,
            // so boons cannot carry an unlevelled character past what gear and the board give.
            // The ledger also learns who the run is: element and weapon entries are offered only
            // to their own, and an entry that would change nothing (Short Chain on a one-basic
            // chain under Multiplication) is never offered.
            bool shortened = false;
            foreach (var n in Mastery.Notables(element))
                if (n == Progression.Notable.Multiplication) shortened = true;
            Modifiers.SetCharacter(element, WeaponClassOf(_profile), _profile.Mastery.For(element).Level,
                                   shortened ? -1 : 0);

            // Max health is read once, here. Thickened Hide and Thin Blood taken later in the run
            // re-apply through OnLedgerChanged rather than being polled - a max that moved every
            // frame would fight Health's own clamping of Current against it.
            //
            // The PERCENTAGE - gear's and the board's Max HP alike - scales the element's own
            // baseline, so Air and Earth keep the same RATIO of health whatever is invested; the
            // ledger's Max Health is a run-layer percentage on top (the layers multiply).
            hp.Configure(Mathf.Max(1f, Art.Gear.StatPercents.Apply(baseHp, stats.MaxHp)
                                       * Modifiers.Current.MaxHpMul));

            // A hit landing on the player shoves the DRAWING for a moment - see
            // PrimitiveCharacterRig.PlayHitReaction. The white flash was the only tell a hit ever
            // had, and a flash alone is easy to miss in the middle of a crowd.
            //
            // The direction comes from where the attacker stood, NOT from DamageInfo.Knockback:
            // enemies never knock the player back (Tuning.Enemy.AttackKnockback is 0), so that
            // vector is zero on almost every hit the player actually takes. A source that has
            // already been destroyed, or a hazard that is nowhere in particular, leaves it zero
            // and the rig simply does not move.
            if (rig is Art.Gear.PrimitiveCharacterRig steps) steps.MakesSound = true;
            if (rig is Art.Gear.PrimitiveCharacterRig primitive)
                hp.Damaged += info =>
                {
                    if (info.Amount <= 0f || info.Source == null || primitive == null) return;
                    primitive.PlayHitReaction(
                        (Vector2)(go.transform.position - info.Source.transform.position));
                };

            // Added before the controller so its Awake finds it.
            var targeting = go.AddComponent<PlayerTargeting>();
            targeting.ModsSource = () => Modifiers.Current;
            var pc = go.AddComponent<PlayerController>();
            FinisherHits.SetPlayer(pc);   // the perfect streak hears its finisher hits

            // The weapon class is read ONCE, here, from what is equipped as the run begins. See
            // PlayerController.Weapon for why it does not track later swaps.
            pc.LockWeaponClass(WeaponClassOf(_profile));
            // A disc art freezes on its first hit only (Hitstop.DiscArtNow).
            Hitstop.DiscArtNow = () => pc != null && pc.Weapon == Art.Gear.WeaponClass.Disc ? pc.ArtSerial : -1;

            // Same reasoning, same moment: the chest's defensive ability is a run-long commitment,
            // not something a loadout swap should be able to change mid-fight.
            pc.LockDefensiveAbility(DefensiveAbilityOf(_profile));

            // A black-diamond weapon or relic's signature finisher, in a slot the floor reward
            // cannot overwrite. Locked to the run for the same reason the class is: the loadout
            // screen opens mid-run, and a swap that removed a finisher already in the rotation
            // would be a build reset three floors in.
            var source = FinisherSource(_profile);
            pc.SetSignatureFinisher(source?.Signature, Modifiers.Current.ExtraFinisherSlots);

            // A relic below Black Diamond still gets to seed slot 3's starting pick - just
            // without locking it - so equipping one gives a real pre-run playstyle direction
            // without demanding the ceiling tier for it. Skipped whenever the line above already
            // locked the slot: a lock always wins over a mere seed, and `source` is only ever the
            // relic here when the weapon itself had nothing to lock.
            if (source != null && source.Slot == Art.Gear.GearSlot.Relic)
            {
                var granted = source.GrantedFinisher;
                if (granted != null) pc.SeedThirdSlot(granted);
            }

            // Re-applied once more: a real black-diamond signature just locked a slot above, and
            // the test harness's whole point is that nothing - including that - should be able to
            // move a slot off the pinned moveset. See PlayerController.ApplyForceMovesetOverride.
            pc.ApplyForceMovesetOverride();

            // A weapon that carries a heat cycle gets the component that tracks it. Added only
            // when the weapon asks for one, so every other sword in the game pays nothing.
            // The cycle comes with the finisher, from whichever source granted it. Conflagration
            // without its heat is a blast that never grows, so the two cannot be separated.
            if (source?.HasHeatCycle == true) pc.Heat = go.AddComponent<Combat.WeaponHeat>();

            // Shadow's chain passive comes from the SOURCE, like the heat cycle and for the same
            // reason: it is mechanics, and mechanics belong to the item that was equipped, never
            // to the one that is merely drawn. So a Shadow in the relic socket makes every swing
            // land twice while the gilded greatsword in your hand keeps its own stats and art.
            if (source?.HasEchoChain == true)
                pc.EchoHitFraction = Tuning.Shadow.ChainEchoFraction;

            // Blood Blade's fuller, the same SOURCE split as heat and echo above - the mechanic
            // belongs to whichever item was actually equipped to grant the signature.
            if (source?.HasBloodVial == true) pc.Vial = go.AddComponent<Combat.BloodVial>();

            // The rig turns to face the aim direction, so it needs no separate indicator.
            Art.Gear.CharacterRigFactory.Paint(rig, _profile);
            pc.SetRig(rig);

            // The heat repaint is wired AFTER Paint, and it keys off the weapon that is DRAWN
            // rather than the one that supplies the cycle. Two reasons, both of which cost a bug:
            //
            //   ORDER - Paint calls Apply, which repaints the weapon layer from the loadout and
            //   resets the swap's baseline. Wiring the initial stage before it was silently undone.
            //
            //   DRAWN, NOT SOURCE - the blade on screen is the one the player sees change, and it
            //   is not always the one granting the cycle. Skin Emberline over another sword and
            //   socket it as a relic and you ARE holding an Emberline blade, so it must heat;
            //   keying off the source instead left that case frozen on red. Conversely a plain
            //   sword held while Emberline sits in the socket has no stages to paint, so
            //   BladeFor returns null and nothing changes - which is also correct.
            var shown = Art.Gear.GearCatalog.Get(
                _profile.Look.Resolve(_profile.Gear).Get(Art.Gear.GearSlot.Weapon));
            if (pc.Heat != null && shown != null && shown.HasHeatCycle)
            {
                pc.Heat.Changed += stage => rig?.SetWeaponSprite(shown.BladeFor(stage));
                rig?.SetWeaponSprite(shown.BladeFor(pc.Heat.Current));
            }

            // Blood Blade's own repaint, wired the identical way and for the identical reason -
            // DRAWN, not SOURCE, and after Paint so the loadout's own reset cannot undo it.
            if (pc.Vial != null && shown != null && shown.HasBloodVial)
            {
                pc.Vial.Changed += fill => rig?.SetWeaponSprite(shown.BladeFor(fill));
                rig?.SetWeaponSprite(shown.BladeFor(pc.Vial.Fill));
            }

            // The shadow duplicate. Built whenever the run has the chain passive, but the
            // TRAILING after-image is gated on the blade being the one on screen, which is the
            // same drawn-versus-source split the heat repaint above lives by.
            //
            // Two of the three rows in that table apply here unchanged: wield Shadow and you get
            // both halves; skin Shadow over another sword and socket it and you still get both,
            // because you ARE holding a shadow blade. Socket it without the skin and every swing
            // still lands twice, with nothing following you - the cost of not wielding the thing,
            // and the same cost a socketed heat cycle pays by not repainting anything.
            if (source?.HasEchoChain == true)
            {
                var chorus = go.AddComponent<Combat.EchoChorus>();
                chorus.Owner = pc;
                chorus.Element = element;
                chorus.Paint = r => Art.Gear.CharacterRigFactory.Paint(r, _profile);
                chorus.ShowsTrail = shown != null && shown.HasEchoChain;
                pc.Echoes = chorus;
            }

            // Separatio's three figures - built whenever the run HAS the finisher (the relic
            // alone grants it), holding the drawn weapon's parts if it has any. Same drawn-versus-
            // source split as the echoes above: the move always lands, the picture follows what
            // is on screen.
            if (source?.Signature?.Finisher?.SplitsThreeWays == true)
            {
                var split = go.AddComponent<Combat.SeparatioFigures>();
                split.Owner = pc;
                split.Element = element;
                split.Paint = r => Art.Gear.CharacterRigFactory.Paint(r, _profile);
                split.Blades = shown?.SplitBlades;
                pc.Split = split;
            }

            // Quintessence's overhead picture: the DRAWN weapon's whole armillary, if it has one -
            // the relic alone grants the move, and the move always lands; the picture follows
            // what is on screen.
            pc.CombinedFrames = shown?.CombinedFrames;
            if (shown != null) pc.CombinedFrameSeconds = shown.IdleFrameSeconds;
            pc.CombinedInFlight = RelicMatchesDrawn(_profile, shown);   // and its relic socketed
            pc.ArrowSprite = Art.Gear.DemoGear.BowKit(shown).arrow;     // the drawn bow's arrow

            // The arena sorts by depth now, same as the hub. The bias is the concession to
            // readability: honest sorting means a crowd closing from below covers you exactly
            // when you most need to see yourself, so the player sorts as if a little nearer and
            // wins close calls, while still going properly behind anything clearly in front.
            DepthSorted.Attach(go, rig, bias: 0.35f);

            // What the reach rings used to say, each on the thing it is about: a rim on the locked
            // target (does a press land, and how), a glint on the weapon (a finisher is banked),
            // and - kept as a ring because it is a warning, not a readout - a leap's landing zone.
            Player.TargetHighlight.Attach(pc);
            Combat.FinisherGlint.Attach(pc);
            Player.LandingZone.Attach(pc);

            // The parry window's own tell, shared by all four defensive abilities. Attached once
            // for the run like the rings above, rather than spawned per activation - see GuardRing.
            Player.GuardRing.Attach(pc);

            // What each ability adds ON TOP of that shared window. Attached only for the one the
            // chest actually granted, which the lock above has already made a run-long fact:
            // Dash's figures cost a rig apiece, and a Barrier build should not build them to
            // never drop one. Parry Stance appears here deliberately as nothing at all - it has
            // no fallback to draw, which is exactly what buys its short cooldown.
            switch (pc.EquippedDefensiveAbility)
            {
                case Art.Gear.DefensiveAbility.Dash:
                    pc.Trail = Player.DashTrail.Attach(pc);
                    break;
                case Art.Gear.DefensiveAbility.Bulwark:
                    pc.Aura = Player.BulwarkAura.Attach(pc);
                    break;
            }
            Player.Phial.Attach(pc, _profile.PhialTier);   // full - a resume sets its charges (RestoreRun)

            pc.Stats = stats;
            // The unbent block too: the element's head starts are bent together with it, live.
            pc.RawStats = raw;

            // Worn weapons hit softer; the stat block hits harder.
            // The element's damage is a head start bent together with the character's own
            // (PlayerController.DamagePointsNow) - not a separate factor at each hit site.
            pc.DamageDealtMultiplier = () =>
                _profile.Wear.DamageDealtMultiplier(_profile.Gear)
                * Art.Gear.StatPercents.Apply(1f, pc.DamagePointsNow);

            // Worn armour hits back harder; Resilience blunts every hit regardless of condition;
            // Bulwark layers a flat reduction on top while it is active. Three independent
            // effects, composed here into the one number both Health and the HUD read - see
            // IncomingDamageMultiplier's own doc for why that matters.
            //
            // Graze and Brace are the two sides of one coin: mitigation earned by MOVING, and
            // mitigation earned by STANDING STILL. Asked of the body's real state (IsMoving), so a
            // finisher's lock counts as standing still.
            //
            // The run layer joins here too: the ledger's Graze and Brace as factors of their own,
            // and Patina (worn armour counts half against you).
            pc.ArmourWearMultiplier = () =>
                _profile.Wear.DamageTakenMultiplier(_profile.Gear, pc.Stats.Armor, Modifiers.Current.ArmourWearPenaltyMul);
            pc.IncomingDamageMultiplier = () =>
            {
                var m = Modifiers.Current;
                // The armour's cover, as worn (Corrosion strips it twice as fast).
                float wear = pc.ArmourWearMultiplier();
                float graze = pc.Stats.Graze;
                return wear
                       * Art.Gear.StatPercents.ReductionFactor(pc.Stats.Resilience) * m.ResilienceFactor   // Adamant
                       * (pc.IsMoving ? Art.Gear.StatPercents.ReductionFactor(graze) * m.GrazeFactor
                                      : Art.Gear.StatPercents.ReductionFactor(pc.Stats.Brace) * m.BraceFactor)
                       * (pc.BulwarkActive ? Tuning.Defense.BulwarkDamageMultiplier : 1f);
            };
            pc.MoveSpeed = Art.Gear.StatPercents.Apply(pc.MoveSpeed, pc.Stats.MoveSpeed);

            // Combo Time: how long a PARTIAL chain survives between swings.
            pc.ComboResetSeconds = Art.Gear.StatPercents.Apply(pc.ComboResetSeconds, pc.Stats.ComboTime);

            // Lifesteal comes from the board, and only from THIS element's board - a fire build's
            // investment does nothing on a water run. Read through a lambda rather than captured
            // once, so buying a node mid-session takes effect without restarting the run.
            pc.LifestealFraction = () => Mastery.Extra(element, Progression.BoardStat.Lifesteal)
                                         + Modifiers.Current.BonusLifesteal;

            // The ledger, read live. Not captured: it changes between floors.
            pc.ModsSource = () => Modifiers.Current;

            // The conditional half. Bound through a narrow facade rather than handed the whole
            // controller, so it can read what it needs and cannot drive anything it should not.
            var effects = go.AddComponent<Exchange.RunEffects>();
            effects.Bind(Modifiers, pc);
            pc.Effects = effects;

            // THE OVERHAUL's gates read the run live: the chest's defensive ability and the rotation
            // (the art on each socket), and the enemies read the ledger's world costs through it.
            Exchange.RunModifiers.Live = Modifiers;
            Modifiers.DefenceSource = () => pc != null ? pc.EquippedDefensiveAbility : Art.Gear.DefensiveAbility.Dash;
            Modifiers.SocketArt = i => pc != null && i >= 0 && i < pc.Slots.Count ? pc.Slots[i] : null;
            Modifiers.SocketCount = () => pc != null ? pc.Slots.Count : 0;

            // The element trap boons: the hazards ask, and know nothing of the exchange.
            Hazards.FloorPits.PlayerImmune = kind => effects.ImmuneTo(kind);
            Hazards.Tornado.PlayerImmune = () => effects.ImmuneToTornadoes;
            Hazards.FloorPits.PlayerDamageMul = () => effects.PitDamageMul;   // Hazard Bloom, Dead Ground

            // The principle chains, scoped to the element being played - see PrincipleEffects.
            // Read ONCE here: mastery is spent in the main menu and never mid-run, so a chain
            // cannot grow a link during a fight.
            var principles = go.AddComponent<Progression.PrincipleEffects>();
            principles.Bind(
                Mastery.ChainLinks(element, Progression.Principle.Sulfur),
                Mastery.ChainLinks(element, Progression.Principle.Mercury),
                Mastery.ChainLinks(element, Progression.Principle.Salt),
                new Progression.PrincipleEffects.Facade
                {
                    Health = () => hp,
                    Resilience = () => pc.Stats.Resilience / 100f,
                    Position = () => pc.transform.position,
                    HitUnit = () => pc.HitUnit,
                });
            pc.Principles = principles;

            // The board's rules - Tinctures, Opuses, the humours - and its status power, scoped to
            // the element being played and read ONCE, like the chains above.
            var board = go.AddComponent<Progression.BoardEffects>();
            board.Bind(Mastery.Notables(element),
                Mastery.Extra(element, Progression.BoardStat.BurnPower),
                Mastery.Extra(element, Progression.BoardStat.SoakPower),
                Mastery.Extra(element, Progression.BoardStat.BleedPower),
                Mastery.Extra(element, Progression.BoardStat.StaggerPower),
                new Progression.BoardEffects.Facade
                {
                    Health = () => hp,
                    Position = () => pc.transform.position,
                    IsMoving = () => pc.IsMoving,
                    Resource = () => pc.Resource,
                    HitUnit = () => pc.HitUnit,
                    AreaScale = () => pc.AreaScaleNow,
                });
            pc.Board = board;

            // CHAINED, NOT ASSIGNED. Health.ModifyIncoming is a single delegate rather than an
            // event, so the second system to claim it silently deletes the first - and the two
            // that want it here are the exchange ledger and Salt's Ward, neither of which is
            // optional. Composed explicitly so the order is visible: the ledger's own reductions
            // resolve first, then Ward and Guard reduce what is left.
            hp.ModifyIncoming = a => board.ModifyIncoming(principles.ModifyIncoming(effects.ModifyIncoming(a)));
            // Solution: a soaked enemy's blows land lighter - asked with the hit, since it needs
            // to know who struck.
            // The ledger's own (Senescence, Acetum) needs to know who struck too.
            // The run clock's HEAT on every hit (Core.RunClock): 1 outside the Short Descent.
            hp.ScaleIncoming = info => board.ScaleIncoming(info) * effects.ScaleIncoming(info) * Core.RunClock.IncomingScale(info)
                                       * (pc != null && pc.Resource != null && pc.Resource.SpellArsenal != null ? pc.Resource.SpellArsenal.IncomingFrom(info.Source) : 1f);   // Wither
            // The Pull's burden while it is carried (Alchemy): less healing received.
            hp.ModifyHeal = a => effects.ModifyHeal(a) * (pc != null && pc.Resource != null && pc.Resource.SpellArsenal != null ? pc.Resource.SpellArsenal.BurdenHealing : 1f);
            hp.SurviveLethal = effects.SurviveLethal;

            // Salt reads the hit AFTER it resolved, so the stack that fills the Ward is itself
            // reduced by the stacks already held - see PrincipleEffects.OnDamaged.
            hp.Damaged += info => { if (!info.Price) principles.OnDamaged(info.Amount); };

            // The transmutation circle counts the blows an ENEMY lands while the player stands in
            // it; the player's own landed swings and throws come through the ledger's hook.
            hp.Damaged += info => { if (!info.Price && Exchange.RunEffects.FromEnemy(info, go)) CircleContact(); };
            // The status layer's answers to a blow (Tidewater, Backdraft).
            hp.Damaged += info => { if (!info.Price && Exchange.RunEffects.FromEnemy(info, go)) effects.OnStruckBy(info); };
            effects.Contact = CircleContact;

            // OnWeaponUsed is deliberately left unhooked: weapon degradation is off (see
            // Durability.DamageDealtMultiplier). Wearing the weapon while nothing reads the
            // condition would quietly rot saved gear for a mechanic that no longer exists.

            // Worn armour means taking more; being hit is what wears it. DamageResistance slows
            // the drain the same way the ledger's own ArmourWearMul already does - composed here
            // rather than threaded into Durability, since Durability stays ignorant of stats.
            hp.Damaged += info =>
            {
                var m = Modifiers.Current;
                if (info.Price) return;   // a price the run charges is not a blow
                float resistFactor = Art.Gear.StatPercents.ReductionFactor(pc.Stats.DamageResistance);
                float blows = Mathf.Clamp(info.Amount / (Tuning.Defense.WearReferenceHit * FloorDifficulty.Damage(_floor)),
                                          0f, Tuning.Defense.WearMaxBlows);
                // PLATING first: the floor's first blows wear nothing (Tuning.Defense.ArmorPerPlate).
                float soaked = Mathf.Min(_plating, blows);
                int platesBefore = Mathf.CeilToInt(_plating - 0.001f);
                _plating -= soaked;
                int broken = platesBefore - Mathf.CeilToInt(_plating - 0.001f);
                if (broken > 0) effects.OnPlatesBroken(broken, info);   // Patina
                // The floor's last plate going is a big blow whatever its size (Tuning.Hitstop).
                if (broken > 0 && _plating <= 0.001f && !info.Tick && Exchange.RunEffects.FromEnemy(info, go))
                    Hitstop.TriggerPlayerHit(info.Source);
                blows -= soaked;
                if (blows <= 0f) return;
                _profile.Wear.Wear(_profile.Gear, Art.Gear.SlotKind.Armor,
                                   Tuning.Defense.ArmorWearPerHit * blows * m.ArmourWearMul * resistFactor,
                                   pc.Stats.Armor);
            };

            ElementalResource resource = element switch
            {
                ElementType.Fire => go.AddComponent<FireResource>(),
                ElementType.Water => go.AddComponent<WaterResource>(),
                ElementType.Earth => go.AddComponent<EarthResource>(),
                _ => go.AddComponent<AirResource>(),
            };
            pc.Equip(resource);

            // Everything a release does, scaled by the ledger (Twin Spark) and by gear's
            // Elemental Power. Read live: the ledger changes between floors.
            resource.ReleaseScale = () =>
                effects.ReleaseScale * Art.Gear.StatPercents.Apply(1f, pc.Stats.ElementalEffectiveness);
            // ...and the element's standing bonuses, by the CHARACTER's Elemental Power alone.
            resource.PowerScale = () => Art.Gear.StatPercents.Apply(1f, pc.Stats.ElementalEffectiveness);
            ApplyLedgerReadouts();

            // Prism's four gems - purely cosmetic, unlike the heat cycle above: which element is
            // being played is fixed for the whole run, so this is a one-time swap rather than
            // something that needs a Changed subscription. Same DRAWN-not-SOURCE rule as the heat
            // repaint: `shown` is the resolved loadout weapon, so a Prism skin worn over another
            // sword lights up exactly as a wielded one does, and a plain sword drawn while a
            // Prism sits in the relic socket has no gems to paint - BladeFor returns null and
            // nothing changes, which is correct.
            Art.Gear.Attunement.Set(element);
            Art.Gear.CharacterRigFactory.ApplyAttunement(rig, shown, element);

            // Phantom's poof - also DRAWN, not SOURCE, and also a one-time read: which weapon is
            // on screen does not change mid-run any more than which element is being played does,
            // so this needs no Changed-style subscription either.
            pc.PhantomFlicker = shown != null && shown.HasPhantomFlicker;

            // The Sniper's idle flourish: after a finisher, if no attack follows, the gun is held
            // out and the cylinder turns. DRAWN, not SOURCE, like everything here: a Sniper skin
            // brings its cylinder with it.
            var spinAnchor = rig?.WeaponAnchor;
            if (spinAnchor != null)
            {
                if (shown != null && shown.SpinFrames is { Length: > 0 })
                {
                    var spin = Art.Gear.CylinderSpin.Attach(spinAnchor, rig, shown.SpinFrames, pc);
                    spin.SetShown(true);
                    pc.AttackStarted += spin.OnAttack;
                }
                else spinAnchor.GetComponentInChildren<Art.Gear.CylinderSpin>(true)?.SetShown(false);
            }
            pc.SheatheDrawn   = shown != null && shown.HasSheathAnimation;
            pc.GeminiHalves   = shown != null && shown.HasGeminiSplit ? shown.HalfBlades : null;

            // Phantom's haze animation. SetWeaponSprite first (establishes frame 0 immediately,
            // and calls EnsureLayers internally), WeaponAnchor read after - the same ordering
            // Prism's own wiring above already learned the hard way.
            // Also the Pacemaker's bead (GearItem.IdleFrames), through the same ticker.
            var (flipbook, flipSeconds) = shown != null ? shown.WeaponFlipbook : (null, 0f);
            if (flipbook != null)
            {
                rig?.SetWeaponSprite(flipbook[0]);
                var hazeAnchor = rig?.WeaponAnchor;
                if (hazeAnchor != null)
                    Art.Gear.PhantomHaze.Attach(hazeAnchor, rig, flipbook, flipSeconds).SetShown(true);
            }

            // The meter's growth rate (Fire's included since 2026-11-05: heat fills at a rate now).
            // Composed with gear's ElementGrowth into one multiplier, same as every other stat's
            // mastery+gear boundary.
            // The board's Element Growth is already in raw (it joined the stat block above).
            float gainRatePoints = raw.ElementGrowth;
            // Bent as ONE sum - the board's meter node and gear's Element Growth are the same stat.
            resource.GainRateMultiplier = Art.Gear.StatPercents.Apply(1f,
                Art.Gear.StatCurves.Character(Art.Gear.StatKind.ElementGrowth, gainRatePoints));

            // Read once, same as everything else off Mastery here - see BoardState.UsesSecondAbility.
            // The release arsenal (RELEASES.md): the board's TAP and HOLD choices; a resumed run
            // puts back its own (PlayerController.RestoreRun).
            resource.TapKind = Mastery.TapRelease(element);
            var hold = Mastery.HoldRelease(element);
            resource.HasHold = hold.HasValue;
            if (hold.HasValue) resource.HoldKind = hold.Value;

            // ALCHEMY (behind Tuning.Alchemy.On): a run starts on the metal taken from the start offer
            // (AskStartMetal), at the character's own distillations; a resumed run puts back the spell it
            // carried (PlayerController.RestoreRun).
            var alchemy = new Progression.AlchemyState(_profile ?? new CharacterProfile());
            resource.Arsenal.Spell = _startMetal ?? Metals.Start;
            _startMetal = null;
            resource.Arsenal.LevelOf = alchemy.Level;
            resource.Arsenal.RunesOf = m => { var keys = new List<string>(); foreach (var r in alchemy.Active(m)) keys.Add(r.Key); return keys; };
            Rifts.GearPickup.ReachMul = Rifts.RiftBoxPickup.ReachMul = resource.Arsenal.PickupReachMul;   // Copper III

            return pc;
        }


        IEnumerator NextFloor()
        {
            // The showcase stops at its last floor - nothing builds a floor past it (its Rift is the way out).
            if (Core.RunFormat.Showcase && _floor >= Core.RunFormat.EndFloor)
            {
                Debug.LogWarning($"[Showcase] no floor after {_floor} - the Rift is the way out");
                yield break;
            }
            LeaveGroundGear();
            // A Rift Box left lying stays with its floor too. It lives under _enemyRoot, which
            // outlives floors, and its collapse clock is scaled time - frozen through the
            // transition - so one dropped by the door used to lie in the next room.
            foreach (var box in FindObjectsByType<Rifts.RiftBoxPickup>(FindObjectsInactive.Exclude))
                if (box != null) { box.gameObject.SetActive(false); Destroy(box.gameObject); }
            _spawning = true;
            CloseRift();   // a Rift left unanswered closes behind the player
            ClearPuzzle();
            _circle = null;   // a lit circle left unused stays with its floor; the Nigredo waits for another

            // THE FLOOR-START SNAPSHOT: everything the last floor settled, before this one is so
            // much as planned - a resume replays the floor from here (continuation section).
            SaveRun(Chain.RunStage.Entering);

            _floor++;
            // The run clock: this floor's attempt opens now - the service opens it at the snapshot
            // just written (Core.RunClock).
            Clock.OpenAttempt(_floor);
            _plating = PlatingPerFloor;   // the floor's plating, whole again
            _rewardTaken = false;
            _floorKills = 0;
            _floorSpawns = 0;
            _rewardRerolls = 0;
            _puzzleGivenUp = false;
            // A boss fight left part-way comes back that far down - this floor's boss only.
            _bossStartDown = IsBossFloor(_floor) ? _resumeBossDown : 0;
            _resumeBossDown = 0;
            // ...and a clock left running goes on from where it was (Tuning.Continuation.ReorientSeconds).
            _floorClockSpent = _resumeClockSpent;
            _floorRiftCollapsed = _resumeRiftCollapsed;
            _floorPlaced = _resumePlaced;
            _floorPos = _resumePos;
            _resumeClockSpent = 0f;
            _resumeRiftCollapsed = _resumePlaced = false;
            _clockFull = _clockCredit = 0f;
            // A spire's boon is the floor's, not the run's: it ends at the door - unless Lodestone
            // carries it a floor further.
            if (_floorBoonFloorsLeft > 0) _floorBoonFloorsLeft--;
            else { Modifiers.SetFloorBoon(null); _floorBoon = -1; }
            _stuckWatch?.NotifyFloorChanged();
            if (_player != null) { _player.SwordToHand(); _player.ForgetReshapeGround(); }   // Thrown Blade's, left standing
            _fightStart = -1f;
            _plan = _planner != null ? _planner.Plan(_floor)
                                     : new Rifts.FloorPlan(_floor, Rifts.FloorCategory.Combat, Rifts.RiftKind.None, false);
            _doorsDue = false;
            _plan = DoorPlan(_plan);
            Debug.Log($"[Floor] plan {_plan}");
            DressArena(_floor);

            // The floor decides which of a kind's two looks is on screen, once, before any of
            // this floor's enemies of that kind spawn - see Enemies.EnemyLooks. Same enemy either
            // way. Every kind that currently has two looks gets rolled here; a kind with only one
            // simply has nothing that ever reads EnemyLooks.Of for it.
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Bomb);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Turret);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Chaser);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Ranged);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Dasher);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Gargoyle);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Booster);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Bubbles);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Mortar);
            Enemies.EnemyLooks.Roll(Enemies.EnemyKind.Maelstrom);


            int token = _runToken;
            // REALTIME, AND THAT IS LOAD-BEARING RATHER THAN A PREFERENCE. FloorTransition runs
            // this coroutine underneath its own GamePause.Hold, so Time.timeScale is 0 for the
            // whole of it - and a scaled WaitForSeconds never completes at timeScale 0. Scaled,
            // this deadlocked: NextFloor hung here forever, FloorTransition never reached its
            // FadeIn, and the pause it was holding was never released. The screen stayed black
            // and the game stayed frozen, with no error anywhere to say why.
            //
            // It only ever showed up on the step to FLOOR 2, which is what made it look like a
            // content bug rather than a timing one: floor 0 -> 1 starts NextFloor from
            // StartRunAsync with no pause held, so the door into floor 2 is the first time this
            // wait is ever measured against a clock that the caller has already stopped.
            //
            // The general rule, for anything added here later: the waits in NextFloor pace the
            // BUILDING of a room, not anything happening inside it. Construction must not be
            // governed by a clock that the construction itself stopped. Enemy behaviour stays
            // scaled and so stays frozen behind the black screen, which is what the Hold is for.
            yield return new WaitForSecondsRealtime(_floor == 1 ? 0.6f : 1.4f);
            if (token != _runToken || _state != State.Playing || _player == null)
            {
                _spawning = false;
                yield break;
            }

            // Practice-dummy mode short-circuits the whole wave: one target, parked, unkillable.
            // Nothing else spawns and the floor never clears, so a swing can be watched on loop.
            if (Tuning.Testing.PracticeDummy)
            {
                SpawnPracticeDummy();
                _spawning = false;
                yield break;
            }

            // JUST A RIFT (a Rift door, EXCHANGE-DEPTH.md 8): an empty room with the tear already open. Nothing to beat, so
            // it is cleared as the player walks in, and the doors on stand beside it.
            if (_plan.Rift == Rifts.RiftKind.Still)
            {
                if (_hazardRoot != null)
                    foreach (Transform child in _hazardRoot) Destroy(child.gameObject);
                Hazards.RoomWalls.Apply(null, _hazardRoot);
                _spire = null;
                ResetRounds();
                _platform = PlatformKind.None;
                OpenRiftOnFloor();
                _spawning = false;
                yield break;
            }

            // A PUZZLE FLOOR has no wave and no hazards - pits under the stones would make every
            // step a second question. Its fight, if it comes to one, is built by AdjacentRoom.
            // Read once and spent, whatever the floor turns out to be - it is this floor's answer.
            bool givenUp = _resumeGivenUp;
            _resumeGivenUp = false;
            if (_plan.Category == Rifts.FloorCategory.Puzzle)
            {
                // A puzzle given up (or failed) before the run was left is not offered again: the
                // floor is its adjacent room's fight now. The puzzle is still drawn, so the
                // planner remembers its kind as it did the first time.
                if (givenUp)
                {
                    _planner?.PickPuzzle(_floor);
                    MarkPuzzleGivenUp();
                    yield return BuildFight(token);
                    yield break;
                }
                if (_hazardRoot != null)
                    foreach (Transform child in _hazardRoot) Destroy(child.gameObject);
                Hazards.RoomWalls.Apply(null, _hazardRoot);
                BuildPuzzleRoom();
                _spawning = false;
                yield break;
            }

            yield return BuildFight(token);
        }

        /// <summary>
        /// The floor's room and fight: hazards, then the boss or the wave. Split out of NextFloor
        /// so a puzzle floor's ADJACENT ROOM builds exactly the fight the floor would have had.
        /// Expects _spawning set by the caller; clears it.
        /// </summary>
        IEnumerator BuildFight(int token)
        {
            // Room layout is rerolled fresh every floor, the same "a fresh room each floor" idea
            // the enemy wave already lives by - last floor's columns/fields/lava are cleared
            // first, since unlike enemies they never clear themselves out on their own.
            // Which boss, decided once per floor before the room is built - every boss brings its own
            // room and the floor's usual hazards would argue with it: Medusa a ring of pillars, the
            // Wreathe eight slices round a safe centre that must be open ground to step.
            var bossKind = IsBossFloor(_floor) ? _planner.BossFor(_floor) : Bosses.BossKind.Wreathe;
            bool ownRoom = IsBossFloor(_floor) && (bossKind == Bosses.BossKind.Medusa || bossKind == Bosses.BossKind.Wreathe
                                                   || bossKind == Bosses.BossKind.Viriditas || bossKind == Bosses.BossKind.Mercurius
                                                   || bossKind == Bosses.BossKind.Icarus || bossKind == Bosses.BossKind.Fortuna
                                                   || bossKind == Bosses.BossKind.Colossus || bossKind == Bosses.BossKind.Alkahest
                                                   || bossKind == Bosses.BossKind.Manticore || bossKind == Bosses.BossKind.Darwin);

            if (_hazardRoot != null)
            {
                foreach (Transform child in _hazardRoot) Destroy(child.gameObject);
            }
            if (ownRoom) _spire = null;

            // The wave is decided BEFORE the room (its own seeded System.Random, so this is the
            // same wave it always was): a floor that fields a Turret - or a Red Rift, whose guard
            // may be one - is owed a column to hide behind; a floor whose pool needs ROUNDS may be
            // a platform floor (GameBootstrap.Platforms), which brings its own room.
            ResetRounds();
            var wave = IsBossFloor(_floor) ? null : ComposeWave(_floor);
            _platform = PlatformFor(_floor, wave);
            var platformRoom = PlatformShape(_floor);
            if (platformRoom == null) _platform = PlatformKind.None;

            // The room's SHAPE first: everything placed after this - pits, columns, the spire, the
            // wave's arrival points, a Rift - asks Arena.OnFloor, so the walls must already be in
            // the mask. Never on a boss floor: every boss is built round the open rectangle.
            // The PIT PIECES are laid into it before it is built (Hazards.PitPieces): a piece may
            // bring its own wall, crack or chasm, and the chasm stones come only against a wave
            // that is mostly ranged - which is why the wave is composed first.
            var room = IsBossFloor(_floor) ? null : platformRoom ?? _planner?.ShapeFor(_floor);
            Hazards.PitPieces.Plan pitPlan = null;
            if (!IsBossFloor(_floor))
            {
                pitPlan = Hazards.PitPieces.Lay(room, new Hazards.PitPieces.Context
                {
                    Floor = _floor,
                    Seed = _planner != null ? _planner.PitSeed(_floor) : UnityEngine.Random.Range(int.MinValue, int.MaxValue),
                    RangedWave = wave != null && wave.RangedShare > Tuning.Hazards.StonesRangedShare,
                    EdgeWater = Art.Biomes.Biome.EdgeIsWater,
                    Lift = _platform == PlatformKind.Lift,
                    Bridge = _platform == PlatformKind.Bridge,
                });
                room = pitPlan.Shape;
            }
            Hazards.RoomWalls.Apply(room, _hazardRoot);

            bool needsCover = wave != null && (_plan.Rift == Rifts.RiftKind.Red || wave.Fields(EnemyKind.Turret));

            Hazards.EdgePieces.Clear();   // last floor's pillars no longer steer arrivals
            Hazards.Waking.Clear();       // nor do last floor's sleeping pits wait on this one's wave
            if (_hazardRoot != null && !ownRoom)
            {
                bool hurt = _player.Health.Current < _player.Health.Max - 0.5f;
                bool worn = _profile.Wear.Condition01(_profile.Gear, Art.Gear.SlotKind.Armor,
                                                      _player.Stats?.Armor ?? 0f) < 0.995f;
                _spirePool = 0f;   // set once the wave is queued; 0 holds the spire down
                bool circle = CircleDue();
                _spire = HazardBuilder.Populate(_floor, Arena.HalfExtents, _player.transform, _hazardRoot,
                                                spireAllowed: !IsBossFloor(_floor) && _platform == PlatformKind.None, hurt, worn,
                                                stormAllowed: !IsBossFloor(_floor), circle: circle,
                                                needsCover: needsCover, pitPlan: pitPlan);
                _circle = HazardBuilder.LastRing;
                // Height at the room's edges (Hazards.EdgePieces) - not on a platform's own ground.
                if (_platform == PlatformKind.None)
                    Hazards.EdgePieces.Lay(_hazardRoot, _planner != null ? _planner.SceneSeed(_floor) : _floor,
                                           _spire != null ? (Vector2?)_spire.transform.position : null,
                                           _circle != null ? (Vector2?)_circle.transform.position : null);
                // Set dressing last, round everything placed - a picture only (Art.Biomes.Decor).
                Art.Biomes.Nigredo.PlaceCrystals(_arenaRoot, _planner != null ? _planner.SceneSeed(_floor) : _floor);
                Hazards.FloorRegions.Lay(_hazardRoot, _planner != null ? _planner.SceneSeed(_floor) : _floor,
                                         _spire != null ? (Vector2?)_spire.transform.position : null,
                                         _circle != null ? (Vector2?)_circle.transform.position : null);
                Art.Biomes.Decor.Dress(_hazardRoot, (_planner != null ? _planner.SceneSeed(_floor) : _floor) + 101,
                                       Arena.HalfExtents, _spire != null ? (Vector2?)_spire.transform.position : null,
                                       _circle != null ? (Vector2?)_circle.transform.position : null);
                if (_circle != null)
                    _hud?.Flash("a transmutation circle is drawn  -  land or take three blows inside it, then use it");
            }

            // A BOSS FLOOR IS THE BOSS AND NOTHING ELSE. Adding a wave underneath it would put a
            // pack of chasers between the player and a fight whose whole subject is where they are
            // standing - the hazard phase is unreadable with something else pushing you around,
            // and the stun window would be spent fighting minions instead of the boss.
            if (IsBossFloor(_floor))
            {
                SpawnBoss(bossKind);
                BeginLedgerFloor();
                _spawning = false;
                yield break;
            }

            // THE WAVE IS A BUDGET - see Enemies.WaveComposer. The floor's effective-HP pool is
            // spent on a random mix of every kind the floor has unlocked: which mix is the seed's,
            // how much killing it takes is the pool's. It replaced a count with each kind
            // subtracted from it in turn, which starved every kind introduced late - floors from
            // about 35 down were thirteen Ranged and a Chaser.
            Debug.Log($"[Floor] {Enemies.FloorDifficulty.Describe(_floor)} | pool {wave.Pool:0} ehp, " +
                      $"{wave.Spawns.Count} bodies: {wave.Roster()}");

            // Every enemy this floor will ever field is decided now and queued rather than spawned
            // outright - the on-screen cap is PRESSURE (WaveComposer.Fits), so a swarm fits a dozen
            // and elites arrive two or three at a time. Only the ACTUAL position is deferred (a
            // closure evaluated at spawn time), so a body that trickles in three kills later still
            // places against the player's CURRENT spot rather than one frozen when the floor started.
            _spawnQueue.Clear();
            Func<Vector2> groupAnchor = null;
            var groupNow = Enemies.WaveGroupId.None;
            int groupIndex = 0;
            Func<Vector2> packAnchor = null;
            int packNow = 0, packIndex = 0;
            foreach (var s in wave.Spawns)
            {
                var place = PlacementFor(s.Kind);
                // A DESIGNED GROUP arrives together (Tuning.WaveGroups): one arrival point, chosen when
                // its first member comes in, the rest round it.
                if (s.Group != Enemies.WaveGroupId.None)
                {
                    if (s.Group != groupNow) { groupNow = s.Group; groupAnchor = GroupAnchor(s.Group); groupIndex = 0; }
                    var anchor = groupAnchor;
                    int i = groupIndex++;
                    place = () => NearGroup(anchor(), i);
                }
                // A DROSS PACK arrives the same way (Tuning.Dross): one point at the edge, the rest round it.
                else if (s.Pack != 0)
                {
                    if (s.Pack != packNow)
                    {
                        packNow = s.Pack; packIndex = 0;
                        Vector2? at = null;
                        packAnchor = () => at ??= RandomEdgePoint();
                    }
                    var anchor = packAnchor;
                    int i = packIndex++;
                    place = () => NearGroup(anchor(), i);
                }
                _spawnQueue.Enqueue(new PendingSpawn(s.Kind, s.Elite, place, s.Affix, s.Dross));
            }
            if (wave.Group != Enemies.WaveGroupId.None) Debug.Log($"[Floor] group: {wave.Group}");
            SplitRounds();

            // The whole wave is decided: the spire rises against its cost (see TickSpire).
            _spirePool = wave.Spent;
            _spireKilled = 0f;
            _spireRaised = false;
            // The room starts calm; its fire and spikes wake as the wave falls (Hazards.Waking).
            Hazards.Waking.Begin(_planner != null ? _planner.SceneSeed(_floor) : _floor);

            // Fill up to the on-screen cap now; whatever's left waits in _spawnQueue and is
            // drained one at a time by HookDeath's Died handler as slots open.
            while (NextSpawnFits())
            {
                if (token != _runToken || _player == null) { _spawning = false; yield break; }
                // The first wave is in the room before the player is noticed (EnemyController's
                // Idle partial); bodies that trickle in later arrive alert.
                // The entry grace: nothing starts an attack for a moment after the floor's first
                // body arrives (EnemyController.EntryGraceUntil) - the player is never hit before
                // they could have moved.
                if (EnemyController.EntryGraceUntil < Time.time + 0.01f && _floorSpawns == 0)
                    EnemyController.EntryGraceUntil = Time.time + Tuning.Enemy.EntryGraceSeconds;
                var first = SpawnQueuedEnemy();
                if (first != null && Tuning.Idle.Enabled && !Exchange.LedgerWorld.NoUnaware) first.BeginUnaware();   // Vigilant
                // Realtime for the same reason as the wait above, and it would have deadlocked
                // here next had only that one been fixed.
                yield return new WaitForSecondsRealtime(0.12f);
            }

            // The Gates floor's next round, in view on the terraces from the start.
            yield return PreviewGatedRound(token);

            // The first wave is in: the clear is timed from here (scaled time, so a pause or
            // the door's fade is not counted), and a Collapsing Rift's clock starts with it.
            _fightStart = Time.time;
            BeginLedgerFloor();
            if (_plan.Rift == Rifts.RiftKind.Collapsing) OpenCollapsingRift();
            if (_plan.Rift == Rifts.RiftKind.Red) OpenRedRift();

            _spawning = false;
        }

        /// <summary>A floor's fight begins: the ledger's per-floor memories start again, and the
        /// hazards it draws are priced at this floor's depth like every other hazard.</summary>
        void BeginLedgerFloor()
        {
            Hazards.ProjectionLines.DamageScale = Enemies.FloorDifficulty.Damage(_floor);
            _player?.Effects?.OnFloorStarted();
            _player?.Resource?.SpellArsenal?.FloorStartPerk(_player.Resource);   // Tin III
        }

        /// <summary>Floors a captured spire's boon still has to run past its own (Lodestone).</summary>
        int _floorBoonFloorsLeft;

        // ---------------------------------------------------------------- transmutation circles

        Hazards.TransmutationRing _circle;

        /// <summary>
        /// Whether THIS floor draws a transmutation circle (the user's rules, 2026-10-05). Only
        /// while the run holds a Nigredo, and only on a combat floor: if the next Rift is RED, the
        /// circle is on that Red Rift's floor; otherwise on the LAST combat floor before the next
        /// Rift - walking back past a boss or a puzzle floor to the one before it. A player who
        /// only became eligible after that floor passed waits for the Rift after.
        /// </summary>
        bool CircleDue()
        {
            if (DoorsOn) return false;   // the circle is a door's
            if (_planner == null || !Modifiers.HoldsNigredo || !Modifiers.CanTransmute) return false;
            if (IsBossFloor(_floor) || _plan.Category == Rifts.FloorCategory.Puzzle) return false;
            return CircleFloorFrom(_floor) == _floor;
        }

        int CircleFloorFrom(int floor)
        {
            var plans = new List<Rifts.FloorPlan> { _plan };
            plans.AddRange(_planner.PeekAhead(floor, 30));
            int searchFrom = floor;
            for (int i = 0; i < plans.Count; i++)
            {
                var rift = plans[i];
                if (rift.Rift == Rifts.RiftKind.None) continue;
                int candidate = -1;
                if (rift.Rift == Rifts.RiftKind.Red) candidate = rift.Floor;
                else
                    for (int j = i - 1; j >= 0 && plans[j].Floor >= searchFrom; j--)
                        if (plans[j].Category == Rifts.FloorCategory.Combat && plans[j].Rift == Rifts.RiftKind.None)
                        { candidate = plans[j].Floor; break; }
                if (candidate >= searchFrom) return candidate;
                searchFrom = rift.Floor + 1;   // too late for this Rift: wait for the next one
            }
            return -1;
        }

        /// <summary>A combat contact for the circle: a landed swing or throw, or a blow taken.</summary>
        void CircleContact() => _circle?.Contact();

        /// <summary>
        /// Polled while playing. LIT, the circle waits for the player (the user's call, 2026-11-07):
        /// standing in it, USE opens the Albedo screen - always, one Nigredo or several - and backing
        /// out leaves it lit until the floor is left. A Rift's own USE wins where the two overlap.
        /// </summary>
        void TickCircle()
        {
            if (_circle == null || !_circle.Ready) return;
            if (_circle.JustLit()) _hud?.Flash("the circle is lit  -  stand in it and use it to transmute");
            if (!_circle.PlayerInside || TransmuteScreen.IsOpen) return;
            if (_rift != null && _rift.Usable && _rift.PlayerInside) return;
            Controls.OfferUse("TRANSMUTE");
            if (!Controls.InteractTapped) return;

            var nigredos = Modifiers.Nigredos();
            if (nigredos.Count == 0) { _circle.Complete(); return; }
            TransmuteScreen.Show(_canvas.transform, nigredos, Modifiers, cost => Transmute(cost ?? nigredos[0]),
                                 cancelled: () => { });
        }

        void Transmute(Exchange.ExchangeEntry cost)
        {
            var albedo = Modifiers.Transmute(cost);
            ApplyLedgerToPlayer();
            _circle?.Complete();
            OfferEvolution(null);   // a circle is one of the two places a form may evolve
            if (albedo != null)
            {
                int left = Tuning.Exchange.TransmutationsPerRun - Modifiers.TransmutedCount;
                _hud?.Flash($"{cost.Name} transmuted  -  {albedo.Name}: {albedo.Effect}  " +
                            (left > 0 ? $"({left} circle{(left == 1 ? "" : "s")} left this run)" : "(the last circle this run)"));
                Debug.Log($"[Circle] {cost.Name} -> {albedo.Name} on floor {_floor}");
            }
        }

        /// <summary>
        /// The wave for <paramref name="floor"/>, from the planner's seed. The ONE place a wave
        /// is composed - BuildFight and the Augury preview both call it, so what the preview
        /// shows is what arrives.
        /// </summary>
        Enemies.Wave ComposeWave(int floor)
        {
            // BOOSTER: gated on ACCOUNT progression, not floor depth - see Tuning.Enemy's own
            // notes. BestFloor is "how far has this character ever proven they can go", so a
            // brand-new account's early floors stay exactly as tuned.
            // The Short Descent has its own window for it (Tuning.Waves.ShortBooster*: after the
            // second band's kinds are met, up to the avatar).
            bool boosterEligible = _profile != null
                                 && _profile.BestFloor >= Tuning.Enemy.BoosterUnlockBestFloor
                                 && (Core.RunFormat.Short
                                     ? floor >= Tuning.Waves.ShortBoosterFromFloor && floor <= Tuning.Waves.ShortBoosterToFloor
                                     : Core.RunFormat.Depth(floor) <= Tuning.Enemy.BoosterMaxFloor);
            int seed = _planner != null ? _planner.WaveSeed(floor)
                                        : UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            return Enemies.WaveComposer.Compose(floor, seed, floor % EliteEveryNFloors == 0, boosterEligible);
        }

        /// <summary>Where a kind arrives. The stationary kinds are placed anywhere on the floor,
        /// never walked in from the edge - they never have to close a gap to matter.</summary>
        Func<Vector2> PlacementFor(EnemyKind kind) => kind switch
        {
            EnemyKind.Turret   => () => RandomFloorPoint(Tuning.Enemy.TurretMinPlayerDistance),
            EnemyKind.Gargoyle => () => RandomFloorPoint(Tuning.Enemy.GargoyleMinPlayerDistance),
            EnemyKind.Booster  => () => RandomFloorPoint(Tuning.Enemy.BoosterMinPlayerDistance),
            EnemyKind.Bubbles  => () => RandomFloorPoint(Tuning.Enemy.BubblesMinPlayerDistance),
            _                  => () => RandomEdgePoint(),
        };

        /// <summary>A designed group's arrival point, decided once when its first member comes in:
        /// anywhere on the floor for a group holding a kind that never walks in, else the edge.</summary>
        Func<Vector2> GroupAnchor(Enemies.WaveGroupId id)
        {
            Vector2? at = null;
            bool onFloor = Enemies.WaveGroups.PlacedOnFloor(id);
            float min = Mathf.Max(Tuning.Enemy.TurretMinPlayerDistance,
                                  Mathf.Max(Tuning.Enemy.GargoyleMinPlayerDistance, Tuning.Enemy.BubblesMinPlayerDistance));
            return () => at ??= onFloor ? RandomFloorPoint(min) : RandomEdgePoint();
        }

        /// <summary>A group's member <paramref name="index"/> round its arrival point - the first on
        /// it, the rest on a turning spiral within Tuning.WaveGroups.Spread, on standing floor.</summary>
        Vector2 NearGroup(Vector2 anchor, int index)
        {
            if (index == 0) return anchor;
            float a = index * 2.4f, r = Tuning.WaveGroups.Spread * Mathf.Min(1f, 0.6f + 0.2f * index);
            var p = anchor + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (HasRegion && !InRegion(p)) return anchor;
            return Arena.OnFloor(p, 0.6f) ? p : Arena.NearestFloor(p, 0.6f);
        }

        /// <summary>
        /// Whether the queue's next body may come on screen now: the PRESSURE of what is alive
        /// plus its own under the floor's cap (Enemies.WaveComposer.Fits). Strictly in queue
        /// order - an elite at the head waits for room rather than letting cheaper bodies past.
        /// Everything alive counts, Red Rift guards included.
        /// </summary>
        bool NextSpawnFits()
        {
            if (_spawnQueue.Count == 0) return false;
            var next = _spawnQueue.Peek();
            float pressure = 0f;
            int bodies = 0;
            foreach (var e in _alive)
            {
                if (e == null) continue;
                pressure += Enemies.WaveComposer.Pressure(e.Kind, e.Elite, e.Affix, e.Dross);
                bodies++;
            }
            return Enemies.WaveComposer.Fits(new Enemies.WaveSpawn(next.Kind, next.Elite, affix: next.Affix, dross: next.Dross),
                                             pressure, bodies, _floor);
        }

        /// <summary>Dequeues and spawns one PendingSpawn. Caller's job to have already checked
        /// there's room (NextSpawnFits).</summary>
        EnemyController SpawnQueuedEnemy()
        {
            var next = _spawnQueue.Dequeue();
            var e = EnemyFactory.Spawn(next.Position(), next.Kind, _floor, _player.transform, _enemyRoot,
                                       elite: next.Elite, affix: next.Affix, dross: next.Dross);
            e.RollIndex = _floorSpawns++;   // the queue's order - the seed's, not the fight's
            Harden(e);
            HookDeath(e);
            _alive.Add(e);
            return e;
        }

        /// <summary>
        /// The <see cref="Tuning.Testing.PracticeDummy"/> target: a normal enemy with everything
        /// that would interrupt an animation study switched off.
        ///
        /// Kinematic rather than merely high-poise, because a dynamic body still drifts under a
        /// pull finisher; and its health is huge rather than Immune, because Immune makes attacks
        /// MISS - no flash, no hit event - and the hit feedback is half of what is being judged.
        /// </summary>
        void SpawnPracticeDummy()
        {
            if (_player == null) return;

            var pos = (Vector2)_player.transform.position
                      + Vector2.right * Tuning.Testing.DummyDistance;
            var e = Enemies.EnemyFactory.Spawn(pos, EnemyKind.Bomb, 1, _player.transform, _enemyRoot);
            e.name = "PracticeDummy";
            e.Damage = 0f;
            e.MoveSpeed = 0f;
            e.AttackRange = 0f;

            var hp = e.GetComponent<Combat.Health>();
            hp.Configure(1e9f);
            hp.Poise = 1f;

            var rb = e.GetComponent<Rigidbody2D>();
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;

            // Deliberately NOT added to _alive: the floor-clear check counts that list, and a
            // target that never dies would otherwise keep the floor permanently unfinished
            // while every other system believed a fight was still in progress.
            Debug.Log("[Convergence] PRACTICE DUMMY mode - one immortal target, no waves. " +
                      "Tuning.Testing.PracticeDummy = false to restore normal play.");
        }

        /// <summary>
        /// Floor cleared: heal, a random moveset, or repair. The moveset card is offered only
        /// when there is actually one to give - at the cap, or with every moveset already drawn,
        /// it shows as unavailable rather than burning the pick.
        /// </summary>
        /// <summary>
        /// Floor cleared. The exchange row goes up FIRST and dissolves into the floor reward.
        ///
        /// That order is the design: the reward is a gift, the exchange is a bargain, and a
        /// bargain read after you have already been handed something free stops being a decision.
        /// </summary>
        void OfferFloorReward()
        {
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.FloorClear);
            _rewardTaken = true;
            // The run clock stops at the clear - the menus after it are off it (Core.RunClock).
            Clock.CloseAttempt();
            Exchange.LedgerMeter.FloorCleared(_floor);
            Chain.Service.Telemetry.FloorCleared(_floor, _plan.Category.ToString(), _plan.Rift.ToString(),
                Art.Biomes.Biome.Current.ToString(), Clock.Seconds,
                _player != null && _player.Health != null ? _player.Health.Current / Mathf.Max(1f, _player.Health.Max) : 0f);

            // The spire sinks into the floor, taken or not - see Spire.Sink.
            if (_spire != null) _spire.Sink();
            // An unlit transmutation circle fades with the fight; its Nigredo waits for another. A LIT
            // one stays until the floor is left - it is the player's to use (TickCircle).
            if (_circle != null && !_circle.Spent && !_circle.Ready) { _circle.Fade(); _circle = null; }
            // No enemies left: the storm stops forming and its funnels die away, harmless.
            TornadoStorm.CalmAll();

            // The stake's gate. Counted as a CLEARED floor here rather than read off _floor at run
            // end, because _floor is the floor the run ended ON, which a death leaves uncleared -
            // and whatever system ends a run extracted, a floor cleared is a floor cleared.
            if (!_stakeGateCleared && _profile.StakeGateFloor > 0 && _floor >= _profile.StakeGateFloor)
            {
                _stakeGateCleared = true;
                _hud?.Flash("stake gate cleared  -  extract to claim the matching piece");
                Debug.Log($"[Stake] gate floor {_profile.StakeGateFloor} cleared");
            }

            // The exit door goes up HERE rather than after the deal/reward flow finishes - it
            // used to spawn only once ApplyFloorReward ran, so the player never saw it until both
            // screens had already come and gone. GamePause holds timeScale for the whole exchange
            // + reward flow (see ExchangeScreen/FloorRewardScreen's own Hold/Release), so spawning
            // it early costs nothing: nobody can walk anywhere until the screens release the
            // pause, but the door is standing there the moment the floor actually cleared instead
            // of popping in afterward.
            // THE SHORT DESCENT ENDS ON ITS FINAL FLOOR (SHORT-DESCENT.md): no door, no deal, no
            // reward - its box is paid and every box secured (RollFloorDrop), then the run ends as an
            // extraction. The avatar's dialogue and a cut scene go here when built. Classic carries on.
            bool runEnds = Core.RunFormat.Short && _floor >= Core.RunFormat.EndFloor;
            if (!runEnds && !DoorsOn) OpenFloorDoor();   // the two doors stand once the reward is answered
            RollFloorDrop();
            int lying = GroundGearCount();
            if (lying > 0)
                _hud?.Flash(lying == 1 ? "a piece of gear is still on the floor"
                                       : $"{lying} pieces of gear are still on the floor");
            SettleFloorRift();
            StandMetalRift();   // Alchemy: the run's metal Rift, on the floors it planned
            StandSynthesisTear();   // Alchemy: a synthesis on boss floors and beside a metal Rift
            if (runEnds && Core.RunFormat.Showcase)
            {
                // THE SHOWCASE ends through its Blue Rift (FloorPlanner plans it on the last floor):
                // no door, so the tear is the only way on, and extracting there opens the closing
                // card (OpenRift). The clock's last floor closes now, as the Short Descent's does.
                SaveRun(Chain.RunStage.Cleared, pending: 0);
                _hud?.Flash("the Rift is open - step through to leave the tower");
                _riftHintRun = _runToken;
                return;
            }
            if (runEnds)
            {
                SaveRun(Chain.RunStage.Cleared, pending: 0);   // the run clock's last floor closes (the service times it)
                Debug.Log($"[Run] floor {_floor} cleared - the {Core.RunFormat.WireName} run is complete");
                ShowEnding();
                return;
            }

            // Floor-clear costs settle FIRST, so the exchange row is read against the health you
            // actually have left rather than the health you had a moment before Toll took its cut.
            // The ledger's own counters move with the floor (Withering, Viriditas, Senescence).
            if (_player != null) _player.Effects?.OnFloorCleared();
            // Each boss puts one charge back in the phial (Tuning.Phial).
            if (IsBossFloor(_floor)) _player?.Phial?.AddCharge();
            // TWISTED (a brand): spent on the mini-boss it strengthened.
            if (IsBossFloor(_floor) && !Core.RunFormat.IsAvatarFloor(_floor) && Modifiers.StacksOf("co_twisted") > 0)
                Modifiers.Fulfil("co_twisted");
            Modifiers.FloorCleared();
            ApplyLedgerToPlayer();

            // Mend: worn gear knits a little back together every floor (Corrosion halves it).
            if (_player != null && _player.Stats.Mend > 0f)
                _profile.Wear.Repair(_profile.Gear, _player.Stats.Mend / 100f * Modifiers.Current.RepairMul,
                                     _player.Stats.Armor);

            // THE CLEAR'S SNAPSHOT: what the clear itself paid is now the run's, and a resume from
            // here comes back to this room with the deal and the reward still to come - asked of
            // the same seeds, so they are the same deal and the same rings.
            SaveRun(Chain.RunStage.Cleared, pending: 2);
            if (DoorsOn) DropReward();
            else OfferDeal();
        }

        /// <summary>
        /// THE SHORT DESCENT's ending (UI.EndingScreen): the final avatar's words, the light, the
        /// card - then the run ends as an extraction. Skippable; the run is already written down as
        /// cleared, so a tab closed during it is finished by the resume (ResumeClearedRoom).
        /// </summary>
        void ShowEnding()
        {
            var ending = GetComponent<UI.EndingScreen>();
            if (ending == null) ending = gameObject.AddComponent<UI.EndingScreen>();
            int token = _runToken;
            ending.Show(_canvas.transform, Core.Narrative.FinalAvatarWords, Clock.Seconds, () =>
            {
                if (token == _runToken && _state == State.Playing) EndRun(survived: true);
            });
        }

        /// <summary>
        /// The deal after a clear, when the floor has one, then the reward - from OfferFloorReward,
        /// or from a resume into a cleared room whose deal was still waiting.
        /// </summary>
        void OfferDeal()
        {
            // Scrying Glass. Read HERE, after SettleFloorRift: the floor below's plan depends on
            // whether this floor's Rift was reached, and nothing between now and the door moves it.
            string scry = Modifiers.StacksOf("scrying_glass") > 0 ? ScryNextFloor() : null;
            if (scry != null) Debug.Log($"[Exchange] Scrying Glass: {scry}");

            // A deal after the first floor and every second floor after it (50 a run) - see
            // Tuning.Exchange.DealEvery. Drawn from the run's seed for this floor, so a restart
            // meets the same deals.
            // THE BRAND DEAL (Phase 4): after a mini-boss, one unrefusable pair - a form against a
            // brand - whether or not the floor would have had an ordinary deal.
            bool brand = Exchange.ExchangeOffers.BrandDealAfter(_floor) && _floor < Core.RunFormat.EndFloor;
            if ((!Exchange.ExchangeOffers.DealAfterInRun(_floor) && !brand) || _planner == null)
            {
                if (scry != null) _hud?.Flash(scry);
                OfferFloorRewardCards();
                return;
            }
            // After a BOSS, a form held with its catalyst may evolve first (Phase 5).
            if (Core.RunFormat.Depth(_floor) > 0 && Rifts.FloorPlanner.IsBossFloor(_floor) && !_evolutionAsked
                && Modifiers.Evolvable().Count > 0)
            {
                _evolutionAsked = true;
                OfferEvolution(OfferDeal);
                return;
            }
            _evolutionAsked = false;
            var offer = brand
                ? Exchange.ExchangeOffers.BuildBrand(Modifiers, new System.Random(_planner.DealSeed(_floor)))
                : Exchange.ExchangeOffers.Build(Modifiers, _floor, new System.Random(_planner.DealSeed(_floor)));
            if (brand) _hud?.Flash(offer.Pairs.Count > 0 && offer.Pairs[0].Boon != null && offer.Pairs[0].Boon.IsConcord
                                       ? "a brand deal - a Concord against a rule" : "a brand deal - one pair, a form against a rule");
            if (offer.Pairs.Count == 0)
            {
                if (scry != null) _hud?.Flash(scry);
                OfferFloorRewardCards();
                return;
            }

            // Transmuter's Eye. The reward is rolled ONCE, here, and the same roll is both
            // previewed and later handed to the reward screen - a preview that re-rolled would
            // be a lie, and is the obvious way to get this wrong.
            _pendingReward = RollFloorReward(_rewardRerolls);
            string preview = RingsAfter(_floor) && Modifiers.StacksOf("transmuters_eye") > 0
                ? $"next: {string.Join(" / ", System.Linq.Enumerable.Where(new[] { _pendingReward.Arts[0]?.DisplayName, _pendingReward.Arts[1]?.DisplayName }, n => n != null))}" +
                  $"  or  {RestoreText(_pendingReward.Restore, _pendingReward, 0)}  or  {RestoreText(_pendingReward.Second, _pendingReward, 0)}"
                : null;

            // Oracle: each slate shows the deal that would follow it - built on a copy of the ledger
            // with the seed the real one will use.
            var oracle = !brand && Modifiers.StacksOf("oracle") > 0
                ? Exchange.ExchangeOffers.PreviewNext(Modifiers, offer, _floor, f => _planner.DealSeed(f))
                : null;

            int token = _runToken;
            // The deal is answered: a resume from here shows only the reward.
            void Answered()
            {
                if (token != _runToken || _state != State.Playing) return;
                SaveRun(Chain.RunStage.Cleared, pending: 1);
                OfferFloorRewardCards();
            }
            ExchangeScreen.Show(_canvas.transform, offer, Modifiers, _floor, preview, pair => TakeDeal(offer, pair, Answered), scry, oracle);
        }

        /// <summary>A deal answered on the scales: the pair taken (an Art form's socket asked first), or refused, then
        /// <paramref name="Answered"/>.</summary>
        void TakeDeal(Exchange.ExchangeOffer offer, Exchange.ExchangePair pair, System.Action Answered)
        {
                Chain.Service.Telemetry.Deal(_floor, pair?.Boon?.Id, pair?.Cost?.Id, offer.Pairs.Count);
                if (pair != null)
                {
                    // An ART form is inscribed on the rotation socket the player picks, and its
                    // socket cost goes on the same socket (EXCHANGE.md 5.3). Must be answered.
                    if (pair.Boon != null && pair.Boon.Slot == Exchange.FormSlot.Art && _player != null && _player.Slots.Count > 0)
                    {
                        AskSocket(pair.Boon, socket => { TakePair(pair, socket); Answered(); });
                        return;
                    }
                    TakePair(pair, -1);
                }
                else
                {
                    if (offer.CanRefuse) Modifiers.Refuse();
                    Debug.Log($"[Exchange] refused ({Modifiers.RefusalsLeft} refusals left)");
                    // A refusal may also take a form out of a stacked slot - the refusal and the
                    // deal are its price (the user's call, 2026-10-20).
                    var removable = offer.CanRefuse ? Modifiers.RemovableForms() : null;
                    if (removable != null && removable.Count > 0)
                    {
                        AskRemoval(removable, Answered);
                        return;
                    }
                }
                Answered();
        }

        /// <summary>
        /// The OATHS' line on the HUD (Phase 4): each sworn oath and how far along it is - and the
        /// moment one is fulfilled, said once.
        /// </summary>
        string OathLine()
        {
            var done = Modifiers.LastFulfilled;
            if (done != null)
            {
                Modifiers.ClearLastFulfilled();
                _hud?.Flash($"OATH KEPT · {done.Name}");
            }
            string line = _player != null && _player.Effects != null ? _player.Effects.GrowthLine : null;   // Kindling, Swell
            if (Modifiers.StacksOf("blood_debt") > 0)
                line = (line != null ? line + "      " : "") + $"BLOOD DEBT  {Mathf.FloorToInt(Modifiers.OathProgress("blood_debt"))} / {Tuning.Exchange.BloodDebtWorth:0}";
            if (Modifiers.StacksOf("unbloodied") > 0)
                line = (line != null ? line + "      " : "") + "UNBLOODIED  clear a floor unhit";
            return line;
        }

        bool _evolutionAsked;

        /// <summary>
        /// EVOLUTION (Phase 5): every form held with its catalyst may grow into its evolution - asked
        /// after a circle's transmutation and after a boss. Declining keeps it for the next chance.
        /// </summary>
        void OfferEvolution(System.Action then)
        {
            var ready = Modifiers.Evolvable();
            if (ready.Count == 0) { then?.Invoke(); return; }
            var answers = new List<(string, string)>();
            foreach (var evo in ready)
                answers.Add(($"{Exchange.ExchangeCatalog.Get(evo.EvolvesFrom)?.Name}  >>  {evo.Name}", evo.Effect));
            // The process NAMED, never explained (the user's calls, 2026-10-21).
            Choices.Show(_canvas.transform, "CAUDA PAVONIS", "",
                         answers, i =>
                         {
                             var evo = ready[i];
                             Modifiers.Evolve(evo);
                             ApplyLedgerToPlayer();
                             _hud?.Flash($"CAUDA PAVONIS · {evo.Name}");
                             Debug.Log($"[Exchange] evolved {evo.EvolvesFrom} into {evo.Id}");
                             then?.Invoke();
                         }, "Not now", then);
        }

        /// <summary>A pair taken: boon first (so a cost reshaping the next offer can't be undone by a
        /// boon in the same breath), then the cost; a form and a socket cost inscribed where they go.</summary>
        void TakePair(Exchange.ExchangePair pair, int socket)
        {
            if (pair.Boon != null) { Modifiers.Take(pair.Boon); Modifiers.Inscribe(pair.Boon, socket); }
            if (pair.Cost != null) { Modifiers.Take(pair.Cost); Modifiers.Inscribe(pair.Cost, socket); }
            ApplyLedgerToPlayer();
            // A UNION formed by this take (two opposite humours held level) is announced.
            var union = Modifiers.LastUnion;
            if (union != null) _hud?.Flash($"UNION · {union.Name}");
            Debug.Log($"[Exchange] took {pair.Boon?.Name ?? "nothing"} / {pair.Cost?.Name ?? "nothing"}" +
                      (socket >= 0 ? $" on socket {socket}" : ""));
        }

        UI.ChoiceList Choices
        {
            get
            {
                if (_choices != null) return _choices;
                _choices = GetComponent<UI.ChoiceList>();   // never ?? - a missing component isn't C# null
                if (_choices == null) _choices = gameObject.AddComponent<UI.ChoiceList>();
                return _choices;
            }
        }
        UI.ChoiceList _choices;

        /// <summary>Which art of the rotation an Art form is inscribed on - each with the forms
        /// already there and what every one would run at once this joins.</summary>
        void AskSocket(Exchange.ExchangeEntry form, System.Action<int> onPick)
        {
            var answers = new List<(string, string)>();
            // Only the sockets it fits (the overhaul): a role form on an art of its role, a weight form
            // on its weight, a class form on the arts it names.
            var sockets = new List<int>();
            for (int i = 0; i < _player.Slots.Count; i++) if (Modifiers.SocketFits(form, i)) sockets.Add(i);
            if (sockets.Count == 0) for (int i = 0; i < _player.Slots.Count; i++) sockets.Add(i);
            foreach (int i in sockets)
            {
                var forms = Modifiers.FormsIn(Exchange.FormSlot.Art, i);
                string art = _player.Slots[i]?.DisplayName ?? "an art";
                string held = forms.Count == 0 ? "no forms yet - it runs at full strength"
                    : $"{string.Join(", ", forms.ConvertAll(f => f.Name))} - with this one, each runs at " +
                      $"{Mathf.RoundToInt(Exchange.RunModifiers.ShareFor(forms.Count + 1) * 100f)}%";
                answers.Add(($"{i + 1}.  {art}", held));   // numbered: one art can sit in two sockets
            }
            Choices.Show(_canvas.transform, $"Inscribe {form.Name}", "Which art carries it? Its burden goes on the same art.",
                         answers, k => onPick(sockets[k]));
        }

        /// <summary>After a refusal: take a form out of a stacked slot, or keep them all.</summary>
        void AskRemoval(List<Exchange.ExchangeEntry> removable, System.Action then)
        {
            var answers = new List<(string, string)>();
            foreach (var f in removable)
            {
                int socket = Modifiers.SocketOf(f.Id);
                string where = f.Slot == Exchange.FormSlot.Art && _player != null && socket >= 0 && socket < _player.Slots.Count
                    ? $"on {_player.Slots[socket]?.DisplayName}" : $"on your {f.Slot.ToString().ToLowerInvariant()}";
                answers.Add(($"Take out {f.Name}", where + " - gone for the run; the others there grow stronger"));
            }
            Choices.Show(_canvas.transform, "Take a form out?", "Your refusal can also take one form out of a slot that holds two or more.",
                         answers, i =>
                         {
                             Modifiers.RemoveForm(removable[i]);
                             Debug.Log($"[Exchange] took out {removable[i].Name}");
                             then();
                         }, "Keep them all", then);
        }

        /// <summary>
        /// What Scrying Glass shows: the floor below's kind, and its whole roster when it is a
        /// fight. Both come from the same calls that will BUILD that floor - FloorPlanner.Peek
        /// (the plan, drawn on a copy so nothing moves) and ComposeWave (the same seed) - so the
        /// preview cannot drift from what arrives. A boss is not named: which boss is a shuffle
        /// bag that a peek would have to draw from.
        /// </summary>
        string ScryNextFloor()
        {
            int next = _floor + 1;
            if (_planner == null || next > Core.RunFormat.EndFloor) return null;
            var plan = _planner.Peek(next);
            string rift = plan.Rift != Rifts.RiftKind.None ? $"  -  and a {plan.Rift} Rift" : "";
            return plan.Category switch
            {
                Rifts.FloorCategory.Boss   => $"below: a boss{rift}",
                Rifts.FloorCategory.Puzzle => "below: a puzzle",
                _                          => $"below: {ComposeWave(next).Roster()}{rift}",
            };
        }

        /// <summary>
        /// Push ledger values that are READ ONCE rather than polled - currently only max health,
        /// because Health clamps Current against Max and a maximum that moved every frame would
        /// fight that clamp.
        /// </summary>
        void ApplyLedgerToPlayer()
        {
            // Sealed Sands (a brand): the heat is read a tier ahead of the run clock.
            Core.RunClock.TierShiftSeconds = Modifiers.StacksOf("sealed_sands") > 0 ? Tuning.RunClock.TierSeconds : 0f;
            if (_player == null || _player.Health == null) return;

            float baseHp = _player.Resource != null && _player.Resource.Element == ElementType.Air
                    ? Tuning.Player.HpAir
                : _player.Resource != null && _player.Resource.Element == ElementType.Earth
                    ? Tuning.Player.HpEarth
                : Tuning.Player.HpFireWater;

            // Same shape as the initial Configure above: percentage on the element's baseline,
            // the ledger's percentage on top. If one moves, move both.
            float want = Mathf.Max(1f,
                Art.Gear.StatPercents.Apply(baseHp, _player.Stats?.MaxHp ?? 0f)
                * Modifiers.Current.MaxHpMul
                * (_player.Resource?.SpellArsenal?.BurdenMaxHealth ?? 1f));   // the Aura's burden (Alchemy)
            _player.Health.SetMax(want);

            // The wheel is the other value that is read once rather than polled. Derived from the
            // ledger for the same reason max health is: Mods is recomputed from every entry held,
            // so a second Extra Sigil has to arrive as arithmetic, not as a one-shot that already
            // fired.
            _player.SyncSlotCount(Modifiers.Current.ExtraFinisherSlots);
            ApplyLedgerReadouts();
        }

        /// <summary>
        /// What the ledger hides or dims, pushed to the systems that draw it: Fog III's readouts,
        /// Murk's telegraphs, Sol Niger's dark and Lucid's outlines. Statics on the drawers, set
        /// whenever the ledger changes and reset when a run ends.
        /// </summary>
        void ApplyLedgerReadouts()
        {
            var m = Modifiers.Current;
            DamageNumbers.Hidden = m.HideEnemyReadouts;
            ArmorRing.Hidden = m.HideEnemyReadouts;
            Enemies.EnemyController.TelegraphStrength = m.TelegraphStrength;
            if (_player != null)
            {
                Exchange.SolNiger.Set(_player.transform, m.SilhouetteBeyond);
                Player.LucidRims.Set(_player, Modifiers.StacksOf("lucid") > 0);
            }
        }

        /// <summary>
        /// The floor's reward, rolled once so it can be previewed and then handed over unchanged:
        /// the FOUR RINGS of UI.FloorRewardScreen - two weapon arts (up, down), a restore (left)
        /// and Experience-or-Calx (right). Only the KINDS are fixed here; amounts are sized at the
        /// screen (OfferFloorRewardCards), after the floor's taper is counted.
        /// </summary>
        class RolledReward
        {
            /// <summary>The two weapon art rings, distinct; null where the class ran out.</summary>
            public Combat.Moveset[] Arts = new Combat.Moveset[2];
            /// <summary>The left ring: Heal or Repair (whichever would help), else the other of
            /// Xp/Calx, else a third art (<see cref="ThirdArt"/>, kind Moveset), else Heal.</summary>
            public UI.FloorReward Restore;
            public Combat.Moveset ThirdArt;
            /// <summary>The right ring: Xp, or Calx while the depth allowance has one.</summary>
            public UI.FloorReward Second;
            public float HealAmount;
        }

        RolledReward _pendingReward;

        /// <summary>The Repair card's fraction with Repair Received applied - that card only.</summary>
        float RepairFractionNow => RepairFraction
            * Art.Gear.StatPercents.Apply(1f, _player != null ? _player.Stats.RepairReceived : 0f)
            * Modifiers.Current.RepairMul;   // Corrosion

        /// <summary>The reward rings, seeded from the run (Rifts.RunRolls) - <paramref name="reroll"/> is
        /// the Curator reroll it is, so a floor replayed after a resume is offered the same rings.</summary>
        RolledReward RollFloorReward(int reroll)
        {
            using (Rifts.RunRolls.Seeded(_planner?.Seed ?? 0, _floor, Rifts.RunRolls.Kind.Reward, reroll))
                return RollFloorRewardNow();
        }

        RolledReward RollFloorRewardNow()
        {
            var arts = _player != null
                ? Combat.MovesetLibrary.RandomOffers(_player.Slots, _player.SlotLocked, _player.Weapon,
                                                     Tuning.FloorRewards.ArtOffers + 1)
                : new List<Combat.Moveset>();
            // The restore ring's HEAL is a phial charge now (Tuning.Phial) - HealAmount stays 0.
            var r = new RolledReward();
            for (int i = 0; i < 2; i++) r.Arts[i] = i < arts.Count ? arts[i] : null;
            var spare = arts.Count > 2 ? arts[2] : null;

            bool calxOk = CalxAllowanceLeft() > 0;
            r.Second = calxOk && UnityEngine.Random.value < Tuning.FloorRewards.CalxChance
                ? UI.FloorReward.Calx : UI.FloorReward.Xp;

            // The restore ring: only a kind that would help. A full player is offered the other
            // of Xp/Calx beside it, then a third art; Heal only when nothing else is left.
            var helpful = new List<UI.FloorReward>(2);
            // A phial charge: only with one missing, and not again for CardCooldownFloors after one is taken.
            var phial = _player != null ? _player.Phial : null;
            if (phial != null && phial.Charges < phial.MaxCharges && _floor >= _phialCardFrom)
                helpful.Add(UI.FloorReward.Heal);
            // Armour only: weapons no longer wear.
            if (_profile.Wear.Condition01(_profile.Gear, Art.Gear.SlotKind.Armor, _player?.Stats.Armor ?? 0f) < 0.995f)
                helpful.Add(UI.FloorReward.Repair);

            if (helpful.Count > 0) r.Restore = helpful[UnityEngine.Random.Range(0, helpful.Count)];
            else if (r.Second == UI.FloorReward.Calx) r.Restore = UI.FloorReward.Xp;
            else if (calxOk) r.Restore = UI.FloorReward.Calx;
            else if (spare != null) { r.Restore = UI.FloorReward.Moveset; r.ThirdArt = spare; }
            else r.Restore = UI.FloorReward.Xp;
            return r;
        }

        /// <summary>The Experience card's mastery XP at the given taper - see Tuning.FloorRewards.</summary>
        int XpCardAmount(float taper)
            => Mathf.Max(1, Mathf.RoundToInt(MasteryXpPerFloor * taper * Tuning.FloorRewards.XpCardFloorShare));

        string RestoreText(UI.FloorReward kind, RolledReward r, int xpAmount) => kind switch
        {
            UI.FloorReward.Heal    => "+1 phial charge",
            UI.FloorReward.Repair  => $"+{Mathf.RoundToInt(RepairFractionNow * 100f)}% condition",
            UI.FloorReward.Calx    => $"+{Tuning.FloorRewards.CalxPerCard} {Tuning.FloorRewards.CalxTier} calx",
            UI.FloorReward.Moveset => r.ThirdArt != null ? r.ThirdArt.DisplayName : "weapon art",
            _                      => xpAmount > 0 ? $"+{xpAmount} mastery XP" : "mastery XP",
        };

        /// <summary>One ring, worded. <paramref name="mastery"/> is what the floor itself paid.</summary>
        UI.FloorRewardScreen.Option RingOption(UI.FloorReward kind, Combat.Moveset art, RolledReward r,
                                               int xpAmount, int mastery, ElementType element)
        {
            switch (kind)
            {
                case UI.FloorReward.Moveset:
                    return art == null
                        ? new() { Kind = kind, Enabled = false, Value = "No art", Blurb = "You already hold every weapon art." }
                        : new() { Kind = kind, Art = art, Enabled = true, Value = art.DisplayName, Blurb = art.ArtDescription };
                case UI.FloorReward.Heal:
                {
                    var phial = _player != null ? _player.Phial : null;
                    int have = phial != null ? phial.Charges : 0, most = phial != null ? phial.MaxCharges : 0;
                    return new()
                    {
                        Kind = kind, Enabled = true, Value = RestoreText(kind, r, xpAmount),
                        Note = $"PHIAL {have} » {Mathf.Min(most, have + 1)} / {most}",
                        Blurb = $"Puts one charge back in your phial. Not offered again for {Tuning.Phial.CardCooldownFloors} floors.",
                    };
                }
                case UI.FloorReward.Repair:
                {
                    float now = _profile.Wear.Condition01(_profile.Gear, Art.Gear.SlotKind.Armor, _player?.Stats.Armor ?? 0f);
                    return new()
                    {
                        Kind = kind, Enabled = true, Value = RestoreText(kind, r, xpAmount),
                        Note = $"ARMOR {Mathf.RoundToInt(now * 100f)}%",
                        Blurb = "Restores worn armor. Does nothing for your health.",
                    };
                }
                case UI.FloorReward.Calx:
                    return new()
                    {
                        Kind = kind, Enabled = true,
                        Value = $"+{Tuning.FloorRewards.CalxPerCard} {Tuning.FloorRewards.CalxTier}",
                        Note = $"CARRIED {_runCalx} » {_runCalx + Tuning.FloorRewards.CalxPerCard}",
                        Blurb = $"Carried. Kept if you extract, lost if you die. " +
                                $"{Tuning.GearRoll.CalxPerBox} make a {Tuning.FloorRewards.CalxTier} box.",
                    };
                default:
                    return new()
                    {
                        Kind = UI.FloorReward.Xp, Enabled = true, Value = $"+{xpAmount} XP",
                        Note = $"{element.ToString().ToUpperInvariant()} MASTERY",
                        Blurb = $"Banked when the run ends, on top of the {mastery} this floor already paid.",
                    };
            }
        }

        /// <summary>The four rings in screen order: up, down, left, right.</summary>
        List<UI.FloorRewardScreen.Option> RingOptions(RolledReward r, int xpAmount, int mastery, ElementType element)
            => new()
            {
                RingOption(UI.FloorReward.Moveset, r.Arts[0], r, xpAmount, mastery, element),
                RingOption(UI.FloorReward.Moveset, r.Arts[1], r, xpAmount, mastery, element),
                RingOption(r.Restore, r.ThirdArt, r, xpAmount, mastery, element),
                RingOption(r.Second, null, r, xpAmount, mastery, element),
            };

        /// <summary>
        /// The reward rings follow this floor's clear: every floor in Classic; in the Short Descent
        /// every SECOND floor (the user's call) - the EVEN ones, so every mini-boss is followed by a
        /// pick. The deal still comes every floor (Exchange.ExchangeOffers.DealAfterInRun).
        /// </summary>
        static bool RingsAfter(int floor) => !Core.RunFormat.Short || floor % 2 == 0;

        /// <summary>The floor's own experience, counted into the day's taper and paid. Once a cleared floor.</summary>
        int PayFloorMastery(out float taper)
        {
            taper = 1f;
            if (_account != null)
            {
                _account.CountFloorCleared();
                taper = Tuning.Taper.Multiplier(_account.FloorsClearedToday);
            }
            int mastery = Mathf.RoundToInt(MasteryXpPerFloor * taper);
            _pendingMastery += mastery;
            return mastery;
        }

        void OfferFloorRewardCards()
        {
            // THE DAILY TAPER, and it applies to XP ONLY - see Tuning.Taper for why loot is
            // deliberately left alone. Read and counted PER FLOOR rather than once at run end, so
            // a long session feels the curve within the run that crosses the allowance rather than
            // being surprised by it afterwards.
            //
            // Counted before the multiplier is read, so the floor being paid for is itself the
            // nth floor of the day rather than the (n-1)th.
            int mastery = PayFloorMastery(out float taper);

            // No rings on this floor (the Short Descent's come every second floor): its XP above is
            // paid, and the floor is fully paid here.
            if (!RingsAfter(_floor))
            {
                _pendingReward = null;
                SaveRun(Chain.RunStage.Cleared, pending: 0);
                SaveAccount();
                return;
            }

            // Reuses the roll the exchange row may already have shown. Rolling again here would
            // make Transmuter's Eye show one thing and deliver another.
            var r = _pendingReward ?? RollFloorReward(_rewardRerolls);
            _pendingReward = null;

            // Sized HERE, after the taper was counted for this floor, so the card pays at the
            // same rate the floor did. (The roll may be older - Transmuter's Eye rolls it before
            // the deal - but only the KIND is fixed there, never the amount.)
            int xpAmount = XpCardAmount(taper);
            var element = _player && _player.Resource ? _player.Resource.Element : ElementType.Fire;

            // Curator: a reroll of all four rings per stack, spent on the screen. The heal amount
            // rides each roll, so the callback reads whichever roll is showing.
            // A reroll spent is written down at once, so leaving and resuming shows the roll it
            // ended on - not the first one back, which would make a reroll free to take back.
            var showing = r;
            System.Func<List<UI.FloorRewardScreen.Option>> reroll = () =>
            {
                _rewardRerolls++;
                showing = RollFloorReward(_rewardRerolls);
                ResaveRerolls();
                return RingOptions(showing, xpAmount, mastery, element);
            };

            FloorRewardScreen.Show(
                _canvas.transform, _floor, RingOptions(r, xpAmount, mastery, element),
                _player != null ? _player.Slots : System.Array.Empty<Combat.Moveset>(),
                _player != null ? _player.SlotLocked : _ => false,
                _player != null ? _player.RotationIndex : 0,
                element, reroll, Mathf.Max(0, Modifiers.Current.ExtraRewardOptions - _rewardRerolls),
                (outcome, slot, art) => ApplyFloorReward(outcome, slot, art, showing.HealAmount, xpAmount),
                // REORDER ARTS: the loadout's reorder window, then back to the reward. The door is
                // already up here (OfferFloorReward), so the window is open.
                _player != null ? resume => CharacterScreen.OpenReorder(_canvas.transform, ScreenElement(), resume) : null);
        }

        void ApplyFloorReward(UI.FloorOutcome outcome, int slot, Combat.Moveset offered, float healAmount,
                              int xpAmount)
        {
            SettleReward(outcome, slot, offered, healAmount, xpAmount);

            // No OpenFloorDoor() call here any more - it already went up in OfferFloorReward,
            // before the exchange row ever showed, so the door is standing there for the whole
            // deal-and-reward flow rather than popping in only once both screens are done.

            // The floor is fully paid: a resume from here is the cleared room and nothing else. The
            // taper's count rides the account, written with it - the floor it counted is now one
            // a resume cannot pay again.
            SaveRun(Chain.RunStage.Cleared, pending: 0);
            SaveAccount();
        }

        /// <summary>What the pick on the reward rings gives.</summary>
        void SettleReward(UI.FloorOutcome outcome, int slot, Combat.Moveset offered, float healAmount, int xpAmount)
        {
            switch (outcome)
            {
                case UI.FloorOutcome.Heal:
                    // A phial charge back (Tuning.Phial), and the ring rests for CardCooldownFloors.
                    if (_player != null && _player.Phial != null && _player.Phial.AddCharge())
                    {
                        _phialCardFrom = _floor + Tuning.Phial.CardCooldownFloors;
                        // Green motes rising round the feet past the head (the user's pick, group 4),
                        // behind the body - unlike lifesteal's single plus over the head.
                        var feet = Combat.ReleaseCanvas.Feet(_player.transform);
                        var rig = _player.GetComponentInChildren<Art.Gear.ICharacterRig>() as MonoBehaviour;
                        float height = rig != null ? Player.PlayerController.HeadTop(rig).y - feet.y + 0.2f : 1.2f;
                        Combat.TexelFx.Motes(feet, Combat.TexelFx.Heal, height, Combat.ReleaseCanvas.UnderBody(_player.transform));
                    }
                    break;

                case UI.FloorOutcome.Xp:
                    // Element mastery, banked with the floors' own at the run-end checkpoint.
                    _pendingMastery += xpAmount;
                    _cardMastery += xpAmount;
                    Debug.Log($"[Mastery] reward card +{xpAmount} xp (run total {_pendingMastery})");
                    break;

                case UI.FloorOutcome.Calx:
                    // Carried, not banked: EndRun adds it to the profile only on an extraction.
                    int give = Mathf.Min(Tuning.FloorRewards.CalxPerCard, CalxAllowanceLeft());
                    _runCalx += give;
                    _runCalxTaken += give;
                    Debug.Log($"[Convergence] reward card +{give} calx (carrying {_runCalx}, {_runCalxTaken} taken this run)");
                    break;

                case UI.FloorOutcome.Repair:
                    int repaired = _profile.Wear.Repair(_profile.Gear, RepairFractionNow,
                                                         _player?.Stats.Armor ?? 0f);
                    Debug.Log($"[Convergence] repaired {repaired} piece(s) of gear");
                    break;

                case UI.FloorOutcome.MovesetInto:
                    if (_player != null && offered != null && _player.SetSlot(slot, offered))
                    {
                        Debug.Log($"[Convergence] slot {slot + 1} -> '{offered.DisplayName}' " +
                                  $"(earned {_player.EarnedCount}/{_player.Slots.Count})");
                        // THE TRANSLATION (the overhaul): the socket's role forms become their family's
                        // forms for the new art.
                        foreach (var (from, to) in Modifiers.TranslateSocket(slot))
                        {
                            _hud?.Flash($"{from.Name}  >>  {to.Name}");
                            Debug.Log($"[Exchange] {from.Id} became {to.Id} on socket {slot}");
                        }
                    }
                    break;

                case UI.FloorOutcome.Forfeit:
                    // Backed out at the confirm step. The reward is spent regardless - that is
                    // what makes taking the finisher card a commitment rather than a free look.
                    Debug.Log("[Convergence] floor reward forfeited (swap canceled)");
                    break;
            }
        }

        FloorDoor _activeDoor;

        /// <summary>
        /// True while reordering the finisher wheel is open - the one crack in "all gear locked
        /// mid-run", scoped to exactly this window rather than being available whenever the
        /// character sheet is open.
        /// </summary>
        public bool ReorderOpen => _activeDoor != null || _doorsDue;

        /// <summary>
        /// Replaces the old flat WaitForSeconds before NextFloor with a real place to walk to.
        /// Parented under _enemyRoot so a run ending mid-walk (the player dying, or abandoning)
        /// tears the door down the same way it already tears down every enemy - deactivated
        /// before the deferred Destroy, so its Update stops the same frame.
        ///
        /// Called from OfferFloorReward, before the deal/reward screens ever show - idempotent
        /// against a stray second call (there isn't one any more, but a door already open must
        /// never be replaced out from under a player who might already be standing at it).
        /// </summary>
        /// <summary>
        /// Where a floor is entered from - the same offset off the SOUTH wall that
        /// <see cref="OpenFloorDoor"/> mirrors off the north one, so a player always arrives
        /// facing into open room rather than into whatever the door itself last stood in front
        /// of. Shared by <see cref="FloorTransition"/> and by the run's very first floor, or the
        /// two would drift the moment either one's offset was retuned. Backed by
        /// <see cref="Arena.SouthSpawnPoint"/> so HazardBuilder can exclude the same spot from the
        /// column lattice rather than only ever protecting wherever the player happens to stand.
        /// </summary>
        static Vector3 SouthSpawnPoint() => Arena.SouthSpawnPoint;

        /// <summary>
        /// The door was already open and correctly detected touch - see DoorFadeSeconds. This is
        /// the one place a floor actually changes under a black screen: the character turns to
        /// face away as they step through (see ICharacterRig.SetFacingAway - a scripted beat, not
        /// combat facing), the screen covers the cut, and the new floor's build - the existing
        /// NextFloor coroutine, untouched - runs entirely behind it. Position is reset to
        /// SouthSpawnPoint BEFORE NextFloor runs, not after: hazard placement reads the player's
        /// transform for clearance (see FloorPit's own note on Large pits centring on the player
        /// spawn), and populating against the OLD position would silently place them wrong.
        /// </summary>
        const float DoorFadeSeconds = 0.45f;

        /// <summary>
        /// ARRIVAL (Art.Biomes.Arrival): as a floor's screen opens - the place's sting, the room
        /// tone swelling in from silence, dust at the feet; the Nigredo's boom and cinders over
        /// them near the top. Never holds the player. Called just before each fade-in onto a floor.
        /// </summary>
        void ArrivalBeat()
        {
            if (_player == null) return;
            Vector2 at = _player.transform.position;
            var biome = Art.Biomes.Biome.Current;
            float nig = Art.Biomes.Nigredo.Strength;
            Convergence.Audio.Ambience.Swell();
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Arrive, (int)biome, at);
            if (nig > 0f) Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.ArriveNigredo, at, 0.5f + 0.5f * nig);
            Art.Biomes.Arrival.Dust(at + new Vector2(0f, -0.5f), biome, nig > 0f, _floor * 7919 + 13);
        }

        /// <param name="door">The door walked through - it stands until the screen is black, then goes.</param>
        IEnumerator FloorTransition(FloorDoor door)
        {
            // Held for the whole transition so enemies/physics can't simulate behind the black
            // screen - ScreenFade itself doesn't freeze anything (see its own note), and without
            // this the new floor's enemies were spawning and acting in real time under NextFloor,
            // landing hits before the fade-in had even finished revealing the room to the player.
            // ScreenFade runs on unscaled time for exactly this reason, so the fade itself still
            // animates while paused.
            // Set BEFORE the first yield, so there is never a frame between the door being
            // reached and this being true - the whole point of it is to close a gap measured in
            // frames. See the field's own note.
            _transitioning = true;
            GamePause.Hold(this);

            // try/finally, because EVERYTHING BETWEEN THE FADE OUT AND THE FADE IN HAPPENS WITH
            // THE SCREEN BLACK AND THE GAME FROZEN, and this coroutine holds the only handle to
            // undoing either. Anything that stops it partway - an exception out of NextFloor,
            // StopAllCoroutines during teardown - otherwise leaves the black screen up and the
            // pause held with nothing left running that could release them, which is not a bug
            // the player can recover from without relaunching.
            //
            // This is a backstop and not a fix for anything in particular: the deadlock that
            // prompted it is fixed at its cause (see the realtime waits in NextFloor). It is here
            // because the COST of this failure is total, so it should not depend on every future
            // line of NextFloor being correct. A floor that fails to build now drops the player
            // into a half-built room, which is survivable and reportable; a black screen is not.
            try
            {
                _player?.Rig?.SetFacingAway(true);
                yield return _fade.FadeOut(DoorFadeSeconds);
                if (door != null) Destroy(door.gameObject);

                if (_player != null)
                {
                    _player.transform.position = SouthSpawnPoint();
                    Physics2D.SyncTransforms();   // see the physics-read trap this file already documents
                    _player.Rig?.SetFacingAway(false);
                }

                yield return NextFloor();
                ArrivalBeat();
                yield return _fade.FadeIn(DoorFadeSeconds);
            }
            finally
            {
                _transitioning = false;
                GamePause.Release(this);
                // A no-op on the normal path - FadeIn has already run and the panel is clear.
                _fade.Clear();
            }
        }

        void OpenFloorDoor()
        {
            if (_activeDoor != null) return;
            if (_player == null) { StartCoroutine(NextFloor()); return; }

            int token = _runToken;
            var pos = Arena.NorthDoorPoint;
            _activeDoor = FloorDoor.Spawn(pos, _player.transform, _enemyRoot, ScreenElement(), () =>
            {
                var door = _activeDoor;
                _activeDoor = null;
                if (token != _runToken) { Destroy(door.gameObject); return; }
                StartCoroutine(FloorTransition(door));
            }, inWall: true);
        }

        /// <summary>
        /// Floors that hold a boss: every mini-boss interval, plus the avatar floors.
        ///
        /// WHICH boss is Rifts.FloorPlanner.BossFor: mini-boss floors draw from a pool (the Wreathe
        /// and Medusa so far) as a seeded shuffle bag; the four avatars are all still the Wreathe,
        /// standing in until they are their own set-pieces. A new boss is a Bosses.Boss subclass,
        /// a BossKind, and a case in Boss.Spawn.
        /// </summary>
        static bool IsBossFloor(int floor) => Rifts.FloorPlanner.IsBossFloor(floor);

        /// <summary>The reincarnation avatars. Separate from IsBossFloor because the run economy
        /// keys the loot bands and the Black Diamond roll off these four specifically.</summary>
        static bool IsAvatarFloor(int floor) => Rifts.FloorPlanner.IsAvatarFloor(floor);

        void SpawnBoss(Bosses.BossKind kind)
        {
            if (_player == null) return;

            // Spawned at the centre so the fight opens where it will later be vulnerable - the
            // middle of the room has to mean one thing all fight, and the player should have seen
            // it there once before being asked to run to it.
            Bosses.Boss.NextSeed = _planner != null ? _planner.BossSeed(_floor) : _floor;
            Bosses.Boss.NextBand = Core.RunFormat.BossBand(_floor, _planner != null ? _planner.Seed : 0);
            _boss = Bosses.Boss.Spawn(kind, Vector2.zero, _player.transform, _enemyRoot, _floor);
            // A boss fights at the heat of its arrival, to the end (SHORT-DESCENT.md).
            Clock.LockHeat();
            Debug.Log($"[Floor] Boss floor {_floor}: {_boss.DisplayName}");
            Chain.Service.Telemetry.BossStarted(kind, Bosses.Boss.NextBand);

            // A fight left part-way and resumed: the boss comes back down the eighths it had lost,
            // rounded in its favour (Tuning.Continuation.BossSteps). Its own logic reads health live
            // (the enrage, the window cap), so starting lower needs nothing else.
            if (_bossStartDown > 0 && _boss.Health != null)
            {
                int steps = Tuning.Continuation.BossSteps;
                _boss.Health.Restore(_boss.Health.Max * (steps - _bossStartDown) / steps);
                Debug.Log($"[Run] {_boss.DisplayName} resumed at {steps - _bossStartDown}/{steps} health");
            }
            _beatBossDown = _bossStartDown;

            var hp = _boss.Health;
            hp.Died += h =>
            {
                if (_player) _player.RegisterKill();
                Chain.Service.Telemetry.BossOver("won");
                // The board hears every death, whatever caused it - a hit, a burn, a fall.
                if (_player && _player.Board) _player.Board.OnEnemyDied(h);
                if (_player && _player.Effects) _player.Effects.OnEnemyDied(h, Tuning.Exchange.KillWorthCap);
                _boss.DeathPicture();

                // Cease BEFORE destroying, so the fight's coroutine and any lit slice stop on the
                // frame it dies rather than at the end of it - Destroy is deferred, and a phrase
                // that kept firing after the boss was dead would damage the player during the
                // reward screen.
                _boss.Cease();
                _boss = null;
                Destroy(h.gameObject);
            };
        }

        /// <summary>How many pieces a Rift will take. The capacity domain is on the mastery board
        /// and is read live, so a point spent between runs is felt on the next one.</summary>
        int RiftCapacity()
            => Tuning.Boss.BaseRiftCapacity
             + Mathf.RoundToInt(Mastery.Extra(_profile.LastElement, Progression.BoardStat.RiftCapacity));

        void OpenRiftOnFloor()
        {
            if (!TearRift()) return;
            _hud?.SetRiftPrompt(true);
        }

        bool TearRift(float distance = 4.5f)
        {
            if (_rift != null || _player == null) return false;

            // Torn where the player is NOT, so walking to it is a real decision rather than
            // something that happens to them - the whole fixture is a question and they should
            // have to go and answer it.
            var at = Arena.Clamp((Vector2)_player.transform.position
                                 + UnityEngine.Random.insideUnitCircle.normalized * distance, 2f);
            // Never inside a spire's ring: the Rift's [ E ] and the capture would fight over
            // the same ground. Pushed straight out past the rim.
            if (_spire != null)
            {
                var off = at - _spire.Centre;
                float need = Tuning.Spire.CaptureRadius + 1.2f;
                if (off.magnitude < need)
                    at = Arena.Clamp(_spire.Centre + (off.sqrMagnitude > 0.0001f ? off.normalized : Vector2.up) * need, 2f);
            }
            // Off the room's walls - a tear half inside one could not be reached to answer.
            at = Arena.NearestFloor(at, 1.2f);
            _rift = Rifts.Rift.Open(at, _arenaRoot, _player.transform);
            return true;
        }

        /// <summary>
        /// A Collapsing Rift, torn as the floor's first wave arrives, on the clock the planner
        /// fits to this player. It does NOT reset the planner's Rift count here - only reaching
        /// it does (SettleFloorRift), so a collapse is followed by better odds, not a reset.
        /// </summary>
        void OpenCollapsingRift()
        {
            // Run out before the run was left: it stays run out, and its quiet stretch stands - a
            // quit must not buy the race again.
            if (_floorRiftCollapsed)
            {
                _planner?.MarkRiftCollapsed(_floor);
                _hud?.Flash("the Rift had already collapsed");
                Debug.Log($"[Floor] Collapsing Rift on floor {_floor} had run out before the run was left");
                return;
            }
            if (!TearRift()) return;
            // A race left part-way goes on from where it was (plus a moment to find one's feet)
            // rather than starting again - against the replayed floor's fresh wave.
            float full = _planner.CollapseSeconds(_floor)
                         + (Modifiers.StacksOf("fo_long_rift") > 0 ? Tuning.Overhaul.LongRiftSeconds : 0f);   // Long Rift
            _clockFull = full;
            _clockCredit = _floorClockSpent > 0f ? Mathf.Min(Tuning.Continuation.ReorientSeconds, _floorClockSpent) : 0f;
            float seconds = Mathf.Max(Tuning.Continuation.ReorientSeconds, full - _floorClockSpent + _clockCredit);
            if (_floorClockSpent > 0f)
                Debug.Log($"[Run] Collapsing Rift resumed with {seconds:0.0}s of {full:0.0}s ({_floorClockSpent:0.0}s spent)");
            Debug.Log($"[Floor] Collapsing Rift on floor {_floor}: {seconds:0.0}s " +
                      $"(estimate {Rifts.FloorPlanner.EstimateSeconds(_floor):0.0}s, " +
                      $"{_planner.PaceRatios.Count} clears timed)");
            _rift.BeginCollapse(seconds, () =>
            {
                _rift = null;
                _hud?.SetRiftTimer(-1f);
                _hud?.Flash("the Rift collapsed");
                _planner?.MarkRiftCollapsed(_floor);
                Debug.Log($"[Floor] Collapsing Rift on floor {_floor} ran out - " +
                          $"no Rift for {_planner?.QuietFloors} floor(s)");
                // Written down at once - a resume must find it run out, not race it again.
                ResaveEntering(s => s.RiftCollapsed = true);
            });
        }

        /// <summary>
        /// A Red Rift: torn SHUT as the first wave arrives, and DORMANT. Nothing comes for the
        /// player until they break the seal at the tear and confirm (AskBreakRedSeal); then its
        /// guard of elites arrives, and the Rift opens once that guard has fallen. Never touched, it
        /// stays shut - no exit on this floor, and nothing lost. Torn farther off than an open Rift
        /// so a guard called mid-fight does not arrive on top of the player.
        /// </summary>
        void OpenRedRift()
        {
            if (!TearRift(Tuning.Floors.RedTearDistance)) return;
            _rift.Seal(dormant: true);   // cold until the seal is broken (SummonRedGuard wakes it)
            _redSummoned = false;
            _redGuard ??= new();
            _redGuard.Clear();
            _hud?.SetRedRiftPrompt(true);
            Debug.Log($"[Floor] Red Rift on floor {_floor}, sealed until the player breaks it");
        }

        int RedGuardCount => Tuning.Floors.RedGuards + (Core.RunFormat.Depth(_floor) >= Tuning.Floors.RedGuardsExtraFloor ? 1 : 0);

        void AskBreakRedSeal()
        {
            int guards = RedGuardCount;
            ConfirmDialog.Show(_canvas.transform, "Break the seal?",
                $"Its guard of {guards} elite{(guards == 1 ? "" : "s")} will come for you. " +
                "The Rift opens once they fall. Leave it shut and nothing comes.",
                "Break it", "Not now", SummonRedGuard);
        }

        /// <summary>
        /// The seal broken: the guard comes. Called BEFORE the floor clears, it joins _alive and
        /// holds the floor like any enemy - the reward cannot open over a fight still going. Called
        /// AFTER, the exit door is already up and the guard is optional: walking out through the
        /// door leaves the Rift shut, and CloseRift takes the guard with it.
        /// </summary>
        void SummonRedGuard()
        {
            if (_rift == null || !_rift.Sealed || _redSummoned || _player == null) return;
            _redSummoned = true;
            _rift.Wake();   // the ember burns now - the guard is coming
            _redGuard ??= new();
            _hud?.SetRedRiftPrompt(false);

            int guards = RedGuardCount;
            Vector2 at = _rift.transform.position;
            for (int i = 0; i < guards; i++)
            {
                // Spread round the tear, a little in front of it.
                float a = (i + 0.5f) / guards * Mathf.PI * 2f;
                var pos = Arena.NearestFloor(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.6f, 0.8f);
                // Only a kind the run has already introduced (it drew from every elite kind - an
                // elite Bell could guard a floor-5 Rift before any Bell had been met).
                var kinds = System.Array.FindAll(Enemies.WaveComposer.EliteKinds, k => Enemies.WaveComposer.Unlocked(k, _floor));
                if (kinds.Length == 0) kinds = new[] { EnemyKind.Chaser };
                var kind = kinds[UnityEngine.Random.Range(0, kinds.Length)];
                var e = EnemyFactory.Spawn(pos, kind, _floor, _player.transform, _enemyRoot, elite: true);
                e.RollIndex = RedGuardRollBase + i;
                Harden(e);
                HookDeath(e);
                _redGuard.Add(e.GetComponent<Health>());
                if (!_rewardTaken) _alive.Add(e);
            }
            _hud?.Flash("THE SEAL BREAKS  -  its guard must fall before the Rift opens");
            Debug.Log($"[Floor] Red Rift on floor {_floor}: seal broken, {guards} elite guard(s)" +
                      (_rewardTaken ? " after the clear" : ""));
        }

        /// <summary>
        /// Opens a Red Rift whose guard has fallen. Polled, so a guard called after the clear opens
        /// it the moment the last one drops; and only once the floor is clear, so a guard called
        /// mid-fight opens it with the clear, like every other exit. Only an opened one counts as
        /// an exit reached.
        /// </summary>
        void TryOpenRedRift()
        {
            if (_plan.Rift != Rifts.RiftKind.Red || _rift == null || !_rift.Sealed || !_redSummoned || !_rewardTaken)
                return;
            if (_redGuard != null)
                foreach (var g in _redGuard)
                    if (g != null && !g.IsDead) return;

            _rift.Unseal();
            _hud?.SetRiftPrompt(true);
            _planner?.MarkRiftReached();
            Debug.Log($"[Floor] Red Rift on floor {_floor} opened - its guard has fallen");
            // Opened after the clear: a resume stands the cleared room up with the Rift open.
            ResaveCleared();
        }

        /// <summary>
        /// The floor just cleared pays out - carried, not banked. AT THE CLEAR, not when the next
        /// floor starts: it used to be rolled at the top of NextFloor, so a player who extracted at
        /// this floor's Rift left without the drop they had just earned.
        /// </summary>
        void RollFloorDrop()
        {
            if (_floor <= 0) return;
            // Only a BOSS floor pays on the clear - a guaranteed box. Every other floor's gear came
            // off its enemies (TryDropGear); see Tuning.GearRoll.EnemyGearDropChance.
            // Floor 100's box is the STORE's decision - it carries the weekly guarantee.
            // Seeded from the run (Rifts.RunRolls): a boss fought again after a resume pays the
            // same box, and an avatar the same design-box rolls.
            using var rolls = Rifts.RunRolls.Seeded(_planner?.Seed ?? 0, _floor, Rifts.RunRolls.Kind.Clear, 0);
            if (_floor == Rifts.RunLoot.FinalFloor) ClaimFinalFloor();
            else if (IsBossFloor(_floor))
            {
                var tier = _loot.RollBossBox(_floor);
                Debug.Log($"[Rift] boss floor {_floor} paid a {tier} box " +
                          $"(carrying {_loot.CarriedCount}, secured {_loot.SecuredCount})");
                if (!Chain.DesignDrops.IsDesignTier(tier)) _hud?.Flash($"{tier.ToString().ToUpper()} BOX");
            }

            // An avatar's own design boxes, on top of the floor's drop - the STORE's decision (the
            // service's, for a service player), asked inside the seeded scope so a local save's
            // roll is the same on a replay.
            if (Rifts.RunLoot.IsRolledAvatar(_floor)) ClaimAvatarBoxes(_floor);

            // A MILESTONE - the first clear of one of the format's milestone floors, once per
            // character (Tuning.Cosmetics): a dye, and for the first a Diamond box.
            if (System.Array.IndexOf(Tuning.Cosmetics.MilestoneFloors, _floor) >= 0) ClaimMilestone(_floor);

            // QUARTZ - the floor's last enemy, at its band's rate (GEAR.md "Quartz"): the store's
            // decision, once per run per floor. Never a puzzle floor's, never in the showcase.
            if (Tuning.Quartz.Rolls && _plan.Category != Rifts.FloorCategory.Puzzle) ClaimQuartzFloor(_floor);

            // FLOOR 100 SECURES THE RUN'S BOXES (the user's call, 2026-10-09) - the completion
            // floor has no Rift, and the boxes it pays are the point of reaching it. From here a
            // death still banks them, and the run end mints the design boxes to the wallet.
            if (_floor == Rifts.RunLoot.FinalFloor)
            {
                _loot.SecureAllBoxes();
                _hud?.Flash($"floor {Rifts.RunLoot.FinalFloor} cleared  -  every box is secured");
            }
        }

        /// <summary>
        /// FLOOR 100's BOX, asked of the store - the service decides it for a service player (the
        /// weekly guarantee: Chain/FinalFloorReward). It arrives after the clear's own flash; a
        /// failed ask is left for EndRun to ask again (the service answers the decision it
        /// recorded, never a reroll).
        /// </summary>
        async void ClaimFinalFloor()
        {
            var ask = _finalAsk = _store.FinalFloorRewardAsync(_profile, _runId);
            FinalFloorReward? reward = null;
            try { reward = await ask; }
            catch (Exception e) { Debug.LogWarning($"[Rift] floor {Rifts.RunLoot.FinalFloor}'s box: {e.Message}"); }
            if (_finalAsk != ask) return;   // EndRun has settled it already
            if (reward == null)
            {
                _hud?.Flash($"floor {Rifts.RunLoot.FinalFloor}'s box is waiting on the service");
                return;
            }
            CreditFinalFloor(reward);
        }

        /// <summary>
        /// An AVATAR's boxes, asked of the store - the service decides them for a service player
        /// (Chain/AvatarBoxes) and the run's end mints only what it recorded. They arrive after the
        /// clear's own flash; a failed ask is left for EndRun to ask again (the service answers the
        /// decision it recorded, never a reroll).
        /// </summary>
        async void ClaimAvatarBoxes(int floor)
        {
            var ask = _avatarAsk = _store.AvatarBoxesAsync(_profile, _runId, floor);
            _avatarAskFloor = floor;
            AvatarBoxes? boxes = null;
            try { boxes = await ask; }
            catch (Exception e) { Debug.LogWarning($"[Rift] floor {floor}'s avatar boxes: {e.Message}"); }
            if (_avatarAsk != ask) return;   // EndRun has settled it already
            if (boxes == null)
            {
                Debug.Log($"[Rift] floor {floor}'s avatar boxes are waiting on the store - asked again at the run's end");
                return;
            }
            CreditAvatarBoxes(boxes.Value);
        }

        /// <summary>Milestone floors asked about this run with no answer yet - EndRun asks again
        /// (the service answers the decision it recorded for this run, never a second one).</summary>
        List<int> _milestoneAsks = new();

        /// <summary>
        /// A MILESTONE, asked of the store at its floor's clear. Its dye is the character's already
        /// (database first); its Diamond box - the first milestone's - is SECURED on the spot, a
        /// once-in-a-character's-life gift a death must not take, and minted at the run's end like an
        /// avatar's (commit-run counts it).
        /// </summary>
        /// <summary>A floor's Quartz roll, asked of the store; a box is flashed when one comes. A failed
        /// ask pays nothing - nothing was recorded, and the box is the store's to give.</summary>
        async void ClaimQuartzFloor(int floor)
        {
            int boxes = 0;
            try { boxes = await _store.QuartzFloorAsync(_profile, _runId, floor); }
            catch (Exception e) { Debug.LogWarning($"[Rift] floor {floor}'s Quartz roll: {e.Message}"); }
            if (boxes <= 0) return;
            _hud?.Flash("QUARTZ BOX");
            Debug.Log($"[Rift] floor {floor} paid a Quartz box");
        }

        async void ClaimMilestone(int floor)
        {
            (_milestoneAsks ??= new List<int>()).Add(floor);
            MilestoneReward? m = null;
            bool answered = true;
            try { m = await _store.MilestoneAsync(_profile, _runId, floor); }
            catch (Exception e) { answered = false; Debug.LogWarning($"[Rift] floor {floor}'s milestone: {e.Message}"); }
            if (answered) _milestoneAsks.Remove(floor);
            if (m != null) CreditMilestone(m.Value);
        }

        async System.Threading.Tasks.Task SettleMilestonesAsync()
        {
            if (_milestoneAsks == null || _milestoneAsks.Count == 0) return;
            foreach (int floor in _milestoneAsks.ToArray())
            {
                MilestoneReward? m = null;
                try { m = await _store.MilestoneAsync(_profile, _runId, floor); }
                catch (Exception e) { Debug.LogWarning($"[Rift] floor {floor}'s milestone, asked again: {e.Message}"); continue; }
                _milestoneAsks.Remove(floor);
                if (m != null) CreditMilestone(m.Value);
            }
        }

        void CreditMilestone(MilestoneReward m)
        {
            for (int i = 0; i < m.Diamond; i++)
            {
                _loot.FindTieredBox(Art.Gear.LootTier.Diamond);
                _loot.SecureTieredBox(Art.Gear.LootTier.Diamond);
            }
            var dye = Art.Gear.DyeCatalog.Get(m.Dye);
            string what = m.Diamond > 0 ? "a DIAMOND BOX" + (dye != null ? $" and {dye.Name.ToUpper()} DYE" : "")
                                        : dye != null ? $"{dye.Name.ToUpper()} DYE" : null;
            if (what != null) _hud?.Flash($"FIRST FLOOR {m.Floor}  -  {what}");
            if (m.Diamond > 0) ResaveCleared();
            RefreshItems();
            Debug.Log($"[Rift] milestone {m.Milestone} (floor {m.Floor}): {m.Diamond} Diamond, dye {m.Dye}");
        }

        /// <summary>Flashes the cosmetics a decision paid (already the character's) and re-reads the
        /// character's items, so the Forge and the booth show them.</summary>
        /// <summary>Hub themes won this run, named on the run's end (and waiting on the crate).</summary>
        readonly List<string> _themesWon = new();

        void CreditCosmetics(string dyeId, string poseId, int poseGold)
        {
            var dye = Art.Gear.DyeCatalog.Get(dyeId);
            // A HUB THEME rides the pose's roll (one roll shared by both - the user's call). It is named
            // at the run's end and waits on the crate as a parcel, so it is not flashed here.
            if (Hub.HubThemes.TryParse(poseId, out var wonTheme))
            {
                _profile?.Items?.Grant(poseId);
                _profile.Hub ??= new HubLook();
                if (!_profile.Hub.Unopened.Contains(poseId)) _profile.Hub.Unopened.Add(poseId);
                _themesWon.Add(Hub.HubThemes.NameOf(wonTheme));
                poseId = null;
                RefreshItems();
            }
            var pose = Art.Gear.PoseCatalog.Get(poseId);
            if (dye != null) _hud?.Flash($"RARE DYE  -  {dye.Name.ToUpper()}");
            if (pose != null) _hud?.Flash($"NEW POSE  -  {pose.Name.ToUpper()}");
            if (poseGold > 0) _loot.FindTieredBoxes(Art.Gear.LootTier.Gold, poseGold);
            if (dye != null || pose != null) RefreshItems();
        }

        /// <summary>A Quartz box an avatar or the final floor paid - already the character's (the store
        /// credited it at the decision), so only named, and the items re-read for the Forge.</summary>
        void CreditQuartz(int quartz)
        {
            if (quartz <= 0) return;
            _hud?.Flash(quartz > 1 ? $"{quartz} QUARTZ BOXES" : "QUARTZ BOX");
            RefreshItems();
        }

        /// <summary>Re-reads what the database holds for the character, in the background.</summary>
        async void RefreshItems()
        {
            try { await _store.ItemsAsync(_profile); }
            catch (Exception e) { Debug.LogWarning($"[Items] refresh failed: {e.Message}"); }
        }

        /// <summary>EndRun's half: an outstanding or failed ask is awaited, then asked once more,
        /// and credited before anything banks.</summary>
        async System.Threading.Tasks.Task SettleAvatarBoxesAsync()
        {
            var ask = _avatarAsk;
            if (ask == null) return;
            int floor = _avatarAskFloor;
            AvatarBoxes? boxes = null;
            try { boxes = await ask; } catch { /* asked again below */ }
            if (_avatarAsk != ask) return;   // ClaimAvatarBoxes credited it meanwhile
            if (boxes == null)
                try { boxes = await _store.AvatarBoxesAsync(_profile, _runId, floor); }
                catch (Exception e) { Debug.LogWarning($"[Rift] floor {floor}'s avatar boxes, asked again: {e.Message}"); }
            _avatarAsk = null;
            if (boxes != null) CreditAvatarBoxes(boxes.Value);
        }

        /// <summary>An avatar's boxes into the run's loot - FOUND, carried at risk like every box
        /// until a Rift, extraction or floor 100 secures it. No answer at all pays nothing: nothing
        /// was recorded, so the run's end could not mint it anyway.</summary>
        void CreditAvatarBoxes(AvatarBoxes boxes)
        {
            _avatarAsk = null;
            for (int i = 0; i < boxes.Diamond; i++) _loot.FindTieredBox(Art.Gear.LootTier.Diamond);
            for (int i = 0; i < boxes.BlackDiamond; i++) _loot.FindTieredBox(Art.Gear.LootTier.BlackDiamond);
            if (boxes.BlackDiamond > 0) _hud?.Flash("BLACK DIAMOND BOX");
            else if (boxes.Diamond > 0) _hud?.Flash("DIAMOND BOX");
            CreditCosmetics(boxes.Dye, boxes.Pose, boxes.PoseGold);
            CreditQuartz(boxes.Quartz);
            if (boxes.Diamond > 0 || boxes.BlackDiamond > 0 || boxes.PoseGold > 0)
            {
                ResaveCleared();   // the boxes are the run's now - a resume must not ask for them again
                Debug.Log($"[Rift] floor {boxes.Floor}'s avatar paid {boxes.Diamond} Diamond, {boxes.BlackDiamond} Black Diamond");
            }
        }

        /// <summary>EndRun's half: an outstanding or failed ask is awaited, then asked once more,
        /// and credited before anything banks.</summary>
        async System.Threading.Tasks.Task SettleFinalFloorAsync()
        {
            var ask = _finalAsk;
            if (ask == null) return;
            FinalFloorReward? reward = null;
            try { reward = await ask; } catch { /* asked again below */ }
            if (_finalAsk != ask) return;   // ClaimFinalFloor credited it meanwhile
            if (reward == null)
                try { reward = await _store.FinalFloorRewardAsync(_profile, _runId); }
                catch (Exception e) { Debug.LogWarning($"[Rift] floor {Rifts.RunLoot.FinalFloor}'s box, asked again: {e.Message}"); }
            CreditFinalFloor(reward);
        }

        /// <summary>Floor 100's box into the run's loot, secured like every box floor 100 pays. No
        /// answer at all pays the least Gold it could have, and leaves the week's guarantee
        /// unspent - nothing was recorded against it.</summary>
        void CreditFinalFloor(FinalFloorReward? answered)
        {
            _finalAsk = null;
            var reward = answered ?? FinalFloorReward.Unanswered;
            if (reward.Count > 0) _loot.FindTieredBoxes(reward.Tier, reward.Count);
            CreditCosmetics(reward.Dye, reward.Pose, reward.PoseGold);
            CreditQuartz(reward.Quartz);
            _loot.SecureAllBoxes();
            if (reward.Guaranteed) _runGuaranteeWeek = reward.Week;
            string boxes = reward.Count > 1 ? $"{reward.Count} {reward.Tier.ToString().ToUpper()} BOXES"
                                            : $"{reward.Tier.ToString().ToUpper()} BOX";
            if (reward.Tier == Art.Gear.LootTier.BlackDiamond) boxes = "BLACK DIAMOND BOX";
            if (reward.Count > 0) _hud?.Flash(reward.Guaranteed ? $"WEEKLY {boxes}" : boxes);
            ResaveCleared();   // the box is the run's now - a resume must not ask for it again
            Debug.Log($"[Rift] floor {Rifts.RunLoot.FinalFloor} paid {reward.Count} {reward.Tier}" +
                      (reward.Guaranteed ? $" (the weekly guarantee, week {reward.Week})" : "") +
                      (answered == null ? " - no answer from the store, the guarantee is still unspent" : ""));
        }

        /// <summary>
        /// The floor just cleared: time the clear for the Collapsing clock, then give the floor its
        /// exit if it has one. Reaching an exit - any Blue, a Collapsing Rift beaten in time, the
        /// avatar's guaranteed one - is what resets the planner's Rift count.
        /// </summary>
        void SettleFloorRift()
        {
            if (_planner == null) return;
            if (!IsBossFloor(_floor) && _fightStart >= 0f)
                _planner.RecordClear(_floor, Time.time - _fightStart);
            _fightStart = -1f;

            switch (_plan.Rift)
            {
                case Rifts.RiftKind.Still:   // open since the player walked in
                    _planner.MarkRiftReached();
                    break;
                case Rifts.RiftKind.Blue:
                    OpenRiftOnFloor();
                    _planner.MarkRiftReached();
                    break;
                case Rifts.RiftKind.Collapsing:
                    if (_rift != null && _rift.Unstable)
                    {
                        _rift.Stabilise();
                        _hud?.SetRiftTimer(-1f);
                        _hud?.SetRiftPrompt(true);
                        _planner.MarkRiftReached();
                        Debug.Log($"[Floor] Collapsing Rift on floor {_floor} held with {_rift.Remaining:0.0}s left");
                    }
                    break;
                case Rifts.RiftKind.Red:
                    // A guard called before the clear was part of the wave, so a cleared floor is a
                    // fallen guard and the Rift opens now. Never called, the tear stays shut and
                    // can still be broken after the clear (see SummonRedGuard).
                    TryOpenRedRift();
                    break;
            }
        }

        void OpenRift()
        {
            _hud?.SetRiftPrompt(false);
            SyncCarry();
            RiftScreen.Open(_canvas.transform, _loot, RiftCapacity(), _floor, _rift,
                onExtract: () =>
                {
                    // Extraction: everything carried comes out, and the run ends on the player's
                    // own terms rather than on a death.
                    _loot.SecureAll();
                    Chain.Service.Telemetry.Rift(_floor, _plan.Rift.ToString(), "extract", _loot.SecuredCount);
                    CloseRift();
                    // The showcase's last Rift is its ending: the closing card, then the run ends.
                    if (Core.RunFormat.Showcase && _floor >= Core.RunFormat.EndFloor) ShowShowcaseEnding();
                    else EndRun(survived: true);
                },
                onPushOn: () =>
                {
                    // NOT YET: whatever was secured stays secured, the rest stays carried and at
                    // risk, and the tear stays open - the exit door is how the run goes on, and
                    // until the player takes it they may come back and leave after all.
                    if (_rift != null) _hud?.SetRiftPrompt(true);
                    Chain.Service.Telemetry.Rift(_floor, _plan.Rift.ToString(), "push", _loot.SecuredCount);
                    ResaveCleared();   // what was secured, kept by a resume
                });
        }

        void CloseRift()
        {
            if (_rift != null) { Destroy(_rift.gameObject); _rift = null; }

            // A Red Rift's guard goes with it. One called after the clear is not in _alive, and
            // enemies never clear themselves out, so it would follow the player to the next floor.
            if (_redGuard != null)
            {
                foreach (var g in _redGuard)
                    if (g != null && !g.IsDead) Destroy(g.gameObject);
                _redGuard.Clear();
            }
            _redSummoned = false;

            _hud?.SetRiftPrompt(false);
            _hud?.SetRedRiftPrompt(false);
            _hud?.SetRiftTimer(-1f);
        }

        // ------------------------------------------------------------------ puzzle floors

        /// <summary>This floor's puzzle, while it is a puzzle floor and the player is still in
        /// the puzzle room. Like the boss and the Rift it is not in _alive and holds the floor on
        /// its own. See Tuning.Puzzle.</summary>
        Puzzles.PuzzleRoom _puzzle;

        /// <summary>This floor's spire, or null. A UnityEngine.Object reference, so it survives a
        /// domain reload; destroyed with the hazard root when the next room is built.</summary>
        Hazards.Spire _spire;

        /// <summary>The floor's wave cost and how much of it has been killed - what the spire's
        /// rise is measured against. Set when the wave is queued; a share of the COST rather
        /// than of the bodies, so a floor of five elites is not one kill from its spire.</summary>
        float _spirePool, _spireKilled;
        bool _spireRaised;

        /// <summary>
        /// POLLED, not called back (the puzzle's reason). Heal and Repair land once, here; every
        /// other boon is folded into the ledger for the rest of the floor via SetFloorBoon, which
        /// NextFloor drops.
        /// </summary>
        void TickSpire()
        {
            // THE FLOOR EVENT: it rises once a share of the floor's enemies are dead - mid-fight,
            // so taking it is a choice made with a pack still on the floor, not a stroll after.
            // Named as it rises: colour is what draws the player there, and the name is what
            // tells a colourblind player the same thing.
            if (!_spireRaised && _spirePool > 0f && _player != null)
            {
                if (_spireKilled > 0f && _spireKilled >= _spirePool * Tuning.Spire.RiseAtDefeatedFraction)
                {
                    _spireRaised = true;
                    _spire.Rise();
                    _hud?.Flash($"a spire of {Hazards.SpireBoons.NameOf(_spire.Boon)} rises  -  " +
                                Hazards.SpireBoons.Describe(_spire.Boon));
                }
            }

            if (!_spire.TryClaim(out var boon) || _player == null) return;

            switch (boon)
            {
                case Hazards.SpireBoon.Heal:
                    _player.Health.Heal(_player.Health.Max * Tuning.Spire.HealFraction);
                    break;
                case Hazards.SpireBoon.Repair:
                    _profile.Wear.Repair(_profile.Gear,
                                         Tuning.Spire.RepairFraction * Modifiers.Current.RepairMul,
                                         _player.Stats?.Armor ?? 0f);
                    break;
                default:
                    Modifiers.SetFloorBoon(Hazards.SpireBoons.Apply(boon));
                    _floorBoon = (int)boon;   // a delegate can't be snapshotted; the boon can
                    _floorBoonFloorsLeft = Modifiers.Current.SpireExtraFloors;   // Lodestone
                    break;
            }
            _hud?.Flash($"spire of {Hazards.SpireBoons.NameOf(boon)} taken  -  {Hazards.SpireBoons.Describe(boon)}");
            _player?.Effects?.OnSpireTaken();   // Spite Spires, a cost
            Debug.Log($"[Spire] captured {boon} on floor {_floor}");
        }
        /// <summary>The floor's exit, SHUT until the puzzle is solved. Becomes _activeDoor then.</summary>
        FloorDoor _puzzleDoor;
        /// <summary>The way to the adjacent room - giving up and failing both end here.</summary>
        FloorDoor _sideDoor;
        bool _puzzleSettled;

        void BuildPuzzleRoom()
        {
            if (_player == null || _planner == null) return;
            int token = _runToken;
            var kind = _planner.PickPuzzle(_floor);
            _puzzle = Puzzles.PuzzleRoom.Build(kind, _enemyRoot, _player.transform, _floor,
                                               _planner.PuzzleSeed(_floor));
            _puzzleSettled = false;
            _mazeBoxClaimed = false;
            Chain.Service.Telemetry.PuzzleStarted(kind);
            if (kind == Puzzles.PuzzleKind.Maze) AskMazeBox(_puzzle as Puzzles.MazePuzzle, token);

            // A clocked puzzle (the Labyrinth) left part-way is put back as it was: its clock goes on
            // from the seconds spent, plus a moment to find one's feet, and the player stands where
            // they stood. It has no other state - the maze is the seed's.
            _clockFull = _puzzle.Countdown > 0f ? _puzzle.Countdown : 0f;
            _clockCredit = 0f;
            if (_clockFull > 0f && _floorClockSpent > 0f)
            {
                _clockCredit = Mathf.Min(Tuning.Continuation.ReorientSeconds, _floorClockSpent);
                _puzzle.SetClock(Mathf.Max(Tuning.Continuation.ReorientSeconds, _clockFull - _floorClockSpent + _clockCredit));
                Debug.Log($"[Run] {kind} resumed with {_puzzle.Countdown:0.0}s ({_floorClockSpent:0.0}s spent)");
            }
            if (_floorPlaced)
            {
                _player.transform.position = _floorPos;
                var rb = _player.GetComponent<Rigidbody2D>();
                if (rb != null) { rb.position = _floorPos; rb.linearVelocity = Vector2.zero; }
                Physics2D.SyncTransforms();
            }

            // The exit stands where every floor's exit stands, shut. Its walk-through is the
            // ordinary one - only solving the puzzle can open it.
            _puzzleDoor = FloorDoor.Spawn(Arena.NorthDoorPoint, _player.transform, _enemyRoot,
                ScreenElement(), () =>
                {
                    var door = _puzzleDoor;
                    _activeDoor = null;
                    _puzzleDoor = null;
                    if (token != _runToken) { Destroy(door.gameObject); return; }
                    StartCoroutine(FloorTransition(door));
                }, shut: true, inWall: !(_puzzle is Puzzles.MazePuzzle));

            // Far left or right, from the seed, OPEN from the moment the room is entered: the
            // player may decline the puzzle at any point, before trying it or after failing it.
            // Except where the puzzle fills the floor (the labyrinth) - there it opens on a failure.
            if (_puzzle.SideDoorFromStart) SpawnSideDoor();

            // Built under the transition's black, so the close view snaps rather than eases.
            SetCloseView(_puzzle.CloseView, ease: false);

            _hud?.Flash(_puzzle.Intro);
            Debug.Log($"[Floor] puzzle floor {_floor}: {kind}");
        }

        void SpawnSideDoor()
        {
            if (_sideDoor != null || _player == null || _planner == null) return;
            int token = _runToken;
            float side = (_planner.PuzzleSeed(_floor) & 1) == 0 ? -1f : 1f;
            var sideAt = new Vector2(side * (Arena.HalfExtents.x - Tuning.Puzzle.SideDoorInset),
                                     Arena.NorthDoorPoint.y);
            _sideDoor = FloorDoor.Spawn(sideAt, _player.transform, _enemyRoot, ScreenElement(), () =>
            {
                var door = _sideDoor;
                _sideDoor = null;
                if (token != _runToken) { Destroy(door.gameObject); return; }
                StartCoroutine(AdjacentRoom(door));
            }, inWall: !(_puzzle is Puzzles.MazePuzzle));
        }

        // ------------------------------------------------------------------ the close view

        /// <summary>True while the camera is at menu density for a puzzle (the labyrinth).</summary>
        bool _closeView;
        /// <summary>The pull back out: 0..1 while easing, -1 at rest. Not serialized on purpose -
        /// a reload mid-ease just lands the camera at the arena's zoom on the next frame.</summary>
        float _viewEase = -1f, _viewEaseFrom;

        /// <summary>The armoury's zoom - a whole number of screen pixels per MENU texel.</summary>
        static float CloseViewSize => Tuning.Armoury.ViewHalfHeight(Screen.height);

        /// <summary>
        /// The CLOSE VIEW: the camera at the armoury's zoom and the character in its MENU art at
        /// scale 1 - the armoury's own reason for dropping the arena's 4/3: at this zoom 4/3 puts
        /// a body texel on a fractional number of pixels, and it shimmers. Both are undone here
        /// and only here, so a puzzle can never leave the run zoomed in or drawn in menu art.
        /// </summary>
        void SetCloseView(bool on, bool ease)
        {
            // A snap still lands an ease that is under way (a run torn down mid-pull-back must not
            // leave the zoom unsnapped).
            if (on == _closeView && (ease || _viewEase < 0f)) return;
            _closeView = on;
            var rig = _player != null ? _player.Rig : null;
            if (rig != null)
            {
                rig.SetVisualScale(on ? 1f : Tuning.Player.ArenaVisualScale);
                rig.SetDetailArt(on);
            }
            if (_cam == null) return;
            var zoom = _cam.GetComponent<PixelPerfectZoom>();
            float target = on ? CloseViewSize : ArenaViewSize;
            if (zoom == null) { _cam.orthographicSize = target; return; }
            if (ease)
            {
                // Through every size between, unsnapped - snapped, the way out from 1.8 at 1080p
                // is three hard steps (1.8, 2.4, 3.6). Snap comes back on at the end.
                _viewEaseFrom = _cam.orthographicSize;
                _viewEase = 0f;
                zoom.Snap = false;
            }
            else
            {
                _viewEase = -1f;
                zoom.Snap = true;
                zoom.TargetSize = target;
            }
        }

        /// <summary>Every arena frame, before the follow: keeps a held close view snapped to the
        /// window (a resize), and runs the ease back out.</summary>
        void TrackCloseView()
        {
            if (!_closeView && _viewEase < 0f) return;
            var zoom = _cam.GetComponent<PixelPerfectZoom>();
            if (zoom == null) return;
            float target = _closeView ? CloseViewSize : ArenaViewSize;
            if (_viewEase < 0f) { zoom.TargetSize = target; return; }

            _viewEase += Time.unscaledDeltaTime / Tuning.Puzzle.CloseViewOutSeconds;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_viewEase));
            zoom.TargetSize = Mathf.Lerp(_viewEaseFrom, target, k);
            if (_viewEase >= 1f)
            {
                _viewEase = -1f;
                zoom.Snap = true;
                zoom.TargetSize = target;
            }
        }

        /// <summary>0 following the player .. 1 held on the room's centre, zoomed out (a boss's
        /// cadence - <see cref="Bosses.Boss.HoldsCamera"/>). Serialized: a reload keeps the view.</summary>
        [SerializeField] float _held;

        /// <summary>Eases the hold in and out with the boss's cadence: through every size between,
        /// unsnapped (the close view's way), snapped again at either end.</summary>
        void TrackHold()
        {
            bool hold = _boss != null && _boss.HoldsCamera && !_closeView;
            float to = hold ? 1f : 0f;
            if (_held == to) return;
            var zoom = _cam.GetComponent<PixelPerfectZoom>();
            _held = Mathf.MoveTowards(_held, to, Time.unscaledDeltaTime / Tuning.Boss.HoldEaseSeconds);
            float size = Mathf.Lerp(ArenaViewSize, Tuning.Boss.HoldViewHalfHeight, Mathf.SmoothStep(0f, 1f, _held));
            if (zoom == null) { _cam.orthographicSize = size; return; }
            zoom.Snap = _held <= 0f || _held >= 1f;
            zoom.TargetSize = size;
        }

        /// <summary>Drops a held view at once - a run ending or leaving the arena.</summary>
        void ReleaseHold()
        {
            if (_held <= 0f) return;
            _held = 0f;
            var zoom = _cam != null ? _cam.GetComponent<PixelPerfectZoom>() : null;
            if (zoom != null) { zoom.Snap = true; zoom.TargetSize = ArenaViewSize; }
        }

        /// <summary>Reads the puzzle's state once per frame and answers it ONCE.</summary>
        bool _mazeBoxClaimed;

        /// <summary>
        /// Whether this Labyrinth holds the run's QUARTZ box (GEAR.md "Quartz"): one in the LAST band,
        /// else - when the forecast shows no Labyrinth there - one in band 3. The store decides
        /// whether it is there (once per run) and the maze stands it in a dead end.
        /// </summary>
        async void AskMazeBox(Puzzles.MazePuzzle maze, int token)
        {
            if (maze == null || !Tuning.Quartz.Rolls) return;
            int band = RunFormat.EnemyBand(_floor);
            bool eligible = band >= Tuning.Quartz.MazeBand ||
                            (band == Tuning.Quartz.MazeBand - 1 &&
                             !_planner.ForecastsMaze(_floor, RunFormat.FirstFloorOfBand(Tuning.Quartz.MazeBand), RunFormat.EndFloor));
            if (!eligible) return;
            bool present = false;
            try { present = await _store.QuartzMazeAsync(_profile, _runId, _floor, take: false) > 0; }
            catch (Exception e) { Debug.LogWarning($"[Puzzle] floor {_floor}'s Quartz box: {e.Message}"); }
            if (!present || token != _runToken || maze == null || _puzzle != maze) return;
            maze.ShowQuartzBox();
            Debug.Log($"[Puzzle] floor {_floor}'s labyrinth holds a Quartz box");
        }

        async void ClaimMazeBox(int floor)
        {
            int boxes = 0;
            try { boxes = await _store.QuartzMazeAsync(_profile, _runId, floor, take: true); }
            catch (Exception e) { Debug.LogWarning($"[Puzzle] floor {floor}'s Quartz box, taken: {e.Message}"); }
            if (boxes > 0) { _hud?.Flash("QUARTZ BOX"); RefreshItems(); }
        }

        void TickPuzzle()
        {
            if (!_mazeBoxClaimed && _puzzle is Puzzles.MazePuzzle maze && maze.TookQuartzBox)
            {
                _mazeBoxClaimed = true;
                ClaimMazeBox(_floor);
            }
            _hud?.SetPuzzle(_puzzle.Title, _puzzle.Body);
            _hud?.SetCountdown(_puzzle.Countdown);
            SetCloseView(_puzzle.CloseView, ease: true);
            if (_puzzleSettled || _puzzle.State == Puzzles.PuzzleState.Active) return;
            _puzzleSettled = true;

            if (_puzzle.State == Puzzles.PuzzleState.Solved)
            {
                // The side door goes - there is no fight to decline any more. The shut door IS the
                // floor's exit, so it becomes _activeDoor before the reward flow, whose own
                // OpenFloorDoor then finds a door already standing and leaves it alone.
                if (_sideDoor != null) { Destroy(_sideDoor.gameObject); _sideDoor = null; }
                if (DoorsOn)
                {
                    // Its shut door makes way for the reward and the two that follow (GameBootstrap.Doors); the labyrinth
                    // goes with it, or its walls would stand across them.
                    if (_puzzleDoor != null) { Destroy(_puzzleDoor.gameObject); _puzzleDoor = null; }
                    if (_puzzle is Puzzles.MazePuzzle) ClearPuzzle();
                }
                else
                {
                    _puzzleDoor?.Open();
                    _activeDoor = _puzzleDoor;
                }
                Debug.Log($"[Floor] puzzle floor {_floor} solved");
                Chain.Service.Telemetry.PuzzleOver(true);
                OfferFloorReward();
            }
            else
            {
                _puzzleDoor?.Seal();
                // A resume must not hand a failed puzzle back for another go - and the room has
                // nothing left to fight, so the run clock STOPS until the side door (the user's
                // call, 2026-10-29). The service stops its own on this snapshot.
                _puzzleGivenUp = true;
                if (_runSave != null) ResaveEntering(s => { s.PuzzleGivenUp = true; s.ClockStopped = true; });
                Clock.CloseAttempt();
                SpawnSideDoor();   // already standing unless the puzzle filled the floor
                _hud?.Flash("the sigil door is sealed  -  take the side door");
                Debug.Log($"[Floor] puzzle floor {_floor} failed");
            }
        }

        /// <summary>
        /// Through the side door: the same floor's ordinary fight, in a fresh room. Built under
        /// the black screen like any floor change (see FloorTransition for why the pause and the
        /// try/finally), but the floor number does not move - this is the room NEXT to the
        /// puzzle, not the one after it.
        /// </summary>
        IEnumerator AdjacentRoom(FloorDoor door)
        {
            MarkPuzzleGivenUp();   // the floor is this fight now, on a resume too
            // After a failed puzzle the clock stood still: the fight starts it again, here and on the
            // service (the snapshot no longer stopped).
            if (!Clock.AttemptOpen)
            {
                Clock.OpenAttempt(_floor);
                if (_runSave != null && _runSave.ClockStopped) ResaveEntering(s => s.ClockStopped = false);
            }
            _transitioning = true;
            GamePause.Hold(this);
            try
            {
                _player?.Rig?.SetFacingAway(true);
                yield return _fade.FadeOut(DoorFadeSeconds);
                if (door != null) Destroy(door.gameObject);

                ClearPuzzle();
                if (_player != null)
                {
                    _player.transform.position = SouthSpawnPoint();
                    Physics2D.SyncTransforms();
                    _player.Rig?.SetFacingAway(false);
                }

                _spawning = true;
                yield return BuildFight(_runToken);
                ArrivalBeat();
                yield return _fade.FadeIn(DoorFadeSeconds);
            }
            finally
            {
                _transitioning = false;
                GamePause.Release(this);
                _fade.Clear();
            }
        }

        void ClearPuzzle()
        {
            // Switched off before the deferred Destroy: the labyrinth takes its wall mask down in
            // OnDisable, and the adjacent room publishes its own on this same frame.
            if (_puzzle != null) { _puzzle.gameObject.SetActive(false); Destroy(_puzzle.gameObject); _puzzle = null; }
            SetCloseView(false, ease: false);
            if (_sideDoor != null) { Destroy(_sideDoor.gameObject); _sideDoor = null; }
            // Only while still shut: once solved it is _activeDoor and the walk-through owns it.
            if (_puzzleDoor != null && _puzzleDoor != _activeDoor) Destroy(_puzzleDoor.gameObject);
            _puzzleDoor = null;
            _hud?.SetPuzzle(null, null);
            _hud?.SetCountdown(-1f);
        }

        /// <summary>
        /// Is the blade in the player's hand a Rift Blade, for the purposes of how a kill LOOKS?
        ///
        /// Reads the DRAWN weapon, not the equipped one - the resolved loadout, so a transmog
        /// counts. That is the same split the heat repaint lives by and the rule is the same: this
        /// changes a picture and nothing else, so it follows the picture. A skinned Rift Blade
        /// imploding its kills is consistent with a skinned Emberline still heating.
        ///
        /// Recomputed per kill rather than cached at BuildPlayer, because the loadout screen opens
        /// mid-run and a cached answer would keep imploding after the sword had been put away.
        /// </summary>
        bool RiftBladeDrawn()
        {
            if (_profile?.Look == null || _profile.Gear == null) return false;
            var drawn = _profile.Look.Resolve(_profile.Gear);
            // A flag now, not the Rift Blade's id - the Rift Disc implodes its kills too.
            var item = Art.Gear.GearCatalog.Get(drawn.Get(Art.Gear.GearSlot.Weapon));
            return item != null && item.ImplodesKills;
        }

        /// <summary>
        /// Is the blade being DRAWN the katana, for the purpose of whether a draw-cut kill splits
        /// the body? Same "picture follows the picture" rule as <see cref="RiftBladeDrawn"/>: the
        /// bisection is art, so a skinned Zanmato still splits its kills and a plain sword
        /// skinned as Zanmato does not. The finisher's own damage and animation are granted by
        /// the weapon OR the saya relic and are unaffected by this.
        /// </summary>
        bool KatanaDrawn()
        {
            if (_profile?.Look == null || _profile.Gear == null) return false;
            var drawn = _profile.Look.Resolve(_profile.Gear);
            return drawn.Get(Art.Gear.GearSlot.Weapon) == "zanmato_blade";
        }

        /// <summary>
        /// Is the blade being DRAWN one of the reactive weapons (anything Kindled - the Aether
        /// Greatsword, the Aether Longbow, the Aether Dual Discs), for whether a Magnum Opus kill comes
        /// apart into texels? Same "picture follows the picture" rule as <see cref="KatanaDrawn"/>:
        /// the relic grants the art to any weapon of its class, the death is the reactive weapon's.
        /// </summary>
        bool ReactiveWeaponDrawn()
        {
            if (_profile?.Look == null || _profile.Gear == null) return false;
            var drawn = _profile.Look.Resolve(_profile.Gear);
            return Art.Gear.GearCatalog.Get(drawn.Get(Art.Gear.GearSlot.Weapon)) is { Kindled: true };
        }

        /// <summary>
        /// The ledger's hand in what an enemy brings (Induration, Coagulation, Mollification): its
        /// health and armour scaled as it spawns - deep down armour is most of a body, so health
        /// alone was a third of the cost on the card. The wave was bought at the factory's numbers,
        /// so a tougher wave is a longer floor - the cost - not a smaller one.
        /// </summary>
        void Harden(EnemyController enemy)
        {
            var m = Modifiers.Current;
            // PLATED (a cost): an unarmoured body arrives with armour of its own.
            float plated = Exchange.LedgerWorld.PlatedShare(enemy.Elite);
            var hpP = enemy.GetComponent<Health>();
            if (plated > 0f && hpP != null && enemy.GetComponent<Combat.EnemyArmor>() == null)
            {
                float armourMax = hpP.Max * plated;
                var armour = Combat.EnemyArmor.Attach(enemy.gameObject, armourMax, hpP.Max * Tuning.Enemy.ArmorBarFraction);
                Combat.ArmorRing.Attach(enemy.gameObject, armour, enemy.BodyRadius + 0.12f);
            }
            float mul = m.EnemyHealthMul * (enemy.Elite ? m.EliteHealthMul : 1f);
            if (Mathf.Approximately(mul, 1f)) return;
            var hp = enemy.GetComponent<Health>();
            if (hp != null) hp.Configure(hp.Max * mul);
            enemy.GetComponent<Combat.EnemyArmor>()?.Scale(mul);
        }

        void HookDeath(EnemyController enemy)
        {
            var hp = enemy.GetComponent<Health>();
            hp.Died += h =>
            {
                // What this body was worth against the floor's pool - the spire rises on it, a
                // Rift Box drops in proportion to it, and the ledger's per-kill entries count it.
                float cost = Enemies.WaveComposer.Cost(enemy.Kind, enemy.Elite, _floor, enemy.Dross);
                float worth = cost / Enemies.WaveComposer.Ehp(EnemyKind.Chaser, false, _floor);

                if (_player) _player.RegisterKill(enemy.Dross);
                // The board hears every death, whatever caused it - a hit, a burn, a fall.
                if (_player && _player.Board) _player.Board.OnEnemyDied(h);
                if (_player && _player.Effects) _player.Effects.OnEnemyDied(h, worth);

                // REINFORCED (a cost): an elite's death calls more, at the edge like any arrival.
                int reinforced = Modifiers.StacksOf("co_reinforced");
                if (enemy.Elite && reinforced > 0 && _state == State.Playing)
                    for (int i = 0; i < reinforced * Tuning.Overhaul.ReinforcedBodies + (Modifiers.AtMax("co_reinforced") ? 1 : 0); i++)
                        _spawnQueue.Enqueue(new PendingSpawn(EnemyKind.Chaser, false, RandomEdgePoint));

                // BASIC AND ELITE ONLY. This is HookDeath, which is the wave path - a boss has its
                // own Died handler and its own set-piece, and a weapon's cosmetic has no business
                // overriding how a boss dies. Elites come through here too and are included, being
                // a tier on an ordinary enemy rather than a kind of their own.
                // A body that FELL IN has had its death drawn already - down the drop or under
                // the water (Enemies.ChasmFall). A flash or a weapon's death at the lip, where
                // the kill is credited, would show it dying a second time somewhere else.
                if (!enemy.FellIn)
                {
                    if (RiftBladeDrawn())
                        Rifts.RiftImplosion.At(h.transform.position, 0.85f);
                    else if (h.LastDamage.Bisects && KatanaDrawn())
                        Combat.Bisection.At(h.transform, Tuning.Katana.Tint);
                    else if (h.LastDamage.Disintegrates && ReactiveWeaponDrawn())
                        Combat.Disintegration.At(h.transform, h.LastDamage);
                    else   // a pale wisp leaves it and rises (the user's pick, 2026-10-26)
                        Combat.TexelFx.Wisp(Combat.ReleaseCanvas.Feet(h.transform) + Vector2.up * 0.3f, Combat.TexelFx.Bone);
                    // What it leaves on the floor - not for a body that came apart into light.
                    if (!h.LastDamage.Disintegrates || !ReactiveWeaponDrawn())
                    {
                        var src = h.LastDamage.Source;
                        Vector2 away = h.LastDamage.Knockback.sqrMagnitude > 1e-4f ? h.LastDamage.Knockback
                                     : src != null ? (Vector2)(h.transform.position - src.transform.position) : Vector2.zero;
                        Combat.FightMarks.Death(h.transform.position, enemy.Kind, away, enemy.Elite);
                    }
                }

                _spireKilled += cost;
                if (_spirePool > 0f) Hazards.Waking.Progress(_spireKilled / _spirePool);
                // Each body rolls its OWN drops (its place in the wave), so a floor replayed after a
                // resume pays the same drops off the same enemies, whatever order they fall in -
                // nothing to gain by choosing which to kill first.
                int roll = enemy.RollIndex >= 0 ? enemy.RollIndex : LooseRollBase + _floorKills++;
                // The floor's last body - the showcase's owed Rift Box falls off it (RiftBoxOwed).
                bool lastBody = !_spawning && _alive.Count <= 1 && _spawnQueue.Count == 0 && !HasLaterRound
                                && (_gated == null || _gated.Count == 0);
                TryDropRiftBox(h.transform.position, worth, roll, lastBody);
                TryDropGear(h.transform.position, worth, roll);
                _alive.Remove(enemy);
                Destroy(h.gameObject);

                // Room just opened - let the next queued bodies in, as many as now fit (an elite
                // leaving frees room for two or three). Guarded the same way the initial
                // trickle-in is: a death arriving after the run/floor moved on (teardown, a fresh
                // NextFloor) must not spawn into a room nobody's fighting in any more.
                if (_state == State.Playing && _player != null)
                    while (NextSpawnFits()) SpawnQueuedEnemy();
            };
        }

        /// <summary>
        /// A Rift Box, from any enemy, at Tuning.Boss.RiftBoxDropChance per basic Chaser it was
        /// worth (<paramref name="chasers"/>, its wave cost over a Chaser's on this floor) - an
        /// elite is likelier to drop one than a Bubbles, and a floor pays in proportion to its
        /// pool whatever mix it rolled.
        ///
        /// PER ENEMY RATHER THAN PER FLOOR, so the yield scales with how deep the run went on its
        /// own - pools already grow with depth, so nothing has to say "deeper pays better"
        /// a second time. It also makes the box a thing that DROPS off a body in front of the
        /// player rather than a number that appears between floors, which is the whole reason it
        /// is worth being a physical pickup.
        ///
        /// Spawned into the enemy root, so a teardown that clears the wave clears any box lying
        /// on the floor with it - a consumable surviving into the next run would be loot the
        /// player never carried.
        /// </summary>
        void TryDropRiftBox(Vector2 at, float chasers, int kill, bool lastBody)
        {
            if (_player == null) return;
            bool drop;
            using (Rifts.RunRolls.Seeded(_planner?.Seed ?? 0, _floor, Rifts.RunRolls.Kind.KillBox, kill))
                drop = UnityEngine.Random.value < Tuning.Boss.RiftBoxDropChance * chasers * Tuning.GearRoll.FormatDropScale
                                                * (Core.RunFormat.Showcase ? Tuning.Showcase.RiftBoxDropScale : 1f);
            if (!drop && !(lastBody && RiftBoxOwed())) return;
            _lastRiftBoxFloor = _floor;
            LayRiftBoxAt(at);
        }

        /// <summary>The showcase's floor under its Rift Boxes (Tuning.Showcase.RiftBoxEveryFloors):
        /// true from the window's owed floor on, while nothing has dropped in the window yet.</summary>
        bool RiftBoxOwed()
        {
            if (!Core.RunFormat.Showcase || _floor <= 0) return false;
            int every = Tuning.Showcase.RiftBoxEveryFloors;
            int window = (_floor - 1) / every, start = window * every;   // floors start+1 .. start+every
            if (_lastRiftBoxFloor > start) return false;
            int first = Tuning.Showcase.RiftBoxOwedFirst, span = Tuning.Showcase.RiftBoxOwedLast - first + 1;
            uint h = (uint)Rifts.RunRolls.SeedFor(_planner?.Seed ?? 0, window, Rifts.RunRolls.Kind.BoxGuarantee, 0);
            return _floor >= start + first + (int)(h % (uint)span);
        }

        /// <summary>A Rift Box lying on the floor to be taken - a fresh drop, or one a resumed cleared
        /// room puts back with the seconds it had left.</summary>
        void LayRiftBoxAt(Vector2 at, float life = -1f)
        {
            if (_player == null) return;
            Rifts.RiftBoxPickup.Drop(at, _enemyRoot, _player.transform, () =>
            {
                _loot.FindBox();
                Debug.Log($"[Rift] picked up a RIFT BOX (boxes {_loot.TotalBoxes})");
                _hud?.Flash("RIFT BOX");
            }, life);
        }

        /// <summary>
        /// A gear piece from any enemy, at Tuning.GearRoll.EnemyGearDropChance per basic Chaser it
        /// was worth - the Rift Box's measure, so the yield grows with depth the same way. Straight
        /// into the carried loot (at risk until secured or extracted), announced where it fell.
        /// </summary>
        void TryDropGear(Vector2 at, float chasers, int kill)
        {
            if (_player == null || _floor <= 0) return;
            MintedGearRecord drop;
            using (Rifts.RunRolls.Seeded(_planner?.Seed ?? 0, _floor, Rifts.RunRolls.Kind.KillGear, kill))
            {
                float band = RunFormat.EnemyBand(_floor) == 0 ? Tuning.GearRoll.BandZeroGearDropScale : 1f;
                if (UnityEngine.Random.value >= Tuning.GearRoll.EnemyGearDropChance * chasers * Tuning.GearRoll.FormatDropScale * band
                                                * (Core.RunFormat.Showcase ? Tuning.Showcase.GearDropScale : 1f)) return;
                drop = _loot.RollGear(_floor);
            }
            Debug.Log($"[Rift] floor {_floor} enemy dropped {drop.DisplayName} (on the ground)");
            LayGearAt(at, drop);
        }

        /// <summary>A piece lying on the floor to be taken - a fresh drop, or one a resumed cleared
        /// room puts back where it lay.</summary>
        void LayGearAt(Vector2 at, MintedGearRecord drop)
        {
            if (_player == null || drop == null) return;
            _groundGear ??= new List<Rifts.GearPickup>();
            _groundGear.Add(Rifts.GearPickup.Drop(at, drop, _enemyRoot, _player.transform, taken =>
            {
                _loot.Add(taken);
                _hud?.Flash(taken.DisplayName);
                Debug.Log($"[Rift] picked up {taken.DisplayName} " +
                          $"(carrying {_loot.CarriedCount}, secured {_loot.SecuredCount})");
            }, full: () => { SyncCarry(); return _loot.BagFull; },
               onFull: () => _hud?.Flash($"bag full ({_loot.CarryLimit})  -  secure something at a Rift")));
        }

        /// <summary>
        /// The run's bag, with its drops (the user's call, 2026-11-06): a carried piece goes down at
        /// the player's feet and lies there like any drop until the floor is left; a carried Rift
        /// Box is thrown away behind a confirm - it lands, winds down and implodes, and is gone.
        /// </summary>
        void OpenRunInventory(System.Action onClosed)
        {
            SyncCarry();
            InventoryScreen.Open(_canvas.transform, _loot, onClosed,
                onDropGear: gear =>
                {
                    if (_player == null) return;
                    LayGearAt(DropBeside(), gear);
                    Debug.Log($"[Rift] dropped {gear.DisplayName} (carrying {_loot.CarriedCount})");
                },
                onDropBox: closed => ConfirmDialog.Show(_canvas.transform,
                    "DROP A RIFT BOX?",
                    "A dropped Rift Box disappears - it can't be picked up again.",
                    "DROP IT", "KEEP IT",
                    onConfirm: () =>
                    {
                        if (_player == null || !_loot.DropFoundBox()) return;
                        Rifts.RiftBoxPickup.DropFleeting(DropBeside(), _enemyRoot, _player.transform);
                        Debug.Log($"[Rift] dropped a RIFT BOX (boxes {_loot.TotalBoxes})");
                    },
                    onCancel: () => OpenRunInventory(closed)));
        }

        /// <summary>Where a dropped thing lands: a step to the player's side, so the body doesn't
        /// hide it (Arena.NearestFloor in each Drop keeps it on the ground).</summary>
        Vector2 DropBeside() => (Vector2)_player.transform.position + new Vector2(0.6f, -0.2f);

        /// <summary>
        /// The bag's size for where the run stands (Tuning.Boss.CarrySlotsAfter): read off the
        /// deepest floor CLEARED - this one once its reward is taken, else the one before - so it
        /// needs no saving and a resume derives it again. Called before anything reads it.
        /// </summary>
        void SyncCarry()
        {
            if (_loot == null) return;
            _loot.CarryLimit = Tuning.Boss.CarrySlotsAfter(_rewardTaken ? _floor : _floor - 1);
        }

        /// <summary>
        /// Gear dropped this floor and still lying on it. Non-readonly and null-guarded (a reload
        /// gives a fresh list; a lost entry only means a piece that isn't cleared at the door).
        /// The pickups live under _enemyRoot, which survives floor changes - so leaving the floor
        /// has to clear them here, or they would lie in the next room.
        /// </summary>
        List<Rifts.GearPickup> _groundGear = new();

        int GroundGearCount()
        {
            if (_groundGear == null) return 0;
            _groundGear.RemoveAll(g => g == null);
            return _groundGear.Count;
        }

        /// <summary>Leaving the floor leaves what is still on the ground behind - it was never
        /// picked up, so it was never the player's.</summary>
        void LeaveGroundGear()
        {
            if (_groundGear == null) return;
            int left = 0;
            foreach (var g in _groundGear)
                if (g != null) { left++; g.gameObject.SetActive(false); Destroy(g.gameObject); }
            _groundGear.Clear();
            if (left > 0) Debug.Log($"[Rift] left {left} piece(s) of gear behind on floor {_floor}");
        }

        Vector2 RandomEdgePoint()
        {
            // A platform floor's round arrives on its own ground.
            if (HasRegion) return RegionPoint(Tuning.Enemy.SafeSpawnRadius);
            // THE SAFE ZONE (the user's report: a Brimstone Heart arrived beside the entry and its
            // fireballs swept the player before they could move). The edge ellipse runs straight
            // through the arrival point, so a spot within Tuning.Enemy.SafeSpawnRadius of the
            // player is refused and another drawn; failing that, the farthest one tried.
            Vector2 best = Vector2.zero; float bestD = -1f;
            Vector2 at = _player != null ? (Vector2)_player.transform.position : Arena.SouthSpawnPoint;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                var q = EdgePointOnce();
                float d = Vector2.Distance(q, at);
                if (d >= Tuning.Enemy.SafeSpawnRadius) return q;
                if (d > bestD) { bestD = d; best = q; }
            }
            return best;
        }

        Vector2 EdgePointOnce()
        {
            var angle = UnityEngine.Random.value * Mathf.PI * 2f;
            var p = new Vector2(Mathf.Cos(angle) * (HalfWidth - 1.4f),
                                Mathf.Sin(angle) * (HalfHeight - 1.4f));
            // Never on an island (the chasm stones): a body arriving there could never leave. Never
            // inside an edge pillar either (Hazards.EdgePieces): walk in past it.
            if (Arena.OnFloor(p, 0.6f) && !Arena.OnIsland(p, 0.6f) && !Hazards.EdgePieces.Near(p, 0.6f)) return p;
            // The room's shape walled this stretch of edge (a corner block, a hall's flank):
            // walk in toward the middle until there is floor - the pack still arrives from that
            // side of the room, just from the inside face of the wall.
            for (float t = 0.1f; t < 1f; t += 0.1f)
            {
                var q = Vector2.Lerp(p, Vector2.zero, t);
                if (Arena.OnFloor(q, 0.6f) && !Arena.OnIsland(q, 0.6f) && !Hazards.EdgePieces.Near(q, 0.6f)) return q;
            }
            return Arena.NearestFloor(p, 0.6f);
        }

        /// <summary>
        /// Anywhere on the floor, edges included - unlike RandomEdgePoint, which only ever chases
        /// enemies use. Retries a few times against the min-distance floor rather than clamping
        /// into it, so the result stays uniformly random instead of piling up at that radius.
        /// </summary>
        Vector2 RandomFloorPoint(float minDistanceFromPlayer)
        {
            minDistanceFromPlayer = Mathf.Max(minDistanceFromPlayer, Tuning.Enemy.SafeSpawnRadius);   // the safe zone
            if (HasRegion) return RegionPoint(minDistanceFromPlayer);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var p = new Vector2(
                    UnityEngine.Random.Range(-HalfWidth + 1.4f, HalfWidth - 1.4f),
                    UnityEngine.Random.Range(-HalfHeight + 1.4f, HalfHeight - 1.4f));
                if (!Arena.OnFloor(p, 0.6f) || Arena.OnIsland(p, 0.6f)) continue;
                if (_player == null ||
                    Vector2.Distance(p, _player.transform.position) >= minDistanceFromPlayer)
                    return p;
            }
            return RandomEdgePoint();
        }

        /// <summary>The profile's design boxes when the run began - see RunSummary.SecuredDiamondBoxes.
        /// Plain ints: they survive a domain reload.</summary>
        int _runStartDiamondBoxes, _runStartBlackDiamondBoxes;

        /// <summary>The run-end screen's figures, filled by SettleRunAsync for EndRun to show.</summary>
        UI.RunEndScreen.Report _runReport;

        async void EndRun(bool survived)
        {
            if (_state != State.Playing) return;
            if (_profile == null) return;
            _state = State.RunOver;
            // Before anything awaits: the run is ending, and a tab closed from here on must find it
            // ended, not waiting (SettleEndedWaitingAsync). No snapshot is written after this.
            NoteRunEnding(_profile.ProfileId, _runId, survived);
            _runSave = null;
            bool died = _player != null && _player.Health != null && _player.Health.IsDead;
            Chain.Service.Telemetry.EndRun(survived ? "extract" : died ? "death" : "abandon", _floor, Clock.Seconds,
                _player ? _player.Kills : 0, died ? _player.Health.LastDamage : (Combat.DamageInfo?)null);
            // State is already RunOver, so CharacterScreen's onClosed (OpenPauseMenu) no-ops.
            if (PauseScreen.IsOpen) PauseScreen.Close();
            if (InventoryScreen.IsOpen) InventoryScreen.Close();
            if (CharacterScreen.IsOpen) CharacterScreen.Close();
            if (FloorRewardScreen.IsOpen) FloorRewardScreen.Close();
            if (MasteryScreen.IsOpen) MasteryScreen.Close();
            if (ConfirmDialog.IsOpen) ConfirmDialog.Close();

            var tally = new RunTally
            {
                RunId = _runId,
                Element = _player && _player.Resource ? _player.Resource.Element : ElementType.Fire,
                Kills = _player ? _player.Kills : 0,
                DrossKills = _player ? _player.DrossKills : 0,
                Floors = _floor,
                Seconds = Time.time - _runStartTime,
                PendingMastery = _pendingMastery,
                CardMastery = _cardMastery,
                RunCalx = _runCalx,
                StakeGateCleared = _stakeGateCleared,
                RunStartDiamondBoxes = _runStartDiamondBoxes,
                RunStartBlackDiamondBoxes = _runStartBlackDiamondBoxes,
            };
            _pendingMastery = 0;
            _cardMastery = 0;
            _runCalx = 0;
            var weapon = _player ? _player.Weapon : Art.Gear.WeaponClass.Greatsword;
            if (survived) NoteEscape();
            // ALCHEMY: a death, an escape or the tower cleared uses up the start offer (saved with the run's end
            // below); an abandoned run keeps it, so quitting never re-rolls it.
            if (Tuning.Alchemy.On && (survived || died)) new Progression.AlchemyState(_profile).UseStartOffer();

            // An avatar's boxes still outstanding, then floor 100's box, so they are secured and
            // banked with everything else.
            await SettleAvatarBoxesAsync();
            await SettleMilestonesAsync();
            await SettleFinalFloorAsync();
            tally.GuaranteeWeek = _runGuaranteeWeek;

            var summary = await SettleRunAsync(tally, _loot, survived);

            // The run is over on the store's side too - AFTER the run-end checkpoint, so a tab closed
            // between the two finds a run still waiting, and settles it then (it is noted as ended).
            _keeper.End(_runId);
            _waiting = null;

            var report = _runReport ?? new UI.RunEndScreen.Report();
            _runReport = null;
            report.How = survived ? UI.RunEndScreen.Outcome.Escaped
                       : died ? UI.RunEndScreen.Outcome.Fallen : UI.RunEndScreen.Outcome.Abandoned;
            report.Weapon = weapon;
            ShowRunOver(report);
        }

        /// <summary>What a run comes to, for <see cref="SettleRunAsync"/> - read off the live run, or
        /// off a waiting run's snapshot.</summary>
        struct RunTally
        {
            public string RunId;
            public ElementType Element;
            public int Kills, DrossKills, Floors, PendingMastery, CardMastery, RunCalx, GuaranteeWeek;
            public float Seconds;
            public bool StakeGateCleared;
            public int RunStartDiamondBoxes, RunStartBlackDiamondBoxes;
        }

        /// <summary>
        /// THE RUN'S END, settled into the profile and checkpointed: mastery banked, the loot banked
        /// or forfeit, the reward cards' calx, the stake, and the run-end write. The live run's end
        /// (EndRun) and a waiting run's (abandoned from the hub, or one whose end never got written)
        /// both come through here, so the two can never settle a run differently.
        /// </summary>
        async System.Threading.Tasks.Task<RunSummary> SettleRunAsync(RunTally t, Rifts.RunLoot loot, bool survived)
        {
            var summary = new RunSummary
            {
                RunId = t.RunId,
                Element = t.Element,
                Kills = t.Kills,
                // A Dross pays a share of a kill's XP, as it is a share of a body (Tuning.Dross).
                XpEarned = (t.Kills - t.DrossKills) * XpPerKill
                         + Mathf.RoundToInt(t.DrossKills * XpPerKill * Tuning.Dross.XpShare),
                Floors = t.Floors,
                DurationSeconds = t.Seconds,
                Survived = survived,
                EndedAtUtc = DateTime.UtcNow.ToString("o"),
                GuaranteeWeek = t.GuaranteeWeek,
            };

            // What the run-end screen shows (UI/RunEndScreen), read as each part settles.
            var report = new UI.RunEndScreen.Report
            {
                Floor = t.Floors,
                Element = t.Element,
                Kills = t.Kills,
                Seconds = t.Seconds,
                NewBest = t.Floors > _profile.BestFloor && _profile.TotalRuns > 0,
                Gained = Mathf.Max(0, t.PendingMastery),
                FromCards = Mathf.Clamp(t.CardMastery, 0, Mathf.Max(0, t.PendingMastery)),
                StartLevel = _profile.Mastery.For(t.Element).Level,
                StartXp = _profile.Mastery.For(t.Element).Xp,
            };
            _runReport = report;

            if (t.PendingMastery > 0)
            {
                var em = _profile.Mastery.For(t.Element);
                int levels = em.Grant(t.PendingMastery);
                Mastery.Invalidate();
                Debug.Log($"[Mastery] {t.Element} +{t.PendingMastery} xp" +
                          (levels > 0 ? $" -> {levels} level(s), now {em.Level}" : "") +
                          $" (total {_profile.Mastery.TotalLevel})");
            }

            // THE EXTRACTION LOOP'S ONLY WRITE. Whatever was carried and never pushed through a
            // Rift is gone - that is the stake, and it is forfeited HERE rather than on the death
            // itself so there is exactly one place a run's loot is resolved. Secured loot banks on
            // the same checkpoint everything else rides.
            //
            // XP AND MASTERY ARE UNTOUCHED BY EITHER OUTCOME, deliberately: the run economy's rule
            // is that death costs the tradeable stake and never the progression, so a bad
            // extraction is a bad payday rather than a wasted hour.
            int lost = loot.CarriedCount;
            report.Lost.AddRange(loot.Carried);
            report.Home.AddRange(loot.Secured);
            foreach (Art.Gear.LootTier tier in UI.RunEndScreen.BoxTiers)
                if (loot.FoundTieredBoxes(tier) > 0) report.LostBoxes.Add((tier, loot.FoundTieredBoxes(tier)));
            report.LostRiftBoxes = loot.FoundBoxes;
            var boxesBefore = new int[UI.RunEndScreen.BoxTiers.Length];
            for (int i = 0; i < boxesBefore.Length; i++) boxesBefore[i] = _profile.Boxes.Get(UI.RunEndScreen.BoxTiers[i]);
            int riftBefore = _profile.RiftBoxes;
            loot.ForfeitCarried();
            int banked = loot.Bank(_profile);
            if (banked > 0 || lost > 0)
                Debug.Log($"[Rift] banked {banked} piece(s), lost {lost} carried");
            // The reward card's calx rides with the carried loot: home on an extraction, gone on a
            // death. Added before the checkpoint so both stores serialise the same profile - and
            // AFTER Bank, which writes the tiered box counts over the profile's: a box the calx
            // made before it was overwritten away.
            if (t.RunCalx > 0)
            {
                if (survived)
                {
                    int calxBoxes = GearForge.AddCalx(_profile, Tuning.FloorRewards.CalxTier, t.RunCalx);
                    Debug.Log($"[Rift] banked {t.RunCalx} calx" +
                              (calxBoxes > 0 ? $" -> {calxBoxes} {Tuning.FloorRewards.CalxTier} box(es)" : ""));
                }
                else Debug.Log($"[Rift] lost {t.RunCalx} carried calx");
            }
            if (t.RunCalx > 0) { if (survived) report.HomeCalx = t.RunCalx; else report.LostCalx = t.RunCalx; }
            for (int i = 0; i < boxesBefore.Length; i++)
            {
                int gain = _profile.Boxes.Get(UI.RunEndScreen.BoxTiers[i]) - boxesBefore[i];
                if (gain > 0) report.HomeBoxes.Add((UI.RunEndScreen.BoxTiers[i], gain));
            }
            report.HomeRiftBoxes = Mathf.Max(0, _profile.RiftBoxes - riftBefore);
            // What the server's box ledger is credited from - the gain, not the absolute count.
            // Design boxes are never spent mid-run, so the difference is exactly what was secured.
            summary.SecuredDiamondBoxes = Mathf.Max(0, _profile.Boxes.Diamond - t.RunStartDiamondBoxes);
            summary.SecuredBlackDiamondBoxes = Mathf.Max(0, _profile.Boxes.BlackDiamond - t.RunStartBlackDiamondBoxes);

            // THE STAKE SETTLES ON THE SAME CHECKPOINT, keyed on `survived` - which is to say on
            // EXTRACTION: a run only ends survived when the player took it out. Whatever system
            // ends a run extracted has to keep passing that, and the stake follows on its own.
            var (stakeOutcome, stakeItem, payout) =
                GearStake.Resolve(_profile, extracted: survived, gateCleared: t.StakeGateCleared,
                                  new System.Random());
            if (payout != null) Art.Gear.GearCatalog.Register(payout.ToGearItem());
            _stakeLine = stakeOutcome switch
            {
                GearStake.Outcome.Paid     => $"stake        {stakeItem.DisplayName} kept, matching piece claimed",
                GearStake.Outcome.Returned => $"stake        {stakeItem.DisplayName} came home (gate not cleared)",
                GearStake.Outcome.Lost     => $"stake        {stakeItem.DisplayName} DESTROYED",
                GearStake.Outcome.Saved    => $"stake        {stakeItem.DisplayName} came home (insured)",
                _ => null,
            };
            report.Stake = stakeOutcome switch
            {
                GearStake.Outcome.Paid     => $"{stakeItem.DisplayName} kept, matching piece claimed",
                GearStake.Outcome.Returned => $"{stakeItem.DisplayName} came home - gate not cleared",
                GearStake.Outcome.Lost     => $"{stakeItem.DisplayName} destroyed",
                GearStake.Outcome.Saved    => $"{stakeItem.DisplayName} came home - insured",
                _ => null,
            };
            report.StakeLost = stakeOutcome == GearStake.Outcome.Lost;
            if (_stakeLine != null) Debug.Log($"[Stake] {stakeOutcome}: {stakeItem.InstanceId}" +
                                              (payout != null ? $" -> {payout.InstanceId}" : ""));

            // CHECKPOINT 2 of 2.
            await _store.CommitRunAsync(_profile, summary);

            // The taper counter is ACCOUNT state, not character state, so it rides the account
            // write rather than the profile checkpoint. Saved on every run end including a death -
            // a lost run still spent the taper for the floors it cleared, because it also banked
            // the XP for them. The day of the run rides it too: the hub's sigil door stays open for
            // the rest of the day (AccountProfile.LastRunDay).
            if (_account != null) _account.LastRunDay = AccountProfile.UtcDay;
            if (_account != null) await _accounts.SaveAsync(_account);
            return summary;
        }

        /// <summary>The element to open the loadout sheet against - the run's, or the last played
        /// one before a player exists.</summary>
        ElementType ScreenElement()
            => _player != null && _player.Resource != null
                ? _player.Resource.Element
                : _profile.LastElement;

        /// <summary>
        /// The mid-run pause menu: a circle that resumes, in a triangle whose three points are the
        /// loadout sheet, the carried-loot screen and abandoning the run.
        ///
        /// Each point CLOSES this menu and opens that screen; backing out of that screen calls
        /// straight back here (CharacterScreen and InventoryScreen take an onClosed, the abandon
        /// dialog an onCancel). So only ever one screen is up at a time, and this method is the
        /// single re-entry point for all three return paths.
        /// </summary>
        void OpenPauseMenu()
        {
            if (_state != State.Playing || PauseScreen.IsOpen
                || CharacterScreen.IsOpen || InventoryScreen.IsOpen || ConfirmDialog.IsOpen)
                return;

            PauseScreen.Open(_canvas.transform,
                onCharacter: () =>
                {
                    PauseScreen.Close();
                    CharacterScreen.Open(_canvas.transform, ScreenElement(), OpenPauseMenu);
                },
                onInventory: () =>
                {
                    PauseScreen.Close();
                    OpenRunInventory(OpenPauseMenu);
                },
                onEndRun: () =>
                {
                    PauseScreen.Close();
                    AskLeaveRun();   // suspend for later, or abandon
                },
                onSettings: () =>
                {
                    PauseScreen.Close();
                    OpenSettings();
                });
        }

        /// <summary>Settings, from the hub or the pause menu. Mid-run, closing it returns to the
        /// pause menu - through Controller Configuration and back as well.</summary>
        void OpenSettings()
            => SettingsScreen.Open(_canvas.transform, OpenControlsScreen,
                                   _state == State.Playing ? OpenPauseMenu : null,
                                   Chain.Web.ChainWallet.Available ? OpenWalletMenu : null,
                                   OpenHudSettings);

        /// <summary>HUD &amp; TOUCH, the same closes-this-opens-that hand-off as
        /// <see cref="OpenControlsScreen"/>.</summary>
        void OpenHudSettings()
        {
            if (SettingsScreen.IsOpen) SettingsScreen.Close();
            HudSettingsScreen.Open(_canvas.transform, () =>
            {
                HudSettingsScreen.Close();
                OpenSettings();
            });
        }

        /// <summary>
        /// Closes SettingsScreen and opens ControlsScreen; ControlsScreen's own BACK button closes
        /// it and reopens SettingsScreen through this same method - the same closes-this-opens-
        /// that hand-off OpenPauseMenu's three points already use, never nested.
        /// </summary>
        void OpenControlsScreen()
        {
            if (SettingsScreen.IsOpen) SettingsScreen.Close();
            ControlsScreen.Open(_canvas.transform, () =>
            {
                ControlsScreen.Close();
                OpenSettings();
            });
        }

        /// <summary>
        /// Confirm before throwing a run away. Names what is actually lost: the floor in progress
        /// yields nothing, while mastery from floors already cleared was banked as they finished
        /// and is kept. Backing out returns to the pause menu it was opened from.
        /// </summary>
        void AskAbandonRun()
        {
            if (ConfirmDialog.IsOpen || _state != State.Playing) return;

            int kills = _player != null ? _player.Kills : 0;
            int carried = _loot.CarriedCount;
            string carriedLine = carried == 0
                ? " Everything on this floor is lost."
                : carried == 1
                    ? " The 1 carried piece you have not secured at a Rift is lost."
                    : $" The {carried} carried pieces you have not secured at a Rift are lost.";
            string body =
                $"Floor {_floor} is not complete, so it pays nothing.\n\n" +
                $"You keep the {kills} kill{(kills == 1 ? "" : "s")} and the mastery from floors " +
                "you already cleared." + carriedLine;
            var staked = GearStake.Staked(_profile);
            if (staked != null) body += $" Your staked {staked.DisplayName} is destroyed.";

            ConfirmDialog.Show(_canvas.transform, "ABANDON RUN?", body,
                "ABANDON", "KEEP PLAYING",
                onConfirm: () => EndRun(false),
                onCancel: OpenPauseMenu);
        }

        /// <summary>Remove everything a run owns. Safe to call when no run is running.</summary>
        void TeardownRun()
        {
            ReleaseHold();   // a boss's held view never outlives the run
            _runToken++;
            StopAllCoroutines();   // in-flight NextFloor would spawn against a destroyed player
            _spawning = false;
            // FloorTransition's own finally already clears this when StopAllCoroutines disposes
            // it. Cleared again here for the same reason _spawning is: a run boundary is where
            // this class asserts its state rather than inferring it, and a _transitioning stuck
            // true would silently stop every floor after it from ever advancing.
            _transitioning = false;

            // A run can end with a screen still up - abandoning from the confirm dialog, or dying
            // while one is open. Those screens are about to be closed or destroyed and would never
            // release their hold, leaving the menu frozen.
            FloorRewardScreen?.Close();
            ExchangeScreen?.Close();
            TransmuteScreen?.Close();
            _circle = null;
            CharacterScreen?.Close();
            InventoryScreen?.Close();
            PauseScreen?.Close();
            GamePause.ReleaseAll();

            foreach (var e in _alive) if (e) Destroy(e.gameObject);
            _alive.Clear();
            _spawnQueue.Clear();
            DropRounds();
            Enemies.EnemyRegistry.Prune();

            // The boss owns a coroutine and a hazard layer, neither of which is a child of
            // _enemyRoot's wave and neither of which stops on its own. Ceased explicitly, for the
            // documented reason: a coroutine outliving its run is one of this project's own
            // lifecycle bugs, and here it would leave slices erupting on the main menu.
            if (_boss != null) { _boss.Cease(); Destroy(_boss.gameObject); _boss = null; }
            CloseRift();
            ClearPuzzle();
            DamageNumbers.Teardown();
            DamageNumbers.Hidden = false;
            ArmorRing.Hidden = false;
            Enemies.EnemyController.TelegraphStrength = 1f;
            Hazards.FloorPits.PlayerImmune = null;
            Hazards.Tornado.PlayerImmune = null;
            Hazards.FloorPits.PlayerDamageMul = null;
            Hazards.ProjectionLines.CalmAll();
            Exchange.SolNiger.Clear();
            Player.LucidRims.Clear();
            _floorBoonFloorsLeft = 0;
            Hitstop.Teardown();
            CameraKick.Teardown();
            FinisherHits.Teardown();

            // Deactivate before destroying: Destroy is deferred to end of frame, so without this
            // the outgoing player keeps taking hits from the outgoing enemies and its death
            // handler fires against whatever run has started in the meantime.
            if (_enemyRoot)
            {
                _enemyRoot.gameObject.SetActive(false);
                Destroy(_enemyRoot.gameObject);
                _enemyRoot = null;
            }

            // The door is parented under _enemyRoot, already gone above - explicit here anyway,
            // matching every other run-owned reference in this method, rather than relying on
            // Unity's destroyed-object equality to make the field read null on its own.
            _activeDoor = null;

            if (_hazardRoot)
            {
                Destroy(_hazardRoot.gameObject);
                _hazardRoot = null;
            }

            if (_player)
            {
                if (_onPlayerDied != null && _player.Health != null)
                    _player.Health.Died -= _onPlayerDied;
                _player.gameObject.SetActive(false);
                Destroy(_player.gameObject);
            }
            _onPlayerDied = null;

            // DestroyImmediate: a deferred Destroy would leave the old HUD alive for the rest of
            // the frame, and the replacement is built before it ever runs.
            if (_hud) DestroyImmediate(_hud);
            _player = null;
            _hud = null;
        }

        // ------------------------------------------------------------------ continuation
        //
        // A RUN SURVIVES A CLOSED TAB, A CRASH OR A LOST CONNECTION, AND A PLAYER CAN LEAVE ONE TO
        // COME BACK TO (CONTINUATION.md - option 2, the user's lean of 2026-10-13).
        //
        //     SNAPSHOTS   the whole run (Chain.RunSnapshot) at every floor's START (NextFloor) and
        //                 at its CLEAR - then again once the deal is answered and once the reward is
        //                 taken - to the run store beside the character (Chain.IRunStore)
        //     HEARTBEATS  health and armour, while they move, every Tuning.Continuation.BeatSeconds
        //     RESUME      a floor in progress is REPLAYED from its start - the same room, wave and
        //                 drops (Rifts.RunRolls) - at the LOWER of the snapshot's health and the
        //                 beat's: leaving buys a replay, never a heal. A cleared floor comes back as
        //                 its cleared room, the deal and the reward waiting with the same choices.
        //     LEAVE       the pause menu's bottom ring: SUSPEND (the run waits at the sigil door) or
        //                 ABANDON (a death, as it always was)
        //
        // While a run waits, its character is the run's: no equipping and no mastery board, which
        // the run read once as it began. A waiting run is never dropped silently - the gate offers
        // it back, and ending it there settles it as a death. The stake rides in it.

        RunKeeper NewKeeper()
        {
            var k = new RunKeeper(() => _runs) { Superseded = OnRunSuperseded };
            // A domain reload rebuilt the keeper mid-run: it carries on under the run's session.
            if (_profile != null && !string.IsNullOrEmpty(_runSession)) k.Begin(_profile.ProfileId, _runSession);
            return k;
        }

        /// <summary>A run in flight under a session of its own - a new run's, or the one a resume claimed.</summary>
        void BeginRunSession(string session = null)
        {
            _runSession = session ?? Guid.NewGuid().ToString("N");
            _keeper.Begin(_profile.ProfileId, _runSession);
            _floorKills = 0;
            _floorSpawns = 0;
            _rewardRerolls = 0;
            _puzzleGivenUp = false;
            _resumeBossDown = 0;
            _bossStartDown = 0;
            _beatBossDown = 0;
            _resumeClockSpent = _floorClockSpent = 0f;
            _resumeRiftCollapsed = _floorRiftCollapsed = _resumePlaced = _floorPlaced = false;
            _clockFull = _clockCredit = 0f;
            _beatHealth = -1f;
            _beatWear = -1f;
            _beatAt = 0f;
        }

        static LootBoxes CopyBoxes(LootBoxes b) => b == null ? new LootBoxes() : new LootBoxes
        {
            Bronze = b.Bronze, Silver = b.Silver, Gold = b.Gold, Diamond = b.Diamond, BlackDiamond = b.BlackDiamond,
        };

        static List<DurabilityEntry> CopyWear(List<DurabilityEntry> entries)
        {
            var list = new List<DurabilityEntry>();
            if (entries != null)
                foreach (var e in entries)
                    if (e != null) list.Add(new DurabilityEntry { ItemId = e.ItemId, Current = e.Current });
            return list;
        }

        float WearSum()
        {
            float sum = 0f;
            if (_profile?.Wear?.Entries != null)
                foreach (var e in _profile.Wear.Entries) if (e != null) sum += e.Current;
            return sum;
        }

        /// <summary>The run as it stands, written down. ENTERING is taken before the floor is planned
        /// (its Floor is the one about to be entered); CLEARED after, with the room's door, Rift and
        /// ground loot, and the screens still to come.</summary>
        RunSnapshot CaptureRun(RunStage stage, int pending)
        {
            var s = new RunSnapshot
            {
                RunId = _runId,
                ProfileId = _profile.ProfileId,
                Seq = (_runSave?.Seq ?? 0) + 1,
                SavedAtUtc = DateTime.UtcNow.ToString("o"),
                Element = ScreenElement(),
                Stage = stage,
                Floor = stage == RunStage.Entering ? _floor + 1 : _floor,
                PendingScreens = stage == RunStage.Cleared ? pending : 0,
                RewardRerolls = stage == RunStage.Cleared ? _rewardRerolls : 0,
                PuzzleGivenUp = stage == RunStage.Entering ? _resumeGivenUp : _puzzleGivenUp,
                BossEighthsDown = stage == RunStage.Entering ? _resumeBossDown : 0,
                ClockSpent = stage == RunStage.Entering ? _resumeClockSpent : 0f,
                RiftCollapsed = stage == RunStage.Entering && _resumeRiftCollapsed,
                Placed = stage == RunStage.Entering && _resumePlaced,
                PosX = _resumePos.x,
                PosY = _resumePos.y,
                Planner = _planner?.Copy(),
                Wish = _runWish ?? "",   // the doors and reshapes: CaptureRunDoors, below
                MetalRifts = new List<int>(_metalRiftsUsed ?? new List<int>()),
                RunSeconds = Time.time - _runStartTime,
                RunClock = Clock.Seconds,
                Format = Core.RunFormat.WireName,
                PendingMastery = _pendingMastery,
                CardMastery = _cardMastery,
                RunCalx = _runCalx,
                RunCalxTaken = _runCalxTaken,
                StakeGateCleared = _stakeGateCleared,
                LastRiftBoxFloor = _lastRiftBoxFloor,
                GuaranteeWeek = _runGuaranteeWeek,
                RunStartRiftBoxes = _runStartRiftBoxes,
                RunStartBoxes = CopyBoxes(_runStartBoxes),
                Loot = _loot.Capture(),
                Ledger = Modifiers.Capture(),
                FloorBoon = _floorBoon,
                FloorBoonFloorsLeft = _floorBoonFloorsLeft,
                PhialCardFrom = _phialCardFrom,
                Health = _player.Health.Current,
                Wear = CopyWear(_profile.Wear.Entries),
            };
            if (stage == RunStage.Cleared)
            {
                s.PlanCategory = _plan.Category;
                s.PlanRift = _plan.Rift;
                s.PlanForced = _plan.Forced;
                s.Rift = _rift == null ? RiftSave.None
                       : _rift.Sealed ? RiftSave.Sealed
                       : _rift.Unstable ? RiftSave.None
                       : RiftSave.Open;
                s.RiftSecured = _rift != null ? _rift.Secured : 0;
                s.FinalFloorUnsettled = _finalAsk != null;
                s.AvatarUnsettledFloor = _avatarAsk != null ? _avatarAskFloor : 0;
                if (_groundGear != null)
                    foreach (var g in _groundGear)
                        if (g != null && !g.Taken && g.Record != null)
                            s.Ground.Add(new GroundGear { Record = g.Record, X = g.transform.position.x, Y = g.transform.position.y });
                // A Rift Box the last kills dropped is still lying there through the deal and the
                // reward (their pause stops its clock) - it comes back with the room.
                foreach (var b in FindObjectsByType<Rifts.RiftBoxPickup>(FindObjectsInactive.Exclude))
                    if (b != null && !b.Taken && !b.Fleeting)
                        s.GroundBoxes.Add(new GroundBox { X = b.transform.position.x, Y = b.transform.position.y, Life = b.LifeSeconds });
            }
            CaptureRunDoors(s);
            _player.CaptureRun(s);
            if (_player.Effects != null) _player.Effects.CaptureCounters(s);
            return s;
        }

        /// <summary>Snapshot the live run and send it. A no-op outside a run, or once one is ending.</summary>
        void SaveRun(RunStage stage, int pending = 0)
        {
            if (_state != State.Playing || _player == null || _player.Health == null || _profile == null
                || _planner == null || string.IsNullOrEmpty(_runSession)) return;
            var s = CaptureRun(stage, pending);
            _runSave = s;
            _keeper.Save(s);
            _beatHealth = s.Health;
            _beatWear = WearSum();
            _beatBossDown = BossEighthsDownNow();
            _beatAt = Time.unscaledTime;
        }

        /// <summary>
        /// A cleared room changed (a Rift opened or used, floor 100's box credited): written again -
        /// but ONLY once its screens are done. While the deal or the reward is still to come, the
        /// stage's own snapshot is the resume point, taken BEFORE the screen's side effects: after
        /// them, a resume would build the deal a second time (its clocks ticking twice, the next
        /// deal's owed changes already spent) or pay the floor's mastery and taper again. What
        /// changes meanwhile is written by the next stage's snapshot.
        /// </summary>
        void ResaveCleared()
        {
            if (_runSave != null && _runSave.Stage == RunStage.Cleared && _runSave.PendingScreens == 0)
                SaveRun(RunStage.Cleared, 0);
        }

        /// <summary>A Curator reroll spent: the waiting reward's snapshot learns only that - the rest
        /// of it stays as it was before the reward's own side effects (see ResaveCleared).</summary>
        void ResaveRerolls()
        {
            var at = _runSave;
            if (at == null || at.Stage != RunStage.Cleared || at.PendingScreens != 1) return;
            var s = JsonUtility.FromJson<RunSnapshot>(JsonUtility.ToJson(at));
            s.Seq = at.Seq + 1;
            s.SavedAtUtc = DateTime.UtcNow.ToString("o");
            s.RewardRerolls = _rewardRerolls;
            _runSave = s;
            _keeper.Save(s);
        }

        /// <summary>
        /// This floor's puzzle is behind the player (given up, or failed): the floor-start snapshot is
        /// told so, and a resume builds the adjacent room's fight rather than the puzzle. The snapshot
        /// stays the floor's START - its health and armour only come down to what they are now.
        /// </summary>
        void MarkPuzzleGivenUp()
        {
            _puzzleGivenUp = true;
            Chain.Service.Telemetry.PuzzleOver(false);
            if (_runSave != null && !_runSave.PuzzleGivenUp) ResaveEntering(s => s.PuzzleGivenUp = true);
        }

        /// <summary>
        /// Something about THIS floor that a replay must not undo (a puzzle given up, a Collapsing
        /// Rift run out): the floor-start snapshot copied, changed, and sent again. It stays the
        /// floor's START - so what the fight has taken since (health, armour, the boss, a clock) is
        /// folded in as the heartbeat it replaces would have carried it, never given back.
        /// </summary>
        void ResaveEntering(Action<RunSnapshot> change)
        {
            var at = _runSave;
            if (at == null || at.Stage != RunStage.Entering || at.Floor != _floor
                || _player == null || _player.Health == null) return;
            var now = BeatNow();
            var w = new SuspendedRun { Snapshot = at, Beat = now };
            var s = JsonUtility.FromJson<RunSnapshot>(JsonUtility.ToJson(at));
            s.Seq = at.Seq + 1;
            s.SavedAtUtc = DateTime.UtcNow.ToString("o");
            s.Health = w.Health;
            s.Wear = w.Wear();
            s.BossEighthsDown = w.BossEighthsDown;
            s.ClockSpent = w.ClockSpent;
            s.Placed = w.Placed;
            s.PosX = w.PosX;
            s.PosY = w.PosY;
            change?.Invoke(s);
            _runSave = s;
            _keeper.Save(s);
        }

        /// <summary>
        /// The run's first-run hints (UI/FirstRunHints), asked in the order a new player meets
        /// them; each shows once per character, one at a time. The exchange's is asked in Update,
        /// over its screen.
        /// </summary>
        void TickHints()
        {
            if (_player == null || !UI.FirstRunHints.Ready(_floor)) return;
            bool touch = Controls.TouchMode, pad = Controls.GamepadMode;
            var me = UI.FirstRunHints.OnScreen(_player.transform.position);
            const string green = "<color=#7fd27f>GREEN</color>";

            if (!UI.FirstRunHints.Seen("move"))
            {
                UI.FirstRunHints.Offer("move",
                    touch ? "DRAG ON THE LEFT TO MOVE  -  ATTACK TO SWING"
                    : pad ? $"LEFT STICK TO MOVE  -  {GamepadGlyphs.Attack} TO ATTACK"
                    : "WASD TO MOVE  -  CLICK TO ATTACK", me);
                return;
            }

            // LOCK-ON (the user's call, 2026-11-13: it replaced auto-target, and nothing else teaches it): the first
            // time an enemy is close enough to lock and nothing is locked, the line points at that enemy.
            var targeting = _player.Targeting;
            if (!UI.FirstRunHints.Seen("lock") && targeting != null && !targeting.IsLocked && !_player.Ledger.NoLock)
            {
                foreach (var e in _alive)
                {
                    if (e == null) continue;
                    if (Vector2.Distance(e.transform.position, _player.transform.position) > targeting.LockRadius) continue;
                    UI.FirstRunHints.Offer("lock",
                        touch ? "TAP AN ENEMY TO LOCK ON  -  TAP IT AGAIN TO LET GO"
                        : pad ? "CLICK THE RIGHT STICK TO LOCK ON  -  FLICK IT TO SWITCH"
                        : "TAB TO LOCK ON THE ENEMY UNDER THE CURSOR  -  TAB AGAIN TO LET GO",
                        UI.FirstRunHints.OnScreen(e.transform.position), me);
                    return;
                }
            }

            var bar = _player.StrikeBarFilling;
            if (bar != null)
            {
                UI.FirstRunHints.Offer("bar",
                    touch ? $"TAP ATTACK AS THE BAR REACHES {green}"
                    : pad ? $"{GamepadGlyphs.Attack} AS THE BAR REACHES {green}"
                    : $"CLICK AS THE BAR REACHES {green}", UI.FirstRunHints.OnScreen(bar.position));
                return;
            }

            if (_player.ArtAimPossible && !UI.FirstRunHints.Seen("aim"))
            {
                Vector2? at = me;
                if (touch && _touchControls != null && _touchControls.ButtonCentre("ATTACK", out var b)) at = b;
                UI.FirstRunHints.Offer("aim",
                    touch ? "HOLD ATTACK AND DRAG TO AIM THE ART"
                    : pad ? $"HOLD {GamepadGlyphs.Attack} AND AIM WITH THE RIGHT STICK"
                    : "HOLD THE MOUSE BUTTON AND POINT TO AIM THE ART", at);
                return;
            }

            if (!UI.FirstRunHints.Seen("guard"))
            {
                foreach (var e in _alive)
                {
                    if (e == null || e.TelegraphRemaining <= 0f) continue;
                    if (Vector2.Distance(e.transform.position, _player.transform.position) > Tuning.Hints.GuardReach) continue;
                    UI.FirstRunHints.Offer("guard",
                        $"A WIND-UP: {(touch ? "GUARD" : pad ? GamepadGlyphs.Guard : "Q")} TO DEFEND",
                        UI.FirstRunHints.OnScreen(e.transform.position), me);
                    return;
                }
            }

            // The meter's first fill: what the release button does with it.
            if (!UI.FirstRunHints.Seen("meter") && Controls.ReleaseProgress01 != null && Controls.ReleaseProgress01() >= 0.999f)
            {
                Vector2? at = _hud != null ? _hud.SealScreen : null;
                if (touch && _touchControls != null && _touchControls.ButtonCentre("ABILITY", out var b)) at = b;
                string fire = touch ? "TAP ABILITY TO RELEASE IT" : pad ? $"{GamepadGlyphs.Release} TO RELEASE IT" : "RIGHT-CLICK TO RELEASE IT";
                UI.FirstRunHints.Offer("meter",
                    "YOUR ELEMENT METER IS FULL\n" + fire +
                    (_player.Resource != null && _player.Resource.HasHold ? "  -  HOLD FOR YOUR SECOND RELEASE" : ""), at, me);
                return;
            }

            if (_riftHintRun == _runToken && _rift != null)
                UI.FirstRunHints.Offer("rift", "THE BLUE RIFT ENDS THE SHOWCASE  -  STEP THROUGH",
                    UI.FirstRunHints.OnScreen(_rift.transform.position), me);
        }

        /// <summary>
        /// THE DEAL OVERVIEW (the user's call, 2026-11-13): the first deal walks through the whole exchange in
        /// steps - the scale, stacks and the Rubedo, costs and the Nigredo, the circle and the Albedo,
        /// combinations, and refusing. Replaces the one-line "exchange" hint.
        /// </summary>
        void OfferDealOverview()
        {
            Vector2? At(string part) => ExchangeScreen.HintAnchor(part, out var p) ? p : (Vector2?)null;
            var steps = new List<(string, Vector2?)>
            {
                ("EVERY DEAL IS A BENEFIT AND A BURDEN\nTHE SCALE TIPS TO THE HEAVIER SIDE", At("scale")),
                ("TAKE A BENEFIT AGAIN TO STACK IT\nAT FULL STACKS IT BECOMES A RUBEDO AND PLAYS DIFFERENTLY", At("boon")),
                ("BURDENS STACK TOO\nA FULL BURDEN BECOMES A NIGREDO", At("cost")),
                ("STAND IN A LIT CIRCLE TO TRANSMUTE A NIGREDO INTO AN ALBEDO\nTHE LONGER YOU CARRY IT, THE STRONGER IT COMES OUT", null),
                ("HOLD THE RIGHT TWO AND A COMBINATION OPENS, MARKED NEW\nFEEDS COUNTS WHAT YOU HOLD THAT A BENEFIT WORKS WITH", At("boon")),
            };
            if (ExchangeScreen.CanDismiss)
                steps.Add(($"REFUSE TO TAKE NOTHING\n{ExchangeScreen.RefusalsLeft} REFUSALS LEFT THIS RUN", At("refuse")));
            UI.FirstRunHints.Mark("exchange");
            UI.FirstRunHints.OfferSteps("deals", steps);
        }

        /// <summary>Health and armour since the last snapshot, sent while they move - polled from Update.</summary>
        /// <summary>Also sent AT ONCE when the boss crosses an eighth - a step it can't lose again.</summary>
        void TickRunBeat()
        {
            if (_runSave == null || _player == null || _player.Health == null) return;
            bool bossStep = BossEighthsDownNow() != _beatBossDown;
            if (!bossStep)
            {
                // A running clock beats every second whatever health does - its seconds ARE the state.
                if (ClockRunning(out _))
                {
                    if (Time.unscaledTime - _beatAt < Tuning.Continuation.ClockBeatSeconds) return;
                }
                // A fight beats on its cadence whatever health does too: the service times every
                // floor ATTEMPT itself (web/service runProgress.ts - the run clock), and a floor left
                // part-way counts up to the last beat it heard. A quiet fight sending none would be
                // timed as if it stopped at its last hit.
                else if (FightLive())
                {
                    if (Time.unscaledTime - _beatAt < Tuning.Continuation.BeatSeconds) return;
                }
                else
                {
                    if (Mathf.Approximately(_player.Health.Current, _beatHealth) && Mathf.Approximately(WearSum(), _beatWear)) return;
                    if (Time.unscaledTime - _beatAt < Tuning.Continuation.BeatSeconds) return;
                }
            }
            SendBeat();
        }

        /// <summary>A floor is being FOUGHT: a wave arriving or alive, a boss, or a puzzle in play -
        /// the time the run clock counts (SHORT-DESCENT.md: from the first spawn to the clear).</summary>
        /// <summary>A fight on this floor: a wave arriving or alive, or a boss - FightLive without the puzzles.</summary>
        bool FightOn() =>
            _state == State.Playing && _floor > 0 &&
            (_spawning || _alive.Count > 0 || _spawnQueue.Count > 0 || _boss != null);

        bool FightLive() =>
            _state == State.Playing && _floor > 0 &&
            (_spawning || _alive.Count > 0 || _spawnQueue.Count > 0 || _boss != null ||
             (_puzzle != null && _puzzle.State == Puzzles.PuzzleState.Active));

        /// <summary>
        /// Whether a clock is running on this floor (the Labyrinth's, a Collapsing Rift's), and the
        /// seconds of it truly SPENT - the reorientation a resume granted is added back, so the
        /// next resume grants it against the real time, never on top of the last one.
        /// </summary>
        bool ClockRunning(out float spent)
        {
            spent = 0f;
            float left = _puzzle != null && _puzzle.Countdown >= 0f ? _puzzle.Countdown
                       : _rift != null && _rift.Unstable ? _rift.Remaining
                       : -1f;
            if (left < 0f || _clockFull <= 0f) return false;
            spent = Mathf.Max(0f, _clockFull - left + _clockCredit);
            return true;
        }

        /// <summary>The fight since the last snapshot, as a heartbeat carries it.</summary>
        RunBeat BeatNow()
        {
            ClockRunning(out float spent);
            bool maze = _puzzle is Puzzles.MazePuzzle && _puzzle.State == Puzzles.PuzzleState.Active;
            Vector2 at = _player != null ? (Vector2)_player.transform.position : Vector2.zero;
            return new RunBeat
            {
                RunId = _runId,
                Seq = _runSave != null ? _runSave.Seq : 0,
                Health = _player != null && _player.Health != null ? _player.Health.Current : 0f,
                Wear = CopyWear(_profile?.Wear?.Entries),
                BossEighthsDown = BossEighthsDownNow(),
                ClockSpent = spent,
                Placed = maze,
                PosX = at.x,
                PosY = at.y,
                RunClock = Clock.Seconds,
            };
        }

        /// <summary>The live boss's health in whole eighths taken, rounded in its favour - a boss at
        /// 40% is three down (it would come back at 50%). 0 with no boss.</summary>
        int BossEighthsDownNow()
        {
            if (_boss == null || _boss.Health == null || _boss.Health.Max <= 0f) return 0;
            int steps = Tuning.Continuation.BossSteps;
            float left = _boss.Health.Current / _boss.Health.Max;
            // The epsilon keeps a boss restored to exactly 6/8 at six, not seven, through float error.
            int up = Mathf.CeilToInt(left * steps - 1e-4f);
            return Mathf.Clamp(steps - up, 0, steps - 1);
        }

        void SendBeat()
        {
            if (_runSave == null || _player == null || _player.Health == null || _profile == null) return;
            var beat = BeatNow();
            // Not taken (a snapshot is ahead of it): left unmarked, so the next tick tries again.
            if (!_keeper.Beat(beat)) return;
            _beatHealth = beat.Health;
            _beatWear = WearSum();
            _beatBossDown = beat.BossEighthsDown;
            _beatAt = Time.unscaledTime;
        }

        /// <summary>The window losing focus may be the tab closing: the run's health goes now.</summary>
        void OnApplicationFocus(bool focus)
        {
            if (!focus && _state == State.Playing) SendBeat();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && _state == State.Playing) SendBeat();
        }

        async void SaveAccount()
        {
            if (_account == null) return;
            try { await _accounts.SaveAsync(_account); }
            catch (Exception e) { Debug.LogWarning($"[Run] account not saved: {e.Message}"); }
        }

        // ---- a run that ended while its end was still being written

        static string EndedKey(string profileId) => "equivalence.run-ended." + profileId;

        /// <summary>Noted on THIS device the moment a run starts to end, before anything awaits - a tab
        /// closed while the end is written finds the run ended, never waiting to be resumed.</summary>
        static void NoteRunEnding(string profileId, string runId, bool survived)
        {
            if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(runId)) return;
            PlayerPrefs.SetString(EndedKey(profileId), runId + (survived ? "|extracted" : "|died"));
            PlayerPrefs.Save();
        }

        /// <summary>How this device saw <paramref name="runId"/> end - true extracted, false died -
        /// or null when it never saw it end.</summary>
        static bool? EndedAs(string profileId, string runId)
        {
            var v = PlayerPrefs.GetString(EndedKey(profileId), "");
            if (string.IsNullOrEmpty(runId) || !v.StartsWith(runId + "|")) return null;
            return v.EndsWith("|extracted");
        }

        // ---- the hub: a run waiting

        /// <summary>Asks the run store what waits for this character. Never throws.</summary>
        async System.Threading.Tasks.Task LookUpWaitingRunAsync()
        {
            _waiting = null;
            _waitingUnknown = false;
            if (_profile == null) return;
            RunLookup look;
            try { look = await _runs.LoadAsync(_profile.ProfileId); }
            catch (Exception e)
            {
                Debug.LogWarning($"[Run] could not ask for a waiting run: {e.Message}");
                _waitingUnknown = true;
                return;
            }
            if (!look.Read) { _waitingUnknown = true; return; }
            if (look.Run?.Snapshot == null || string.IsNullOrEmpty(look.Run.Snapshot.RunId)) return;
            _waiting = look.Run;
            var s = _waiting.Snapshot;
            Debug.Log($"[Run] {_profile.ProfileId} has run {s.RunId} waiting: {s.Element}, floor {s.Floor} ({s.Stage}" +
                      (s.Stage == RunStage.Cleared ? $", {s.PendingScreens} screen(s) to come" : "") + $"), seq {s.Seq}");
        }

        /// <summary>
        /// A waiting run that in fact ENDED - its end noted on this device but never all written
        /// (NoteRunEnding), or already in the character's runs - is settled as it ended and taken
        /// off the store, never offered as a resume.
        /// </summary>
        async System.Threading.Tasks.Task SettleEndedWaitingAsync()
        {
            var w = _waiting;
            if (w?.Snapshot == null || _profile == null) return;
            bool committed = Committed(w.Snapshot.RunId);
            bool? ended = EndedAs(_profile.ProfileId, w.Snapshot.RunId);
            if (!committed && ended == null) return;   // genuinely waiting
            Debug.Log($"[Run] run {w.Snapshot.RunId} ended before its end was all written - settling it as " +
                      (committed ? "already committed" : ended == true ? "an extraction" : "a death"));
            try { await SettleWaitingAsync(w, ended ?? false); }
            catch (Exception e) { Debug.LogWarning($"[Run] could not settle run {w.Snapshot.RunId}: {e.Message}"); }
        }

        bool Committed(string runId)
            => _profile?.RecentRuns != null && _profile.RecentRuns.Exists(r => r != null && r.RunId == runId);

        /// <summary>
        /// A WAITING run, ended without being played: settled into the profile exactly as the live
        /// run's end would be (SettleRunAsync) from its snapshot - the armour as the beat left it,
        /// the loot's banked pools rebased on the profile now - then taken off the store. Claimed
        /// first, so the end is this session's to write and a device still playing it stops.
        /// Null when it had already been committed (only its store row went).
        /// </summary>
        async System.Threading.Tasks.Task<RunSummary> SettleWaitingAsync(SuspendedRun w, bool survived)
        {
            var s = w.Snapshot;
            string session = Guid.NewGuid().ToString("N");
            var claimed = await _runs.ClaimAsync(_profile.ProfileId, s.RunId, session);
            if (claimed?.Snapshot != null) { w = claimed; s = w.Snapshot; }

            RunSummary summary = null;
            if (!Committed(s.RunId))
            {
                _profile.Wear.Entries = w.Wear();
                var loot = new Rifts.RunLoot();
                loot.Restore(s.Loot, s.RunStartRiftBoxes, s.RunStartBoxes, _profile);
                var tally = new RunTally
                {
                    RunId = s.RunId,
                    Element = s.Element,
                    Kills = s.Kills,
                    DrossKills = s.DrossKills,
                    Floors = s.Floor,
                    Seconds = s.RunSeconds,
                    PendingMastery = s.PendingMastery,
                    CardMastery = s.CardMastery,
                    RunCalx = s.RunCalx,
                    StakeGateCleared = s.StakeGateCleared,
                    GuaranteeWeek = s.GuaranteeWeek,
                    // Rebased pools: the profile's count now is where this run's gain is measured from.
                    RunStartDiamondBoxes = _profile.Boxes.Diamond,
                    RunStartBlackDiamondBoxes = _profile.Boxes.BlackDiamond,
                };
                // An avatar's boxes, asked again - the service answers the decision it recorded.
                if (s.AvatarUnsettledFloor > 0)
                {
                    AvatarBoxes? answered = null;
                    try { answered = await _store.AvatarBoxesAsync(_profile, s.RunId, s.AvatarUnsettledFloor); }
                    catch (Exception e) { Debug.LogWarning($"[Rift] avatar boxes, asked at settling: {e.Message}"); }
                    if (answered != null)
                    {
                        for (int i = 0; i < answered.Value.Diamond; i++) loot.FindTieredBox(Art.Gear.LootTier.Diamond);
                        for (int i = 0; i < answered.Value.BlackDiamond; i++) loot.FindTieredBox(Art.Gear.LootTier.BlackDiamond);
                    }
                }
                // Floor 100's box, asked again - the service answers the decision it recorded.
                if (s.FinalFloorUnsettled)
                {
                    FinalFloorReward? answered = null;
                    try { answered = await _store.FinalFloorRewardAsync(_profile, s.RunId); }
                    catch (Exception e) { Debug.LogWarning($"[Rift] floor {Rifts.RunLoot.FinalFloor}'s box, asked at settling: {e.Message}"); }
                    var reward = answered ?? FinalFloorReward.Unanswered;
                    loot.FindTieredBoxes(reward.Tier, reward.Count);
                    loot.SecureAllBoxes();
                    if (reward.Guaranteed) tally.GuaranteeWeek = reward.Week;
                }
                if (survived) loot.SecureAll();
                summary = await SettleRunAsync(tally, loot, survived);
            }

            _keeper.Begin(_profile.ProfileId, session);
            _keeper.End(s.RunId);
            await _keeper.FlushAsync(Tuning.Continuation.LeaveFlushSeconds);
            _waiting = null;
            return summary;
        }

        /// <summary>A hub fixture that would change the character refuses while a run waits - the run
        /// read its gear and board once, as it began. True when it refused.</summary>
        bool GuardWaitingRun()
        {
            if (_waiting?.Snapshot == null || ConfirmDialog.IsOpen) return _waiting != null;
            var s = _waiting.Snapshot;
            ConfirmDialog.ShowNotice(_canvas.transform, "A RUN IS WAITING",
                $"Your {s.Element.ToString().ToLowerInvariant()} run on floor {s.Floor} holds this character as it " +
                "went in - its gear and its mastery board stay as they are until the run ends.\n\n" +
                "Resume it, or end it, at the sigil door.",
                "OK");
            return true;
        }

        string DescribeWaiting(RunSnapshot s)
        {
            string where = s.Stage == RunStage.Cleared
                ? $"Floor {s.Floor} is cleared" + (s.PendingScreens > 0 ? " - its reward still waits for you." : ".")
                : $"Floor {s.Floor} begins again from its start.";
            int carried = s.Loot?.Carried?.Count ?? 0;
            string loot = carried == 0 ? "" : carried == 1 ? " 1 carried piece rides with it." : $" {carried} carried pieces ride with it.";
            var staked = GearStake.Staked(_profile);
            string stake = staked != null ? $" So does your staked {staked.DisplayName}." : "";
            return $"{s.Element.ToString().ToUpperInvariant()}  -  {s.Kills} kill{(s.Kills == 1 ? "" : "s")}.\n\n{where}{loot}{stake}";
        }

        /// <summary>The gate, with a run waiting: carry it on, end it, or leave it be.</summary>
        void AskWaitingRun()
        {
            if (_waiting?.Snapshot == null || ConfirmDialog.IsOpen || _state != State.Hub) return;
            ConfirmDialog.ShowChoice(_canvas.transform, "YOUR RUN WAITS", DescribeWaiting(_waiting.Snapshot),
                "END IT", "RESUME", "NOT NOW",
                onConfirm: AskEndWaiting, onAlt: ResumeRun, onCancel: null);
        }

        void AskEndWaiting()
        {
            var s = _waiting?.Snapshot;
            if (s == null || ConfirmDialog.IsOpen) return;
            int carried = s.Loot?.Carried?.Count ?? 0;
            string body = $"It ends as a death on floor {s.Floor}. You keep the {s.Kills} kill{(s.Kills == 1 ? "" : "s")}, " +
                          "the mastery from floors you cleared, and everything secured at a Rift." +
                          (carried == 0 ? "" : carried == 1 ? " The 1 carried piece is lost." : $" The {carried} carried pieces are lost.");
            var staked = GearStake.Staked(_profile);
            if (staked != null) body += $" Your staked {staked.DisplayName} is destroyed" +
                                        (_profile.StakeInsured ? " - unless insured, which brings it home." : ".");
            ConfirmDialog.Show(_canvas.transform, "END THE RUN?", body, "END IT", "KEEP IT",
                onConfirm: EndWaitingRun, onCancel: AskWaitingRun);
        }

        async void EndWaitingRun()
        {
            var w = _waiting;
            if (w?.Snapshot == null || _state != State.Hub) return;
            try
            {
                var summary = await SettleWaitingAsync(w, survived: false);
                await ShowHubAsync();
                ConfirmDialog.ShowNotice(_canvas.transform, "RUN ENDED",
                    summary == null ? "The run had already ended." :
                    $"Floor {summary.Floors}  -  {summary.Kills} kill{(summary.Kills == 1 ? "" : "s")}." +
                    (_stakeLine != null ? "\n\n" + _stakeLine.Replace("stake        ", "Stake: ") : ""),
                    "OK");
            }
            catch (Exception e) { Debug.LogError($"[Run] ending the waiting run failed: {e}"); }
        }

        async void ResumeRun()
        {
            try { await ResumeRunAsync(); }
            catch (Exception e) { Debug.LogError($"[Convergence] ResumeRun failed: {e}"); }
        }

        /// <summary>
        /// THE RESUME. The run is claimed (from now this session writes it; any other is told to
        /// stop), the run's systems are put back from its snapshot - planner, ledger, loot rebased
        /// on the profile now, the wheel, kills and streak, health and armour at the lower of
        /// snapshot and beat - and the floor is built again under the black: from its start, or as
        /// its cleared room. No run-start checkpoint: this is the same run.
        /// </summary>
        async System.Threading.Tasks.Task ResumeRunAsync()
        {
            if (_state != State.Hub || _waiting?.Snapshot == null || !ReadyForRun("ResumeRun")) return;

            string session = Guid.NewGuid().ToString("N");
            var w = await _runs.ClaimAsync(_profile.ProfileId, _waiting.Snapshot.RunId, session);
            if (_state != State.Hub) return;
            if (w?.Snapshot == null)
            {
                // Ended elsewhere, or the store could not be reached - ask again what waits.
                await LookUpWaitingRunAsync();
                ConfirmDialog.ShowNotice(_canvas.transform, "THE RUN COULD NOT BE RESUMED",
                    _waiting == null ? "It has already ended - on another device, or in another window."
                                     : "Its save could not be reached. Try again in a moment.",
                    "OK");
                return;
            }
            var s = w.Snapshot;
            // The run comes back in the FORMAT it started in (Core.RunFormat) - its rules are its own.
            if (!string.IsNullOrEmpty(s.Format))
                Core.RunFormat.Current = Core.RunFormat.FromWire(s.Format);
            // The run clock carries on from the last beat heard (Core.RunClock) - never restarted.
            Clock.Restore(w.RunClock);

            await LeaveHubAsync();

            _runId = s.RunId;
            _finalAsk = null;
            _avatarAsk = null;
            _milestoneAsks?.Clear();
            _runGuaranteeWeek = s.GuaranteeWeek;
            _pendingMastery = s.PendingMastery;
            _cardMastery = s.CardMastery;
            _runCalx = s.RunCalx;
            _runCalxTaken = s.RunCalxTaken;
            _runStartTime = Time.time - s.RunSeconds;
            _planner = s.Planner?.Copy() ?? new Rifts.FloorPlanner(Guid.NewGuid().GetHashCode());
            RestoreRunAlchemy(s);
            RestoreRunDoors(s);
            _alive.Clear();
            _spawnQueue.Clear();
            ResetRounds();

            // The loot's banked pools, rebased on the profile as it is now - and from here measured
            // from it, which is what the next snapshot records as the run's start.
            _loot.Restore(s.Loot, s.RunStartRiftBoxes, s.RunStartBoxes, _profile);
            _runStartRiftBoxes = _profile.RiftBoxes;
            _runStartBoxes = CopyBoxes(_profile.Boxes);
            _runStartDiamondBoxes = _profile.Boxes.Diamond;
            _runStartBlackDiamondBoxes = _profile.Boxes.BlackDiamond;

            // The ledger (and a spire's boon still riding it) BEFORE the player is built: max health
            // and the wheel's size are read from it there.
            Modifiers.Restore(s.Ledger);
            _floorBoon = s.FloorBoon;
            _floorBoonFloorsLeft = s.FloorBoonFloorsLeft;
            _phialCardFrom = s.PhialCardFrom;
            if (_floorBoon >= 0) Modifiers.SetFloorBoon(Hazards.SpireBoons.Apply((Hazards.SpireBoon)_floorBoon));
            _stakeGateCleared = s.StakeGateCleared;
            _lastRiftBoxFloor = s.LastRiftBoxFloor;
            _stakeLine = null;
            _profile.Wear.Entries = w.Wear();

            BeginRunSession(session);
            _runSave = s;
            _resumeGivenUp = s.Stage == RunStage.Entering && s.PuzzleGivenUp;
            _resumeBossDown = s.Stage == RunStage.Entering ? w.BossEighthsDown : 0;
            if (s.Stage == RunStage.Entering)
            {
                _resumeClockSpent = w.ClockSpent;
                _resumeRiftCollapsed = s.RiftCollapsed;
                _resumePlaced = w.Placed;
                _resumePos = new Vector2(w.PosX, w.PosY);
            }
            _rewardRerolls = s.Stage == RunStage.Cleared ? s.RewardRerolls : 0;

            BuildRunScene(s.Element);
            _player.RestoreRun(s);
            NoteRunStart(s.Element, resumed: true, floor: s.Floor);
            if (_player.Effects != null) _player.Effects.RestoreCounters(s);
            _player.Health.Restore(w.Health);
            _hud.Flash(s.Stage == RunStage.Cleared ? $"run resumed  -  floor {s.Floor}, cleared"
                                                   : $"run resumed  -  floor {s.Floor}, from its start");
            Debug.Log($"[Run] resumed {s.RunId} at floor {s.Floor} ({s.Stage}), {w.Health:0} hp" +
                      (w.Beat != null && w.Beat.Seq == s.Seq ? $" (beat {w.Beat.Health:0}, snapshot {s.Health:0})" : ""));

            _waiting = null;
            _state = State.Playing;
            if (s.Stage == RunStage.Entering)
            {
                _floor = s.Floor - 1;
                StartCoroutine(BuildUnderBlack(NextFloor()));
            }
            else StartCoroutine(BuildUnderBlack(ResumeClearedRoom(s)));
        }

        /// <summary>A floor built under the black screen, then revealed - FloorTransition without the
        /// walk to a door (see it for why the pause and the try/finally).</summary>
        IEnumerator BuildUnderBlack(IEnumerator build)
        {
            _transitioning = true;
            GamePause.Hold(this);
            try
            {
                yield return build;
                ArrivalBeat();
                yield return _fade.FadeIn(DoorFadeSeconds);
            }
            finally
            {
                _transitioning = false;
                GamePause.Release(this);
                _fade.Clear();
            }
        }

        /// <summary>
        /// A CLEARED floor, stood up again: its scenery and walls, the open door, the Rift as it was
        /// (open, or a Red one still sealed - and breakable), and gear still lying where it fell.
        /// No hazards or enemies - the fight is over. Then whatever screens were still to come.
        /// </summary>
        IEnumerator ResumeClearedRoom(RunSnapshot s)
        {
            int token = _runToken;
            _spawning = true;
            _floor = s.Floor;
            // A Short Descent left during its ending: its final floor was cleared and written down -
            // the run ends now, as it would have when the ending closed.
            if (Core.RunFormat.Short && s.Floor >= Rifts.RunLoot.FinalFloor)
            {
                _spawning = false;
                yield return null;
                if (token == _runToken && _state == State.Playing) EndRun(survived: true);
                yield break;
            }
            _plan = new Rifts.FloorPlan(s.Floor, s.PlanCategory, s.PlanRift, s.PlanForced);
            _rewardTaken = true;
            _puzzleGivenUp = s.PuzzleGivenUp;
            _fightStart = -1f;
            _stuckWatch?.NotifyFloorChanged();
            DressArena(_floor);
            if (_hazardRoot != null)
                foreach (Transform child in _hazardRoot) Destroy(child.gameObject);
            bool walled = !IsBossFloor(_floor) && (s.PlanCategory != Rifts.FloorCategory.Puzzle || s.PuzzleGivenUp);
            Hazards.RoomWalls.Apply(walled ? _planner.ShapeFor(_floor) : null, _hazardRoot);

            // Realtime: built under BuildUnderBlack's pause (NextFloor's note on why).
            yield return new WaitForSecondsRealtime(0.4f);
            if (token != _runToken || _state != State.Playing || _player == null) { _spawning = false; yield break; }

            // The showcase's last floor has no door - its Blue Rift is the way out, open whatever was saved.
            bool showcaseEnd = Core.RunFormat.Showcase && _floor >= Core.RunFormat.EndFloor;
            if (!showcaseEnd && !DoorsOn) OpenFloorDoor();
            switch (showcaseEnd ? RiftSave.Open : s.Rift)
            {
                case RiftSave.Open:
                    if (TearRift())
                    {
                        _rift.Secured = s.RiftSecured;
                        _hud?.SetRiftPrompt(true);
                    }
                    break;
                case RiftSave.Sealed:
                    OpenRedRift();
                    break;
            }
            if (s.Ground != null)
                foreach (var g in s.Ground)
                    if (g?.Record != null) LayGearAt(new Vector2(g.X, g.Y), g.Record);
            if (s.GroundBoxes != null)
                foreach (var b in s.GroundBoxes)
                    if (b != null) LayRiftBoxAt(new Vector2(b.X, b.Y), b.Life);
            if (s.FinalFloorUnsettled) ClaimFinalFloor();
            if (s.AvatarUnsettledFloor > 0) ClaimAvatarBoxes(s.AvatarUnsettledFloor);
            _spawning = false;

            if (DoorsOn && !showcaseEnd) { if (s.PendingScreens > 0) DropReward(); else StandDoors(); }
            else if (s.PendingScreens >= 2) OfferDeal();
            else if (s.PendingScreens == 1) OfferFloorRewardCards();
        }

        // ---- leaving a run

        /// <summary>The pause menu's bottom ring: suspend the run for later, or abandon it.</summary>
        void AskLeaveRun()
        {
            if (ConfirmDialog.IsOpen || _state != State.Playing) return;

            // A run the store never took (its run start never reached the service) cannot wait for
            // anyone - leaving it is abandoning it.
            if (_runSave == null || _keeper.Refusing || _keeper.Dead) { AskAbandonRun(); return; }

            string where = _runSave.Stage == RunStage.Cleared
                ? "it picks up here, in this cleared room"
                : $"floor {_floor} starts again from its beginning, at the health you have now";
            ConfirmDialog.ShowChoice(_canvas.transform, "LEAVE THE RUN?",
                $"SUSPEND keeps it: the run waits for you at the sigil door, and {where}. " +
                "Until then this character's gear and mastery board stay as they are.\n\n" +
                "ABANDON ends it here, as a death.",
                "ABANDON", "SUSPEND", "KEEP PLAYING",
                onConfirm: AskAbandonRun, onAlt: SuspendRun, onCancel: OpenPauseMenu);
        }

        /// <summary>
        /// SUSPEND: the run is written as it stands - a cleared room as a fresh snapshot, a fight as
        /// a last heartbeat on its floor-start snapshot - and the player goes back to the hub. Nothing
        /// is settled: the run, its stake with it, waits at the gate.
        /// </summary>
        async void SuspendRun()
        {
            if (_runSave == null || _state != State.Playing) return;
            try
            {
                // A cleared room with nothing left to show is written as it stands; one with a screen
                // up already has its resume point (ResaveCleared says why it must not be redone).
                if (_runSave.Stage == RunStage.Cleared) ResaveCleared();
                // Nothing more of the run plays from here - no death, no floor logic, no further writes.
                _state = State.RunOver;
                GamePause.Hold(this);
                await RunAsTask(_fade.FadeOut(DoorFadeSeconds));

                // The beat goes once any snapshot ahead of it has landed (a beat waiting behind one
                // is dropped - it belongs to the snapshot before).
                bool sent = await _keeper.FlushAsync(Tuning.Continuation.LeaveFlushSeconds);
                if (_runSave.Stage == RunStage.Entering && _player != null && _player.Health != null)
                {
                    _beatAt = 0f;
                    _keeper.Beat(BeatNow());
                    sent = await _keeper.FlushAsync(Tuning.Continuation.LeaveFlushSeconds) && sent;
                }
                if (!sent) Debug.LogWarning("[Run] left before the last write landed - the run waits as its store last heard it");
                Debug.Log($"[Run] suspended {_runId} on floor {_floor} ({_runSave.Stage})");

                _runSave = null;
                TeardownRun();   // releases every pause, this one included
                await LookUpWaitingRunAsync();
                await ShowHubAsync();
                await RunAsTask(_fade.FadeIn(DoorFadeSeconds));
            }
            catch (Exception e) { Debug.LogError($"[Run] suspending failed: {e}"); }
        }

        /// <summary>Another session took this run over (a resume elsewhere): it is left here unsettled -
        /// it carries on there.</summary>
        void OnRunSuperseded()
        {
            if (_state != State.Playing) return;
            _state = State.RunOver;
            _runSave = null;
            Debug.LogWarning($"[Run] {_runId} was resumed in another session - leaving it here, unsettled");
            TeardownRun();
            ShowHub();
            ConfirmDialog.ShowNotice(_canvas.transform, "RUN CONTINUED ELSEWHERE",
                "This run was resumed in another window or on another device, and carries on there. " +
                "Nothing of it was lost - it can be taken back at the sigil door.",
                "OK");
            // The gate shows what the store holds - the run, as the other session last wrote it.
            RefreshWaiting();
        }

        async void RefreshWaiting()
        {
            try { await LookUpWaitingRunAsync(); }
            catch (Exception e) { Debug.LogWarning($"[Run] could not refresh the waiting run: {e.Message}"); }
        }

        void ShowRunOver(UI.RunEndScreen.Report report)
        {
            TeardownRun();
            report.Themes.AddRange(_themesWon);
            _themesWon.Clear();
            var end = GetComponent<UI.RunEndScreen>();
            if (end == null) end = gameObject.AddComponent<UI.RunEndScreen>();
            end.Show(_canvas.transform, report, ReturnToHub);
        }

        void ReturnToHub()
        {
            GetComponent<UI.RunEndScreen>()?.Close();
            if (_enemyRoot) Destroy(_enemyRoot.gameObject);
            if (_hazardRoot) Destroy(_hazardRoot.gameObject);
            ShowHub();
            // The week's showcase ending: the thank-you as the hub comes back (NoteEscape).
            if (_thanksOnArrival is { } thanks)
            {
                _thanksOnArrival = null;
                UI.SupportCard.Open(_canvas.transform, thanks);
            }
        }

        // ------------------------------------------------------------------ the thank-you (UI/SupportCard)

        /// <summary>The thank-you to open when the hub comes back, or null.</summary>
        UI.SupportCard.Escape? _thanksOnArrival;

        /// <summary>
        /// An ESCAPE, noted before the run-end checkpoint so it saves with it (the user's picks,
        /// 2026-11-03): the showcase's ending (floor 10's boss, then its Blue Rift) opens the thank-you
        /// on arrival the first time each week; otherwise a character's first escape leaves the sealed
        /// letter on the hub's table, which opens it. The thank-you on arrival counts as the letter.
        /// </summary>
        void NoteEscape()
        {
            if (_profile == null) return;
            var e = new UI.SupportCard.Escape
            {
                Floor = _floor,
                Secured = _loot != null ? _loot.SecuredCount : 0,
                Seconds = Clock.Seconds,
                Element = (_player && _player.Resource ? _player.Resource.Element : ElementType.Fire).ToString(),
                Weapon = (_player ? _player.Weapon : Art.Gear.WeaponClass.Greatsword).ToString(),
            };
            // The "was there" mark: the account's first showcase escape (saved with the run's account write).
            if (Core.RunFormat.Showcase && _account != null && string.IsNullOrEmpty(_account.ShowcaseEscapedUtc))
                _account.ShowcaseEscapedUtc = DateTime.UtcNow.ToString("o");

            int week = FinalFloorReward.ThisWeek;
            if (Core.RunFormat.Showcase && _floor >= Core.RunFormat.EndFloor && _account != null && _account.ThanksWeek != week)
            {
                _account.ThanksWeek = week;   // saved with the run's account write
                _thanksOnArrival = e;
                if (_profile.EscapeLetter == 0) _profile.EscapeLetter = 2;
                return;
            }
            if (_profile.EscapeLetter != 0) return;
            _profile.EscapeLetter = 1;
            _profile.EscapeLetterRun = new EscapeRecord
            {
                Floor = e.Floor, Secured = e.Secured, Seconds = e.Seconds, Element = e.Element, Weapon = e.Weapon,
            };
        }

        /// <summary>The sealed letter on the table: read once, it opens the thank-you for that escape.</summary>
        void ReadLetter()
        {
            if (_profile == null || _profile.EscapeLetter != 1) return;
            var r = _profile.EscapeLetterRun ?? new EscapeRecord();
            _profile.EscapeLetter = 2;
            SaveHubLook();
            _hub?.TakeLetter();
            UI.SupportCard.Open(_canvas.transform, new UI.SupportCard.Escape
            {
                Floor = r.Floor, Secured = r.Secured, Seconds = r.Seconds,
                Element = string.IsNullOrEmpty(r.Element) ? "Fire" : r.Element, Weapon = r.Weapon,
            });
        }
    }
}
