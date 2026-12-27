using System.Collections.Generic;
using UnityEngine;

namespace Convergence.Core
{
    /// <summary>
    /// ALCHEMY IN A RUN (ALCHEMY.md, the tab1 picks 2026-12-17). Every run starts on a metal taken from the start
    /// offer (AskStartMetal, the user 2026-12-18); the run's metal Rifts (Rifts.MetalRift) offer two other metals, take one or neither. All seven metals are in the
    /// pool from the start (distilling unlocks nothing; it pays through its permanent bonuses), and nothing
    /// weights the draw but the WISH: a metal wished for in the hub is twice as likely at this run's Rifts,
    /// and the wish is used up by the run that starts with it.
    ///
    /// Seeded from the run (Rifts.RunRolls.Kind.MetalRift): which floors carry a tear and what each offers
    /// are the same on every attempt of a resumed floor. Answered floors are saved with the run
    /// (RunSnapshot.MetalRifts), so a tear is never offered twice.
    /// </summary>
    public partial class GameBootstrap
    {
        /// <summary>Floors whose metal Rift has been answered. Not readonly: a domain reload re-creates it.</summary>
        List<int> _metalRiftsUsed = new();
        /// <summary>The wish this run took from the profile at its start ("metal:Iron", "syn:...", or empty).</summary>
        string _runWish = "";
        Rifts.MetalRift _metalRift;

        /// <summary>The run begins: the wish is taken from the profile, the answered floors forgotten.</summary>
        void BeginRunAlchemy()
        {
            _metalRiftsUsed = new List<int>();
            _runWish = Tuning.Alchemy.On && _profile != null ? new Progression.AlchemyState(_profile).TakeWish() : "";
        }

        /// <summary>A resumed run puts back what it had.</summary>
        void RestoreRunAlchemy(Chain.RunSnapshot s)
        {
            _metalRiftsUsed = s.MetalRifts != null ? new List<int>(s.MetalRifts) : new List<int>();
            _runWish = s.Wish ?? "";
        }

        /// <summary>Whether the run planned a metal Rift on <paramref name="floor"/>: one in each equal window
        /// of the floors from <see cref="Tuning.Alchemy.RiftFirstFloor"/> to the last, never a boss floor.</summary>
        bool PlansMetalRift(int floor)
        {
            if (!Tuning.Alchemy.On || _planner == null) return false;
            int first = Tuning.Alchemy.RiftFirstFloor, end = RunFormat.EndFloor;
            if (floor < first || floor >= end || Rifts.FloorPlanner.IsBossFloor(floor)) return false;
            int n = RunFormat.Short ? Tuning.Alchemy.RiftsPerShortRun : Mathf.Max(1, (end - first) / 10);
            int span = Mathf.Max(1, (end - first) / n);
            for (int k = 0; k < n; k++)
            {
                int lo = first + k * span;
                int pick = lo + (int)((uint)Rifts.RunRolls.SeedFor(_planner.Seed, 0, Rifts.RunRolls.Kind.MetalRift, k) % (uint)span);
                while (Rifts.FloorPlanner.IsBossFloor(pick)) pick++;
                if (pick == floor) return true;
            }
            return false;
        }

        /// <summary>The two metals a floor's tear offers: any but the one carried, the wished-for one twice as likely.</summary>
        List<MetalKind> MetalOffer(int floor, MetalKind carried)
        {
            var rng = new System.Random(Rifts.RunRolls.SeedFor(_planner.Seed, floor, Rifts.RunRolls.Kind.MetalRift, 1));
            var pool = new List<MetalKind>();
            foreach (var m in Metals.All) if (m != carried) pool.Add(m);
            var offer = new List<MetalKind>();
            for (int i = 0; i < Tuning.Alchemy.RiftOffers && pool.Count > 0; i++)
            {
                float total = 0f;
                foreach (var m in pool) total += Weight(m);
                double roll = rng.NextDouble() * total;
                int pick = pool.Count - 1;
                for (int j = 0; j < pool.Count; j++) { roll -= Weight(pool[j]); if (roll <= 0) { pick = j; break; } }
                offer.Add(pool[pick]);
                pool.RemoveAt(pick);
            }
            return offer;

            float Weight(MetalKind m) => _runWish == "metal:" + m ? Tuning.Alchemy.WishWeight : 1f;
        }

        /// <summary>The floor cleared: its metal Rift stands, if it planned one and it hasn't been answered.</summary>
        void StandMetalRift()
        {
            if (_player == null || !PlansMetalRift(_floor) || _metalRiftsUsed.Contains(_floor)) return;
            if (_metalRift != null) Destroy(_metalRift.gameObject);
            Vector2 near = _activeDoor != null ? (Vector2)_activeDoor.transform.position + new Vector2(2.6f, -1.8f)
                                               : (Vector2)_player.transform.position + new Vector2(2f, 0f);
            int floor = _floor;
            _metalRift = Rifts.MetalRift.Stand(near, FloorRoot, _player.transform, () => OfferMetals(floor));
            _hud?.Flash("a metal Rift has opened");
        }

        /// <summary>
        /// SYNTHESES IN A RUN (ALCHEMY.md): a pale tear stands on boss floors and beside a metal Rift, offering two
        /// syntheses the carried metal can take (its rewrites in this element, and every Perfect, none already
        /// held). Only while the metal has a free slot - one per distillation, three at most. A wished-for synthesis
        /// is twice as likely. Answered tears are remembered by their floor (as negative numbers in MetalRifts).
        /// </summary>
        void StandSynthesisTear()
        {
            if (!Tuning.Alchemy.On || _player == null || _player.Resource == null) return;
            if (!(Rifts.FloorPlanner.IsBossFloor(_floor) || PlansMetalRift(_floor)) || _metalRiftsUsed.Contains(-_floor)) return;
            if (_player.Resource.Arsenal.FreeSynthesisSlots <= 0 || SynthesisOffer(_floor).Count == 0) return;
            if (_synthesisTear != null) Destroy(_synthesisTear.gameObject);
            Vector2 near = _activeDoor != null ? (Vector2)_activeDoor.transform.position + new Vector2(-2.6f, -1.8f)
                                               : (Vector2)_player.transform.position + new Vector2(-2f, 0f);
            int floor = _floor;
            _synthesisTear = Rifts.MetalRift.Stand(near, FloorRoot, _player.transform, () => OfferSyntheses(floor),
                                                   "SYNTHESIS", new Color(0.78f, 0.7f, 1f));
        }

        Rifts.MetalRift _synthesisTear;

        List<AlchemyCatalog.Synthesis> SynthesisOffer(int floor)
        {
            var arsenal = _player.Resource.Arsenal;
            var pool = new List<AlchemyCatalog.Synthesis>();
            foreach (var s in AlchemyCatalog.OfferableFor(arsenal.Spell, _player.Resource.Element))
                if (!arsenal.HoldsSynthesis(s.Key)) pool.Add(s);
            var rng = new System.Random(Rifts.RunRolls.SeedFor(_planner.Seed, floor, Rifts.RunRolls.Kind.Synthesis, (int)arsenal.Spell));
            var offer = new List<AlchemyCatalog.Synthesis>();
            for (int i = 0; i < 2 && pool.Count > 0; i++)
            {
                float total = 0f;
                foreach (var s in pool) total += Weight(s);
                double roll = rng.NextDouble() * total;
                int pick = pool.Count - 1;
                for (int j = 0; j < pool.Count; j++) { roll -= Weight(pool[j]); if (roll <= 0) { pick = j; break; } }
                offer.Add(pool[pick]);
                pool.RemoveAt(pick);
            }
            return offer;

            float Weight(AlchemyCatalog.Synthesis s) => _runWish == "syn:" + s.Key ? Tuning.Alchemy.WishWeight : 1f;
        }

        void OfferSyntheses(int floor)
        {
            if (_player == null || _player.Resource == null || UI.ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen) return;
            var arsenal = _player.Resource.Arsenal;
            var offer = SynthesisOffer(floor);
            var answers = new List<(string Label, string Detail)>();
            foreach (var s in offer)
                answers.Add(($"{s.Name.ToUpperInvariant()}   ({(s.IsPerfect ? "a Perfect" : "a rewrite of " + Metals.Name(s.Metal, s.Element))})", s.Text));
            string body = $"A synthesis for the {Metals.Spell(arsenal.Spell)}: {arsenal.FreeSynthesisSlots} slot(s) free. "
                          + "It lasts this run; swap the metal away and it waits for it.";
            Choices.Show(_canvas.transform, "A SYNTHESIS", body, answers, pick =>
            {
                if (pick >= 0 && pick < offer.Count)
                {
                    arsenal.TakeSynthesis(offer[pick].Key);
                    new Progression.AlchemyState(_profile).MarkFound(offer[pick].Key);
                    _hud?.Flash($"synthesis: {offer[pick].Name}");
                }
                CloseSynthesisTear(floor);
            }, "NEITHER", () => CloseSynthesisTear(floor));
        }

        void CloseSynthesisTear(int floor)
        {
            if (!_metalRiftsUsed.Contains(-floor)) _metalRiftsUsed.Add(-floor);
            if (_synthesisTear != null) { _synthesisTear.Close(); _synthesisTear = null; }
        }

        void OfferMetals(int floor)
        {
            if (_player == null || _player.Resource == null || UI.ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen) return;
            var arsenal = _player.Resource.Arsenal;
            var e = _player.Resource.Element;
            var carried = arsenal.Spell;
            var offer = MetalOffer(floor, carried);
            var al = new Progression.AlchemyState(_profile);
            var answers = new List<(string Label, string Detail)>();
            foreach (var m in offer)
                answers.Add(($"{Metals.Spell(m).ToUpperInvariant()}  -  {Metals.Name(m, e)}   (distilled {al.Level(m)} of {Tuning.Alchemy.MaxLevel})",
                             $"{Metals.Text(m, e)}  Burden while carried: {Player.ReleaseArsenal.BurdenText(m)}."));
            string named = Metals.Name(carried, e) == Metals.Spell(carried) ? "" : $" ({Metals.Name(carried, e)})";
            string body = $"You carry the {Metals.Spell(carried)}{named}. Burden: {Player.ReleaseArsenal.BurdenText(carried)}.\n"
                          + "Take a metal in its place, or keep yours. The Rift closes either way.";
            Choices.Show(_canvas.transform, "A METAL RIFT", body, answers, pick =>
            {
                if (pick >= 0 && pick < offer.Count) SwapSpell(offer[pick]);
                CloseMetalRift(floor);
            }, "KEEP MINE", () => CloseMetalRift(floor));
        }

        void CloseMetalRift(int floor)
        {
            if (!_metalRiftsUsed.Contains(floor)) _metalRiftsUsed.Add(floor);
            if (_metalRift != null) { _metalRift.Close(); _metalRift = null; }
        }

        /// <summary>The metal taken from the start offer, for BuildPlayer; null until one is taken.</summary>
        MetalKind? _startMetal;

        /// <summary>
        /// THE START OFFER (the user, 2026-12-18): before a run, two metals - one must be taken. Shown by MetalChoiceScreen
        /// (the orrery and the banners, mock https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C); ESC goes back to the hub
        /// with the offer kept. The roll is the character's (AlchemyState.StartOffer), saved as soon as it is made, and
        /// only a death, an escape or the tower cleared rolls a new one (EndRun). <paramref name="spin"/> false skips the
        /// orrery's spin - coming back from the stake.
        /// </summary>
        void AskStartMetal(ElementType element, bool spin, System.Action then)
        {
            if (_profile == null || UI.MetalChoiceScreen.IsOpen || MetalChoice == null) return;
            var al = new Progression.AlchemyState(_profile);
            bool rolled = _profile.Alchemy == null || _profile.Alchemy.StartOffer == null || _profile.Alchemy.StartOffer.Count == 0;
            var offer = al.StartOffer();
            if (rolled) SaveAlchemy();
            var levels = new List<int>();
            foreach (var m in offer) levels.Add(al.Level(m));
            MetalChoice.Open(_canvas.transform, offer, levels, element, kept: !rolled, spin: spin,
                onTake: m => { _startMetal = m; then(); },
                onCancel: () => { _startMetal = null; });
        }

        /// <summary>The run's spell changes: the old one lets go, and the stats that read the burden are applied again.</summary>
        void SwapSpell(MetalKind m)
        {
            if (_player == null || _player.Resource == null) return;
            _player.Resource.Arsenal.SetSpell(m);
            ApplyLedgerToPlayer();   // max health reads the Aura's burden
            _hud?.Flash($"you carry the {Metals.Spell(m)}: {Metals.Name(m, _player.Resource.Element)}");
            Debug.Log($"[Alchemy] floor {_floor}: took the {m}");
        }
    }
}
