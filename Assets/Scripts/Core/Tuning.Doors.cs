using System.Collections.Generic;

namespace Convergence.Core
{
    /// <summary>What a floor pays, and the mark on the door that leads to it (EXCHANGE-DEPTH.md 7). Append only: a run saves it.</summary>
    public enum DoorReward { None, Light, Heavy, Art, Guard, Alchemy, Phial, Circle, Rift, Boss, RefineLight, RefineHeavy }

    public static partial class Tuning
    {
        /// <summary>
        /// THE TWO DOORS (EXCHANGE-DEPTH.md 7-12), a first playable cut on the greatsword with Combat Depth on: a clear drops
        /// the reward its door promised, and taking it stands two marked doors, each the next floor's reward. In place of
        /// the deal after every floor and the reward rings. Every number is mine and unplayed.
        /// </summary>
        public static class Doors
        {
            /// <summary>Off by default; the Editor menu Convergence/Dev/Two Doors turns it on. Builds never read the menu.</summary>
            public static bool On = false;

            /// <summary>Half the space between the two doors, and how near one is opened from.</summary>
            public const float Apart = 1.7f, UseReach = 1.5f;
            /// <summary>The reward stands this far in front of the doors.</summary>
            public const float DropBelow = 1.3f;

            /// <summary>How often each comes up beside the others (the first door is always one of the three attack kinds).</summary>
            public const float WeightLight = 1f, WeightHeavy = 1f, WeightArt = 1.2f;
            public const float WeightGuard = 0.8f, WeightAlchemy = 1f, WeightPhial = 1f, WeightCircle = 1.2f;
            /// <summary>An attack kind as the SECOND door, against its weight as the first.</summary>
            public const float SecondAttack = 0.5f;
            /// <summary>Refine, beside an attack door: its weight, the first floor whose doors may offer one, and how many floors
            /// must pass before another is offered.</summary>
            public const float WeightRefine = 1.3f;
            public const int RefineFrom = 3, RefineApart = 4;
            /// <summary>How many of a reshape's three steps a Refine shows.</summary>
            public const int RefineShown = 2;
            /// <summary>What was just taken comes up again at this share of its weight.</summary>
            public const float RepeatShare = 0.25f;
            /// <summary>THE RIFT DOORS (2026-12-24): with the doors on a Rift comes from a door or an avatar, never from the tower's own
            /// draw. The first stands at a clear between these two floors, each one after it this many floors on; both rolled from
            /// the run, evenly (DoorPlanner.RiftDue).</summary>
            public const int RiftFirst = 3, RiftFirstLast = 6, RiftApartLeast = 3, RiftApartMost = 5;
            /// <summary>How often a Rift door leads to a room that is only a Rift, and not a fight with one behind it.</summary>
            public const float StillRift = 0.5f;
            /// <summary>EVERY OFFER IS THREE (the user, 2026-12-24): this many of the door's own, and one from the kinds no door
            /// has (ExchangeOffers.OffDoor: a stat, a humour, a fortune). Only floor 1 shows four, all reshapes.</summary>
            public const int OfDoor = 2;
            /// <summary>The heaviest the third choice may be where the door's own two are free (it is free there too).</summary>
            public const int FreeWeight = 2;
            /// <summary>A benefit shown within this many deals comes up again at this share of its weight.</summary>
            public const int LatelyDeals = 3;
            public const float LatelyShare = 0.25f;
            /// <summary>How often an Art door offers new arts, and not an effect on one held.</summary>
            public const float NewArtShare = 0.5f;

            /// <summary>Kept out of every deal while the doors are on (EXCHANGE-DEPTH.md 1 and 15). In the new combat they do nothing or
            /// happen on the wrong hit; the last row speaks of the old reward rings and the old pair count, which the doors replace.
            /// Three costs are here for the Albedo they turn into.</summary>
            public static readonly HashSet<string> Left = new()
            {
                "short_chain", "ouroboros", "ar_cull", "ar_harvest", "ar_reel", "ar_steady", "ar_quickfuse", "ac_rebound", "ac_settle", "gd_echo_guard",
                "ch_connector", "ch_coated_opener", "serrated",
                "long_chain", "co_slow_link", "co_planted_link", "co_dull_link",
                "encumbered", "co_wrath", "heavy_arms",
                "curator", "transmuters_eye", "scrying_glass", "prima_materia",
            };
        }
    }
}
