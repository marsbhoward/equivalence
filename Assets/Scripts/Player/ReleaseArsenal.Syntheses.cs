using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using A = Convergence.Core.Tuning.Alchemy;
using R3 = Convergence.Core.Tuning.Releases;

namespace Convergence.Player
{
    /// <summary>
    /// ALCHEMY'S SYNTHESES (ALCHEMY.md, settled through relics4, 2026-12-17; Core.AlchemyCatalog): found in a run,
    /// lost at its end. Held under the metal whose slots took them (<see cref="Syntheses"/>, "Iron:pf.corona"):
    /// a metal has a slot per distillation, three at most, and only the carried metal's are awake - swap it away
    /// and they wait, dormant, and wake if it comes back (the user, 2026-12-17).
    ///
    /// PERFECTS fire on a Perfect weapon art (the timing bar; PlayerController.ResolveStreak) and belong to no
    /// spell. REWRITES change one element's version of one spell; the spells ask <see cref="Syn"/> where theirs act.
    /// </summary>
    public partial class ReleaseArsenal
    {
        /// <summary>The run's syntheses as "Metal:key" (saved with the run, RunSnapshot.Syntheses).</summary>
        public List<string> Syntheses = new();

        /// <summary>Whether a synthesis is held under the carried metal and awake (within its slots).</summary>
        bool Syn(string key)
        {
            if (!Tuning.Alchemy.On || Syntheses.Count == 0) return false;
            int slots = Mathf.Min(LevelOfMetal(Spell), A.MaxSyntheses), seen = 0;
            string head = Spell + ":";
            foreach (var s in Syntheses)
            {
                if (!s.StartsWith(head)) continue;
                if (++seen > slots) return false;
                if (s.Length == head.Length + key.Length && s.EndsWith(key)) return true;
            }
            return false;
        }

        /// <summary>Synthesis slots the carried metal has free now.</summary>
        public int FreeSynthesisSlots
        {
            get
            {
                int slots = Mathf.Min(LevelOfMetal(Spell), A.MaxSyntheses), used = 0;
                foreach (var s in Syntheses) if (s.StartsWith(Spell + ":")) used++;
                return Mathf.Max(0, slots - used);
            }
        }

        /// <summary>Whether a synthesis is held under any metal (so it is never offered twice).</summary>
        public bool HoldsSynthesis(string key)
        {
            foreach (var s in Syntheses) if (s.EndsWith(":" + key)) return true;
            return false;
        }

        public void TakeSynthesis(string key) => Syntheses.Add(Spell + ":" + key);

        // ---- the Perfects ----

        float _perfectArtUntil, _primedUntil, _castPrimedUntil;
        Health _lastArtHit;
        float _lastArtAmount;

        /// <summary>A finisher hit's body and amount, noted before the streak hears it.</summary>
        public void NoteArtHit(Health on, float amount) { _lastArtHit = on; _lastArtAmount = amount; }

        /// <summary>A Perfect weapon art connected (the streak rose to <paramref name="streak"/>).</summary>
        public void OnPerfect(int streak)
        {
            if (!Tuning.Alchemy.On || Pc == null) return;
            int times = Syn("pf.crescendo") && streak > 0 && streak % 5 == 0 ? 2 : 1;
            for (int i = 0; i < times; i++) StartCoroutine(PerfectOnce(i * 0.15f));
            _perfectArtUntil = Time.time + 0.3f;
            if (Syn("pf.activation")) _primedUntil = Time.time + 3f;
        }

        IEnumerator PerfectOnce(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var t = _lastArtHit;
            Vector2 at = t != null ? (Vector2)t.transform.position : Me + Pc.Facing * 1.5f;
            if (Syn("pf.corona"))
            {
                foreach (var h in Bodies(Me, 2f * Area)) { SpellHit(h, 2f, (Vector2)h.transform.position - Me, 1f); SpellMark(h, 0.5f); }
                TexelFx.Ring(Feet, Ramp, 0.3f, 2f * Area, 0.3f, 1.6f);
            }
            if (Syn("pf.imprint"))
            {
                foreach (var h in Bodies(at, 1.2f * Area)) SpellHit(h, 2.5f, (Vector2)h.transform.position - at, 1f);
                TexelFx.Ring(Drawn(at), Ramp, 0.2f, 1.2f * Area, 0.25f, 1.6f);
            }
            if (Syn("pf.meniscus"))
            {
                var dir = Pc.Facing.sqrMagnitude > 0.01f ? Pc.Facing.normalized : Vector2.right;
                ArsenalFx.Line(ArsenalFx.Band.Wave, Feet, dir, 4f, 0.7f, Ramp, 0.25f, 0.4f);
                foreach (var h in InLine(Me, Me + dir * 4f, 0.8f)) SpellHit(h, 2f, dir, 1f);
            }
            if (Syn("pf.incubation") && t != null) StartCoroutine(Incubate(t));
            if (Syn("pf.epicycle")) AddMote();
            if (Syn("pf.catalysis") && t != null)
            {
                var skip = new List<Health> { t };
                for (int k = 0; k < 2; k++)
                {
                    var n = Nearest(at, 3f, skip);
                    if (n == null) break;
                    skip.Add(n);
                    Pc.ReleaseHit(n, new DamageInfo(_lastArtAmount * 0.5f, Element, gameObject) { Spell = true });
                    SpellMark(n, 0.5f);
                    TexelFx.Mote(Drawn(at), Drawn(n.transform.position), Ramp, 0.12f, null, TexelFx.Air);
                }
            }
            if (Syn("pf.infusion") && t != null && !t.IsDead && ((Time.frameCount * 7919) % 10) < 3) SpellMark(t, 2f);
            if (Syn("pf.diffusion") && t != null)
            {
                var st = t.GetComponent<StatusEffects>();
                if (st != null)
                    foreach (var h in Bodies(at, 2f))
                    {
                        if (h == t) continue;
                        if (st.Burning) Pc.Burn(h, R3.ComboBurnHitUnits * Unit, 2f);
                        if (st.Soaked) Pc.Soak(h, 2f, Tuning.Elements.Water.SoakVulnerability);
                        if (st.Staggered) Pc.Stagger(h, 0.4f);
                    }
            }
            if (Syn("pf.reaction") && t != null && !t.IsDead && HasMyStatus(t))
            {
                var st = t.GetComponent<StatusEffects>();
                int n = (st.Burning ? 1 : 0) + (st.Soaked ? 1 : 0) + (st.Staggered ? 1 : 0) + (st.Cursed ? 1 : 0);
                SpellHit(t, 2f * n, Vector2.up, 1f);
                TexelFx.Shock(t.transform.position, Ramp, TexelFx.RubbleOf(), 0.6f + 0.3f * n, 0.3f);
            }
            if (Syn("pf.slipstep") && t != null)
            {
                var d = (Vector2)t.transform.position - Me;
                if (Bow) Step(-d.normalized, 1.2f, 0.12f);
                else if (d.sqrMagnitude > 0.01f) Step(d.normalized, d.magnitude + 1f, 0.16f);
            }
            if (Syn("pf.solitude") && t != null && !t.IsDead && Bodies(at, 3f).Count <= 1)
                Pc.ReleaseHit(t, new DamageInfo(_lastArtAmount * 0.3f, Element, gameObject) { Spell = true });
        }

        IEnumerator Incubate(Health t)
        {
            yield return new WaitForSeconds(0.5f);
            if (t == null || t.IsDead) yield break;
            Vector2 at = t.transform.position;
            ArsenalFx.Pillar(Drawn(at), Ramp, 1.6f, 0.3f, TexelFx.Air, 0.4f);
            foreach (var h in Bodies(at, 1f * Area)) SpellHit(h, 3f, Vector2.up, 1f);
        }

        /// <summary>Catharsis: a streak of three or more breaking lets go as a ring round you.</summary>
        public void OnStreakBroken(int streak)
        {
            if (!Tuning.Alchemy.On || streak < 3 || !Syn("pf.catharsis")) return;
            float r = (1.2f + 0.25f * streak) * Area;
            foreach (var h in Bodies(Me, r)) SpellHit(h, 1f * streak, (Vector2)h.transform.position - Me, 1.5f);
            TexelFx.Ring(Feet, Ramp, 0.3f, r, 0.35f, 1.8f);
        }

        /// <summary>Resonance and Activation on a spell's hits.</summary>
        float SynSpellMul => (Syn("pf.resonance") && Pc != null && Pc.PerfectStreak >= 5 ? 1.2f : 1f)
                             * (Time.time < _castPrimedUntil ? 1.3f : 1f);

        /// <summary>A cast begins: Activation's primed cast is this one.</summary>
        void PrimeCast()
        {
            if (Time.time < _primedUntil) { _castPrimedUntil = Time.time + 2.5f; _primedUntil = 0f; }
        }

        /// <summary>Permeation: every body a Perfect art hits takes the element's status.</summary>
        void PermeationHit(Health h)
        {
            if (Time.time < _perfectArtUntil && Syn("pf.permeation")) SpellMark(h);
        }

        // ---- Epicycle: motes circling you ----

        int _motes;
        IEnumerator _moteRun;

        void AddMote()
        {
            _motes = Mathf.Min(3, _motes + 1);
            _moteUntil = Time.time + 6f;
            if (_moteRun == null) { _moteRun = Motes(); StartCoroutine(_moteRun); }
        }

        float _moteUntil;

        IEnumerator Motes()
        {
            var lastHit = new Dictionary<Health, float>();
            while (Time.time < _moteUntil && _motes > 0 && Pc != null)
            {
                for (int k = 0; k < _motes; k++)
                {
                    float a = Time.time * 3f + k * Mathf.PI * 2f / _motes;
                    var p = Me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.4f;
                    TexelFx.Glint(Drawn(p) + Vector2.up * 0.4f, Ramp, 3, 0.1f);
                    foreach (var h in Bodies(p, 0.5f))
                    {
                        if (lastHit.TryGetValue(h, out var when) && Time.time - when < 0.5f) continue;
                        lastHit[h] = Time.time;
                        SpellHit(h, 1f, (Vector2)h.transform.position - Me, 0.5f);
                    }
                }
                yield return new WaitForSeconds(0.08f);
            }
            _motes = 0;
            _moteRun = null;
        }
    }
}
