using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Convergence.Core
{
    /// <summary>
    /// Every input the game reads, in one place, with the device it came from made irrelevant.
    ///
    /// This exists because the project was written against <c>Keyboard.current</c> and
    /// <c>Mouse.current</c> directly, in eighteen places, and A PHONE HAS NEITHER. Two of those
    /// eighteen were not merely unresponsive on a touch device, they were fatal:
    /// <c>GameBootstrap.Update</c> and <c>PlayerController.Update</c> both opened with
    /// <c>if (kb == null) return;</c>, so with no keyboard attached the whole game loop - floor
    /// clearing, run start, camera tracking, every attack - simply never ran. Nothing about that
    /// looks like an input problem from the outside; the game just sits there.
    ///
    /// So the rule is: NOTHING OUTSIDE THIS FILE TOUCHES A DEVICE. A caller asks for an action,
    /// not for a key, and a new input device is one edit here rather than eighteen.
    ///
    /// **Edges are computed here, not read off the device.** The Input System's
    /// <c>wasPressedThisFrame</c> only exists for real controls, and half the actions below can
    /// now come from an on-screen button that has no such thing. Taking the edge of the UNION in
    /// one place is what lets a virtual button and a physical key be the same action rather than
    /// two branches at every call site.
    ///
    /// <see cref="Sync"/> is lazy and idempotent per frame, so this needs no component, no
    /// execution order and no initialisation - the first getter to be called each frame does the
    /// work and the rest read the same snapshot.
    /// </summary>
    public static class Controls
    {
        // ---------------------------------------------------------------- virtual input
        //
        // Written by UI/TouchControls, which runs at a negative execution order so its state is
        // already up to date by the time anything asks. LEVEL state only - never an edge - because
        // the edge is this file's job and a virtual button that set its own would fire twice or
        // not at all depending on which Update happened to run first.

        public static Vector2 VirtualMove;
        /// <summary>A virtual aim - written by TouchControls while the ATTACK button is dragged
        /// to aim a weapon art (see <see cref="Aim"/>).</summary>
        public static Vector2 VirtualAim;
        public static bool VirtualAttack;
        /// <summary>The combat depth prototype's art button, pressed on the touch overlay's ART button.</summary>
        public static bool VirtualArt;
        /// <summary>DEV: the attack and art buttons held from a test driver (Editor/DepthDriver) - the touch overlay
        /// writes VirtualAttack and VirtualArt every frame, so a scripted hold cannot ride on them.</summary>
        public static bool DevAttack, DevArt, DevGuard, DevUse;
        /// <summary>DEV (Editor/DepthDriver): a held stick, added to the move like the touch stick's.</summary>
        public static Vector2 DevMove;
        public static bool VirtualRelease;
        public static bool VirtualSecondAbility;
        public static bool VirtualInteract;
        public static bool VirtualCancel;
        public static bool VirtualLoadout;
        public static bool VirtualAlt;
        public static bool VirtualHang;
        public static bool VirtualTurnLeft;
        public static bool VirtualTurnRight;
        /// <summary>The touch overlay's PHIAL button.</summary>
        public static bool VirtualPhial;
        /// <summary>The hub's SETTINGS pill - touch has no Escape or Select.</summary>
        public static bool VirtualSettings;
        /// <summary>The hub's BAG pill (a run reaches its carried loot through MENU).</summary>
        public static bool VirtualInventory;

        /// <summary>
        /// True while the left mouse button is on one of the overlay's buttons - set by
        /// TouchControls from the press until the frame it lets go. The overlay's buttons are
        /// clickable as well as tappable (the user's call, 2026-10-29: they are drawn on every
        /// device, so a click on one that did nothing read as the button being broken), and a
        /// click that pressed a button is THAT button's: it must not also swing (LMB is attack)
        /// or land on whatever screen sits under it.
        /// </summary>
        public static bool MouseClaimed;

        /// <summary>
        /// Which set of on-screen buttons is up.
        ///
        /// Data on this static rather than a method on the overlay, so anything that changes what
        /// the player can do - the room while carrying a trophy, the bootstrap between hub and run
        /// - just says what state it is in and never needs a reference to a UI object it does not
        /// own. The overlay reads it; nothing reads the overlay.
        /// </summary>
        public enum Context { Hidden, Hub, Placing, Arena, Modal }

        public static Context Screen = Context.Hidden;

        /// <summary>
        /// Whether the ability button should read as live. Set by whoever owns the run so the
        /// button can be dim exactly when pressing it would do nothing - the one thing a touch
        /// player cannot discover by hovering.
        /// </summary>
        public static System.Func<bool> ReleaseReady;

        /// <summary>The minimal run HUD's "becoming pressable" signals (the user's pick, 2026-12-20: ping once, then a
        /// slow pulse): the release at FULL (ReleaseReady can be true from a fifth of a charge, so it cannot carry
        /// the pulse), and the phial while health is low and a drink is left. Wired by GameBootstrap.</summary>
        public static System.Func<bool> ReleaseFull, PhialUrgent;

        /// <summary>The spell the run carries (Alchemy on), for the ability button's sign; null without Alchemy or a
        /// run - the button shows the element's triangle then. Set by whoever owns the run, like ReleaseReady.</summary>
        public static System.Func<MetalKind?> CarriedMetal;

        /// <summary>Same as <see cref="ReleaseReady"/>, for the chest's defensive ability (GUARD)
        /// - dim exactly while it's on cooldown, which a touch player has no other way to see.</summary>
        public static System.Func<bool> GuardReady;
        /// <summary>The phial's charges left and whether a drink would go now (Player.Phial) - the
        /// touch button's count and dimming.</summary>
        public static System.Func<int> PhialCharges;
        public static System.Func<bool> PhialReady;

        /// <summary>Whether a weapon art the hand can aim is pending - a drag on the touch ATTACK
        /// button aims only then (PlayerController.ArtAimPossible). Wired by GameBootstrap like
        /// the Ready flags above.</summary>
        public static System.Func<bool> ArtAimable;

        /// <summary>THE ART BUTTON (COMBAT-DEPTH.md, the combat depth prototype): whether the weapon art has its own
        /// button right now (the greatsword with the prototype on) - right mouse then fires the art, not the
        /// release; whether one is paid for (the touch ART button's dimming, the wheel's prompt); whether a drag on
        /// the touch ART button aims it; and the next art's glyph for that button. Wired by GameBootstrap.</summary>
        public static System.Func<bool> ArtOnButton, ArtReady, ArtButtonAimable;
        /// <summary>The meter toward the next art's price, 0 to 1, for the ART button's ring (the minimal run HUD).</summary>
        public static System.Func<float> ArtProgress01;
        public static System.Func<Sprite> ArtIcon;
        static bool ArtButtonLive => Tuning.CombatDepth.On && (ArtOnButton?.Invoke() ?? false);

        /// <summary>The character's position on screen, in pixels - written by the player each
        /// frame so the MOUSE can aim from it (<see cref="Aim"/>). Null with no player.</summary>
        public static Vector2? AimOriginScreen;

        /// <summary>
        /// Called by the player every frame a weapon art is HELD TO AIM (PlayerController's
        /// _artHolding); <paramref name="aimShown"/> once past the threshold. Stamped by frame, so
        /// a player destroyed mid-hold leaves nothing switched on. While it holds:
        /// - a fresh press on any OTHER action cancels the hold (<see cref="ArtHoldCancelled"/>)
        ///   and is SWALLOWED - the user's call: it must not also fire an ability or attack the
        ///   player did not mean. A press that opens a screen (pause, loadout, loot) cancels too,
        ///   but still opens it.
        /// - aimed, with the LEFT MOUSE BUTTON the one held, the mouse aims wherever the pointer
        ///   rests, not only within MouseAimIdleSeconds of moving it. Held on Space, a resting
        ///   cursor still means nothing.
        /// </summary>
        public static void HoldingArt(bool aimShown)
        {
            _artHeldFrame = Time.frameCount;
            if (aimShown) _artAimShownFrame = Time.frameCount;
        }

        /// <summary>This frame, a press cancelled a weapon art held to aim - see HoldingArt.</summary>
        public static bool ArtHoldCancelled { get { Sync(); return _artHoldCancelled; } }

        /// <summary>
        /// A first-run hint holds the world still (UI/FirstRunHints): while set, every world action
        /// - attack, ability, guard, interact, VIEW, alt - reads as up, so the press that dismisses
        /// a hint over the timing bar is never judged as the strike, nor a swing, nor a guard. The
        /// hint holds it until every button is let go, so no edge appears when it clears.
        /// </summary>
        public static bool WorldBlocked;
        /// <summary>Any world action's button down this frame, read raw - the hint's "go on".</summary>
        public static bool WorldPressed { get { Sync(); return _worldPressed; } }
        static bool _worldPressed;

        static int _artHeldFrame = -10, _artAimShownFrame = -10;
        static bool _artHoldCancelled;

        // ------------------------------------------------------------ the button rings
        //
        // Each of the Ready flags above answers "would pressing this do anything" - a
        // yes/no, which is all a dim button ever needed. The rings answer the question that
        // follows it, and which a touch player previously had no way to ask at all: HOW LONG.
        //
        // Deliberately separate Funcs rather than one struct: they come from three unrelated
        // owners (the attack gate, the defensive cooldown, the elemental meter) and only the
        // overlay ever wants them together. Same lambda-not-field reasoning as the Ready flags -
        // the player is rebuilt every run, so nothing may hold a reference to it.
        //
        // All three are 0..1 filling TOWARD ready, never counting down. A ring that sometimes
        // empties and sometimes fills is a ring nobody can read at a glance.

        /// <summary>How ready the next swing is - see PlayerController.AttackCooldown01.</summary>
        public static System.Func<float> AttackProgress01;

        /// <summary>The elemental meter, 0 to 1. Its FULLNESS, not its spendability -
        /// <see cref="ReleaseReady"/> owns the latter, and for two elements they differ.</summary>
        public static System.Func<float> ReleaseProgress01;

        /// <summary>The defensive cooldown - see PlayerController.DefenseCooldown01.</summary>
        public static System.Func<float> GuardProgress01;

        /// <summary>
        /// Screen points touched this frame that the on-screen controls did NOT claim.
        ///
        /// The stick and the buttons own their own fingers, so a UI hit test must not also see
        /// them - otherwise steering the character would press whatever the HUD happens to have
        /// under the stick. Everything else is free, which is what lets a second finger tap a
        /// button while the first one is still driving.
        /// </summary>
        public static readonly System.Collections.Generic.List<Vector2> FreeTaps = new();

        /// <summary>
        /// Screen points TAPPED on the world this frame: a free finger landing, or a quick still tap where
        /// the stick would start (TouchControls) - so an enemy anywhere on the screen can be tapped to lock.
        /// Cleared each frame with <see cref="FreeTaps"/>.
        /// </summary>
        public static readonly System.Collections.Generic.List<Vector2> WorldTaps = new();

        /// <summary>
        /// Where an unclaimed finger currently IS, or null when none is down.
        ///
        /// Separate from <see cref="FreeTaps"/>, which only ever holds fingers that went down
        /// THIS frame. A drag needs the finger tracked for its whole life, and the release has to
        /// be the moment it stops being tracked - reading Touchscreen.primaryTouch instead looked
        /// equivalent and is not: "primary" is the first finger down, which after a stick drag or
        /// a held button is somebody else's, so a tap by a second finger never reported a release
        /// and every press-then-release on a screen was swallowed.
        /// </summary>
        public static Vector2? FreePointer;

        // ---------------------------------------------------------------- device mode

        static bool _touchMode;
        static bool _gamepadMode;

        /// <summary>
        /// How long after the last finger a mouse event is taken for the browser's echo of that
        /// finger rather than a real mouse.
        ///
        /// A mobile browser follows every TAP with emulated mousemove/mousedown/mouseup at the
        /// same point, for pages that only listen to the mouse - and the game's web build hears
        /// them. Read as a real mouse they switched the overlay off after every tap (the mouse
        /// "spoke last"), dropped whatever the other thumb was holding, and arrived as a click
        /// of their own: a phantom swing, or a second press on the screen under the finger.
        /// </summary>
        const float GhostMouseSeconds = 0.6f;

        static float _touchSeenAt = -999f;

        /// <summary>Whether a mouse event now is most likely a browser's echo of a touch -
        /// see <see cref="GhostMouseSeconds"/>. Never true on a device with no touchscreen.</summary>
        public static bool MouseIsGhost
        {
            get { DetectDevice(); return Time.unscaledTime - _touchSeenAt < GhostMouseSeconds; }
        }

        /// <summary>
        /// Whether to draw on-screen controls.
        ///
        /// LAST DEVICE WINS rather than a platform check: a touch turns it on, a mouse click or a
        /// key turns it off. That keeps a touchscreen laptop and the Editor's device simulator
        /// working without a build flag, and it means the controls do not sit over the game on a
        /// desktop that happens to have a digitiser attached. Mobile platforms start with it on,
        /// because the first frame should already be playable.
        ///
        /// A gamepad turns this OFF, same as a mouse or a key - the on-screen stick and buttons
        /// are for a finger that has nothing else to press, and a gamepad already has real ones.
        /// </summary>
        public static bool TouchMode { get { DetectDevice(); return _touchMode; } }

        /// <summary>
        /// Whether a gamepad is the last device the player touched. Drives the virtual cursor's
        /// menu highlight (<see cref="UI.GamepadCursor"/>) the same "last device wins" way
        /// <see cref="TouchMode"/> already drives the on-screen stick.
        /// </summary>
        public static bool GamepadMode { get { DetectDevice(); return _gamepadMode; } }

        /// <summary>Force the overlay on for testing on a desktop. Null returns to auto.</summary>
        public static bool? TouchModeOverride;

        /// <summary>
        /// Whether the on-screen stick and buttons are drawn as TOUCH controls (rather than as
        /// readouts, or not at all): <see cref="TouchMode"/>, unless the player has chosen ALWAYS
        /// or OFF in HUD &amp; TOUCH (<see cref="HudPrefs.OnScreen"/>). Kept apart from TouchMode
        /// itself, which still answers "which device is in hand" - the prompts, the HUD layout
        /// and the mouse's aim all want that, whatever the overlay is doing.
        /// </summary>
        public static bool OverlayTouch => HudPrefs.OnScreen switch
        {
            HudPrefs.Overlay.Off => false,
            HudPrefs.Overlay.Always => true,
            _ => TouchMode,
        };

        /// <summary>
        /// Where the movement stick is, for the HUD's rotation wheel to sit on when it IS the stick
        /// (<see cref="HudPrefs.Layout.Wheel"/>). In the overlay's canvas units from the bottom-left
        /// corner; written by TouchControls every frame. <see cref="StickShown"/> is false while no
        /// stick is drawn (keys and pad, the overlay off, a modal), and then the wheel rests at
        /// <see cref="StickBase"/>, which still holds the stick's home.
        /// </summary>
        public static Vector2 StickBase, StickKnob;
        public static bool StickShown;

        /// <summary>
        /// What USE would act on right now, by name, or null when nothing is in reach - the hub's
        /// focused fixture (HubRoom.SetFocus). The overlay prints it over USE and dims the button
        /// without it, which is the only way a touch player can tell "out of reach" from "broken".
        /// </summary>
        public static string InteractTarget;

        /// <summary>
        /// The touch name of what Alt (Q) would do at the hub's focused fixture - PICK UP, EDIT, WEAR - or null
        /// when it does nothing there (HubRoom.SetFocus). The hub's touch overlay shows its third button only
        /// while this is set: a phone had no Q, so the prompts named a key it could not press.
        /// </summary>
        public static string AltTarget;

        /// <summary>The same for the second ability's key (R) - VIEW, STORE, COUCH - or null (HubRoom.SetFocus).</summary>
        public static string SecondTarget;

        /// <summary>
        /// What USE would act on IN A RUN this frame, by name, or null - a drop in reach, the open
        /// Rift, the Red Rift's seal, a thrown blade to blink to. Raised every frame by whatever is
        /// in reach (<see cref="OfferUse"/>) rather than written by one owner, since the things that
        /// answer Interact in a run are separate objects with their own reach. While it is set the
        /// touch USE button takes ABILITY's spot (the user's call, 2026-11-03: on keyboard both are
        /// E already). Lasts one frame past the last offer, so the order Updates
        /// run in never flickers it.
        /// </summary>
        public static string ArenaUse => Time.frameCount - _useOfferFrame <= 1 ? _useOffer : null;

        /// <summary>Something in a run answers Interact this frame - see <see cref="ArenaUse"/>.</summary>
        public static void OfferUse(string what)
        {
            _useOffer = string.IsNullOrEmpty(what) ? "USE" : what;
            _useOfferFrame = Time.frameCount;
        }

        static string _useOffer;
        static int _useOfferFrame = -10;

        /// <summary>Attack calls a thrown blade home this frame (Wanderblade out) - the touch ATTACK
        /// button reads RECALL. Raised every frame the blade is out, like <see cref="OfferUse"/>.</summary>
        public static bool ArenaRecall => Time.frameCount - _recallFrame <= 1;
        public static void OfferRecall() => _recallFrame = Time.frameCount;
        static int _recallFrame = -10;

        static bool _started;

        static void Start()
        {
            _started = true;
            _touchMode = Application.isMobilePlatform;
        }

        // ---------------------------------------------------------------- per-frame snapshot

        static int _frame = -1;

        static bool _attack, _attackPrev;
        static bool _release, _releasePrev;
        /// <summary>E's press began while USE was on offer - it is USE until let go (the release above).</summary>
        static bool _eIsUse, _eWasDown;
        static bool _secondAbility, _secondAbilityPrev;
        static bool _interact, _interactPrev;
        static bool _cancel, _cancelPrev;
        static bool _loadout, _loadoutPrev;
        static bool _confirm, _confirmPrev;
        static bool _mastery, _masteryPrev;
        static bool _alt, _altPrev;
        static bool _hang, _hangPrev, _turnLeft, _turnLeftPrev, _turnRight, _turnRightPrev;
        static bool _guard, _guardPrev;
        static bool _phial, _phialPrev;
        /// <summary>The COMBAT DEPTH prototype's art button (Tuning.CombatDepth.On) - R, or RB.</summary>
        static bool _art, _artPrev;
        static bool _pagePrev, _pagePrevPrev, _pageNext, _pageNextPrev;
        static bool _tabPrev, _tabPrevPrev, _tabNext, _tabNextPrev;
        static bool _menu, _menuPrev;
        static bool _lock, _lockPrev, _flickArmed = true;
        static Vector2? _lockPoint, _flick;
        static bool _inventory, _inventoryPrev;
        static bool _settingsMenu, _settingsMenuPrev;
        static Vector2 _move;
        static Vector2? _aim;

        static bool _pointerDown, _pointerHeld, _pointerUp;
        static Vector2 _pointer, _pointerPrevPos, _pointerDelta;
        static float _zoom;

        /// <summary>Deadzone applied to the left stick, as a fraction of full deflection - the same
        /// "a thumb resting on the glass must not read as input" reasoning the touch stick's own
        /// DeadZone exists for, just for an analog stick instead of a screen zone.</summary>
        const float StickDeadzone = 0.2f;

        /// <summary>How far the AIM stick must be pushed before it aims - wider than the move
        /// stick's: an aim is a direction, and a thumb drifting back to centre must not swing it
        /// round on the way.</summary>
        const float AimDeadzone = 0.4f;

        /// <summary>How long after the mouse last moved its direction from the character still
        /// aims (the user's call, 2026-10-14: the mouse aims "while the pointer has moved
        /// recently"); a keyboard player who never touches it keeps the auto-target.</summary>
        const float MouseAimIdleSeconds = 1f;

        /// <summary>How far from the character the pointer must be, in pixels, for its direction
        /// to mean anything.</summary>
        const float MouseAimMinPixels = 24f;

        static float _mouseMovedAt = -999f;

        /// <summary>Radial deadzone remap: below it, nothing; above it, rescaled so the stick still
        /// reaches full magnitude at full deflection instead of topping out early.</summary>
        static Vector2 ApplyDeadzone(Vector2 v, float deadzone)
        {
            float mag = v.magnitude;
            if (mag < deadzone) return Vector2.zero;
            return v / mag * Mathf.InverseLerp(deadzone, 1f, mag);
        }

        /// <summary>Where the pad's pointer is, in real screen pixels: the centre of the rect the
        /// D-pad has focused, so a press of A clicks it through the ordinary pointer path. Never
        /// drawn - menus are D-pad only, and the highlight is what shows the selection.</summary>
        static Vector2 _gamepadCursor;

        // ---------------------------------------------------------------- D-pad menu navigation
        //
        // Every screen already hit-tests its OWN clickable rects against the pointer position
        // rather than going through Unity's Button/EventSystem, so there is no generic "list of
        // buttons" this file could discover by itself - a screen REGISTERS its own candidates,
        // once a frame while it's open, and this file does the rest: which one is focused, what a
        // D-pad press moves it to, and relocating the shared gamepad cursor there so a South-
        // button press clicks it through the exact same pointer pipeline every screen already
        // reads. A screen needs no new interaction code of its own at all.
        //
        // Stale entries left behind by a screen that closed without registering an empty list are
        // harmless rather than dangerous: every lookup below already skips a null (destroyed)
        // RectTransform, the same overloaded check the rest of this project relies on everywhere
        // else a MonoBehaviour reference might outlive the thing it pointed at.

        static readonly List<RectTransform> _focusCandidates = new();
        static RectTransform _focused, _focusedBefore;
        static int _candidatesFrame = -10;

        /// <summary>Called by whichever screen is open, every frame, with its own current list of
        /// clickable rects. Replaces the previous list outright - only one screen is ever open at
        /// a time in this project's modal model, so there is nothing to merge.
        ///
        /// ORDER MATTERS: the first live entry is what a freshly opened screen focuses, so a
        /// screen lists its main choice first (and a destructive dialog its safe answer).</summary>
        public static void SetFocusCandidates(List<RectTransform> candidates)
        {
            _focusCandidates.Clear();
            if (candidates != null) _focusCandidates.AddRange(candidates);
            _candidatesFrame = Time.frameCount;
        }

        /// <summary>The rect the D-pad has selected, or null while a gamepad isn't the device in
        /// use, or no screen has registered candidates in the last
        /// frame (a closed screen's list goes stale rather than lingering as a phantom
        /// highlight). Read by <see cref="UI.GamepadCursor"/> to draw the highlight, and by the
        /// scrolling screens to keep it in view.</summary>
        public static RectTransform Focused
        {
            get
            {
                Sync();
                return _gamepadMode && CandidatesLive && Valid(_focused) ? _focused : null;
            }
        }

        /// <summary>Move the D-pad's selection to <paramref name="rt"/> - for a screen that rebuilt the rect that
        /// had it, or that sends the selection somewhere on purpose. The screen must have registered a list
        /// holding it (SetFocusCandidates) first, or the next sync drops it as stale.</summary>
        public static void Focus(RectTransform rt)
        {
            if (rt == null) return;
            if (_focused != null && _focused != rt) _focusedBefore = _focused;
            _focused = rt;
        }

        /// <summary>This frame's press (a tap, a click, or the pad's A through the shared cursor) landed on one of
        /// the open screen's registered choices - Audio.UiSounds plays the menu's confirm off it, so no screen
        /// has to.</summary>
        public static bool TappedChoice
        {
            get
            {
                Sync();
                if (!_pointerDown || !CandidatesLive) return false;
                foreach (var c in _focusCandidates)
                    if (c != null && c.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(c, _pointer, null))
                        return true;
                return false;
            }
        }

        // Screens register from their own Update, which can run before or after the first Sync of
        // a frame - so last frame's list still counts.
        static bool CandidatesLive => Time.frameCount - _candidatesFrame <= 1;

        static bool Valid(RectTransform rt)
            => rt != null && rt.gameObject.activeInHierarchy && _focusCandidates.Contains(rt);

        static RectTransform FirstValid()
        {
            foreach (var c in _focusCandidates) if (c != null && c.gameObject.activeInHierarchy) return c;
            return null;
        }

        static void SyncFocusNavigation(Gamepad pad)
        {
            if (pad == null) return;
            if (!CandidatesLive) return;
            if (_focusCandidates.Count == 0) return;

            Vector2 dir = Vector2.zero;
            if (pad.dpad.up.wasPressedThisFrame) dir = Vector2.up;
            else if (pad.dpad.down.wasPressedThisFrame) dir = Vector2.down;
            else if (pad.dpad.left.wasPressedThisFrame) dir = Vector2.left;
            else if (pad.dpad.right.wasPressedThisFrame) dir = Vector2.right;

            if (dir != Vector2.zero)
            {
                // A D-pad press is unambiguous gamepad activity.
                _touchMode = false;
                _gamepadMode = true;
            }
            if (!_gamepadMode) return;

            // AUTO-FOCUS. A menu opened on a gamepad has something selected from its first frame -
            // otherwise the first press of A clicks nothing, and the
            // first D-pad press has nothing to move FROM. When the focused rect goes away (a
            // picker closing, a screen rebuilding) the one focused before it is tried first, so
            // coming back from the gear grid lands on the slot that opened it.
            if (!Valid(_focused))
            {
                var fallback = Valid(_focusedBefore) ? _focusedBefore : FirstValid();
                if (_focused != null && _focused != fallback) _focusedBefore = _focused;
                _focused = fallback;
                if (_focused == null) return;
                if (dir != Vector2.zero) return;   // the press that woke the menu only selects
            }

            if (dir != Vector2.zero)
            {
                var next = NearestInDirection(_focused, dir, _focusCandidates);
                if (next != null) _focused = next;
            }
        }

        static readonly Vector3[] _corners = new Vector3[4];

        static Vector2 RectCenter(RectTransform rt)
        {
            rt.GetWorldCorners(_corners);
            return (Vector2)(_corners[0] + _corners[2]) * 0.5f;
        }

        /// <summary>
        /// The candidate whose center sits furthest along <paramref name="dir"/> from
        /// <paramref name="from"/> for the least sideways drift - a standard console-menu spatial
        /// nav: filter to the correct half-plane, then prefer whatever is most directly in line
        /// over whatever is merely closest, so navigating a row doesn't jump diagonally into the
        /// next one.
        /// </summary>
        static RectTransform NearestInDirection(RectTransform from, Vector2 dir, List<RectTransform> candidates)
        {
            Vector2 fromPos = RectCenter(from);
            RectTransform best = null;
            float bestScore = float.MaxValue;
            foreach (var c in candidates)
            {
                if (c == null || c == from || !c.gameObject.activeInHierarchy) continue;
                Vector2 delta = RectCenter(c) - fromPos;
                float along = Vector2.Dot(delta, dir);
                if (along <= 1f) continue;   // must be meaningfully IN that direction, not beside it
                float perp = (delta - dir * along).magnitude;
                float score = along + perp * 2.5f;   // in-line beats merely-closer-but-off-axis
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        static int _deviceFrame = -1;

        /// <summary>
        /// Which device the player is actually using, resolved SEPARATELY from the rest of the
        /// frame's snapshot and deliberately so.
        ///
        /// TouchControls runs at a negative execution order and has to ask this before it decides
        /// what to draw. If that question ran the full Sync, the snapshot would be taken BEFORE
        /// the overlay had written this frame's stick and button state - so every touch would be
        /// read one frame late, which is not a crash, it is the controls feeling slightly wrong
        /// forever. This half looks only at hardware, so asking it early costs nothing.
        /// </summary>
        static void DetectDevice()
        {
            if (_deviceFrame == Time.frameCount) return;
            _deviceFrame = Time.frameCount;
            if (!_started) Start();

            var touch = Touchscreen.current;
            if (ActiveTouches(touch) > 0) _touchSeenAt = Time.unscaledTime;

            if (TouchModeOverride.HasValue) { _touchMode = TouchModeOverride.Value; return; }

            var mouse = Time.unscaledTime - _touchSeenAt < GhostMouseSeconds ? null : Mouse.current;
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            // LAST DEVICE WINS. A touch turns the overlay on; a mouse, a key or a gamepad turn it
            // off (and a gamepad additionally turns ITS OWN mode on, for the virtual cursor).
            //
            // HELD state, not an edge, and that is not a detail: an edge is true for exactly one
            // frame, so missing that frame for any reason leaves the overlay stuck on the wrong
            // device until the player presses something again. A hold is true for as long as the
            // finger, the key or the stick is held, so this cannot be missed - and it is the same
            // answer to the same question, since nobody presses a key for less than a frame.
            if (touch != null && touch.primaryTouch.press.isPressed) { _touchMode = true; _gamepadMode = false; }
            else if (pad != null && IsPadActive(pad)) { _touchMode = false; _gamepadMode = true; }
            else if ((mouse != null && (mouse.leftButton.isPressed
                                        || mouse.delta.ReadValue().sqrMagnitude > 4f))
                     || (kb != null && kb.anyKey.isPressed)) { _touchMode = false; _gamepadMode = false; }
        }

        /// <summary>Any bound button held or the left stick pushed past a deadzone - used only to
        /// decide which device last spoke, so a small deadzone is fine even though the deadzone
        /// that actually shapes movement is applied separately in Sync. Checks the controls this
        /// file actually binds rather than every control the device exposes, so it stays cheap
        /// and so an incidental sensor/touchpad control some pads expose can't count as input.</summary>
        static bool IsPadActive(Gamepad pad)
        {
            return pad.leftStick.ReadValue().sqrMagnitude > 0.04f
                || pad.rightStick.ReadValue().sqrMagnitude > 0.04f
                || pad.buttonSouth.isPressed || pad.buttonNorth.isPressed
                || pad.buttonEast.isPressed || pad.buttonWest.isPressed
                || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed
                || pad.leftTrigger.isPressed || pad.rightTrigger.isPressed
                || pad.startButton.isPressed || pad.selectButton.isPressed || pad.rightStickButton.isPressed
                || pad.dpad.up.isPressed || pad.dpad.down.isPressed
                || pad.dpad.left.isPressed || pad.dpad.right.isPressed;
        }

        static void Sync()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            if (!_started) Start();

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var touch = Touchscreen.current;
            var pad = Gamepad.current;

            DetectDevice();

            // A mouse button that pressed an overlay button, or that is a touch's echo, is no
            // action and no click - see MouseClaimed and GhostMouseSeconds. The mouse still
            // aims and hovers; only its buttons are withheld.
            bool ghost = MouseIsGhost;
            bool mouseLeft = mouse != null && !ghost && !MouseClaimed;
            bool mouseRight = mouse != null && !ghost;

            Pinching = ActiveTouches(touch) >= 2;

            // ---- movement ----
            Vector2 keys = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) keys.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) keys.y -= 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keys.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keys.x += 1;
            }
            if (pad != null) keys += ApplyDeadzone(pad.leftStick.ReadValue(), StickDeadzone);
            _move = Vector2.ClampMagnitude(keys + VirtualMove + DevMove, 1f);

            // ---- aim: a DIRECTION or nothing - the right stick, a touch drag, then the mouse ----
            bool artLive = ArtButtonLive;
            Vector2 aim = VirtualAim;
            if (pad != null) aim += pad.rightStick.ReadValue();
            _aim = aim.sqrMagnitude > AimDeadzone * AimDeadzone ? aim.normalized : (Vector2?)null;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 1f) _mouseMovedAt = Time.unscaledTime;
            if (_aim == null && !_touchMode && !_gamepadMode && mouse != null && AimOriginScreen.HasValue
                && ((Time.frameCount - _artAimShownFrame <= 1 && mouseLeft && (mouse.leftButton.isPressed || (artLive && mouse.rightButton.isPressed)))
                    || Time.unscaledTime - _mouseMovedAt < MouseAimIdleSeconds))
            {
                Vector2 fromBody = mouse.position.ReadValue() - AimOriginScreen.Value;
                if (fromBody.sqrMagnitude > MouseAimMinPixels * MouseAimMinPixels) _aim = fromBody.normalized;
            }

            // ---- actions ----
            // Every one of these reads its gamepad button through GamepadBindings rather than
            // naming one directly, so a player who remaps a button in the controller
            // configuration screen changes what THIS reads without either of them knowing about
            // the other - see GamepadBindings' own header for why the lookup lives there.
            var attackBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Attack));
            var abilityBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Ability));
            var interactBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Interact));
            var guardBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Guard));
            var secondBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.SecondAbility));
            var masteryBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Mastery));
            var altBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Alt));
            var confirmBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Confirm));
            var cancelBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Cancel));
            var artBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Art));
            var phialBtn = GamepadBindings.Control(pad, GamepadBindings.Get(GamepadAction.Phial));

            // INSIDE A MENU, THE MENU'S TWO BUTTONS ARE THE MENU'S. By default A is both Interact
            // and a menu's click, and B is Guard, View and a menu's back - shared on purpose,
            // since a fight, the hub and a menu never need them at once. But a screen is open
            // OVER the world: the click that closes the forge would also be the Interact that
            // reopens it, and Interact closes several screens outright (E's "let go of the key
            // that opened it"), so A in the mastery board would shut it instead of buying a node.
            // "A menu is up" is a screen having registered focus candidates last frame - every
            // modal does, every frame.
            bool menuLive = CandidatesLive;
            // And a menu's D-pad moves its focus, so an action bound to the D-pad (the phial's default) waits.
            bool World(UnityEngine.InputSystem.Controls.ButtonControl b)
                => b != null && b.isPressed
                   && !(menuLive && (b == confirmBtn || b == cancelBtn || (pad != null && b.parent == pad.dpad)));

            Edge(ref _attack, ref _attackPrev,
                 (mouseLeft && mouse.leftButton.isPressed) || (kb != null && kb.spaceKey.isPressed)
                 || World(attackBtn)
                 || VirtualAttack || DevAttack);

            // The element release. Its own pad button, never Interact's: on keyboard both still
            // ride E, but on a pad the ability is a trigger and the A button is the action.
            // E is USE, not the release, while something in reach answers it (ArenaUse - a lit
            // circle, a Rift, a drop, a blink; the user's call, 2026-11-07): a press that starts
            // there stays USE until E is let go, so walking out of reach holding it fires nothing.
            // Shift and the right button still release - right mouse not while the weapon art has its own button
            // (ArtOnButton: the user picked right mouse for the art, 2026-12-20), Shift and E then.
            bool e = kb != null && kb.eKey.isPressed;
            if (!e) _eIsUse = false;
            else if (!_eWasDown && ArenaUse != null) _eIsUse = true;
            _eWasDown = e;
            Edge(ref _release, ref _releasePrev,
                 (mouseRight && !artLive && mouse.rightButton.isPressed)
                 || (e && !_eIsUse)
                 || (kb != null && kb.leftShiftKey.isPressed)
                 || World(abilityBtn)
                 || VirtualRelease);

            // R on keyboard and, by default, B on a pad - the hub's VIEW ("look closer") and
            // AnyDismiss. Named for the second ability it once fired.
            Edge(ref _secondAbility, ref _secondAbilityPrev,
                 (kb != null && kb.rKey.isPressed)
                 || World(secondBtn)
                 || VirtualSecondAbility);

            // Use a fixture, take a Rift Box, open a Rift - and, while a thrown blade is out, blink
            // to it (a weapon art's mid-move choice is an action, not the element release).
            Edge(ref _interact, ref _interactPrev,
                 (kb != null && (kb.eKey.isPressed || kb.enterKey.isPressed))
                 || World(interactBtn)
                 || VirtualInteract || DevUse);

            // Backspace as well as Escape (the user's call, 2026-10-31): in a browser's fullscreen the
            // first Escape leaves fullscreen and never reaches the page. No screen takes typed text,
            // so Backspace has nothing else to mean.
            Edge(ref _cancel, ref _cancelPrev,
                 (kb != null && (kb.escapeKey.isPressed || kb.backspaceKey.isPressed))
                 || (cancelBtn != null && cancelBtn.isPressed)
                 || VirtualCancel);

            // Start is fixed, like Select below: the loadout in the hub, and (through MenuTapped,
            // read first) the pause menu in a run. C and the GEAR pill open the sheet in a run too.
            // Not Tab since 2026-11-12: Tab is the lock (below).
            Edge(ref _loadout, ref _loadoutPrev,
                 (kb != null && kb.cKey.isPressed)
                 || (pad != null && pad.startButton.isPressed)
                 || VirtualLoadout);

            // The run's pause menu: Escape, Start, or the overlay's MENU. Not C or GEAR since
            // 2026-11-18 - they open the run's sheet straight away (the user's call). Not the pad's
            // Cancel - B is the defensive ability in a fight, and backing out of a menu must not be
            // the same button that opens one.
            Edge(ref _menu, ref _menuPrev,
                 (kb != null && kb.escapeKey.isPressed)
                 || (pad != null && pad.startButton.isPressed)
                 || VirtualCancel);

            // THE LOCK (the user's call, 2026-11-12): Tab, or R3 - fixed, like Start. The cursor names
            // the enemy (LockPointScreen); with none, PlayerTargeting takes the one nearest the aim.
            Edge(ref _lock, ref _lockPrev,
                 (kb != null && kb.tabKey.isPressed) || (pad != null && pad.rightStickButton.isPressed));
            _lockPoint = !_touchMode && !_gamepadMode && mouse != null && !ghost
                ? mouse.position.ReadValue() : (Vector2?)null;

            // A FLICK of the right stick: it passes FlickThreshold from below FlickRearm. Moves a held lock.
            _flick = null;
            if (pad != null)
            {
                var rs = pad.rightStick.ReadValue();
                float m = rs.magnitude;
                if (m < Tuning.Targeting.FlickRearm) _flickArmed = true;
                else if (_flickArmed && m > Tuning.Targeting.FlickThreshold) { _flick = rs / m; _flickArmed = false; }
                if (Time.frameCount - _artHeldFrame <= 1) _flick = null;   // the stick is aiming a held art
            }

            // Keyboard only. A gamepad's A used to be Confirm too, and that is what made two-answer
            // dialogs unanswerable on a pad: A confirmed the destructive answer whichever button
            // the D-pad had selected. On a pad, A is a CLICK on the focused rect (the pointer
            // pipeline below), which picks whichever answer is selected.
            Edge(ref _confirm, ref _confirmPrev,
                 kb != null && (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed));

            Edge(ref _mastery, ref _masteryPrev,
                 (kb != null && kb.mKey.isPressed) || World(masteryBtn));

            // The hub's edit mode / pick up. Q, as Guard is - the overlay's GUARD and CRATE
            // buttons both drive VirtualAlt; the arena reads Guard and the hub reads Alt.
            Edge(ref _alt, ref _altPrev,
                 (kb != null && kb.qKey.isPressed) || World(altBtn)
                 || VirtualAlt);

            // A frame being carried in the hub: hang it or stand it, and turn its art a quarter. Fixed
            // buttons rather than rebindable ones - they are only read while placing, where nothing
            // else wants Y or the D-pad (no menu is up, so the D-pad moves no focus).
            Edge(ref _hang, ref _hangPrev,
                 (kb != null && kb.rKey.isPressed) || (pad != null && pad.buttonNorth.isPressed)
                 || VirtualHang);
            Edge(ref _turnLeft, ref _turnLeftPrev,
                 (kb != null && kb.zKey.isPressed) || (pad != null && pad.dpad.left.isPressed)
                 || VirtualTurnLeft);
            Edge(ref _turnRight, ref _turnRightPrev,
                 (kb != null && kb.xKey.isPressed) || (pad != null && pad.dpad.right.isPressed)
                 || VirtualTurnRight);

            // A menu's pages - the bumpers, fixed like Start. Only read by a screen that has pages, and the
            // mastery board stays shut while one is up (GameBootstrap), so LB's default bind cannot double.
            Edge(ref _pagePrev, ref _pagePrevPrev, pad != null && pad.leftShoulder.isPressed);
            Edge(ref _pageNext, ref _pageNextPrev, pad != null && pad.rightShoulder.isPressed);
            // A sheet's tabs: Q and E, or the bumpers. Only the run's sheet reads them (CharacterScreen),
            // and the game is paused under it, so Q's guard and E's use never see them.
            Edge(ref _tabPrev, ref _tabPrevPrev, (kb != null && kb.qKey.isPressed) || (pad != null && pad.leftShoulder.isPressed));
            Edge(ref _tabNext, ref _tabNextPrev, (kb != null && kb.eKey.isPressed) || (pad != null && pad.rightShoulder.isPressed));

            Edge(ref _guard, ref _guardPrev,
                 (kb != null && kb.qKey.isPressed) || World(guardBtn)
                 || VirtualAlt || DevGuard);

            // The phial: F, or its pad binding (D-pad down by default; World holds a D-pad bind while a menu is up).
            Edge(ref _phial, ref _phialPrev,
                 (kb != null && kb.fKey.isPressed) || World(phialBtn)
                 || VirtualPhial);

            // THE ART BUTTON (COMBAT-DEPTH.md): the weapon art off the attack chain, on its own button - only while
            // it has one (ArtButtonLive: the prototype on, every class), so nothing changes otherwise. Right mouse
            // (the user's pick, 2026-12-20) or R, the pad's Art binding (RB by default - a menu's next page and the
            // hub's pick up, neither read in a fight; rebindable on the controller screen), and the touch ART button.
            Edge(ref _art, ref _artPrev, artLive
                 && ((mouseRight && mouse.rightButton.isPressed) || (kb != null && kb.rKey.isPressed)
                     || (artBtn != null && !menuLive && artBtn.isPressed) || VirtualArt || DevArt));

            // Opens the hub's settings menu. Escape specifically, not the Cancel action (which
            // also fires on the gamepad's B and on touch's virtual cancel) - a settings menu is
            // summoned on its own key, never backed into by the button that closes everything
            // else. Select is fixed rather than rebindable for the same reason the D-pad and
            // sticks are: a menu button has to work even before the player has pressed anything
            // else, including before they have looked at the rebind screen.
            Edge(ref _settingsMenu, ref _settingsMenuPrev,
                 (kb != null && kb.escapeKey.isPressed) || (pad != null && pad.selectButton.isPressed)
                 || VirtualSettings);

            // The run's carried loot, straight past the pause menu. Select again, as the hub's
            // settings: the two never meet, since settings is hub-only and loot is run-only.
            Edge(ref _inventory, ref _inventoryPrev,
                 (kb != null && kb.iKey.isPressed) || (pad != null && pad.selectButton.isPressed)
                 || VirtualInventory);

            // ---- a first-run hint holds the world still (see WorldBlocked) ----
            _worldPressed = _attack || _release || _guard || _interact || _secondAbility || _alt || _art;
            if (WorldBlocked)
            {
                _attack = _attackPrev = _release = _releasePrev = _guard = _guardPrev = false;
                _interact = _interactPrev = _secondAbility = _secondAbilityPrev = _alt = _altPrev = false;
                _phial = _phialPrev = false;
                _art = _artPrev = false;
            }

            // ---- a weapon art held to aim: another press cancels it, and is swallowed ----
            _artHoldCancelled = false;
            if (Time.frameCount - _artHeldFrame <= 1)
            {
                bool fight = (_release && !_releasePrev) || (_secondAbility && !_secondAbilityPrev)
                          || (_interact && !_interactPrev) || (_guard && !_guardPrev)
                          || (_alt && !_altPrev) || (_cancel && !_cancelPrev);
                bool screen = (_menu && !_menuPrev) || (_loadout && !_loadoutPrev)
                           || (_inventory && !_inventoryPrev);
                _artHoldCancelled = fight || screen;
                if (fight)
                {
                    _releasePrev = _release; _secondAbilityPrev = _secondAbility;
                    _interactPrev = _interact; _guardPrev = _guard;
                    _altPrev = _alt; _cancelPrev = _cancel;
                }
            }

            // Focus is resolved BEFORE the pointer, so the press of A on the frame a D-pad press
            // lands clicks the rect it landed on. While something is focused the pad's pointer
            // sits on its CURRENT centre - read every frame, not copied once at the D-pad press,
            // because the mastery board pans and the lists scroll the focused rect under it.
            SyncFocusNavigation(pad);
            if (pad != null && _gamepadMode && CandidatesLive && Valid(_focused))
                _gamepadCursor = RectCenter(_focused);

            // ---- pointer: a mouse click, a finger tap and a gamepad's cursor click are the same event ----
            bool mouseDown = mouseLeft && mouse.leftButton.wasPressedThisFrame;
            bool mouseHeld = mouseLeft && mouse.leftButton.isPressed;
            bool mouseUp = mouseLeft && mouse.leftButton.wasReleasedThisFrame;

            bool fingerDown = FreeTaps.Count > 0;
            bool fingerHeld = FreePointer.HasValue;

            // Only while a menu is up: outside one, A is the world's Interact, and a click at the
            // last focused rect's stale centre would land on whatever screen that press opens.
            bool padDown = menuLive && confirmBtn != null && confirmBtn.wasPressedThisFrame;
            bool padHeld = menuLive && confirmBtn != null && confirmBtn.isPressed;

            _pointerDown = mouseDown || fingerDown || padDown;

            bool heldPrev = _pointerHeld;
            _pointerHeld = mouseHeld || fingerHeld || padHeld;

            // The release is the EDGE of the held state, computed here like every other edge in
            // this file, rather than read off a device control that only one of the two input
            // paths has. A finger that went down AND up between two frames (TouchControls.QuickTap)
            // is a press with no held frame at all - it releases on the frame it lands, or a
            // screen that commits on release (the mastery board) never heard the tap.
            _pointerUp = mouseUp || (heldPrev && !_pointerHeld) || (fingerDown && !fingerHeld);

            // A MOUSE HAS A POSITION WITHOUT A BUTTON; A FINGER DOES NOT. That asymmetry is the
            // whole reason for the last two branches, and leaving the hover case out was a real
            // bug rather than an omission: with nothing pressed the pointer stayed wherever it was
            // last SET, which on a freshly loaded scene is (0, 0). Every screen that asks "is the
            // cursor over this rectangle" before acting on a scroll - the mastery board and the
            // character preview both - therefore answered no forever, and their zoom did nothing
            // at all until something had been clicked inside them first. It reads as scroll-to-zoom
            // being unimplemented, not as a stale coordinate.
            //
            // Held fingers and the pad cursor still win, so touch is unaffected: a phone has no
            // Mouse.current for this to fall through to, and on a touchscreen laptop a finger down
            // is matched two branches earlier.
            var prev = _pointer;
            _pointer = fingerDown ? FreeTaps[0]
                     : fingerHeld ? FreePointer.Value
                     : mouseHeld || mouseDown ? mouse.position.ReadValue()
                     : padHeld || padDown ? _gamepadCursor
                     // On a pad the HOVER is the pad's cursor too. Left to the resting mouse, the
                     // release of A read wherever the mouse happened to be - so every screen that
                     // commits on release (the lists, the mastery board) took the press for a
                     // drag - and a mouse parked over the loadout preview held that screen's
                     // gesture forever.
                     : _gamepadMode ? _gamepadCursor
                     // A FINGER'S RELEASE IS WHERE IT LIFTED. A mobile browser's echoed mouse
                     // (GhostMouseSeconds) lands at a tap's point only after the touch has ended,
                     // so on the release frame it still stood at the LAST tap - the mastery board
                     // read every lift as a drag from there and no node ever opened.
                     : mouse != null && !ghost ? mouse.position.ReadValue()
                     : prev;

            // Zeroed on the frame the pointer goes down, or a drag begins with a jump from
            // wherever the last one ended - which on touch is anywhere on the screen.
            _pointerDelta = _pointerDown ? Vector2.zero : _pointer - prev;

            // ZOOM IS IN NOTCHES, and every device is converted into that one unit here rather
            // than each screen guessing. A pinch is measured as a fraction of screen height, and
            // spreading by an eighth of the screen is worth one notch. Without a shared unit the
            // same code either crawled on the wheel or ran away on a pinch - the raw pinch delta
            // was being multiplied to 12% PER FRAME, which over a half-second gesture is a
            // thirty-fold zoom. The triggers have neither a wheel's continuous roll nor a pinch's
            // continuous spread, so they just step one notch per press rather than trying to
            // approximate either - and they leave the D-pad free for menu navigation below, which
            // needs all four directions.
            float padZoom = 0f;
            if (pad != null)
            {
                if (pad.leftTrigger.wasPressedThisFrame) padZoom -= 1f;
                if (pad.rightTrigger.wasPressedThisFrame) padZoom += 1f;
            }
            _zoom = WheelNotches(mouse)
                  + PinchDelta / Mathf.Log(NotchRatio)
                  + padZoom;
            PinchDelta = 0f;
        }

        /// <summary>
        /// This frame's wheel travel, in notches.
        ///
        /// THE DIVISOR IS A SETTING, NOT A CONSTANT, and getting that wrong is why zooming looked
        /// dead rather than slow. 120 is WHEEL_DELTA - the raw units Windows reports - but the
        /// Input System's `scrollDeltaBehavior` defaults to UniformAcrossAllPlatforms, which
        /// normalises every platform into [-1, 1] BEFORE anything here sees it. Dividing an
        /// already-normalised 1.0 by 120 gives 0.0083 notches, and a screen stepping 12% per notch
        /// then moves by 1.0009x - a tenth of a percent per scroll event, on every platform, not
        /// just this one. Nothing errored and the gesture genuinely arrived; the number was simply
        /// two orders of magnitude too small to see.
        ///
        /// A MAC TRACKPAD CANNOT SEND A PINCH. macOS delivers magnification as an NSEvent gesture
        /// that Unity does not surface at all, and a trackpad populates no Touchscreen - so
        /// <see cref="PinchDelta"/> is touchscreen-only and always will be. What a trackpad DOES
        /// send is two-finger scroll, as ordinary wheel events with fractional deltas, which is
        /// what this reads. That makes two-finger scroll the trackpad's zoom, and it arrives
        /// continuously rather than in steps - which is the better gesture of the two anyway.
        /// </summary>
        static float WheelNotches(Mouse mouse)
        {
            if (mouse == null) return 0f;
            float raw = mouse.scroll.ReadValue().y;
            return InputSystem.settings.scrollDeltaBehavior
                       == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
                 ? raw / WindowsWheelDelta
                 : raw;
        }

        /// <summary>Windows' WHEEL_DELTA. Only reachable if the project opts out of normalisation.</summary>
        const float WindowsWheelDelta = 120f;

        static void Edge(ref bool now, ref bool prev, bool state)
        {
            prev = now;
            now = state;
        }

        /// <summary>
        /// True while the on-screen controls own the primary finger. Set by TouchControls, and the
        /// reason a UI drag does not fight the movement stick.
        /// </summary>
        public static bool ClaimedPrimary;

        /// <summary>
        /// What one notch is worth as a zoom factor. Shared so the wheel and the pinch cannot
        /// drift apart: the pinch reports the LOG of how much the fingers spread, and dividing by
        /// the log of this converts it into the same notches a wheel step produces.
        /// </summary>
        public const float NotchRatio = 1.12f;

        /// <summary>
        /// This frame's pinch as a natural log of the RATIO the fingers moved apart. Consumed by
        /// Sync.
        ///
        /// A ratio, not a distance, because that is what a pinch physically means: spread your
        /// fingers to twice the separation and the thing under them should be twice the size,
        /// whatever the screen or the starting gap. Measured as a fraction of screen height
        /// instead, the same gesture did nothing at one zoom and ran away at another - closing
        /// 30% of the screen was worth a 25% zoom change, so getting from the opening zoom to the
        /// overview took a gesture one and a half screens long.
        /// </summary>
        public static float PinchDelta;

        /// <summary>
        /// True while two or more fingers are down.
        ///
        /// Anything that DRAGS has to stand down while this is set. The mastery board panned from
        /// the primary finger and pinched from both, so a pinch also dragged: the board zoomed and
        /// bolted sideways at once. A pinch is one gesture, not a pan with a zoom on top.
        ///
        /// DERIVED here every frame rather than latched by whoever noticed the second finger.
        /// As a field the overlay wrote, it stuck on - and a stuck "pinching" is a board that can
        /// never be panned again, which is a far worse failure than the one it was added to fix.
        /// One owner, recomputed, no way to go stale.
        /// </summary>
        public static bool Pinching { get; private set; }

        static int ActiveTouches(Touchscreen touch)
        {
            if (touch == null) return 0;
            int n = 0;
            foreach (var t in touch.touches)
            {
                var p = t.phase.ReadValue();
                if (p is UnityEngine.InputSystem.TouchPhase.Began
                       or UnityEngine.InputSystem.TouchPhase.Moved
                       or UnityEngine.InputSystem.TouchPhase.Stationary) n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- the public verbs

        public static Vector2 Move { get { Sync(); return _move; } }

        /// <summary>
        /// Where the player is AIMING by hand, normalised, or null (the user's calls, 2026-10-14):
        /// the gamepad's RIGHT STICK past AimDeadzone; else a DRAG on the touch ATTACK button
        /// (<see cref="VirtualAim"/>, TouchControls); else, on keyboard and mouse, the direction
        /// from the character to the POINTER while it has moved in the last MouseAimIdleSeconds.
        /// Aims a weapon art HELD to aim (PlayerController's _artHolding), the Dash and the
        /// Barrier; everything else keeps the auto-target.
        /// </summary>
        public static Vector2? Aim { get { Sync(); return _aim; } }

        public static bool AttackHeld { get { Sync(); return _attack; } }
        public static bool AttackTapped { get { Sync(); return _attack && !_attackPrev; } }
        /// <summary>The combat depth prototype's art button (Tuning.CombatDepth).</summary>
        public static bool ArtTapped { get { Sync(); return _art && !_artPrev; } }
        public static bool ArtHeld { get { Sync(); return _art; } }
        public static bool ReleaseTapped { get { Sync(); return _release && !_releasePrev; } }
        public static bool SecondAbilityTapped { get { Sync(); return _secondAbility && !_secondAbilityPrev; } }
        public static bool InteractTapped { get { Sync(); return _interact && !_interactPrev; } }
        public static bool CancelTapped { get { Sync(); return _cancel && !_cancelPrev; } }
        public static bool LoadoutTapped { get { Sync(); return _loadout && !_loadoutPrev; } }

        /// <summary>Make, move or let go of the lock: Tab, or R3 (PlayerTargeting).</summary>
        public static bool LockTapped { get { Sync(); return _lock && !_lockPrev; } }

        /// <summary>The mouse's screen point when a mouse is the device - the enemy under it is the one Tab
        /// locks. Null on a pad or touch.</summary>
        public static Vector2? LockPointScreen { get { Sync(); return _lockPoint; } }

        /// <summary>The right stick's flick direction, the frame it is flicked, else null.</summary>
        public static Vector2? LockFlick { get { Sync(); return _flick; } }
        public static bool ConfirmTapped { get { Sync(); return _confirm && !_confirmPrev; } }
        public static bool MasteryTapped { get { Sync(); return _mastery && !_masteryPrev; } }

        // Held states, for the readout buttons TouchControls draws off-touch - a button shown
        // pressed while its key is down. Nothing gameplay should key off these; it wants the edges.
        public static bool ReleaseHeld { get { Sync(); return _release; } }
        public static bool SecondAbilityHeld { get { Sync(); return _secondAbility; } }
        public static bool InteractHeld { get { Sync(); return _interact; } }
        public static bool CancelHeld { get { Sync(); return _cancel; } }
        public static bool LoadoutHeld { get { Sync(); return _loadout; } }
        public static bool AltHeld { get { Sync(); return _alt; } }
        public static bool GuardHeld { get { Sync(); return _guard; } }

        /// <summary>
        /// Spend this frame's Cancel press: <see cref="CancelTapped"/> reads false for the rest of
        /// the frame. For a screen stacked over another (the gear grid over the loadout, the
        /// armour stand, the circle) - nothing here consumes input, so without this whichever
        /// Update ran second saw the same press and closed the screen underneath as well.
        /// </summary>
        public static void ConsumeCancel() { Sync(); _cancelPrev = _cancel; }

        /// <summary>The third option, where one exists. Only trophy placement has one.</summary>
        public static bool AltTapped { get { Sync(); return _alt && !_altPrev; } }

        /// <summary>A carried frame: hang it on the wall or stand it on the floor. R, or Y on a pad.</summary>
        public static bool HangTapped { get { Sync(); return _hang && !_hangPrev; } }

        /// <summary>A carried frame's art a quarter turn anticlockwise - Z, or the D-pad's left.</summary>
        public static bool TurnLeftTapped { get { Sync(); return _turnLeft && !_turnLeftPrev; } }

        /// <summary>A carried frame's art a quarter turn clockwise - X, or the D-pad's right.</summary>
        public static bool TurnRightTapped { get { Sync(); return _turnRight && !_turnRightPrev; } }

        /// <summary>The previous / next page of a menu with pages: LB and RB.</summary>
        public static bool PagePrevTapped { get { Sync(); return _pagePrev && !_pagePrevPrev; } }
        public static bool PageNextTapped { get { Sync(); return _pageNext && !_pageNextPrev; } }
        public static bool TabPrevTapped { get { Sync(); return _tabPrev && !_tabPrevPrev; } }
        public static bool TabNextTapped { get { Sync(); return _tabNext && !_tabNextPrev; } }

        /// <summary>The chest's defensive ability, in a run. Q on keyboard, as Alt is.</summary>
        public static bool GuardTapped { get { Sync(); return _guard && !_guardPrev; } }
        /// <summary>Drink from the phial: F, the pad's D-pad down (fixed, like the hub's turns), touch PHIAL.</summary>
        public static bool PhialTapped { get { Sync(); return _phial && !_phialPrev; } }

        /// <summary>Opens the run's pause menu - Escape, C, Start, or the overlay's MENU/GEAR.
        /// Deliberately not the pad's Cancel; see the field.</summary>
        public static bool MenuTapped { get { Sync(); return _menu && !_menuPrev; } }

        /// <summary>Opens (and closes) the run's carried loot - I, or Select on a pad.</summary>
        public static bool InventoryTapped { get { Sync(); return _inventory && !_inventoryPrev; } }

        /// <summary>Opens the hub's settings menu - Escape (keyboard) or Select (gamepad) only.
        /// See the field this reads for why it is not folded into <see cref="CancelTapped"/>.</summary>
        public static bool SettingsTapped { get { Sync(); return _settingsMenu && !_settingsMenuPrev; } }

        /// <summary>
        /// F8: the dev run-format toggle (Tuning.Testing.FormatToggle). Keyboard only, as
        /// <see cref="DigitTapped"/> - a testing switch, never something a player needs on a phone.
        /// </summary>
        public static bool DevFormatTapped
        {
            get { var kb = Keyboard.current; return kb != null && kb.f8Key.wasPressedThisFrame; }
        }

        /// <summary>A click or a tap this frame, and where it landed.</summary>
        public static bool Tapped(out Vector2 position)
        {
            Sync();
            position = _pointer;
            return _pointerDown;
        }

        public static bool PointerHeld(out Vector2 position)
        {
            Sync();
            position = _pointer;
            return _pointerHeld;
        }

        public static bool PointerReleased { get { Sync(); return _pointerUp; } }
        public static Vector2 PointerPosition { get { Sync(); return _pointer; } }
        public static Vector2 PointerDelta { get { Sync(); return _pointerDelta; } }

        /// <summary>
        /// Mouse wheel or pinch this frame, in NOTCHES - one wheel step, or spreading the fingers
        /// by an eighth of the screen. Positive zooms in. A caller decides what a notch is worth.
        /// </summary>
        public static float Zoom { get { Sync(); return _zoom; } }

        /// <summary>
        /// Digit shortcuts (element doors, exchange slates). Keyboard only and deliberately so -
        /// these are the shortcut PAST a thing the player can already touch, not the only way to
        /// reach it, so there is nothing to replace on a phone.
        /// </summary>
        public static bool DigitTapped(int index)
        {
            var kb = Keyboard.current;
            return kb != null && index >= 0 && index < 9
                   && kb[(Key)((int)Key.Digit1 + index)].wasPressedThisFrame;
        }

        /// <summary>
        /// Polls for a fresh press of any rebindable gamepad button, for the controller
        /// configuration screen. This is the one caller allowed to ask "which button was that",
        /// rather than "is action X held" - remapping which physical button an action reads is a
        /// question about the device itself, not about any action this file already exposes, and
        /// it still goes through <see cref="GamepadBindings.Control"/> rather than naming a button
        /// itself.
        /// </summary>
        public static bool TryCaptureGamepadButton(out GamepadButtonId button)
        {
            Sync();
            button = default;
            var pad = Gamepad.current;
            if (pad == null) return false;
            foreach (var id in GamepadBindings.AllButtons)
            {
                var ctrl = GamepadBindings.Control(pad, id);
                if (ctrl != null && ctrl.wasPressedThisFrame) { button = id; return true; }
            }
            return false;
        }

        /// <summary>
        /// Any dismiss press at all - the run-over screen doesn't care which. Reads the same
        /// Sync()-computed edges every other action uses (R/second-ability, Space/attack) rather
        /// than polling <c>Keyboard.current</c> directly, which is what this used to do and which
        /// is exactly the pattern this file's header bans: a raw <c>wasPressedThisFrame</c> read
        /// sees only a physical keyboard, so a gamepad or touch player had no way to dismiss this
        /// screen short of Stopping the Editor.
        /// </summary>
        public static bool AnyDismiss
        {
            get
            {
                Sync();
                return SecondAbilityTapped || AttackTapped || _pointerDown;
            }
        }
    }
}
