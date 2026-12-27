using System;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Doors;

namespace Convergence.Rifts
{
    /// <summary>What the run remembers of its doors (saved in Chain.RunSnapshot).</summary>
    [Serializable]
    public class DoorState
    {
        /// <summary>What the floor being played pays when it is cleared: the mark on the door walked through.</summary>
        public DoorReward Next;
        /// <summary>Floors since a Rift door was offered.</summary>
        public int SinceRift;
        /// <summary>The last floor whose doors offered a Refine; 0 none yet.</summary>
        public int RefinedAt;
    }

    /// <summary>
    /// WHICH TWO DOORS stand after a clear (EXCHANGE-DEPTH.md 7, 10): one is always an attack (light, heavy, art), the other
    /// anything else that has something to give, never the same mark twice, and rarely what was just taken. One door, the
    /// skull, before a boss. Rolled from the run (RunRolls.Kind.Doors), so a resumed room stands the same pair.
    /// </summary>
    public static class DoorPlanner
    {
        static readonly DoorReward[] Attacks = { DoorReward.Light, DoorReward.Heavy, DoorReward.Art };
        static readonly DoorReward[] Others = { DoorReward.Guard, DoorReward.Alchemy, DoorReward.Phial, DoorReward.Circle, DoorReward.RefineLight, DoorReward.RefineHeavy };

        static float Weight(DoorReward r) => r switch
        {
            DoorReward.Light => T.WeightLight, DoorReward.Heavy => T.WeightHeavy, DoorReward.Art => T.WeightArt,
            DoorReward.Guard => T.WeightGuard, DoorReward.Alchemy => T.WeightAlchemy, DoorReward.Phial => T.WeightPhial,
            DoorReward.Circle => T.WeightCircle,
            DoorReward.RefineLight or DoorReward.RefineHeavy => T.WeightRefine, _ => 0f,
        };

        /// <param name="live">Whether a kind has anything to give this player now.</param>
        public static (DoorReward left, DoorReward right) Pair(int runSeed, int floor, DoorState state, Func<DoorReward, bool> live)
        {
            if (FloorPlanner.IsBossFloor(floor + 1)) return (DoorReward.Boss, DoorReward.None);
            using var roll = RunRolls.Seeded(runSeed, floor, RunRolls.Kind.Doors, 0);

            var first = Pick(Attacks, DoorReward.None, state, live, 1f, null);
            if (first == DoorReward.None) first = DoorReward.Art;
            var second = live(DoorReward.Rift) && RiftDue(runSeed, floor, state) ? DoorReward.Rift
                       : Pick(Others, first, state, live, 1f, Attacks);
            return UnityEngine.Random.value < 0.5f ? (first, second) : (second == DoorReward.None ? first : second, second == DoorReward.None ? second : first);
        }

        static DoorReward Pick(DoorReward[] from, DoorReward not, DoorState state, Func<DoorReward, bool> live, float share, DoorReward[] also)
        {
            var kinds = new List<(DoorReward r, float w)>();
            float total = 0f;
            void Add(DoorReward r, float k)
            {
                if (r == not || !live(r)) return;
                float w = Weight(r) * k * (r == state.Next ? T.RepeatShare : 1f);
                kinds.Add((r, w));
                total += w;
            }
            foreach (var r in from) Add(r, share);
            if (also != null) foreach (var r in also) Add(r, T.SecondAttack);
            float at = UnityEngine.Random.value * total;
            foreach (var (r, w) in kinds) { at -= w; if (at <= 0f) return r; }
            return kinds.Count > 0 ? kinds[^1].r : DoorReward.None;
        }

        /// <summary>Whether one of this floor's doors is a Rift's: a floor rolled evenly for the first, and evenly again from the last
        /// one offered. Passed over by a boss's lone door, it waits for the next pair.</summary>
        static bool RiftDue(int runSeed, int floor, DoorState state)
        {
            int last = floor - state.SinceRift - 1;   // the floor whose doors last showed one; 0 for none yet
            using var roll = RunRolls.Seeded(runSeed, last, RunRolls.Kind.Doors, 6);
            int at = last <= 0 ? UnityEngine.Random.Range(T.RiftFirst, T.RiftFirstLast + 1)
                               : last + UnityEngine.Random.Range(T.RiftApartLeast, T.RiftApartMost + 1);
            return floor >= at;
        }

        /// <summary>
        /// The room behind a door. The tower's own Rift is left out: with the doors on, one comes only from a Rift door or from an
        /// avatar's fall. Behind a Rift door is a room that is only a Rift, or a fight with one of the tower's three kinds.
        /// </summary>
        public static FloorPlan Room(int runSeed, FloorPlan plan, DoorReward door)
        {
            if (FloorPlanner.IsAvatarFloor(plan.Floor)) return plan;
            if (plan.Category == FloorCategory.Boss) return new FloorPlan(plan.Floor, FloorCategory.Boss, RiftKind.None, false);
            if (door == DoorReward.Rift)
            {
                using var roll = RunRolls.Seeded(runSeed, plan.Floor, RunRolls.Kind.Doors, 1);
                return new FloorPlan(plan.Floor, FloorCategory.Rift, UnityEngine.Random.value < T.StillRift ? RiftKind.Still
                    : FloorPlanner.PickRift(plan.Floor, false, new System.Random(RunRolls.SeedFor(runSeed, plan.Floor, RunRolls.Kind.Doors, 7))), false);
            }
            return plan.Rift == RiftKind.None ? plan : new FloorPlan(plan.Floor, FloorCategory.Combat, RiftKind.None, false);
        }
    }
}
