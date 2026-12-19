using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using A = Convergence.Core.Tuning.Alchemy;
using R2 = Convergence.Core.Tuning.Releases;

namespace Convergence.Player
{
    /// <summary>
    /// ALCHEMY'S RUNES (ALCHEMY.md, all settled 2026-12-17; Core.AlchemyCatalog): one behaviour each for one
    /// metal's spell, the same in every element. Slotted in the hub (three at most, one per distillation) and
    /// read as the run is built (<see cref="RunesOf"/>). Each spell asks <see cref="Rune"/> where its rune acts;
    /// the hooks the player's own hits and moves need are here.
    /// </summary>
    public partial class ReleaseArsenal
    {
        /// <summary>The run's slotted rune keys for a metal (the profile's, read at the run's start).</summary>
        public System.Func<MetalKind, List<string>> RunesOf;

        HashSet<string> _runes;
        MetalKind _runesFor = (MetalKind)(-1);

        bool Rune(string key)
        {
            if (!Tuning.Alchemy.On || RunesOf == null) return false;
            if (_runes == null || _runesFor != Spell)
            {
                _runes = new HashSet<string>(RunesOf(Spell) ?? new List<string>());
                _runesFor = Spell;
            }
            return _runes.Contains(key);
        }

        // ---- Bolt ----

        /// <summary>Brand: bodies a cast marked, and the cast's hit units, until a weapon art cashes them.</summary>
        Dictionary<Health, float> _branded = new();

        /// <summary>The Bolt's per-cast runes, on the body a cast hit.</summary>
        void BoltRunes(Health h, float units, bool third, Vector2 at)
        {
            if (h == null) return;
            if (Rune("iron.brand")) _branded[h] = units;
            if (h.IsDead) return;
            if (third && Rune("iron.overheat")) Pc.Stagger(h, R2.ComboStagger * 1.5f);
            if (third && Rune("iron.freeze") && HasMyStatus(h)) StatusEffects.Get(h.gameObject).ApplySlow(1f, 0.05f);
            if (Rune("iron.scree"))
            {
                foreach (var n in Bodies(at, 1.2f * Area))
                    if (n != h) SpellHit(n, units * 0.3f, (Vector2)n.transform.position - at, 0.6f);
                TexelFx.Chips(at, Ramp, Vector2.up, 1.4f, 6);
            }
        }

        /// <summary>Pierce: how many bodies a single cast passes through (one without the rune).</summary>
        int BoltPierce => Rune("iron.pierce") ? 3 : 1;

        // ---- Meteor ----

        Vector2 MeteorSpot()
        {
            if (Rune("gold.seeker") && (Pc.Targeting == null || Pc.Targeting.Locked == null))
            {
                var near = Nearest(Me, A.Meteor.Ahead + 4f);
                if (near != null) return Crowd(A.Meteor.Ahead + 4f);
            }
            return SpellSpot(A.Meteor.Ahead);
        }

        /// <summary>The Meteor's impact runes (after its own hit).</summary>
        void MeteorRunes(Vector2 spot, float r, List<Health> caught, float units)
        {
            if (Rune("gold.recall") && caught.Count > 0) _spellReadyAt = Mathf.Max(Time.time, _spellReadyAt - 0.5f * caught.Count);
            if (Rune("gold.implosion"))
                foreach (var h in caught) if (h != null && !h.IsDead) DragToward.Pull(h, spot, r);
            if (Rune("gold.shatter"))
                for (int k = 0; k < 3; k++)
                {
                    float a = k * Mathf.PI * 2f / 3f + 0.4f;
                    ElementPatch(spot + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.6f, r * 0.35f, 3f, 0.6f);
                }
            if (Rune("gold.seep")) ElementPatch(spot, r * 0.8f, 4f, 1.2f);
            if (Rune("gold.firewall")) RingField(spot, r, 3f);
        }

        /// <summary>Seep: the impact is weaker.</summary>
        float MeteorImpactScale => Rune("gold.seep") ? 0.6f : 1f;

        /// <summary>Drift: what the impact leaves is set down on the nearest body instead of the spot.</summary>
        Vector2 MeteorLeaves(Vector2 spot)
        {
            if (!Rune("gold.drift")) return spot;
            var near = Nearest(spot, 6f);
            return near != null ? (Vector2)near.transform.position : spot;
        }

        // ---- Push ----

        void PushRunes(Vector2 c, float r, float charge, List<Health> caught)
        {
            if (Rune("silver.faultline")) RingField(c, r, 3f);
            if (Rune("silver.second-wave") && charge >= 0.999f) StartCoroutine(SecondWave(c, r));
            if (Rune("silver.wall-slam")) StartCoroutine(WallSlam(caught));
            if (Rune("silver.mist")) _mistUntil = Time.time + 3f;
        }

        IEnumerator SecondWave(Vector2 c, float r)
        {
            yield return new WaitForSeconds(0.25f);
            TexelFx.Ring(Drawn(c), Ramp, 0.3f, r * 1.1f, 0.3f, 1.4f);
            foreach (var h in Bodies(c, r * 1.1f))
            {
                SpellHit(h, A.Push.HitMax * 0.6f, (Vector2)h.transform.position - c, 1f);
                if (!h.IsDead) DragToward.Push(h, c, A.Push.ThrowMax * 0.4f);
            }
        }

        IEnumerator WallSlam(List<Health> caught)
        {
            yield return new WaitForSeconds(0.3f);
            foreach (var h in caught)
            {
                if (h == null || h.IsDead) continue;
                Vector2 p = h.transform.position;
                bool wall = (Arena.Clamp(p, 0.7f) - p).sqrMagnitude > 0.01f;
                bool body = false;
                foreach (var o in caught) if (o != null && o != h && ((Vector2)o.transform.position - p).sqrMagnitude < 0.8f) body = true;
                if (wall || body) { SpellHit(h, A.Push.HitMax * 0.5f, Vector2.zero, 0f); TexelFx.Star(p, Ramp, 4, 0.15f); }
            }
        }

        /// <summary>Brace: less damage taken while charging; Mist: enemy shots miss more inside the cloud.</summary>
        public float RuneDamageTaken => _charging && Rune("silver.brace") ? 0.7f : 1f;
        float _mistUntil;
        /// <summary>Mist: a shot at you while the cloud stands misses this often (read where a shot lands).</summary>
        public float MistMiss => InEye ? 1f : Time.time < _mistUntil ? 0.25f : 0f;

        // ---- Dash ----

        void DashRunes(Vector2 start, Vector2 end, Vector2 dir, List<Health> passed)
        {
            if (Rune("qs.refund") && passed.Count > 0) _r.Refund(0.03f * passed.Count);
            if (Rune("qs.arc-trail")) foreach (var h in passed) SpellMark(h);
            if (Rune("qs.avalanche"))
                foreach (var h in passed) if (h != null && !h.IsDead) DragToward.Pull(h, end, Vector2.Distance(h.transform.position, end));
            if (Rune("qs.burst"))
            {
                foreach (var h in Bodies(end, 1.6f * Area)) { SpellHit(h, 2f, (Vector2)h.transform.position - end, 1.5f); SpellMark(h); }
                TexelFx.Ring(Feet, Ramp, 0.2f, 1.6f * Area, 0.3f, 1.6f);
            }
            if (Rune("qs.chain"))
            {
                var t = Nearest(end, 3f);
                if (t != null) { SpellHit(t, 3f, (Vector2)t.transform.position - end, 1f); TexelFx.Mote(Feet, Drawn(t.transform.position), Ramp, 0.12f, null, TexelFx.Air); }
            }
            if (Rune("qs.tracks")) LineField(start, end, 0.6f, 2f, h => SpellMark(h, 0.5f));
            if (Rune("qs.glaze"))
                LineField(start, end, 0.6f, 4f, h =>
                {
                    switch (Element)
                    {
                        case ElementType.Fire: Pc.Burn(h, 0.4f * Unit, 1f); break;
                        case ElementType.Water: StatusEffects.Get(h.gameObject).ApplySlow(0.6f, 0.5f); break;
                        case ElementType.Earth: Pc.Stagger(h, 0.3f); break;
                        default: DragToward.Push(h, h.transform.position - (Vector3)(Vector2)Pc.Facing, 0.4f); break;
                    }
                });
            if (Rune("qs.follow-through")) _followThrough = true;
            if (Rune("qs.triple"))
            {
                if (_tripleLeft <= 0) _tripleLeft = 2;
                else _tripleLeft--;
            }
        }

        /// <summary>Triple: dashes still free in the chain (two after the first).</summary>
        int _tripleLeft;
        bool _followThrough;

        /// <summary>Weapon-art damage the spell runes add (PlayerController.FinisherPowerMul): Follow-through's
        /// first art after a dash, Edge while the aura is on.</summary>
        public float ArtDamageMul => (_followThrough ? 1.3f : 1f) * (AuraOn && Rune("tin.edge") ? 1.15f : 1f);

        // ---- Pull ----

        Vector2 PullGather(Vector2 aim, float reach)
        {
            if (!Rune("copper.anchor")) return Me + aim * A.Pull.GatherAhead;
            return Pc.Targeting != null && Pc.Targeting.Locked != null ? (Vector2)Pc.Targeting.Locked.transform.position
                                                                       : Me + aim * reach * 0.7f;
        }

        void PullRunes(Vector2 gather, float reach, List<Health> caught, int link)
        {
            foreach (var h in caught)
            {
                if (h == null || h.IsDead) continue;
                if (Rune("copper.soften")) StatusEffects.Get(h.gameObject).ApplyExposed(3f, 1.15f);
                if (Rune("copper.slow")) StatusEffects.Get(h.gameObject).ApplySlow(2f, 0.6f);
                if (Rune("copper.ionise")) SpellMark(h);
            }
            if (Rune("copper.crash") && caught.Count >= 2)
                foreach (var h in caught) if (h != null && !h.IsDead) SpellHit(h, A.Pull.Hit[link] * 0.4f, Vector2.zero, 0f);
            if (link < 2) return;
            if (Rune("copper.linger")) StartCoroutine(Linger(gather, reach));
            if (Rune("copper.scatter")) StartCoroutine(Scatter(gather, caught));
        }

        IEnumerator Linger(Vector2 gather, float reach)
        {
            for (float t = 0f; t < 2f; t += 0.25f)
            {
                foreach (var h in Bodies(gather, reach)) DragToward.Pull(h, gather, 0.6f);
                TexelFx.Ring(Drawn(gather), Ramp, reach * 0.6f, 0.3f, 0.25f, 1.2f, dotted: true);
                yield return new WaitForSeconds(0.25f);
            }
        }

        IEnumerator Scatter(Vector2 gather, List<Health> caught)
        {
            yield return new WaitForSeconds(0.35f);
            foreach (var h in caught) if (h != null && !h.IsDead) DragToward.Push(h, gather, 3f);
            TexelFx.Ring(Drawn(gather), Ramp, 0.3f, 2.4f, 0.3f, 1.6f);
        }

        // ---- the player's own hits and moves, for the runes that answer them ----

        int _crackleCount;
        float _rallyHealed;

        /// <summary>A weapon hit landed (OnWeaponHit): Brand, Crackle, Rally, and the Curse's runes.</summary>
        void RuneWeaponHit(Health target, DamageInfo info, float amount, StatusEffects st)
        {
            if (info.IsFinisher)
            {
                _followThrough = false;
                if (_branded.TryGetValue(target, out var u)) { _branded.Remove(target); if (!target.IsDead) { SpellHit(target, u * 0.3f, Vector2.up, 0.5f); TexelFx.Star(target.transform.position, Ramp, 5, 0.18f); } }
            }
            if (AuraOn && Spell == MetalKind.Tin)
            {
                if (Rune("tin.crackle") && ++_crackleCount % 5 == 0)
                {
                    foreach (var h in Bodies(target.transform.position, 1.5f * Area)) SpellHit(h, 1.5f, (Vector2)h.transform.position - (Vector2)target.transform.position, 0.6f);
                    TexelFx.Ring(target.transform.position, Ramp, 0.2f, 1.5f * Area, 0.25f, 1.4f);
                }
                if (Rune("tin.rally") && Pc.Health != null)
                {
                    float cap = 0.05f * Pc.Health.Max;
                    float heal = Mathf.Min(amount * 0.2f, cap - _rallyHealed);
                    if (heal > 0f) { Pc.HealWithinLimit(heal); _rallyHealed += heal; }
                }
            }
            if (st == null || !st.Cursed || Spell != MetalKind.Lead) return;
            if (Rune("lead.drain")) _r.Refund(0.01f);
            if (info.IsFinisher && Rune("lead.combust") && !target.IsDead)
            {
                SpellHit(target, 2f, Vector2.up, 0.5f);
                TexelFx.FlameRing(target.transform.position, TexelFx.Fire, 0.8f);
            }
            if (info.IsFinisher && Rune("lead.hoarfrost") && !target.IsDead) st.ApplySlow(1f, 0.05f);
            if (Rune("lead.arc"))
            {
                foreach (var h in Bodies(target.transform.position, 2f))
                {
                    if (h == target) continue;
                    var o = h.GetComponent<StatusEffects>();
                    if (o == null || !o.Cursed) continue;
                    var jump = new DamageInfo(amount * A.Curse.DamageTaken, Element, gameObject) { Spell = true };
                    Pc.ReleaseHit(h, jump);
                    TexelFx.Mote(target.transform.position, h.transform.position, Ramp, 0.1f, null, TexelFx.Air);
                    break;
                }
            }
        }

        /// <summary>A cursed body killed (Leech).</summary>
        void RuneCursedDeath()
        {
            if (Spell == MetalKind.Lead && Rune("lead.leech") && Pc.Health != null) Pc.Health.Heal(0.02f * Pc.Health.Max);
        }

        /// <summary>Wither: a cursed body's blows land lighter (GameBootstrap's incoming scale).</summary>
        public float IncomingFrom(GameObject source)
        {
            if (!Tuning.Alchemy.On || source == null || Spell != MetalKind.Lead || !Rune("lead.wither")) return 1f;
            var st = source.GetComponent<StatusEffects>();
            return st != null && st.Cursed ? 0.9f : 1f;
        }

        /// <summary>The player used a dash (the chest's ability): Storm Mark strikes every cursed body.</summary>
        public void OnDefensiveDash()
        {
            if (!Tuning.Alchemy.On || Spell != MetalKind.Lead || !Rune("lead.storm-mark")) return;
            foreach (var h in _cursed)
            {
                if (h == null || h.IsDead) continue;
                SpellHit(h, 1.5f, Vector2.up, 0.3f);
                TexelFx.Bolts(h.transform.position + Vector3.up * 0.6f, Tuning.ReleaseFx.Gust, 2);
            }
        }

        /// <summary>Vigil: a parry while the aura is on refunds meter.</summary>
        void RuneParry(ElementalResource r)
        {
            if (AuraOn && Spell == MetalKind.Tin && Rune("tin.vigil")) r.Refund(0.05f);
        }

        /// <summary>Rally's cap is per floor.</summary>
        void RuneFloorStart() => _rallyHealed = 0f;

        /// <summary>Repel: a Push released this soon after a blow lands counts as having parried it (the
        /// player's parry window is opened as the ring goes).</summary>
        void RepelOnRelease()
        {
            if (Rune("silver.repel")) Pc.OpenParryWindow(0.15f);
        }

        // ---- fields the runes leave ----

        /// <summary>A patch of the element on the floor: ticks its mark (and a little damage) on what stands in it.</summary>
        void ElementPatch(Vector2 at, float r, float seconds, float unitsPerSecond)
        {
            var owner = new GameObject("rune.patch");
            owner.transform.position = at;
            GroundPatch.Spawn(owner, Drawn(at), r, GroundPatch.Of(Element), SortingOrders.GroundLasting);
            Destroy(owner, seconds);
            float tick = 0.5f;
            ArsenalField.Line(at, at, r, seconds, tick, h => { SpellHit(h, unitsPerSecond * tick, Vector2.zero, 0f, tick: true); SpellMark(h, 0.3f); });
        }

        /// <summary>A ring of the element standing for a while: crossing it marks and burns a little.</summary>
        void RingField(Vector2 c, float r, float seconds)
        {
            const int n = 10;
            for (int k = 0; k < n; k++)
            {
                float a0 = k * Mathf.PI * 2f / n, a1 = (k + 1) * Mathf.PI * 2f / n;
                Vector2 p0 = c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r, p1 = c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                LineField(p0, p1, 0.35f, seconds, h => { SpellHit(h, 0.5f, Vector2.zero, 0f, tick: true); SpellMark(h, 0.3f); });
            }
            TexelFx.FaintRing(Drawn(c), Ramp, r, r, seconds);
        }

        void LineField(Vector2 a, Vector2 b, float half, float seconds, System.Action<Health> act)
        {
            var dir = b - a;
            if (dir.sqrMagnitude > 1e-4f)
                ArsenalFx.Line(ArsenalFx.Band.Wet, Drawn(a), dir.normalized, dir.magnitude, half, Ramp, 0f, seconds);
            ArsenalField.Line(a, b, half, seconds, 0.5f, act);
        }

        bool HasMyStatus(Health h)
        {
            var st = h.GetComponent<StatusEffects>();
            return st != null && (st.Burning || st.Soaked || st.Staggered || st.Cursed);
        }
    }
}
