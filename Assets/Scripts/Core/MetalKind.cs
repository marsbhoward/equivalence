namespace Convergence.Core
{
    /// <summary>
    /// ALCHEMY'S SEVEN METALS (ALCHEMY.md): one planetary spell each, in the Chaldean order, Saturn to
    /// the Moon - the order the Alchemy tab's ring is drawn in. Saved by NAME (the profile's levels and
    /// runes, a run's carried spell) - append only, never reorder or rename.
    /// </summary>
    public enum MetalKind
    {
        Lead,         // Saturn  - Curse
        Tin,          // Jupiter - Aura
        Iron,         // Mars    - Bolt
        Gold,         // Sun     - Meteor
        Copper,       // Venus   - Pull
        Quicksilver,  // Mercury - Dash
        Silver,       // Moon    - Push
    }

    /// <summary>How a spell is pressed: each one sets its own input on the release button.</summary>
    public enum SpellInput
    {
        /// <summary>One press, one cast (the Meteor, the Curse).</summary>
        Tap,
        /// <summary>Up to three presses chained, each within the chain window (the Bolt, the Pull).</summary>
        Chain,
        /// <summary>Held to charge, released to fire; held past full it fires itself (the Push).</summary>
        Charge,
        /// <summary>A press switches it on, the next off (the Aura; Fire's Curse, Kindle).</summary>
        Toggle,
        /// <summary>A press goes where the stick points (the Dash).</summary>
        Stick,
    }

    public static class Metals
    {
        /// <summary>The Chaldean order, Saturn to the Moon.</summary>
        public static readonly MetalKind[] All =
        {
            MetalKind.Lead, MetalKind.Tin, MetalKind.Iron, MetalKind.Gold,
            MetalKind.Copper, MetalKind.Quicksilver, MetalKind.Silver,
        };

        /// <summary>The spell every run starts with.</summary>
        public const MetalKind Start = MetalKind.Gold;

        public static string Planet(MetalKind m) => m switch
        {
            MetalKind.Lead => "Saturn",
            MetalKind.Tin => "Jupiter",
            MetalKind.Iron => "Mars",
            MetalKind.Gold => "Sun",
            MetalKind.Copper => "Venus",
            MetalKind.Quicksilver => "Mercury",
            _ => "Moon",
        };

        /// <summary>The planet's sign, for the ring and the seal.</summary>
        public static string Glyph(MetalKind m) => m switch
        {
            MetalKind.Lead => "♄",
            MetalKind.Tin => "♃",
            MetalKind.Iron => "♂",
            MetalKind.Gold => "☉",
            MetalKind.Copper => "♀",
            MetalKind.Quicksilver => "☿",
            _ => "☽",
        };

        /// <summary>The spell's own word, the same in every element.</summary>
        public static string Spell(MetalKind m) => m switch
        {
            MetalKind.Lead => "Curse",
            MetalKind.Tin => "Aura",
            MetalKind.Iron => "Bolt",
            MetalKind.Gold => "Meteor",
            MetalKind.Copper => "Pull",
            MetalKind.Quicksilver => "Dash",
            _ => "Push",
        };

        /// <summary>What the spell is for, in a word or two (the tab's line under the name).</summary>
        public static string Role(MetalKind m) => m switch
        {
            MetalKind.Lead => "sets up",
            MetalKind.Tin => "sustained",
            MetalKind.Iron => "single target",
            MetalKind.Gold => "crowd",
            MetalKind.Copper => "gathers",
            MetalKind.Quicksilver => "repositions",
            _ => "makes space",
        };

        /// <summary>The metal's own colour: its orb, banner, inlay and line on the run-start screens
        /// (mock https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C, settled 2026-12-18).</summary>
        public static UnityEngine.Color Colour(MetalKind m) => m switch
        {
            MetalKind.Lead => new UnityEngine.Color(0.651f, 0.612f, 0.800f),
            MetalKind.Tin => new UnityEngine.Color(0.722f, 0.816f, 0.863f),
            MetalKind.Iron => new UnityEngine.Color(0.878f, 0.416f, 0.271f),
            MetalKind.Gold => new UnityEngine.Color(0.941f, 0.749f, 0.271f),
            MetalKind.Copper => new UnityEngine.Color(0.878f, 0.541f, 0.290f),
            MetalKind.Quicksilver => new UnityEngine.Color(0.624f, 0.878f, 0.925f),
            _ => new UnityEngine.Color(0.902f, 0.925f, 0.969f),
        };

        /// <summary>How the spell is pressed, in a word or two, for the run-start banner.</summary>
        public static string InputWord(MetalKind m, ElementType e) => Input(m, e) switch
        {
            SpellInput.Chain => "chain of 3",
            SpellInput.Charge => "charge",
            SpellInput.Toggle => "toggle",
            SpellInput.Stick => "aimed",
            _ => "tap",
        };

        /// <summary>How the spell is pressed. Fire's Curse (Kindle) is a toggle like the Aura.</summary>
        public static SpellInput Input(MetalKind m, ElementType e) => m switch
        {
            MetalKind.Lead => e == ElementType.Fire ? SpellInput.Toggle : SpellInput.Tap,
            MetalKind.Tin => SpellInput.Toggle,
            MetalKind.Iron => SpellInput.Chain,
            MetalKind.Gold => SpellInput.Tap,
            MetalKind.Copper => SpellInput.Chain,
            MetalKind.Quicksilver => SpellInput.Stick,
            _ => SpellInput.Charge,
        };

        /// <summary>The spell's name in an element (the variant), as the seal, the tab and the swap card show it.</summary>
        public static string Name(MetalKind m, ElementType e) => (m, e) switch
        {
            (MetalKind.Lead, ElementType.Fire) => "Kindle",
            (MetalKind.Lead, ElementType.Water) => "Drench",
            (MetalKind.Lead, ElementType.Earth) => "Petrify",
            (MetalKind.Lead, _) => "Static",
            (MetalKind.Tin, ElementType.Fire) => "Furnace",
            (MetalKind.Tin, ElementType.Water) => "Font",
            (MetalKind.Tin, ElementType.Earth) => "Stoneskin",
            (MetalKind.Tin, _) => "Breeze",
            (MetalKind.Iron, ElementType.Fire) => "Fireball",
            (MetalKind.Iron, ElementType.Water) => "Tide Lance",
            (MetalKind.Iron, ElementType.Earth) => "Boulder",
            (MetalKind.Iron, _) => "Wind Blades",
            (MetalKind.Gold, ElementType.Fire) => "Meteor",
            (MetalKind.Gold, ElementType.Water) => "Deluge",
            (MetalKind.Gold, ElementType.Earth) => "Monolith",
            (MetalKind.Gold, _) => "Downburst",
            (MetalKind.Copper, ElementType.Fire) => "Firestorm",
            (MetalKind.Copper, ElementType.Water) => "Whirlpool",
            (MetalKind.Copper, ElementType.Earth) => "Magnet",
            (MetalKind.Copper, _) => "Twister",
            (MetalKind.Quicksilver, ElementType.Fire) => "Flame Dash",
            (MetalKind.Quicksilver, ElementType.Water) => "Rimeglide",
            (MetalKind.Quicksilver, ElementType.Earth) => "Shoulder Charge",
            (MetalKind.Quicksilver, _) => "Zephyr",
            (MetalKind.Silver, ElementType.Fire) => "Heatwave",
            (MetalKind.Silver, ElementType.Water) => "Geyser Ring",
            (MetalKind.Silver, ElementType.Earth) => "Quake",
            _ => "Blowback",
        };

        /// <summary>What the variant does on screen (the tab's and the swap card's line).</summary>
        public static string Text(MetalKind m, ElementType e) => (m, e) switch
        {
            (MetalKind.Lead, ElementType.Fire) => "Switched on, it drains: bodies round you are cursed, and your hits on them burn.",
            (MetalKind.Lead, ElementType.Water) => "Water falls on the area; the cursed stay soaked and are slowed.",
            (MetalKind.Lead, ElementType.Earth) => "Each hit lays stone; at 10 hits the cursed turn to stone for 1 s and the next hit shatters it.",
            (MetalKind.Lead, _) => "The cursed crackle, taking electric damage over time.",
            (MetalKind.Tin, ElementType.Fire) => "Attack speed while on. Flame stands off your body; nothing round you is harmed.",
            (MetalKind.Tin, ElementType.Water) => "Ribbons of water circle you: you regenerate, and the drain slows while you hit soaked bodies.",
            (MetalKind.Tin, ElementType.Earth) => "A crust sets while you stand still and cuts the damage you take; moving sheds it. Melee hits on it strike back.",
            (MetalKind.Tin, _) => "Attack speed and reach while on; the drain slows while you keep moving.",
            (MetalKind.Iron, ElementType.Fire) => "A short coil, then the bolt snaps out and bursts on impact, setting what it hits alight.",
            (MetalKind.Iron, ElementType.Water) => "Two flowing ribbons that pierce a line and soak, then a slow frost orb spraying shards.",
            (MetalKind.Iron, ElementType.Earth) => "Rolled along the ground through bodies, knocking them aside with a stagger; the third is bigger.",
            (MetalKind.Iron, _) => "Fast homing crescents: two a cast, five on the third.",
            (MetalKind.Gold, ElementType.Fire) => "Molten rock falls on the spot with a white flash; the crater burns for 3 s.",
            (MetalKind.Gold, ElementType.Water) => "A column shoots up out of a pool and slams down, soaking all; the pool stays 4 s.",
            (MetalKind.Gold, ElementType.Earth) => "A pillar slams down, staggers all round it and stands as cover for 6 s.",
            (MetalKind.Gold, _) => "A column of wind slams down; a funnel wanders 3 s, lifting bodies and dropping them.",
            (MetalKind.Copper, ElementType.Fire) => "Rings of flame start at the cone's edge and close in on you, carrying bodies.",
            (MetalKind.Copper, ElementType.Water) => "A whirlpool opens in front of you and pulls bodies in round it, soaking them.",
            (MetalKind.Copper, ElementType.Earth) => "A stone drops; a crisp ring sweeps in to it and bodies slam into it and each other.",
            (MetalKind.Copper, _) => "The wind reversed: streaks rush in toward you, carrying bodies.",
            (MetalKind.Quicksilver, ElementType.Fire) => "A pounce with a flame trail and heat round you; bodies passed through catch.",
            (MetalKind.Quicksilver, ElementType.Water) => "A glide on frost that carries past the end; bodies passed are slowed.",
            (MetalKind.Quicksilver, ElementType.Earth) => "Shorter and heavier: slams the first heavy body back with a stagger.",
            (MetalKind.Quicksilver, _) => "Longer, with a crackling streak along the path.",
            (MetalKind.Silver, ElementType.Fire) => "Three impact waves of fire; the closer a body stands, the further it is thrown.",
            (MetalKind.Silver, ElementType.Water) => "Columns burst up in a ring, soak and drop bodies outward.",
            (MetalKind.Silver, ElementType.Earth) => "A root and a stamp: the ground heaves out in a ring and staggers.",
            _ => "The widest throw; charging doesn't slow you.",
        };

        public static bool TryParse(string s, out MetalKind m)
            => System.Enum.TryParse(s, out m) && System.Enum.IsDefined(typeof(MetalKind), m);
    }
}
