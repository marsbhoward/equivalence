using System.Collections.Generic;
using Convergence.Art.Gear;
using Convergence.Chain;
using Convergence.Core;
using A = Convergence.Core.Tuning.Alchemy;

namespace Convergence.Progression
{
    /// <summary>What something in the Alchemy tab costs: calx of one tier, and Rift Boxes.</summary>
    public readonly struct AlchemyPrice
    {
        public readonly LootTier Tier;
        public readonly int Calx, RiftBoxes;
        public AlchemyPrice(LootTier tier, int calx, int riftBoxes) { Tier = tier; Calx = calx; RiftBoxes = riftBoxes; }
        public override string ToString() => $"{Calx} {Tier} calx" + (RiftBoxes > 0 ? $" + {RiftBoxes} Rift Boxes" : "");
    }

    /// <summary>
    /// THE ALCHEMY TAB'S RULES over a character's save (<see cref="AlchemyProfile"/>, ALCHEMY.md): levels,
    /// prices, buying, slotting, the wish. Everything is bought in the hub only (the user, 2026-12-17), from
    /// the boxes and calx held at home.
    ///
    /// THE PURSE. Prices are in calx, but calx turns into a box of its tier at CalxPerBox the moment it is
    /// made (GearForge.AddCalx), so a purse never holds more than two loose. A price takes the loose calx
    /// first, then breaks boxes of that tier at CalxPerBox each, and the change goes back as loose calx.
    /// A distillation is a choice against gear, tier for tier: 9 Bronze is three Bronze boxes.
    /// </summary>
    public class AlchemyState
    {
        readonly CharacterProfile _profile;

        public AlchemyState(CharacterProfile profile) => _profile = profile;

        AlchemyProfile P => _profile.Alchemy ??= new AlchemyProfile();

        // ---- levels ----

        public int Level(MetalKind m)
        {
            string head = m + ":";
            foreach (var s in P.Levels)
                if (s.StartsWith(head) && int.TryParse(s.Substring(head.Length), out int n))
                    return UnityEngine.Mathf.Clamp(n, 0, A.MaxLevel);
            return 0;
        }

        void SetLevel(MetalKind m, int n)
        {
            string head = m + ":";
            P.Levels.RemoveAll(s => s.StartsWith(head));
            if (n > 0) P.Levels.Add(head + n);
        }

        /// <summary>The calx tier a distillation climbs: the first Bronze, the second Silver, the third Gold.</summary>
        public static LootTier TierFor(int level) => level switch
        {
            0 => LootTier.Bronze,
            1 => LootTier.Silver,
            _ => LootTier.Gold,
        };

        /// <summary>The next distillation's price, or null when the metal is at its last.</summary>
        public AlchemyPrice? DistilPrice(MetalKind m)
        {
            int lv = Level(m);
            if (lv >= A.MaxLevel) return null;
            return new AlchemyPrice(TierFor(lv), A.DistilCalx, A.DistilRiftBoxes[lv]);
        }

        public bool Distil(MetalKind m)
        {
            if (DistilPrice(m) is not { } price || !Pay(price)) return false;
            SetLevel(m, Level(m) + 1);
            return true;
        }

        // ---- the purse ----

        /// <summary>Calx of a tier the purse can spend: the loose calx and every box of that tier broken.</summary>
        public int CalxAvailable(LootTier tier)
            => _profile.Calx.Get(tier) + _profile.Boxes.Get(tier) * Tuning.GearRoll.CalxPerBox;

        public bool CanPay(AlchemyPrice price)
            => CalxAvailable(price.Tier) >= price.Calx && _profile.RiftBoxes >= price.RiftBoxes;

        /// <summary>Takes the price from the purse, or nothing if it can't be paid in full.</summary>
        public bool Pay(AlchemyPrice price)
        {
            if (!CanPay(price)) return false;
            int loose = _profile.Calx.Get(price.Tier);
            int fromLoose = System.Math.Min(loose, price.Calx);
            int rest = price.Calx - fromLoose;
            int per = Tuning.GearRoll.CalxPerBox;
            int boxes = (rest + per - 1) / per;
            _profile.Calx.Add(price.Tier, -fromLoose + (boxes * per - rest));
            _profile.Boxes.Add(price.Tier, -boxes);
            _profile.RiftBoxes -= price.RiftBoxes;
            return true;
        }

        // ---- runes ----

        public static AlchemyPrice RunePrice => new(LootTier.Bronze, A.RuneBronze, 0);

        public bool Owns(string runeKey) => P.Runes.Contains(runeKey);

        public bool BuyRune(string runeKey)
        {
            if (AlchemyCatalog.RuneOf(runeKey) == null || Owns(runeKey) || !Pay(RunePrice)) return false;
            P.Runes.Add(runeKey);
            return true;
        }

        /// <summary>A metal's slotted runes, in slot order.</summary>
        public List<AlchemyCatalog.Rune> Slotted(MetalKind m)
        {
            var list = new List<AlchemyCatalog.Rune>();
            foreach (var k in P.Slotted)
                if (AlchemyCatalog.RuneOf(k) is { } r && r.Metal == m) list.Add(r);
            return list;
        }

        public bool IsSlotted(string runeKey) => P.Slotted.Contains(runeKey);

        /// <summary>Rune slots a metal has open: one per distillation.</summary>
        public int RuneSlots(MetalKind m) => System.Math.Min(Level(m), A.MaxRunes);

        /// <summary>Puts an owned rune in its metal's next free slot.</summary>
        public bool Slot(string runeKey)
        {
            var r = AlchemyCatalog.RuneOf(runeKey);
            if (r == null || !Owns(runeKey) || IsSlotted(runeKey) || Slotted(r.Metal).Count >= RuneSlots(r.Metal)) return false;
            P.Slotted.Add(runeKey);
            return true;
        }

        public bool Unslot(string runeKey) => P.Slotted.Remove(runeKey);

        /// <summary>The runes in effect for a metal: slotted, and no more than its slots allow (a slot can
        /// never be lost, but this keeps a hand-edited save honest).</summary>
        public List<AlchemyCatalog.Rune> Active(MetalKind m)
        {
            var list = Slotted(m);
            int n = RuneSlots(m);
            if (list.Count > n) list.RemoveRange(n, list.Count - n);
            return list;
        }

        // ---- syntheses found, and the wish ----

        public bool HasFound(string synthesisKey) => P.Found.Contains(synthesisKey);

        public void MarkFound(string synthesisKey)
        {
            if (AlchemyCatalog.SynthesisOf(synthesisKey) != null && !HasFound(synthesisKey)) P.Found.Add(synthesisKey);
        }

        /// <summary>Synthesis slots a metal has open in a run: one per distillation. A metal never distilled
        /// carries none.</summary>
        public int SynthesisSlots(MetalKind m) => System.Math.Min(Level(m), A.MaxSyntheses);

        public static AlchemyPrice WishPrice => new(LootTier.Bronze, A.WishBronze, 0);

        public string Wish => P.Wish ?? "";

        public bool WishesMetal(MetalKind m) => Wish == "metal:" + m;

        public bool WishesSynthesis(string key) => Wish == "syn:" + key;

        /// <summary>Wishes for a metal. Replaces a standing wish without refunding it.</summary>
        public bool WishFor(MetalKind m)
        {
            if (WishesMetal(m) || !Pay(WishPrice)) return false;
            P.Wish = "metal:" + m;
            return true;
        }

        /// <summary>Wishes for a synthesis already found. Replaces a standing wish without refunding it.</summary>
        public bool WishFor(string synthesisKey)
        {
            if (!HasFound(synthesisKey) || WishesSynthesis(synthesisKey) || !Pay(WishPrice)) return false;
            P.Wish = "syn:" + synthesisKey;
            return true;
        }

        /// <summary>
        /// The two metals the next run's start offers: the kept roll, or a new one (stored here; the caller saves).
        /// Seeded from the character and its count of used offers, so it is the same however often it is asked
        /// for until <see cref="UseStartOffer"/>. A wished-for metal is twice as likely, like at a metal Rift.
        /// </summary>
        public List<MetalKind> StartOffer()
        {
            var kept = new List<MetalKind>();
            foreach (var s in P.StartOffer ?? new List<string>())
                if (Metals.TryParse(s, out var m) && !kept.Contains(m)) kept.Add(m);
            if (kept.Count >= A.StartOffers) return kept;

            var rng = new System.Random(Seed());
            var pool = new List<MetalKind>(Metals.All);
            var offer = new List<MetalKind>();
            for (int i = 0; i < A.StartOffers && pool.Count > 0; i++)
            {
                float total = 0f;
                foreach (var m in pool) total += Weight(m);
                double roll = rng.NextDouble() * total;
                int pick = pool.Count - 1;
                for (int j = 0; j < pool.Count; j++) { roll -= Weight(pool[j]); if (roll <= 0) { pick = j; break; } }
                offer.Add(pool[pick]);
                pool.RemoveAt(pick);
            }
            P.StartOffer = new List<string>();
            foreach (var m in offer) P.StartOffer.Add(m.ToString());
            return offer;

            float Weight(MetalKind m) => WishesMetal(m) ? A.WishWeight : 1f;

            int Seed()
            {
                // FNV-1a over the character's id and the offers used: stable across sessions and machines.
                uint h = 2166136261;
                foreach (char c in (_profile.ProfileId ?? "") + "/start/" + P.StartRolls) { h ^= c; h *= 16777619; }
                return (int)h;
            }
        }

        /// <summary>A run ended in a death, an escape or the tower cleared: the next run rolls a new offer.</summary>
        public void UseStartOffer()
        {
            P.StartOffer = new List<string>();
            P.StartRolls++;
        }

        /// <summary>The run starting takes the wish with it (RunSnapshot.WishUsed).</summary>
        public string TakeWish()
        {
            string w = Wish;
            P.Wish = "";
            return w;
        }
    }
}
