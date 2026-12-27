using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Convergence.Rifts;
using DK = Convergence.Exchange.DealKind;
using T = Convergence.Core.Tuning.Doors;

namespace Convergence.Core
{
    /// <summary>
    /// TWO DOORS (EXCHANGE-DEPTH.md 7-12), behind <see cref="Tuning.Doors.On"/>, on the greatsword with Combat Depth on.
    /// A clear: what the floor's door promised drops (RewardDrop); USE opens it; once answered, two shut doors stand in the
    /// north wall with the next floor's reward carved on each; USE opens one, and the other goes dark. Floor 1 always drops
    /// four reshapes, two light and two heavy. A Rift is the one reward that is a room (RiftKind.Still, or a fight with a
    /// Blue Rift after it). Stands in for OfferDeal and the reward rings; a boss still pays its brand deal.
    ///
    /// Resuming: the state is in the snapshot (DoorState, the two reshapes), every roll is the run's. PendingScreens 2 is
    /// "the reward still lies there"; 0 is "only the doors".
    ///
    /// Refine raises the reshape held to one of its three steps (OfferRefine; Core/Tuning.Refine.cs, PlayerController.Refine).
    ///
    /// A reshaped attack's door gives effects on it (ExchangeCatalog.Reshaped, PlayerController.ReshapeFx).
    ///
    /// Not built: phial infusions, the harder door, discs and bows.
    /// </summary>
    public partial class GameBootstrap
    {
        DoorState _doors = new();
        RewardDrop _rewardDrop;
        FloorDoor _otherDoor, _doorLeft;
        /// <summary>The floor is cleared and its doors are still to come: nothing else may move the floor on.</summary>
        bool _doorsDue;

        bool DoorsOn => T.On && _player != null && _player.DepthActive && _player.Weapon == Art.Gear.WeaponClass.Greatsword;

        /// <summary>A new run: nothing held with the doors on; what the Editor menu picked without them.</summary>
        void BeginRunDoors()
        {
            _doors = new DoorState();
            _doorsDue = false;
            Tuning.Reshape.Light = T.On ? LightReshape.None : Tuning.Reshape.DevLight;
            Tuning.Reshape.Heavy = T.On ? HeavyReshape.None : Tuning.Reshape.DevHeavy;
            Tuning.Reshape.LightStep = T.On ? ReshapeStep.None : Reshapes.StepAt(Reshapes.Steps(Tuning.Reshape.Light), Tuning.Reshape.DevLightStep);
            Tuning.Reshape.HeavyStep = T.On ? ReshapeStep.None : Reshapes.StepAt(Reshapes.Steps(Tuning.Reshape.Heavy), Tuning.Reshape.DevHeavyStep);
        }

        void CaptureRunDoors(Chain.RunSnapshot s)
        {
            s.DoorNext = (_doors ??= new()).Next;
            s.DoorSinceRift = _doors.SinceRift;
            s.LightReshape = Tuning.Reshape.Light;
            s.HeavyReshape = Tuning.Reshape.Heavy;
            s.LightStep = Tuning.Reshape.LightStep;
            s.HeavyStep = Tuning.Reshape.HeavyStep;
            s.DoorRefinedAt = _doors.RefinedAt;
        }

        void RestoreRunDoors(Chain.RunSnapshot s)
        {
            _doors = new DoorState { Next = s.DoorNext, SinceRift = s.DoorSinceRift, RefinedAt = s.DoorRefinedAt };
            _doorsDue = false;
            Tuning.Reshape.Light = s.LightReshape;
            Tuning.Reshape.Heavy = s.HeavyReshape;
            Tuning.Reshape.LightStep = s.LightStep;
            Tuning.Reshape.HeavyStep = s.HeavyStep;
        }

        /// <summary>The floor's plan with the door it was entered by laid over it.</summary>
        FloorPlan DoorPlan(FloorPlan plan)
        {
            if (_doorLeft != null) { Destroy(_doorLeft.gameObject); _doorLeft = null; }
            if (_otherDoor != null) { Destroy(_otherDoor.gameObject); _otherDoor = null; }   // a floor left another way
            if (_rewardDrop != null) { Destroy(_rewardDrop.gameObject); _rewardDrop = null; }
            return DoorsOn ? DoorPlanner.Room(_planner.Seed, plan, _doors.Next) : plan;
        }

        // ------------------------------------------------------------------ the reward

        /// <summary>The floor is cleared: its reward drops, or the doors stand at once when it has none.</summary>
        void DropReward()
        {
            _doorsDue = true;
            var r = _floor == 1 ? DoorReward.Light : IsBossFloor(_floor) ? DoorReward.Boss : _doors.Next;
            if (r == DoorReward.None || r == DoorReward.Rift) { RewardAnswered(); return; }   // the Rift itself is the reward
            var at = Arena.NorthDoorPoint + Vector2.down * T.DropBelow;
            _rewardDrop = RewardDrop.Stand(at, FloorRoot, _player.transform, r, _floor == 1 ? DoorReward.Heavy : DoorReward.None, () => OpenReward(r));
            if (_floor <= 2) _hud?.Flash("the floor's reward  -  stand by it and use it");
        }

        void OpenReward(DoorReward r)
        {
            if (_rewardDrop == null || UI.ChoiceList.IsOpen || UI.ReshapeScreen.IsOpen || ExchangeScreen.IsOpen || FloorRewardScreen.IsOpen || TransmuteScreen.IsOpen || ConfirmDialog.IsOpen) return;
            int token = _runToken;
            void Done() { if (token == _runToken && _state == State.Playing) RewardAnswered(); }
            if (_floor == 1) { OfferReshapes(2, 2, Done); return; }
            switch (r)
            {
                case DoorReward.Light when Tuning.Reshape.Light == LightReshape.None: OfferReshapes(T.OfDoor, 0, Done, OffDoor()); return;
                case DoorReward.Light: DoorDeal(new[] { DK.LightEffect, DK.Chain }, Done); return;
                case DoorReward.Heavy when Tuning.Reshape.Heavy != HeavyReshape.None: DoorDeal(new[] { DK.HeavyEffect }, Done); return;
                case DoorReward.Heavy: OfferReshapes(0, T.OfDoor, Done, OffDoor()); return;
                case DoorReward.Art when NewArts: OfferArts(Done); return;
                case DoorReward.Art: DoorDeal(new[] { DK.ArtRole, DK.ArtCraft }, Done); return;
                case DoorReward.Guard: DoorDeal(new[] { DK.Guard, DK.Concord }, Done); return;
                case DoorReward.Alchemy when SynthesisReady: OfferDoorSynthesis(Done); return;
                case DoorReward.Alchemy: DoorDeal(new[] { DK.Release }, Done); return;
                case DoorReward.Phial:
                    if (_player.Phial != null && _player.Phial.AddCharge()) _hud?.Flash("a charge back in the phial");
                    Done();
                    return;
                case DoorReward.Circle:
                {
                    var held = Modifiers.Nigredos();
                    if (held.Count == 0) { Done(); return; }
                    // Backing out leaves it standing: it is the player's to use or walk away from by taking a door - so it is asked again.
                    TransmuteScreen.Show(_canvas.transform, held, Modifiers, cost => { Transmute(cost ?? held[0]); Done(); }, cancelled: () => { });
                    return;
                }
                case DoorReward.Boss: BrandDeal(Done); return;
                case DoorReward.RefineLight: OfferRefine(true, Done); return;
                case DoorReward.RefineHeavy: OfferRefine(false, Done); return;
                default: Done(); return;
            }
        }

        /// <summary>Answered: the floor's experience is paid, the room is written down as finished, and the doors stand.</summary>
        void RewardAnswered()
        {
            if (_rewardDrop != null) { _rewardDrop.Close(); _rewardDrop = null; }
            // A room that was only a Rift was not fought: it pays nothing more.
            if (_plan.Rift != RiftKind.Still) PayFloorMastery(out _);
            SaveRun(Chain.RunStage.Cleared, pending: 0);
            SaveAccount();
            StandDoors();
        }

        // ------------------------------------------------------------------ what each holds

        bool NewArts
        {
            get { using (RunRolls.Seeded(_planner.Seed, _floor, RunRolls.Kind.Doors, 2)) return UnityEngine.Random.value < T.NewArtShare; }
        }

        /// <summary>THE THIRD CHOICE where a door's own two are free: a stat, a humour or a fortune, free as well (the user, 2026-12-24:
        /// nobody is held to what the door said). Null when none is left.</summary>
        Exchange.ExchangeEntry OffDoor()
            => Exchange.ExchangeOffers.OffDoor(Modifiers, _floor, new System.Random(_planner.DealSeed(_floor)));

        static string OffKind(Exchange.ExchangeEntry e) => e.Deal == DK.Vessel ? "STAT" : Exchange.DealKinds.Label(e.Deal);

        static (string, string) OffAnswer(Exchange.ExchangeEntry e) => ($"{OffKind(e)}  ·  {OffName(e)}", Glossary.Plain(e.Effect));

        // ---- the same on the reshape screen (UI/ReshapeScreen): stone for a reshape, a note for a step, slate for the rest

        static UI.ReshapeScreen.Card OffCard(Exchange.ExchangeEntry e) => new()
        {
            Of = UI.ReshapeScreen.Matter.Slate, Tag = OffKind(e), Name = OffName(e), Does = Glossary.Plain(e.Effect), Icon = UI.ExchangeScale.IconTexture(e),
        };

        static UI.ReshapeScreen.Card Stone(LightReshape l, string tag = "LIGHT") => new()
        {
            Of = UI.ReshapeScreen.Matter.Stone, Tag = tag, Name = Reshapes.Name(l), Does = Reshapes.Does(l), Gives = Reshapes.Gives(l),
            Figure = l.ToString(), Mark = DoorMarks.Get(DoorReward.Light),
        };

        static UI.ReshapeScreen.Card Stone(HeavyReshape h, string tag = "HEAVY") => new()
        {
            Of = UI.ReshapeScreen.Matter.Stone, Tag = tag, Name = Reshapes.Name(h), Does = Reshapes.Does(h), Gives = Reshapes.Gives(h),
            Figure = h.ToString(), Mark = DoorMarks.Get(DoorReward.Heavy),
        };

        UI.ReshapeScreen ReshapeChoice
        {
            get
            {
                if (_reshapeChoice == null) _reshapeChoice = GetComponent<UI.ReshapeScreen>();
                if (_reshapeChoice == null) _reshapeChoice = gameObject.AddComponent<UI.ReshapeScreen>();
                return _reshapeChoice;
            }
        }
        UI.ReshapeScreen _reshapeChoice;

        /// <summary>Its name, and which stack it would be when one is held already.</summary>
        static string OffName(Exchange.ExchangeEntry e)
        {
            int held = Exchange.RunModifiers.Live?.StacksOf(e) ?? 0;
            return held > 0 ? $"{e.Name} {Exchange.ExchangeEntry.Roman(held + 1)}" : e.Name;
        }

        void TakeOff(Exchange.ExchangeEntry e, System.Action done)
        {
            var pair = new Exchange.ExchangePair { Boon = e };
            var offer = new Exchange.ExchangeOffer();
            offer.Pairs.Add(pair);
            _hud?.Flash(e.Name);
            TakeDeal(offer, pair, done);
        }

        /// <summary>So many light and heavy reshapes, never one already held, and the third choice when there is one.</summary>
        void OfferReshapes(int lights, int heavies, System.Action done, Exchange.ExchangeEntry off = null)
        {
            var l = System.Enum.GetValues(typeof(LightReshape)).Cast<LightReshape>().Where(x => x != LightReshape.None && x != Tuning.Reshape.Light && Reshapes.ClassOf(x) == _player.Weapon).ToList();
            var h = System.Enum.GetValues(typeof(HeavyReshape)).Cast<HeavyReshape>().Where(x => x != HeavyReshape.None && x != Tuning.Reshape.Heavy && Reshapes.ClassOf(x) == _player.Weapon).ToList();
            using (RunRolls.Seeded(_planner.Seed, _floor, RunRolls.Kind.Doors, 3))
            {
                Trim(l, lights);
                Trim(h, heavies);
            }
            var cards = l.Select(x => Stone(x)).Concat(h.Select(x => Stone(x))).ToList();
            if (off != null) cards.Add(OffCard(off));
            ReshapeChoice.Show(_canvas.transform, lights > 0 && heavies > 0 ? "RESHAPE AN ATTACK" : lights > 0 ? "RESHAPE YOUR LIGHTS" : "RESHAPE YOUR HEAVIES",
                "One light and one heavy can be reshaped at a time.", null, cards, i =>
            {
                if (off != null && i == cards.Count - 1) { TakeOff(off, done); return; }
                // A new reshape begins unrefined.
                if (i < l.Count) { Tuning.Reshape.Light = l[i]; Tuning.Reshape.LightStep = ReshapeStep.None; }
                else { Tuning.Reshape.Heavy = h[i - l.Count]; Tuning.Reshape.HeavyStep = ReshapeStep.None; }
                string name = i < l.Count ? Reshapes.Name(l[i]) : Reshapes.Name(h[i - l.Count]);
                _hud?.Flash($"{(i < l.Count ? "lights" : "heavies")}  »  {name}");
                Debug.Log($"[Doors] reshape {name} on floor {_floor}");
                done();
            }, done);

            static void Trim<X>(List<X> list, int keep)
            {
                while (list.Count > keep) list.RemoveAt(UnityEngine.Random.Range(0, list.Count));
            }
        }

        /// <summary>REFINE: two of the held reshape's three steps, and the third choice. A step taken shuts the others for the run.</summary>
        void OfferRefine(bool light, System.Action done)
        {
            var steps = (light ? Reshapes.Steps(Tuning.Reshape.Light) : Reshapes.Steps(Tuning.Reshape.Heavy)).ToList();
            if (steps.Count == 0) { done(); return; }
            using (RunRolls.Seeded(_planner.Seed, _floor, RunRolls.Kind.Doors, 5))
                while (steps.Count > T.RefineShown) steps.RemoveAt(UnityEngine.Random.Range(0, steps.Count));
            string held = light ? Reshapes.Name(Tuning.Reshape.Light) : Reshapes.Name(Tuning.Reshape.Heavy);
            var cards = steps.Select(s => new UI.ReshapeScreen.Card
            {
                Of = UI.ReshapeScreen.Matter.Note, Tag = $"NOTE ON {held.ToUpperInvariant()}", Name = Reshapes.Name(s), Does = Reshapes.Text(s),
                Figure = light ? Tuning.Reshape.Light.ToString() : Tuning.Reshape.Heavy.ToString(), Step = s.ToString(),
            }).ToList();
            var off = OffDoor();
            if (off != null) cards.Add(OffCard(off));
            var stone = light ? Stone(Tuning.Reshape.Light, "YOU HOLD") : Stone(Tuning.Reshape.Heavy, "YOU HOLD");
            ReshapeChoice.Show(_canvas.transform, $"REFINE {held.ToUpperInvariant()}", "A step taken shuts the others for this run.", stone, cards, i =>
            {
                if (i >= steps.Count) { TakeOff(off, done); return; }
                if (light) Tuning.Reshape.LightStep = steps[i]; else Tuning.Reshape.HeavyStep = steps[i];
                _hud?.Flash($"{held}  »  {Reshapes.Name(steps[i])}");
                Debug.Log($"[Doors] refine {held}: {steps[i]} on floor {_floor}");
                done();
            }, done);
        }

        /// <summary>A Refine may be offered: something held and not yet raised, late enough, and not soon after the last.</summary>
        bool RefineLive(bool light)
            => _floor >= T.RefineFrom && (_doors.RefinedAt == 0 || _floor - _doors.RefinedAt >= T.RefineApart)
               && (light ? Tuning.Reshape.Light != LightReshape.None && Tuning.Reshape.LightStep == ReshapeStep.None
                         : Tuning.Reshape.Heavy != HeavyReshape.None && Tuning.Reshape.HeavyStep == ReshapeStep.None);

        /// <summary>Two slates of the door's own kinds and one of a kind no door has, each with its burden.</summary>
        void DoorDeal(DK[] kinds, System.Action done)
        {
            var offer = Exchange.ExchangeOffers.Build(Modifiers, _floor, new System.Random(_planner.DealSeed(_floor)), kinds, Exchange.DealKinds.NoDoor);
            ShowDoorDeal(offer, done);
        }

        void BrandDeal(System.Action done)
        {
            if (Modifiers.Evolvable().Count > 0) { OfferEvolution(Brand); return; }
            Brand();
            void Brand() => ShowDoorDeal(Exchange.ExchangeOffers.BuildBrand(Modifiers, new System.Random(_planner.DealSeed(_floor))), done);
        }

        void ShowDoorDeal(Exchange.ExchangeOffer offer, System.Action done)
        {
            if (offer.Pairs.Count == 0)
            {
                // Nothing left to give of that kind: the floor's experience card instead.
                int xp = XpCardAmount(1f);
                _cardMastery += xp;
                _hud?.Flash($"nothing new to offer  -  +{xp} mastery XP");
                done();
                return;
            }
            ExchangeScreen.Show(_canvas.transform, offer, Modifiers, _floor, null, pair => TakeDeal(offer, pair, done), null, null);
        }

        /// <summary>Two new arts on the reward screen's rings, for a socket each, and the third choice.</summary>
        void OfferArts(System.Action done)
        {
            List<Combat.Moveset> arts;
            using (RunRolls.Seeded(_planner.Seed, _floor, RunRolls.Kind.Doors, 4))
                arts = Combat.MovesetLibrary.RandomOffers(_player.Slots, _player.SlotLocked, _player.Weapon, T.OfDoor);
            if (arts.Count == 0) { DoorDeal(new[] { DK.ArtRole, DK.ArtCraft }, done); return; }
            var element = _player.Resource ? _player.Resource.Element : ElementType.Fire;
            var rings = new List<UI.FloorRewardScreen.Option>();
            foreach (var art in arts) rings.Add(RingOption(UI.FloorReward.Moveset, art, null, 0, 0, element));
            var off = OffDoor();
            if (off != null)
                rings.Add(new UI.FloorRewardScreen.Option
                {
                    Kind = UI.FloorReward.Deal, Entry = off, Enabled = true, Value = OffName(off), Blurb = Glossary.Plain(off.Effect),
                });
            FloorRewardScreen.Show(_canvas.transform, _floor, rings, _player.Slots, _player.SlotLocked, _player.RotationIndex, element,
                                   null, 0, (outcome, slot, art) =>
                                   {
                                       if (outcome == UI.FloorOutcome.Deal) { TakeOff(off, done); return; }
                                       SettleReward(outcome, slot, art, 0f, 0);
                                       done();
                                   },
                                   resume => CharacterScreen.OpenReorder(_canvas.transform, ScreenElement(), resume));
        }

        bool SynthesisReady => Tuning.Alchemy.On && _player.Resource != null && _player.Resource.Arsenal.FreeSynthesisSlots > 0 && SynthesisOffer(_floor).Count > 0;

        void OfferDoorSynthesis(System.Action done)
        {
            var arsenal = _player.Resource.Arsenal;
            var offer = SynthesisOffer(_floor);
            var answers = offer.Select(s => (s.Name.ToUpperInvariant(), s.Text)).ToList();
            var off = OffDoor();
            if (off != null) answers.Add(OffAnswer(off));
            Choices.Show(_canvas.transform, "A SYNTHESIS", "", answers, i =>
            {
                if (i >= offer.Count) { TakeOff(off, done); return; }
                arsenal.TakeSynthesis(offer[i].Key);
                new Progression.AlchemyState(_profile).MarkFound(offer[i].Key);
                _hud?.Flash($"synthesis: {offer[i].Name}");
                done();
            }, "NEITHER", done);
        }

        // ------------------------------------------------------------------ the doors

        /// <summary>Whether a door's kind has anything to give this player now.</summary>
        bool DoorLive(DoorReward r)
        {
            bool Kind(DK k) => Modifiers.KindLive(k, Exchange.ExchangeKind.Boon, Exchange.FormSlot.None);
            return r switch
            {
                DoorReward.Light => Tuning.Reshape.Light == LightReshape.None || Kind(DK.LightEffect) || Kind(DK.PairEffect) || Kind(DK.Chain),
                DoorReward.Heavy => Tuning.Reshape.Heavy == HeavyReshape.None || Kind(DK.HeavyEffect) || Kind(DK.PairEffect),
                DoorReward.Art => true,
                DoorReward.Guard => Kind(DK.Guard) || Kind(DK.Concord),
                DoorReward.Alchemy => SynthesisReady || Kind(DK.Release),
                DoorReward.Phial => _player.Phial != null && _player.Phial.Charges < _player.Phial.MaxCharges,
                DoorReward.Circle => Modifiers.HoldsNigredo && Modifiers.CanTransmute,
                DoorReward.Rift => _floor + 1 >= Tuning.Floors.RiftMinFloor,
                DoorReward.RefineLight => RefineLive(true),
                DoorReward.RefineHeavy => RefineLive(false),
                _ => false,
            };
        }

        void StandDoors()
        {
            _doorsDue = false;
            if (_activeDoor != null) return;
            var (left, right) = DoorPlanner.Pair(_planner.Seed, _floor, _doors, DoorLive);
            Debug.Log($"[Doors] floor {_floor}: {left} / {right}");
            bool pair = right != DoorReward.None;
            _activeDoor = StandDoor(left, pair ? -T.Apart : 0f, left, right);
            _otherDoor = pair ? StandDoor(right, T.Apart, left, right) : null;
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Rubble, _activeDoor.transform.position, 0.6f);
            if (_floor <= 2) _hud?.Flash("each door shows the next floor's reward  -  use one to open it");
        }

        /// <summary>Where along the wall a door may stand: the usual place, or a step aside when a pit, a wall or a pillar
        /// is in front of it.</summary>
        static float SideFor(float side)
        {
            if (side == 0f) return 0f;
            foreach (float step in new[] { 0f, 0.4f, -0.4f, 0.8f, 1.2f })
            {
                float x = side + Mathf.Sign(side) * step;
                bool open = true;
                foreach (float down in new[] { 0.5f, 1.1f })
                {
                    var p = new Vector2(Arena.NorthDoorPoint.x + x, Arena.NorthWallFoot - down);
                    open &= Arena.OnFloor(p, 0.25f) && Hazards.FloorPits.At(p) == null;
                    foreach (var c in Physics2D.OverlapCircleAll(p, 0.25f))
                        if (!c.isTrigger && c.GetComponentInParent<Player.PlayerController>() == null) open = false;
                }
                if (open) return x;
            }
            return side;
        }

        FloorDoor StandDoor(DoorReward r, float side, DoorReward left, DoorReward right)
        {
            int token = _runToken;
            FloorDoor door = null;
            door = FloorDoor.Spawn(Arena.NorthDoorPoint + Vector2.right * SideFor(side), _player.transform, _enemyRoot, ScreenElement(), () =>
            {
                _doorLeft = door == _activeDoor ? _otherDoor : _activeDoor;   // goes once the screen is black
                _activeDoor = _otherDoor = null;
                if (token != _runToken) { Destroy(door.gameObject); return; }
                _doors.Next = r;
                _doors.SinceRift = left == DoorReward.Rift || right == DoorReward.Rift ? 0 : _doors.SinceRift + 1;
                if (left is DoorReward.RefineLight or DoorReward.RefineHeavy || right is DoorReward.RefineLight or DoorReward.RefineHeavy) _doors.RefinedAt = _floor;
                StartCoroutine(FloorTransition(door));
            }, shut: true, inWall: true, mark: r);
            door.Used = () =>
            {
                // One is chosen: the other goes dark and stays shut.
                var other = door == _activeDoor ? _otherDoor : _activeDoor;
                if (other != null) other.Seal();
            };
            return door;
        }
    }
}
