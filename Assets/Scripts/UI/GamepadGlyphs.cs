using Convergence.Core;

namespace Convergence.UI
{
    /// <summary>
    /// What each action's button is CALLED, for hint text.
    ///
    /// TEXT TOKENS, NOT SPRITES, and that is a deliberate match to what is already here: every
    /// keyboard hint in the project reads as a bracketed token - "[C]", "[TAB]", "[ ESC ]" - drawn
    /// by a plain uGUI Text. A drawn glyph would need either TMP inline sprites (which this project
    /// avoids on purpose, see the note about Essential Resources breaking clean checkouts) or
    /// splitting every hint label into interleaved text and image runs. Parenthesised tokens sit
    /// symmetrically beside the bracketed keyboard ones and cost nothing.
    ///
    /// XBOX NAMING BY DEFAULT, because the first non-browser target is EGS on desktop and that is
    /// the convention there. Unity's InputSystem names the face buttons by POSITION (South/East/
    /// West/North), which is what makes a PlayStation face-button label a change to
    /// <see cref="GamepadBindings.Label"/> rather than a hunt through call sites.
    ///
    /// THESE ARE READ LIVE OFF <see cref="GamepadBindings"/> RATHER THAN HARD-CODED, because a
    /// player can remap any of them from the controller configuration screen and every hint that
    /// still said "(A)" afterward would be showing a button that no longer does that. The defaults
    /// below match Core.Controls' own defaults; the properties themselves never go stale, because
    /// they never cache the answer.
    ///
    ///     Attack           Attack         (RT)
    ///     Ability          Ability        (LT)
    ///     Interact         Interact       (A)   - also the blade blink while a thrown blade is out
    ///     Guard            Guard          (B)   - in a fight
    ///     SecondAbility    SecondAbility  (B)   - the hub's VIEW
    ///     Mastery          Mastery        (LB)
    ///     Alt              Alt            (RB)  - the hub's edit / pick up
    ///     Confirm          Confirm        (A)   - a menu's click
    ///     Cancel           Cancel         (B)   - a menu's back
    ///     Art              Art            (RB)  - the weapon art in a fight (combat depth)
    ///     Phial            Phial          (v)   - D-pad down
    ///     Menu / Loadout   fixed          Start - the pause menu in a run, the loadout in the hub
    ///     Settings         fixed          Select (View) - hub; the carried loot in a run
    ///     Zoom             fixed          (LT) / (RT), inside the boards that zoom
    /// </summary>
    public static class GamepadGlyphs
    {
        public static string Attack => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Attack));
        public static string Release => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Ability));
        public static string Interact => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Interact));
        public static string Guard => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Guard));
        public static string SecondAbility => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.SecondAbility));
        public static string Mastery => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Mastery));
        public static string Alt => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Alt));
        public static string Confirm => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Confirm));
        public static string Cancel => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Cancel));
        public static string Art => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Art));
        public static string Phial => GamepadBindings.Label(GamepadBindings.Get(GamepadAction.Phial));

        /// <summary>The pause menu in a run, the loadout in the hub - fixed, as Settings is.</summary>
        public const string Menu = "(Start)";
        public const string Loadout = Menu;

        public const string ZoomOut = "(LT)";
        public const string ZoomIn = "(RT)";

        /// <summary>Opens the settings menu from the hub. Fixed rather than rebindable - see
        /// Controls.SettingsTapped's own note.</summary>
        public const string Settings = "(Select)";
        public const string Inventory = Settings;

        /// <summary>Sticks and the d-pad are named rather than glyphed - there is no short token
        /// for them that reads better than the words.</summary>
        public const string Move = "left stick";
        public const string Navigate = "D-pad";
    }
}
