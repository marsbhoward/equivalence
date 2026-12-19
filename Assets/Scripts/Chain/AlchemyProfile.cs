using System;
using System.Collections.Generic;

namespace Convergence.Chain
{
    /// <summary>
    /// What a character has done in ALCHEMY (ALCHEMY.md), kept like progression: never at stake, never
    /// minted. Strings, not enums or dictionaries, because JsonUtility stores enums by ordinal and drops
    /// dictionaries. Read and changed through <see cref="Progression.AlchemyState"/>, never directly.
    /// </summary>
    [Serializable]
    public class AlchemyProfile
    {
        /// <summary>Distillations per metal, "Iron:2". A metal not listed is at 0.</summary>
        public List<string> Levels = new();

        /// <summary>Rune keys bought (Core.AlchemyCatalog). Kept for good.</summary>
        public List<string> Runes = new();

        /// <summary>Rune keys in their metal's slots, in slot order. A metal holds as many as it has
        /// distillations.</summary>
        public List<string> Slotted = new();

        /// <summary>Synthesis keys ever found in a run: the tab lists them, and the wish may name one.</summary>
        public List<string> Found = new();

        /// <summary>The wish for the next run: "metal:Iron", "syn:pf.corona", or empty.</summary>
        public string Wish = "";

        /// <summary>THE START OFFER (the user, 2026-12-18): the two metals the next run's start offers, by name.
        /// Rolled once and kept until a run ends in a death, an escape or the tower cleared, so quitting and
        /// starting again never re-rolls it. Empty when none is rolled yet.</summary>
        public List<string> StartOffer = new();

        /// <summary>Start offers used up: seeds the next roll, so a roll lost before it was saved comes back the same.</summary>
        public int StartRolls;
    }
}
