using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using Convergence.Core;
using Convergence.Exchange;
using Convergence.Rifts;
using DK = Convergence.Exchange.DealKind;
using R = Convergence.Core.Tuning.Reshape;
using T = Convergence.Core.Tuning.Doors;

namespace Convergence.EditorTools
{
    /// <summary>
    /// THE DOORS' PAPER RUNS: floors 1 to N rolled through the game's own planner, door pair and deals, with a stand-in
    /// for the player's choices and nothing fought. Play mode, in a greatsword run with Combat Depth and Doors on; back
    /// the saves up first (nothing here writes one, but the run does). The live run is spoiled: stop Play after.
    /// The reshape, Refine and art rolls repeat GameBootstrap.Doors' (their screens take the roll and show it in one go).
    /// <c>DoorRuns.Json(firstSeed, runs, "attack" | "careful" | "coin", floors)</c>
    /// </summary>
    public static class DoorRuns
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        /// <summary>How often a fought floor costs a drink of the phial. A guess, not a measurement.</summary>
        public static float DrinkShare = 0.35f;

        static GameBootstrap _g;
        static object Get(string f) => typeof(GameBootstrap).GetField(f, F).GetValue(_g);
        static void Set(string f, object v) => typeof(GameBootstrap).GetField(f, F).SetValue(_g, v);
        static object Call(string m, params object[] a) => typeof(GameBootstrap).GetMethod(m, F).Invoke(_g, a);
        static object Prop(string p) => typeof(GameBootstrap).GetProperty(p, F).GetValue(_g);

        public static string Json(int firstSeed, int runs, string player, int floors = 9)
        {
            _g = UnityEngine.Object.FindAnyObjectByType<GameBootstrap>();
            var pc = (Player.PlayerController)Get("_player");
            if (pc == null || !(bool)Prop("DoorsOn")) return "\"needs a greatsword run with Combat Depth and Doors on\"";
            var arts = pc.Slots.ToList();
            var held = pc.Resource.Arsenal.Syntheses.ToList();
            var outRuns = new List<string>();
            // As the run began, before each roll and after the last: a second call must start from the same arts.
            void Fresh()
            {
                _g.Modifiers.Clear();
                Call("ApplyLedgerToPlayer");
                while (pc.Slots.Count > arts.Count) pc.Slots.RemoveAt(pc.Slots.Count - 1);
                for (int k = 0; k < arts.Count; k++) pc.Slots[k] = arts[k];
                pc.Resource.Arsenal.Syntheses = held.ToList();
                pc.Phial.SetCharges(-1);
            }
            for (int i = 0; i < runs; i++)
            {
                Fresh();
                outRuns.Add(One(pc, firstSeed + i * 7919, player, floors));
            }
            Fresh();
            return "[" + string.Join(",\n", outRuns) + "]";
        }

        static string One(Player.PlayerController pc, int seed, string player, int floors)
        {
            var rng = new System.Random(seed ^ 0x5bd1e995);   // the player's choices, apart from the run's rolls
            var planner = new FloorPlanner(seed);
            Set("_planner", planner);
            _g.Modifiers.Clear();
            Call("BeginRunDoors");
            var doors = (DoorState)Get("_doors");
            var rows = new List<string>();
            for (int floor = 1; floor <= floors; floor++)
            {
                Set("_floor", floor);
                var plan = planner.Plan(floor);
                plan = DoorPlanner.Room(seed, plan, doors.Next);
                if (plan.Rift != RiftKind.None) planner.MarkRiftReached();
                bool fought = plan.Rift != RiftKind.Still && plan.Category != FloorCategory.Puzzle;
                bool drank = fought && pc.Phial.Charges > 0 && rng.NextDouble() < DrinkShare;
                if (drank) pc.Phial.SetCharges(pc.Phial.Charges - 1);
                _g.Modifiers.FloorCleared();

                string kind = floor == 1 ? "Drop" : doors.Next.ToString();
                var (screen, offered, taken) = Reward(pc, seed, floor, floor == 1 ? DoorReward.Light : doors.Next, rng, player);

                Func<DoorReward, bool> live = r => (bool)Call("DoorLive", r);
                var dead = Enum.GetValues(typeof(DoorReward)).Cast<DoorReward>()
                    .Where(r => r != DoorReward.None && r != DoorReward.Boss && !live(r)).Select(r => r.ToString());
                string deadList = string.Join(" ", dead);
                var (left, right) = DoorPlanner.Pair(seed, floor, doors, live);
                var pick = right == DoorReward.None ? left : Choose(left, right, player, pc, rng);
                rows.Add($"{{\"floor\":{floor},\"room\":{Q(plan.Category.ToString())},\"rift\":{Q(plan.Rift.ToString())},\"metal\":{((bool)Call("PlansMetalRift", floor) ? "true" : "false")}," +
                         $"\"paid\":{Q(kind)},\"screen\":{Q(screen)},\"offer\":[{string.Join(",", offered)}],\"taken\":{taken},\"phial\":{pc.Phial.Charges},\"drank\":{(drank ? "true" : "false")}," +
                         $"\"left\":{Q(left.ToString())},\"right\":{Q(right.ToString())},\"pick\":{Q(pick.ToString())},\"dead\":{Q(deadList)}}}");
                // As StandDoor's opening does it.
                doors.Next = pick;
                doors.SinceRift = left == DoorReward.Rift || right == DoorReward.Rift ? 0 : doors.SinceRift + 1;
                if (IsRefine(left) || IsRefine(right)) doors.RefinedAt = floor;
            }
            return $"{{\"seed\":{seed},\"player\":{Q(player)},\"arts\":[{string.Join(",", pc.Slots.Select(a => Q(a?.DisplayName ?? "")))}]," +
                   $"\"light\":{Q(Reshapes.Name(R.Light))},\"lightStep\":{Q(Reshapes.Name(R.LightStep))},\"heavy\":{Q(Reshapes.Name(R.Heavy))},\"heavyStep\":{Q(Reshapes.Name(R.HeavyStep))},\"floors\":[\n{string.Join(",\n", rows)}]}}";
        }

        static bool IsRefine(DoorReward r) => r is DoorReward.RefineLight or DoorReward.RefineHeavy;

        // ------------------------------------------------------------------ the stand-in player

        static DoorReward Choose(DoorReward a, DoorReward b, string player, Player.PlayerController pc, System.Random rng)
        {
            if (player == "coin") return rng.NextDouble() < 0.5 ? a : b;
            float A = Want(a, player, pc) + (float)rng.NextDouble() * 1.5f, B = Want(b, player, pc) + (float)rng.NextDouble() * 1.5f;
            return A >= B ? a : b;
        }

        static float Want(DoorReward r, string player, Player.PlayerController pc)
        {
            bool newLight = r == DoorReward.Light && R.Light == LightReshape.None, newHeavy = r == DoorReward.Heavy && R.Heavy == HeavyReshape.None;
            bool empty = pc.Phial.Charges == 0;
            if (player == "careful")
                return r switch
                {
                    DoorReward.Phial => empty ? 10f : 7f, DoorReward.Guard => 7f, DoorReward.Rift => 7f,
                    DoorReward.RefineLight or DoorReward.RefineHeavy => 6f, DoorReward.Alchemy => 5f, DoorReward.Circle => 5f,
                    DoorReward.Art => 4f, _ => newLight || newHeavy ? 6f : 3.5f,
                };
            return r switch
            {
                DoorReward.RefineLight or DoorReward.RefineHeavy => 9f, DoorReward.Art => 6f, DoorReward.Phial => empty ? 8f : 2f,
                DoorReward.Alchemy => 5f, DoorReward.Circle => 5f, DoorReward.Rift => 4f, DoorReward.Guard => 3f,
                _ => newLight || newHeavy ? 10f : 5f,
            };
        }

        // ------------------------------------------------------------------ what a floor pays

        static (string screen, List<string> offered, int taken) Reward(Player.PlayerController pc, int seed, int floor, DoorReward r, System.Random rng, string player)
        {
            var none = new List<string>();
            if (floor == 1) return Reshape(seed, floor, 2, 2, rng, player);
            switch (r)
            {
                case DoorReward.Light when R.Light == LightReshape.None: return Reshape(seed, floor, T.OfDoor, 0, rng, player);
                case DoorReward.Light: return Deal(floor, rng, new[] { DK.LightEffect, DK.Chain }, "Light deal");
                case DoorReward.Heavy when R.Heavy != HeavyReshape.None: return Deal(floor, rng, new[] { DK.HeavyEffect }, "Heavy deal");
                case DoorReward.Heavy: return Reshape(seed, floor, 0, T.OfDoor, rng, player);
                case DoorReward.Art when (bool)Prop("NewArts"): return NewArt(pc, seed, floor, rng, player);
                case DoorReward.Art: return Deal(floor, rng, new[] { DK.ArtRole, DK.ArtCraft }, "Art deal");
                case DoorReward.Guard: return Deal(floor, rng, new[] { DK.Guard, DK.Concord }, "Guard deal");
                case DoorReward.Alchemy when (bool)Prop("SynthesisReady"):
                {
                    var offer = ((System.Collections.IEnumerable)Call("SynthesisOffer", floor)).Cast<object>().ToList();
                    string S(object o, string n) => (o.GetType().GetProperty(n)?.GetValue(o) ?? o.GetType().GetField(n)?.GetValue(o))?.ToString();
                    var shown = offer.Select(o => Card(S(o, "Name"), S(o, "Text"))).ToList();
                    if (Other(floor, shown, rng, player, 0.1)) return ("Synthesis", shown, shown.Count - 1);
                    int i = rng.Next(offer.Count);
                    pc.Resource.Arsenal.TakeSynthesis(S(offer[i], "Key"));
                    return ("Synthesis", shown, i);
                }
                case DoorReward.Alchemy: return Deal(floor, rng, new[] { DK.Release }, "Alchemy deal");
                case DoorReward.Phial:
                    bool gave = pc.Phial.AddCharge();
                    return (gave ? "A charge back" : "Phial already full", none, -1);
                case DoorReward.Circle:
                {
                    var n = _g.Modifiers.Nigredos();
                    if (n.Count == 0) return ("Nothing to transmute", none, -1);
                    var albedo = _g.Modifiers.Transmute(n[0]);
                    return ("Transmute", new List<string> { Card(n[0].Name + " » " + albedo?.Name, albedo?.Effect) }, 0);
                }
                case DoorReward.RefineLight: return Refine(seed, floor, true, rng, player);
                case DoorReward.RefineHeavy: return Refine(seed, floor, false, rng, player);
                case DoorReward.Rift: return ("The Rift", none, -1);
                default: return ("", none, -1);
            }
        }

        /// <summary>The third choice where the door's own are free: puts its card on, and takes it so often (a coin flipper one time in
        /// three). A guess.</summary>
        static bool Other(int floor, List<string> cards, System.Random rng, string player, double share)
        {
            var off = (ExchangeEntry)Call("OffDoor");
            if (off == null) return false;
            cards.Add(Card(off.Name, off.Effect, off.Deal.ToString(), id: off.Id));
            if (rng.NextDouble() >= (player == "coin" ? 1.0 / cards.Count : share)) return false;
            Call("TakePair", new ExchangePair { Boon = off }, -1);
            return true;
        }

        static (string, List<string>, int) Reshape(int seed, int floor, int lights, int heavies, System.Random rng, string player)
        {
            var l = Enum.GetValues(typeof(LightReshape)).Cast<LightReshape>().Where(x => x != LightReshape.None && x != R.Light && Reshapes.ClassOf(x) == Art.Gear.WeaponClass.Greatsword).ToList();
            var h = Enum.GetValues(typeof(HeavyReshape)).Cast<HeavyReshape>().Where(x => x != HeavyReshape.None && x != R.Heavy && Reshapes.ClassOf(x) == Art.Gear.WeaponClass.Greatsword).ToList();
            using (RunRolls.Seeded(seed, floor, RunRolls.Kind.Doors, 3))
            {
                while (l.Count > lights) l.RemoveAt(UnityEngine.Random.Range(0, l.Count));
                while (h.Count > heavies) h.RemoveAt(UnityEngine.Random.Range(0, h.Count));
            }
            var cards = l.Select(x => Card(Reshapes.Name(x), Reshapes.Text(x), "Light")).Concat(h.Select(x => Card(Reshapes.Name(x), Reshapes.Text(x), "Heavy"))).ToList();
            int i = rng.Next(cards.Count);
            if (floor > 1 && Other(floor, cards, rng, player, 0.05)) return ("Reshape", cards, cards.Count - 1);
            if (i < l.Count) { R.Light = l[i]; R.LightStep = ReshapeStep.None; } else { R.Heavy = h[i - l.Count]; R.HeavyStep = ReshapeStep.None; }
            return ("Reshape", cards, i);
        }

        static (string, List<string>, int) Refine(int seed, int floor, bool light, System.Random rng, string player)
        {
            var steps = (light ? Reshapes.Steps(R.Light) : Reshapes.Steps(R.Heavy)).ToList();
            using (RunRolls.Seeded(seed, floor, RunRolls.Kind.Doors, 5))
                while (steps.Count > T.RefineShown) steps.RemoveAt(UnityEngine.Random.Range(0, steps.Count));
            int i = rng.Next(steps.Count);
            var cards = steps.Select(s => Card(Reshapes.Name(s), Reshapes.Text(s))).ToList();
            string title = "Refine " + (light ? Reshapes.Name(R.Light) : Reshapes.Name(R.Heavy));
            if (Other(floor, cards, rng, player, 0.05)) return (title, cards, cards.Count - 1);
            if (light) R.LightStep = steps[i]; else R.HeavyStep = steps[i];
            return (title, cards, i);
        }

        static (string, List<string>, int) NewArt(Player.PlayerController pc, int seed, int floor, System.Random rng, string player)
        {
            List<Combat.Moveset> arts;
            using (RunRolls.Seeded(seed, floor, RunRolls.Kind.Doors, 4))
                arts = Combat.MovesetLibrary.RandomOffers(pc.Slots, pc.SlotLocked, pc.Weapon, T.OfDoor);
            if (arts.Count == 0) return Deal(floor, rng, new[] { DK.ArtRole, DK.ArtCraft }, "Art deal");
            var cards = arts.Select(a => Card(a.DisplayName, "")).ToList();
            if (Other(floor, cards, rng, player, 0.3)) return ("New art", cards, cards.Count - 1);
            int i = rng.Next(arts.Count);
            var free = Enumerable.Range(0, pc.Slots.Count).Where(k => !pc.SlotLocked(k)).ToList();
            var plain = free.Where(k => pc.Slots[k] == null || pc.Slots[k].IsDefault).ToList();
            var into = plain.Count > 0 ? plain : free;
            if (into.Count > 0) pc.SetSlot(into[rng.Next(into.Count)], arts[i]);
            return ("New art", cards, i);
        }

        static (string, List<string>, int) Deal(int floor, System.Random rng, DK[] kinds, string name)
        {
            var planner = (FloorPlanner)Get("_planner");
            var offer = ExchangeOffers.Build(_g.Modifiers, floor, new System.Random(planner.DealSeed(floor)), kinds, DealKinds.NoDoor);
            if (offer.Pairs.Count == 0) return ("Nothing new: mastery XP", new List<string>(), -1);
            var cards = offer.Pairs.Select(p => Card(p.Boon?.Name ?? "no benefit", p.Boon?.Effect, p.Boon?.Deal.ToString(), p.Cost?.Name ?? "no burden", p.Cost?.Effect, p.Boon?.Id)).ToList();
            int i = rng.Next(offer.Pairs.Count);
            var pair = offer.Pairs[i];
            var pc = (Player.PlayerController)Get("_player");
            int socket = -1;
            if (pair.Boon != null && pair.Boon.Slot == FormSlot.Art)
            {
                var fits = Enumerable.Range(0, pc.Slots.Count).Where(k => _g.Modifiers.SocketFits(pair.Boon, k)).ToList();
                socket = fits.Count > 0 ? fits[rng.Next(fits.Count)] : 0;
            }
            Call("TakePair", pair, socket);
            return (name, cards, i);
        }

        static string Card(string name, string text, string tag = "", string cost = "", string costText = "", string id = "")
            => $"{{\"n\":{Q(name)},\"t\":{Q(text)},\"k\":{Q(tag)},\"c\":{Q(cost)},\"ct\":{Q(costText)},\"id\":{Q(id)}}}";

        static string Q(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s ?? "") b.Append(c switch { '"' => "\\\"", '\\' => "\\\\", '\n' => " ", _ => c.ToString() });
            return b.Append('"').ToString();
        }
    }
}
