using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Chain;
using Convergence.Core;

namespace Convergence.Rifts
{
    /// <summary>
    /// What a run is carrying, and what it has already got out.
    ///
    /// THE WHOLE STAKE OF THE EXTRACTION LOOP LIVES HERE. Carried is at risk: dying, or leaving
    /// without reaching another Rift, loses all of it. Secured is banked and cannot be lost, even
    /// on death. A Rift is where one becomes the other.
    ///
    /// RUN-SCOPED AND NEVER PERSISTED. Nothing here is written to the profile until it is BANKED -
    /// see <see cref="Bank"/> - which is what makes the risk real rather than a display. A carried
    /// item that had already been saved would be a promise the game could not take back.
    ///
    /// Items are <see cref="MintedGearRecord"/>, the same type the Forge already mints and
    /// `GearCatalog.Register` already knows how to make usable. Rolled at the moment they drop, so
    /// what the player is deciding whether to risk is a specific piece with specific stats rather
    /// than a sealed box - the choice at a Rift is only interesting if you know what is in the bag.
    ///
    /// XP IS DELIBERATELY NOT HERE. The run economy's rule is that death costs the tradeable stake
    /// and never the progression: mastery accrues per floor cleared regardless of how the run ends,
    /// so a bad extraction is a bad payday and never a wasted hour.
    /// </summary>
    public class RunLoot
    {
        readonly List<MintedGearRecord> _carried = new();
        readonly List<MintedGearRecord> _secured = new();

        public IReadOnlyList<MintedGearRecord> Carried => _carried;
        public IReadOnlyList<MintedGearRecord> Secured => _secured;

        public int CarriedCount => _carried.Count;

        /// <summary>How many gear pieces may be carried (Tuning.Boss.CarrySlotsAfter) - set by
        /// GameBootstrap.SyncCarry before anything reads it, so never saved.</summary>
        public int CarryLimit { get; set; } = int.MaxValue;

        /// <summary>No room for another carried piece.</summary>
        public bool BagFull => _carried.Count >= CarryLimit;
        public int SecuredCount => _secured.Count;

        // ------------------------------------------------------------------ Rift Boxes

        /// <summary>
        /// Boxes found on THIS run, or brought into it from the hub's inventory, not yet banked.
        /// At risk exactly as carried loot is.
        ///
        /// THE SPLIT IS THE POINT. A box on the profile is safe while it stays at home; one found
        /// or brought along is only kept if the run secures or extracts it. So a cautious run that
        /// leaves early banks its finds, and a deep run brings a reserve built on earlier, safer
        /// ones - "bank Rift Boxes to spend on a later, more ambitious one" - and stakes it.
        /// </summary>
        public int FoundBoxes { get; private set; }

        /// <summary>Boxes made safe on this run - secured at a Rift, or carried out by an
        /// extraction - and still spendable on it. Untouched by death. (A snapshot from before the
        /// hub's inventory also holds the profile's whole reserve here.)</summary>
        public int BankedBoxes { get; private set; }

        /// <summary>
        /// The profile's boxes LEFT AT HOME (the user's call, 2026-11-02): the hub's inventory
        /// chooses how many come into a run, and the rest are neither spendable on it nor at risk.
        /// Held here only so Bank can write the whole count back as one number.
        /// </summary>
        public int HomeBoxes { get; private set; }

        /// <summary>What the run may spend: never the boxes left at home.</summary>
        public int TotalBoxes => BankedBoxes + FoundBoxes;

        /// <summary>
        /// The run's start: <paramref name="home"/> stay behind and <paramref name="brought"/> come
        /// in AT RISK, carried exactly as a found box is (the user's call, 2026-11-02) - spent first,
        /// securable at a Rift, lost on a death.
        /// </summary>
        public void StartBoxes(int home, int brought)
        {
            HomeBoxes = Mathf.Max(0, home);
            BankedBoxes = 0;
            FoundBoxes = Mathf.Max(0, brought);
        }

        public void FindBox() => FoundBoxes++;

        /// <summary>A found Rift Box thrown away from the inventory (it is gone - see
        /// RiftBoxPickup.DropFleeting). Only a carried one; a banked box is safe and stays.</summary>
        public bool DropFoundBox()
        {
            if (FoundBoxes <= 0) return false;
            FoundBoxes--;
            return true;
        }

        /// <summary>A carried piece put down on the floor from the inventory; it lies there as any
        /// drop does until the floor is left.</summary>
        public bool DropCarried(MintedGearRecord record) => record != null && _carried.Remove(record);

        // ------------------------------------------------------------------ tiered Forge boxes

        /// <summary>
        /// Bronze-BlackDiamond boxes found this run, not yet banked - the same found/banked,
        /// at-risk-until-extraction split as Rift Boxes above, generalised to a tier. Kept as a
        /// Dictionary here (unlike CharacterProfile.LootBoxes) because RunLoot is run-scoped and
        /// never itself passed through JsonUtility.
        /// </summary>
        readonly Dictionary<LootTier, int> _foundTieredBoxes = new();
        readonly Dictionary<LootTier, int> _bankedTieredBoxes = new();

        public void SetBankedTieredBoxes(LootBoxes boxes)
        {
            _bankedTieredBoxes.Clear();
            if (boxes == null) return;
            foreach (LootTier tier in System.Enum.GetValues(typeof(LootTier)))
                _bankedTieredBoxes[tier] = Mathf.Max(0, boxes.Get(tier));
        }

        public int FoundTieredBoxes(LootTier tier) => _foundTieredBoxes.TryGetValue(tier, out int n) ? n : 0;
        public int BankedTieredBoxes(LootTier tier) => _bankedTieredBoxes.TryGetValue(tier, out int n) ? n : 0;
        public int TotalTieredBoxes(LootTier tier) => FoundTieredBoxes(tier) + BankedTieredBoxes(tier);

        public void FindTieredBox(LootTier tier)
            => _foundTieredBoxes[tier] = FoundTieredBoxes(tier) + 1;

        // ------------------------------------------------------------------ securing boxes

        /// <summary>
        /// BOXES ARE SECURED THE WAY GEAR IS (the user's call, 2026-10-09): at a Rift, one at a
        /// time, from its free capacity and then with a Rift Box. A secured box moves into the
        /// BANKED pool - the one death never touches - so it reaches the profile whatever happens
        /// next, and a Diamond or Black Diamond one is minted to the wallet at the run's end even
        /// if that end is a death.
        ///
        /// Counted per run as well, only for the Rift screen's "coming out" column - the banked
        /// pool alone can't tell a box secured this run from one brought in.
        /// </summary>
        readonly Dictionary<LootTier, int> _securedTieredBoxes = new();

        public int SecuredTieredBoxes(LootTier tier) => _securedTieredBoxes.TryGetValue(tier, out int n) ? n : 0;

        public bool SecureTieredBox(LootTier tier)
        {
            int found = FoundTieredBoxes(tier);
            if (found <= 0) return false;
            _foundTieredBoxes[tier] = found - 1;
            _bankedTieredBoxes[tier] = BankedTieredBoxes(tier) + 1;
            _securedTieredBoxes[tier] = SecuredTieredBoxes(tier) + 1;
            return true;
        }

        /// <summary>A Rift Box found this run, secured from free capacity. Never paid for with
        /// another Rift Box - that would trade one box for the same box.</summary>
        public int SecuredRiftBoxes { get; private set; }

        public bool SecureRiftBox()
        {
            if (FoundBoxes <= 0) return false;
            FoundBoxes--;
            BankedBoxes++;
            SecuredRiftBoxes++;
            return true;
        }

        /// <summary>
        /// Clearing floor 100 secures EVERY box found so far, of every kind - the completion prize
        /// is the run's box haul made safe, so a death after it still keeps (and mints) them.
        /// Gear is untouched: it still needs a Rift.
        /// </summary>
        public void SecureAllBoxes()
        {
            foreach (var tier in new List<LootTier>(_foundTieredBoxes.Keys))
                while (FoundTieredBoxes(tier) > 0) SecureTieredBox(tier);
            while (FoundBoxes > 0) SecureRiftBox();
        }

        /// <summary>
        /// An avatar boss whose own design boxes are rolled (floors 25, 50, 75), ON TOP of the
        /// floor's drop. Floor 100 is not one - its box is the store's decision
        /// (Chain/FinalFloorReward).
        /// </summary>
        public static bool IsRolledAvatar(int floor) => FloorPlanner.IsAvatarFloor(floor) && floor < FinalFloor;

        /// <summary>
        /// An avatar's design boxes as a LOCAL save rolls them: a Diamond box and a Black Diamond
        /// box, each rolled separately. A service player's are the SERVICE's decision
        /// (Chain/AvatarBoxes, web/service/src/avatarBoxes.ts - the same numbers), asked through
        /// the store; this is the local store's answer.
        /// </summary>
        public static Chain.AvatarBoxes RollAvatarLocal(int floor) => new()
        {
            Floor = floor,
            Diamond = IsRolledAvatar(floor) && Random.value < (Core.RunFormat.Short
                ? Tuning.GearRoll.ShortAvatarDiamondBoxChance : Tuning.GearRoll.AvatarDiamondBoxChance) ? 1 : 0,
            BlackDiamond = IsRolledAvatar(floor) && Random.value < (Core.RunFormat.Short
                ? Tuning.GearRoll.ShortAvatarBlackDiamondBoxChance : Tuning.GearRoll.AvatarBlackDiamondBoxChance) ? 1 : 0,
        };

        /// <summary>The last avatar, and the run's completion floor - the format's (Core.RunFormat).</summary>
        public static int FinalFloor => Core.RunFormat.FinalFloor;

        /// <summary>
        /// Spend one box. Consumes a FOUND one first.
        ///
        /// Found-first is deliberate: those are the ones that die with the run, so spending them
        /// ahead of the safe reserve is what the player would choose every time. Making them pick
        /// would be a decision with one right answer, which is not a decision.
        /// </summary>
        public bool SpendBox() => SpendBox(out _);

        /// <summary>As <see cref="SpendBox()"/>, saying which pool paid - so a Rift's undo can
        /// give it back to the same one (a refund into found would put a safe box at risk).</summary>
        public bool SpendBox(out bool fromFound)
        {
            fromFound = FoundBoxes > 0;
            if (fromFound) { FoundBoxes--; return true; }
            if (BankedBoxes > 0) { BankedBoxes--; return true; }
            return false;
        }

        public void RefundBox(bool toFound)
        {
            if (toFound) FoundBoxes++;
            else BankedBoxes++;
        }

        // ------------------------------------------------------------------ undoing a secure

        /// <summary>
        /// Back across the line, at the same Rift (the user's call, 2026-11-05: a piece secured by
        /// mistake could not be moved back). The Rift screen only offers it for what it secured
        /// itself, and pays back what it cost. Each refuses anything not actually secured.
        /// </summary>
        public bool Unsecure(MintedGearRecord record)
        {
            if (record == null || !_secured.Remove(record)) return false;
            _carried.Add(record);
            return true;
        }

        public bool UnsecureTieredBox(LootTier tier)
        {
            if (SecuredTieredBoxes(tier) <= 0 || BankedTieredBoxes(tier) <= 0) return false;
            _securedTieredBoxes[tier] = SecuredTieredBoxes(tier) - 1;
            _bankedTieredBoxes[tier] = BankedTieredBoxes(tier) - 1;
            _foundTieredBoxes[tier] = FoundTieredBoxes(tier) + 1;
            return true;
        }

        public bool UnsecureRiftBox()
        {
            if (SecuredRiftBoxes <= 0 || BankedBoxes <= 0) return false;
            SecuredRiftBoxes--;
            BankedBoxes--;
            FoundBoxes++;
            return true;
        }

        public void Clear()
        {
            _carried.Clear();
            _secured.Clear();
            FoundBoxes = 0;
            BankedBoxes = 0;
            HomeBoxes = 0;
            _foundTieredBoxes.Clear();
            _bankedTieredBoxes.Clear();
            _securedTieredBoxes.Clear();
            SecuredRiftBoxes = 0;
        }

        public void Add(MintedGearRecord record)
        {
            if (record != null) _carried.Add(record);
        }

        // ------------------------------------------------------------------ continuation

        static int TierCount => System.Enum.GetValues(typeof(LootTier)).Length;

        /// <summary>Everything the run holds, written down for a snapshot (Chain.RunSnapshot).</summary>
        public RunLootSave Capture()
        {
            var s = new RunLootSave
            {
                Carried = new List<MintedGearRecord>(_carried),
                Secured = new List<MintedGearRecord>(_secured),
                FoundBoxes = FoundBoxes,
                BankedBoxes = BankedBoxes,
                HomeBoxes = HomeBoxes,
                SecuredRiftBoxes = SecuredRiftBoxes,
                FoundTiered = new int[TierCount],
                BankedTiered = new int[TierCount],
                SecuredTiered = new int[TierCount],
            };
            for (int t = 0; t < TierCount; t++)
            {
                s.FoundTiered[t] = FoundTieredBoxes((LootTier)t);
                s.BankedTiered[t] = BankedTieredBoxes((LootTier)t);
                s.SecuredTiered[t] = SecuredTieredBoxes((LootTier)t);
            }
            return s;
        }

        /// <summary>
        /// A snapshot's loot, back. The BANKED pools are rebased: they began as a copy of the
        /// profile at run start (for Rift Boxes, the ones left at home), so what the run itself did
        /// to them (secured into them, spent from them) is kept as a difference and laid on the
        /// profile as it is NOW. Bank overwrites the
        /// profile's counts with these at the run's end, so restoring the snapshot's absolute counts
        /// would hand back anything the profile spent between the sessions.
        /// </summary>
        public void Restore(RunLootSave s, int startRiftBoxes, LootBoxes startBoxes, CharacterProfile now)
        {
            Clear();
            if (s == null) return;
            if (s.Carried != null) foreach (var r in s.Carried) if (r != null) _carried.Add(r);
            if (s.Secured != null) foreach (var r in s.Secured) if (r != null) _secured.Add(r);
            FoundBoxes = Mathf.Max(0, s.FoundBoxes);
            SecuredRiftBoxes = Mathf.Max(0, s.SecuredRiftBoxes);
            // What the profile did between the sessions lands on the boxes left at home; only
            // a shortfall beyond them comes out of the run's own safe ones.
            int home = (now?.RiftBoxes ?? 0) + s.HomeBoxes - startRiftBoxes;
            HomeBoxes = Mathf.Max(0, home);
            BankedBoxes = Mathf.Max(0, s.BankedBoxes + Mathf.Min(0, home));
            for (int t = 0; t < TierCount; t++)
            {
                var tier = (LootTier)t;
                int found = At(s.FoundTiered, t), banked = At(s.BankedTiered, t), secured = At(s.SecuredTiered, t);
                if (found > 0) _foundTieredBoxes[tier] = found;
                if (secured > 0) _securedTieredBoxes[tier] = secured;
                int start = startBoxes != null ? startBoxes.Get(tier) : 0;
                int have = now?.Boxes != null ? now.Boxes.Get(tier) : 0;
                _bankedTieredBoxes[tier] = Mathf.Max(0, have + banked - start);
            }
        }

        static int At(int[] a, int i) => a != null && i < a.Length ? Mathf.Max(0, a[i]) : 0;

        /// <summary>Move one carried item behind the line. Ignores anything not actually carried,
        /// so a double-click at the Rift screen cannot secure the same piece twice.</summary>
        public bool Secure(MintedGearRecord record)
        {
            if (record == null || !_carried.Remove(record)) return false;
            _secured.Add(record);
            return true;
        }

        /// <summary>
        /// Extraction: everything carried comes out too - including unspent boxes found this run.
        ///
        /// The boxes are moved into the BANKED pool here rather than being left to Bank, because
        /// EndRun calls ForfeitCarried before it banks and that zeroes the found pool. Without this
        /// an extracted run would lose exactly the boxes it had earned the right to keep, which is
        /// the opposite of what extracting means.
        /// </summary>
        public void SecureAll()
        {
            _secured.AddRange(_carried);
            _carried.Clear();
            BankedBoxes += FoundBoxes;
            FoundBoxes = 0;

            foreach (var tier in new List<LootTier>(_foundTieredBoxes.Keys))
            {
                _bankedTieredBoxes[tier] = BankedTieredBoxes(tier) + _foundTieredBoxes[tier];
                _foundTieredBoxes[tier] = 0;
            }
        }

        /// <summary>
        /// Death, or leaving without reaching another Rift. Carried is gone; secured is untouched.
        /// </summary>
        public void ForfeitCarried()
        {
            _carried.Clear();

            // Boxes found this run die with it, exactly as carried loot does - they were part of
            // the same stake. The BANKED pool is untouched: it was already safe before the run
            // started, and losing a reserve built over earlier runs because of one bad night is a
            // different and much harsher promise than the one this system makes.
            FoundBoxes = 0;

            foreach (var tier in new List<LootTier>(_foundTieredBoxes.Keys))
                _foundTieredBoxes[tier] = 0;
        }

        /// <summary>
        /// Write the secured half into the profile. Called once, at the run-end checkpoint, so it
        /// rides the same write everything else does rather than opening its own.
        ///
        /// Registers with the catalog as it goes, exactly as the Forge does - a record the catalog
        /// has never seen resolves to nothing the moment anything tries to equip it.
        /// </summary>
        public int Bank(CharacterProfile profile)
        {
            if (profile == null) return 0;
            foreach (var r in _secured)
            {
                profile.MintedGear.Add(r);
                GearCatalog.Register(r.ToGearItem());
            }
            int n = _secured.Count;
            _secured.Clear();

            // Whatever survived - found or brought and unspent, the ones made safe, and those
            // left at home - goes back to the profile as one number.
            profile.RiftBoxes = HomeBoxes + BankedBoxes + FoundBoxes;
            HomeBoxes = 0;
            BankedBoxes = 0;
            FoundBoxes = 0;

            // Same overwrite, per tier - BankedTieredBoxes started as a snapshot of profile.Boxes
            // at run start (SetBankedTieredBoxes) and nothing else writes profile.Boxes mid-run.
            profile.Boxes.Bronze = TotalTieredBoxes(LootTier.Bronze);
            profile.Boxes.Silver = TotalTieredBoxes(LootTier.Silver);
            profile.Boxes.Gold = TotalTieredBoxes(LootTier.Gold);
            profile.Boxes.Diamond = TotalTieredBoxes(LootTier.Diamond);
            profile.Boxes.BlackDiamond = TotalTieredBoxes(LootTier.BlackDiamond);
            _foundTieredBoxes.Clear();
            _bankedTieredBoxes.Clear();
            _securedTieredBoxes.Clear();
            SecuredRiftBoxes = 0;
            return n;
        }

        // ------------------------------------------------------------------ drops

        /// <summary>
        /// What a floor pays, by depth.
        ///
        /// BANDED AT THE BOSS FLOORS RATHER THAN SMOOTHED, deliberately: a visible jump in what a
        /// floor pays is what makes clearing a reincarnation boss feel like it unlocked something.
        /// A continuous curve would be fairer and would say nothing.
        ///
        ///     1-24    Bronze 100%
        ///     25-49   Bronze 70   Silver 30
        ///     50-74   Bronze 40   Silver 45   Gold 15
        ///     75+     Bronze 15   Silver 45   Gold 40
        ///
        /// THE SHORT DESCENT (Core.RunFormat) bands the same four steps at its own bosses, so each
        /// jump still follows a boss (SHORT-DESCENT.md, "Gear tiers"): 1-9 / 10-24 / 25-39 / 40+.
        ///
        /// Floor 100's box is the store's decision (Chain/FinalFloorReward - the weekly guarantee).
        /// Diamond never comes from an ordinary floor: only from floor 100 and the avatar bosses'
        /// rare EXTRA (Chain/AvatarBoxes).
        /// </summary>
        public static LootTier TierFor(int floor)
        {
            float r = Random.value;
            if (Core.RunFormat.Short)
            {
                if (floor >= 40) return r < 0.15f ? LootTier.Bronze : r < 0.60f ? LootTier.Silver : LootTier.Gold;
                if (floor >= 25) return r < 0.40f ? LootTier.Bronze : r < 0.85f ? LootTier.Silver : LootTier.Gold;
                if (floor >= 10) return r < 0.70f ? LootTier.Bronze : LootTier.Silver;
                return LootTier.Bronze;
            }
            if (floor >= 75) return r < 0.15f ? LootTier.Bronze : r < 0.60f ? LootTier.Silver : LootTier.Gold;
            if (floor >= 50) return r < 0.40f ? LootTier.Bronze : r < 0.85f ? LootTier.Silver : LootTier.Gold;
            if (floor >= 25) return r < 0.70f ? LootTier.Bronze : LootTier.Silver;
            return LootTier.Bronze;
        }

        /// <summary>
        /// A BOSS floor's guaranteed box, credited as found (FindTieredBox): the floor's banded
        /// tier. NOT floor 100 - its box carries the weekly guarantee and is the store's decision
        /// (Chain/FinalFloorReward, GameBootstrap.ClaimFinalFloor). Ordinary floors drop nothing on
        /// the clear; their gear comes off enemies (<see cref="RollGear"/>). Returns the tier
        /// credited.
        /// </summary>
        public LootTier RollBossBox(int floor)
        {
            var tier = TierFor(floor);
            FindTieredBox(tier);
            return tier;
        }

        /// <summary>Several boxes of one tier, credited as found.</summary>
        public void FindTieredBoxes(LootTier tier, int count)
        {
            for (int i = 0; i < count; i++) FindTieredBox(tier);
        }

        /// <summary>
        /// A gear piece dropped by an enemy on <paramref name="floor"/> (Tuning.GearRoll.
        /// EnemyGearDropChance). Always Bronze/Silver/Gold - floor 100's Diamond band is its
        /// boss box alone, so a piece there rolls floor 99's band.
        ///
        /// The TIER comes from depth and the stats come from GearRoller as usual - but the roller
        /// picks its own tier from the seed, so the depth-banded tier is applied over the top. That
        /// keeps one source of truth for what a tier is WORTH (the roller) and another for how
        /// often you see one (depth), which are genuinely different questions.
        /// </summary>
        public MintedGearRecord RollGear(int floor)
        {
            // DIAMOND AND BLACK DIAMOND ARE NEVER GEAR (the user's call, 2026-10-09) - they drop
            // as boxes, the design rolled by the server when one is opened. TierFor below 100
            // never names them.
            var tier = TierFor(Mathf.Min(floor, FinalFloor - 1));

            // RELICS DROP NOW. They used to be swapped out for a Torso because "the roller has no
            // relic table" - true while a relic was cosmetic and rolled nothing, and false since
            // a relic's roll became its FINISHER. Excluding them would mean the one slot whose
            // whole content is randomised was the one slot loot never handed you.
            // Only slots the tier makes (no Bronze-Gold accessory), and NOTHING WITHOUT A PICTURE: a roll that comes out
            // bare (DemoGear.HasArt) is rolled again, from the same stream - so a replayed floor still drops the same piece.
            var slots = System.Array.FindAll(GearSlots.Selectable, s => DemoGear.TierMakes(s, tier));
            for (int attempt = 0; ; attempt++)
            {
                var rolled = RollGearIn(slots[Random.Range(0, slots.Length)], tier, floor);
                if (DemoGear.HasArt(rolled)) return rolled;
                Debug.LogWarning($"[Loot] {rolled.Slot} {rolled.Tier} ({rolled.Class}) has no picture - rolled again");
                if (attempt >= 8) slots = new[] { GearSlot.Torso };   // never loops: a Torso always has its tier's look
            }
        }

        MintedGearRecord RollGearIn(GearSlot slot, LootTier tier, int floor)
        {

            // From UnityEngine.Random, not Guid.NewGuid: an enemy's drop is rolled inside a seeded
            // scope (RunRolls), and a floor replayed after a resume must drop the very same piece -
            // its id included, or the roller's seed below would differ and so would the stats.
            var idBytes = new byte[16];
            for (int i = 0; i < idBytes.Length; i++) idBytes[i] = (byte)Random.Range(0, 256);
            string instanceId = $"LOOT-{slot}-{new System.Guid(idBytes):N}{DemoGear.LookGen2}";   // a new drop: every set's look (TierLookFor)

            // ANY CLASS, not the one being played (the user's call, 2026-10-09): the floor is open
            // to every build, so a sword run still finds discs, bows, and relics for them. Only
            // weapons and relics carry a class; everything else is worn by every class.
            var weaponClass = slot is GearSlot.Weapon or GearSlot.Relic
                ? WeaponClasses.RandomAny()
                : WeaponClass.Greatsword;

            // Tier comes from DEPTH and is handed to the roller, never redrawn by it. The roller's
            // seed is drawn from the same stream rather than hashed off the id - a string's hash is
            // not promised to be the same in the next session that replays this floor.
            int seed = Random.Range(int.MinValue, int.MaxValue);
            var (_, _, primary, subs, ability, finisher) =
                GearRoller.RollItem(slot, tier, seed, weaponClass);
            int stars = RollDropStars(slot, tier, floor);
            var grants = GearRoller.BuildGrants(slot, tier, primary, stars, subs);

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
                UpgradeLevel = stars,
                StatsVersion = GearRoller.TablesVersion,
            };
            // A relic wears a standard look, picked off the roll's own seed - no further draw, so the
            // floor's stream is where it was (DemoGear.StandardRelicFor).
            if (slot == GearSlot.Relic) record.WearStandardRelic(DemoGear.StandardRelicFor(seed));
            return record;
        }

        /// <summary>The first floor a tier drops on - where its band begins in TierFor. Keep the
        /// two in step.</summary>
        public static int TierStartFloor(LootTier tier) => tier switch
        {
            LootTier.Silver => 25,
            LootTier.Gold => 50,
            _ => 1,
        };

        /// <summary>
        /// The odds a gear drop of <paramref name="tier"/> on <paramref name="floor"/> arrives at
        /// each star level (one, two, three) - every level possible in every band, climbing with
        /// depth into the band. See Tuning.GearRoll.DropStarRampFloors.
        /// </summary>
        public static (float One, float Two, float Three) DropStarOdds(LootTier tier, int floor)
        {
            // By DEPTH (Core.RunFormat): the ramp is tuned in Classic floors.
            float t = Mathf.Clamp01((Core.RunFormat.Depth(floor) - TierStartFloor(tier)) / Tuning.GearRoll.DropStarRampFloors);
            return (Mathf.Lerp(Tuning.GearRoll.DropOneStarMin, Tuning.GearRoll.DropOneStarMax, t),
                    Mathf.Lerp(Tuning.GearRoll.DropTwoStarMin, Tuning.GearRoll.DropTwoStarMax, t),
                    Mathf.Lerp(Tuning.GearRoll.DropThreeStarMin, Tuning.GearRoll.DropThreeStarMax, t));
        }

        /// <summary>The star level a gear drop arrives at. A relic has no stats and never
        /// combines, so it is always base.</summary>
        static int RollDropStars(GearSlot slot, LootTier tier, int floor)
        {
            if (slot == GearSlot.Relic) return 0;
            var (one, two, three) = DropStarOdds(tier, floor);
            float r = Random.value;
            if (r < three) return 3;
            r -= three;
            if (r < two) return 2;
            r -= two;
            return r < one ? 1 : 0;
        }
    }
}
