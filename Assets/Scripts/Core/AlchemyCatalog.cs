using System.Collections.Generic;

namespace Convergence.Core
{
    /// <summary>
    /// ALCHEMY'S RUNES AND SYNTHESES, as settled with the user (ALCHEMY.md, 2026-12-15 to 12-17; the runes and
    /// syntheses sheets). The KEY is what saves hold and never changes; names and text may.
    ///
    /// A RUNE is one behaviour for one metal's spell, the same in every element (an element changes only how
    /// it looks). Bought with calx, slotted in the hub, three slots per metal (one per distillation).
    ///
    /// A SYNTHESIS is found in a run and lost at its end. A REWRITE changes one element's version of one spell
    /// and is offered only while you carry it; a PERFECT fires on a Perfect weapon art (the timing bar) and
    /// belongs to no spell. Three slots per metal, opened by its distillations; on a swap the old metal's are
    /// held dormant and come back if you swap back (the user, 2026-12-17).
    /// </summary>
    public static class AlchemyCatalog
    {
        public sealed class Rune
        {
            public readonly string Key, Name, Text;
            public readonly MetalKind Metal;
            public Rune(string key, MetalKind metal, string name, string text) { Key = key; Metal = metal; Name = name; Text = text; }
        }

        public sealed class Synthesis
        {
            public readonly string Key, Name, Text;
            /// <summary>A Perfect (no element, no metal) or a rewrite of one element's spell.</summary>
            public readonly bool IsPerfect;
            public readonly ElementType Element;
            public readonly MetalKind Metal;
            Synthesis(string key, string name, string text, bool perfect, ElementType e, MetalKind m)
            { Key = key; Name = name; Text = text; IsPerfect = perfect; Element = e; Metal = m; }
            public static Synthesis Perfect(string key, string name, string text) => new(key, name, text, true, default, default);
            public static Synthesis Rewrite(string key, ElementType e, MetalKind m, string name, string text) => new(key, name, text, false, e, m);
        }

        public static readonly Rune[] Runes =
        {
            new("iron.pierce", MetalKind.Iron, "Pierce", "Casts pass through two bodies."),
            new("iron.charged", MetalKind.Iron, "Charged", "Hold a cast to charge it: +50% damage and range."),
            new("iron.brand", MetalKind.Iron, "Brand", "A cast marks the body; your next weapon art on it bursts for 30% of the cast."),
            new("iron.overheat", MetalKind.Iron, "Overheat", "The third cast staggers."),
            new("iron.freeze", MetalKind.Iron, "Freeze", "The third cast roots a body carrying your status for 1 s."),
            new("iron.scree", MetalKind.Iron, "Scree", "A cast breaks on impact into fragments that hit what is near."),
            new("gold.shatter", MetalKind.Gold, "Shatter", "Breaks on impact into pools of the element."),
            new("gold.seeker", MetalKind.Gold, "Seeker", "With no lock-on it lands on the densest group."),
            new("gold.firewall", MetalKind.Gold, "Firewall", "The rim stands as a wall of the element for 3 s."),
            new("gold.recall", MetalKind.Gold, "Recall", "Each body it hits takes 0.5 s off its cooldown."),
            new("gold.seep", MetalKind.Gold, "Seep", "40% less on impact; a pool of the element ticks for 4 s."),
            new("gold.implosion", MetalKind.Gold, "Implosion", "The impact draws bodies in instead of pushing them out."),
            new("gold.drift", MetalKind.Gold, "Drift", "What the impact leaves drifts toward the nearest body."),
            new("silver.second-wave", MetalKind.Silver, "Second Wave", "One more wave at full charge."),
            new("silver.wall-slam", MetalKind.Silver, "Wall Slam", "Bodies thrown into walls, pillars or others take extra."),
            new("silver.brace", MetalKind.Silver, "Brace", "30% less damage taken while charging."),
            new("silver.repel", MetalKind.Silver, "Repel", "A release as a blow lands on you counts as a parry."),
            new("silver.mist", MetalKind.Silver, "Mist", "A cloud for 3 s; shots at you inside it miss 25%."),
            new("silver.faultline", MetalKind.Silver, "Faultline", "The ring leaves the element on the ground for 3 s."),
            new("quicksilver.burst", MetalKind.Quicksilver, "Burst", "The dash ends in a burst."),
            new("quicksilver.triple", MetalKind.Quicksilver, "Triple", "Three chainable dashes."),
            new("quicksilver.tracks", MetalKind.Quicksilver, "Tracks", "The path keeps the element for 2 s."),
            new("quicksilver.refund", MetalKind.Quicksilver, "Refund", "Each body passed through refunds 3% meter."),
            new("quicksilver.follow-through", MetalKind.Quicksilver, "Follow-through", "The first weapon art after a dash deals +30%."),
            new("quicksilver.glaze", MetalKind.Quicksilver, "Glaze", "The path holds an effect per element for 4 s."),
            new("quicksilver.avalanche", MetalKind.Quicksilver, "Avalanche", "Bodies dashed through are carried to the end."),
            new("quicksilver.chain", MetalKind.Quicksilver, "Chain", "The dash ends in a strike that jumps to the nearest body within 3."),
            new("quicksilver.arc-trail", MetalKind.Quicksilver, "Arc Trail", "Bodies dashed through carry your status for 2 s."),
            new("copper.crash", MetalKind.Copper, "Crash", "Gathered bodies strike each other."),
            new("copper.anchor", MetalKind.Copper, "Anchor", "Bodies gather where you aim."),
            new("copper.soften", MetalKind.Copper, "Soften", "Pulled bodies take 15% more for 3 s."),
            new("copper.slow", MetalKind.Copper, "Slow", "Pulled bodies are slowed 2 s."),
            new("copper.linger", MetalKind.Copper, "Linger", "The last strike keeps pulling for 2 s."),
            new("copper.scatter", MetalKind.Copper, "Scatter", "The third strike throws what it gathered outward."),
            new("copper.ionise", MetalKind.Copper, "Ionise", "Pulled bodies carry your status for 3 s."),
            new("tin.crackle", MetalKind.Tin, "Crackle", "Every fifth hit while on lets off a small burst."),
            new("tin.vigil", MetalKind.Tin, "Vigil", "A parry while on refunds 5% meter."),
            new("tin.edge", MetalKind.Tin, "Edge", "Weapon arts deal +15% while on."),
            new("tin.rally", MetalKind.Tin, "Rally", "Once a floor: your hits heal 20% of their damage, up to 5%."),
            new("lead.combust", MetalKind.Lead, "Combust", "A weapon art makes the cursed flare for extra damage."),
            new("lead.drain", MetalKind.Lead, "Drain", "Hits on the cursed refund 1% meter."),
            new("lead.wither", MetalKind.Lead, "Wither", "The cursed deal 10% less damage."),
            new("lead.leech", MetalKind.Lead, "Leech", "Killing a cursed body heals 2%."),
            new("lead.hoarfrost", MetalKind.Lead, "Hoarfrost", "A weapon art on a cursed body roots it for 1 s."),
            new("lead.arc", MetalKind.Lead, "Arc", "The curse's damage jumps between cursed bodies within 2."),
            new("lead.storm-mark", MetalKind.Lead, "Storm Mark", "Each dash strikes every cursed body."),
        };

        public static readonly Synthesis[] Syntheses =
        {
            Synthesis.Rewrite("rw.ember-fan", ElementType.Fire, MetalKind.Iron, "Ember Fan", "Fireball: each cast is a fan spray of flame in front of you, short and wide, hitting all it reaches."),
            Synthesis.Rewrite("rw.comet-shower", ElementType.Fire, MetalKind.Gold, "Comet Shower", "Meteor: five smaller impacts round the spot over 1 s."),
            Synthesis.Rewrite("rw.pyres-mark", ElementType.Fire, MetalKind.Lead, "Pyre's Mark", "Kindle: the cursed burn on your weapon arts as well, and burning bodies that die set their neighbours alight."),
            Synthesis.Rewrite("rw.tidal-wave", ElementType.Water, MetalKind.Gold, "Tidal Wave", "Deluge: a wave rolls across the spot along your facing instead of the column."),
            Synthesis.Rewrite("rw.tide-hook", ElementType.Water, MetalKind.Copper, "Tide Hook", "Whirlpool: the first strike is a hook that reels the first body in from far."),
            Synthesis.Rewrite("rw.drown", ElementType.Water, MetalKind.Lead, "Drown", "Drench: hits on the drenched heal you, up to 5% a floor."),
            Synthesis.Rewrite("rw.bastion", ElementType.Earth, MetalKind.Gold, "Bastion", "Monolith: stands 12 s and stops enemy shots."),
            Synthesis.Rewrite("rw.statue", ElementType.Earth, MetalKind.Lead, "Statue", "Petrify: a petrified body stays as cover for 3 s and stops shots."),
            Synthesis.Rewrite("rw.fracture", ElementType.Earth, MetalKind.Lead, "Fracture", "Petrify: the shatter does double to a body that is staggered."),
            Synthesis.Rewrite("rw.healstone", ElementType.Earth, MetalKind.Lead, "Healstone", "Petrify: a shattered body drops a stone; walking over it heals 2%, up to 5% a floor."),
            Synthesis.Rewrite("rw.grapple", ElementType.Air, MetalKind.Copper, "Grapple", "Twister: the wind pulls YOU to the target instead of it to you."),
            Synthesis.Rewrite("rw.skyward", ElementType.Air, MetalKind.Gold, "Skyward", "Downburst: the funnel throws bodies higher; they land staggered."),
            Synthesis.Rewrite("rw.eye", ElementType.Air, MetalKind.Gold, "Eye", "Downburst: standing in your own funnel, shots can't touch you."),
            Synthesis.Rewrite("rw.thunderhead", ElementType.Air, MetalKind.Gold, "Thunderhead", "Downburst: lightning strikes each body the funnel lifts."),
            Synthesis.Rewrite("rw.jolt", ElementType.Air, MetalKind.Lead, "Jolt", "Static: every second tick stuns for 0.2 s."),
            Synthesis.Perfect("pf.corona", "Corona", "A Perfect lets off a small ring of your element round you, free."),
            Synthesis.Perfect("pf.imprint", "Imprint", "A Perfect drops a small impact of your element on the target, free."),
            Synthesis.Perfect("pf.resonance", "Resonance", "At a perfect streak of 5 or more, your spell deals 20% more."),
            Synthesis.Perfect("pf.meniscus", "Meniscus", "A Perfect sends the art's own arc out as a wave of the element that travels 4 forward, hitting all it crosses."),
            Synthesis.Perfect("pf.incubation", "Incubation", "Half a second after a Perfect, the element erupts under the target."),
            Synthesis.Perfect("pf.epicycle", "Epicycle", "Each Perfect sets a mote of the element circling you for 6 s, up to three; a mote hits what it passes through."),
            Synthesis.Perfect("pf.catalysis", "Catalysis", "The Perfect's element jumps from the target to the two nearest bodies within 3, at half strength."),
            Synthesis.Perfect("pf.infusion", "Infusion", "A Perfect has a 30% chance to put the element's status on the target at full strength."),
            Synthesis.Perfect("pf.diffusion", "Diffusion", "A Perfect spreads the target's statuses to every body within 2."),
            Synthesis.Perfect("pf.reaction", "Reaction", "A Perfect on a body carrying your status uses it up in a burst: the more built up, the bigger."),
            Synthesis.Perfect("pf.catharsis", "Catharsis", "When a streak of 3 or more breaks, it lets go as a ring of the element round you, bigger the longer the streak was."),
            Synthesis.Perfect("pf.crescendo", "Crescendo", "Every fifth Perfect in a streak sets off each Perfect synthesis you hold twice."),
            Synthesis.Perfect("pf.permeation", "Permeation", "A Perfect weapon art puts the element's status on every body it hits."),
            Synthesis.Perfect("pf.activation", "Activation", "A Perfect primes your spell: its next cast within 3 s is 30% stronger, and the weapon glows until then."),
            Synthesis.Perfect("pf.slipstep", "Slipstep", "A Perfect carries you through the target to its far side, facing it. On a bow, a step back instead."),
            Synthesis.Perfect("pf.solitude", "Solitude", "A Perfect on a body with no other within 3 adds 30% of the hit as the element."),
        };

        static Dictionary<string, Rune> _runes;
        static Dictionary<string, Synthesis> _syntheses;

        public static Rune RuneOf(string key)
        {
            if (_runes == null) { _runes = new(); foreach (var r in Runes) _runes[r.Key] = r; }
            return key != null && _runes.TryGetValue(key, out var x) ? x : null;
        }

        public static Synthesis SynthesisOf(string key)
        {
            if (_syntheses == null) { _syntheses = new(); foreach (var s in Syntheses) _syntheses[s.Key] = s; }
            return key != null && _syntheses.TryGetValue(key, out var x) ? x : null;
        }

        /// <summary>A metal's runes, in the sheet's order.</summary>
        public static List<Rune> RunesFor(MetalKind m)
        {
            var list = new List<Rune>();
            foreach (var r in Runes) if (r.Metal == m) list.Add(r);
            return list;
        }

        /// <summary>The syntheses a run may offer while carrying a metal in an element: its rewrites, then every Perfect.</summary>
        public static List<Synthesis> OfferableFor(MetalKind m, ElementType e)
        {
            var list = new List<Synthesis>();
            foreach (var s in Syntheses) if (!s.IsPerfect && s.Metal == m && s.Element == e) list.Add(s);
            foreach (var s in Syntheses) if (s.IsPerfect) list.Add(s);
            return list;
        }
    }
}
