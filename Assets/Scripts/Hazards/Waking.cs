using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;

namespace Convergence.Hazards
{
    /// <summary>
    /// HAZARDS THAT WAKE WITH THE WAVE (the user's pick, round dress1, 2026-12-19; from the Hades
    /// level-design thread: Asphodel's room is calm on entry, and new dangers switch on as each
    /// wave falls). On a floor with a wave, every DANGER pit (fire, spikes - FloorPit.CanSleep)
    /// is laid asleep: a cold dark fire, sunk spikes, harmless. As the wave's cost is killed (the
    /// same share the spire rises on) they wake in two stages - <see cref="Tuning.Waking.FirstShare"/>
    /// of the pits at <see cref="Tuning.Waking.FirstAt"/>, the rest at <see cref="Tuning.Waking.SecondAt"/> -
    /// each with a flare and its own sound, and the floor's weather (TornadoStorm) forms only from
    /// the first stage. Sand and water are ground, not dangers: they never sleep. Which pits wake
    /// first is the floor's seed (no UnityEngine.Random).
    ///
    /// A floor with no wave (a boss, a puzzle) never calls <see cref="Begin"/>, so its pits are as
    /// they always were.
    /// </summary>
    public static class Waking
    {
        // Not readonly, null-guarded: a domain reload brings them back null.
        static List<FloorPit> _first = new(), _second = new();
        static int _stage;
        static bool _armed;

        /// <summary>The room has not woken yet (true only on a floor that began calm).</summary>
        public static bool Calm => _armed && _stage == 0;

        public static void Clear()
        {
            (_first ??= new()).Clear();
            (_second ??= new()).Clear();
            _stage = 0;
            _armed = false;
        }

        /// <summary>Put this floor's danger pits to sleep and split them into the two stages.</summary>
        public static void Begin(int seed)
        {
            Clear();
            if (!Tuning.Waking.Enabled) return;
            var pits = new List<FloorPit>();
            foreach (var p in FloorPits.Live) if (p != null && p.CanSleep) pits.Add(p);
            _armed = true;   // calm even with no pits: the weather still waits for the first stage
            if (pits.Count == 0) return;
            // Seeded order, by position, so a replayed floor wakes the same pits first.
            var rng = new System.Random(seed * 59 + 7);
            pits.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            for (int i = pits.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pits[i], pits[j]) = (pits[j], pits[i]); }
            int first = Mathf.Clamp(Mathf.CeilToInt(pits.Count * Tuning.Waking.FirstShare), 1, pits.Count);
            for (int i = 0; i < pits.Count; i++)
            {
                pits[i].Sleep();
                (i < first ? _first : _second).Add(pits[i]);
            }
        }

        /// <summary>The share of the wave's cost killed so far: wakes each stage as it is passed.</summary>
        public static void Progress(float killedShare)
        {
            if (!_armed) return;
            if (_stage < 1 && killedShare >= Tuning.Waking.FirstAt) { _stage = 1; WakeAll(_first); }
            if (_stage < 2 && killedShare >= Tuning.Waking.SecondAt) { _stage = 2; WakeAll(_second); }
        }

        static void WakeAll(List<FloorPit> pits)
        {
            if (pits == null) return;
            foreach (var p in pits) if (p != null) p.Wake();
        }
    }
}
