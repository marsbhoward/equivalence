using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Art.Gear;
using A = Convergence.Core.Tuning.Alchemy.Curse;
using R = Convergence.Core.Tuning.Releases;
using M = Convergence.Combat.AttackMotion;

namespace Convergence.Player
{
    /// <summary>
    /// SATURN'S SPELL, THE CURSE (ALCHEMY.md; sets up the rest). An area on the lock, else ahead; every
    /// body in it is cursed for <see cref="A.Seconds"/> and takes <see cref="A.DamageTaken"/> more from
    /// everything (StatusEffects.ApplyCurse). The element adds its own weakness:
    ///   Fire  KINDLE   switched on like the Aura and draining: bodies round you are cursed, and your hits
    ///                  on them burn (ReleaseArsenal.Aura).
    ///   Water DRENCH   water falls on the area; the cursed stay soaked and are slowed.
    ///   Earth PETRIFY  each hit lays stone; at ten the cursed turn to stone for a moment and the next hit
    ///                  shatters it. Bosses only crust and slow. A cursed body dying passes half its stone
    ///                  to the cursed near it (the user's addition).
    ///   Air   STATIC   the cursed crackle, taking electric damage over time.
    /// Distillations: I radius, II duration, III a cursed body dying passes the curse to the nearest body.
    /// </summary>
    public partial class ReleaseArsenal
    {
        /// <summary>The bodies this player has cursed and that may still be (pruned as they lapse).</summary>
        List<Health> _cursed = new();
        float _curseTickAt;

        float CurseRadius => A.Radius * Area * (Lv >= 1 ? 1f + A.DistilRadius : 1f);
        float CurseSeconds => A.Seconds * (Lv >= 2 ? 1f + A.DistilDuration : 1f);

        static M CurseMotion(ElementType e, WeaponClass w)
            => Pick(w, M.Cast, M.DiscMarkFlick, e == ElementType.Air ? M.CantedDraw : M.LobDraw);

        IEnumerator CastCurse()
        {
            var spot = SpellSpot(A.Ahead);
            PaySpell(A.Cost);
            Cooldown(A.Cooldown);
            _lastSpot = spot;
            _casting = true;
            try { yield return CastMotion(CurseMotion(Element, Weapon), spot - Me, R.MotionWindow); }
            finally { _casting = false; }
            if (Pc == null || Pc.Health == null || Pc.Health.IsDead) yield break;
            Pc.OnSpellCast(A.Cost);
            yield return CurseAt(spot);
        }

        IEnumerator CurseAt(Vector2 spot)
        {
            float r = CurseRadius;
            var at = Drawn(spot);
            TexelFx.Ring(at, Ramp, r, r * 0.2f, 0.35f, 1.2f, dotted: true);
            if (Element == ElementType.Water) TexelFx.Sift(at + Vector2.up * 2.5f, Tuning.ReleaseFx.Water, r, 2.4f, 18, 0.5f);
            else TexelFx.Sift(at + Vector2.up * 1.2f, Ramp, r * 0.8f, 1.1f, 10, 0.6f);
            yield return new WaitForSeconds(0.2f);
            TexelFx.FaintRing(at, Ramp, r, r, 0.6f);
            foreach (var h in Bodies(spot, r)) Curse(h, CurseSeconds);
        }

        /// <summary>Curses one body for <paramref name="seconds"/> (refreshing a running curse).</summary>
        void Curse(Health h, float seconds)
        {
            if (h == null || h.IsDead) return;
            var st = StatusEffects.Get(h.gameObject);
            bool fresh = !st.Cursed;
            st.ApplyCurse(seconds, 1f + A.DamageTaken, Element);
            if (!_cursed.Contains(h)) _cursed.Add(h);
            if (fresh) TexelFx.Plus(h.transform.position + Vector3.up * 0.9f, Ramp, TexelFx.Air);
            if (Element == ElementType.Water)
            {
                Pc.Soak(h, Mathf.Min(seconds, 2f), Tuning.Elements.Water.SoakVulnerability);
                st.ApplySlow(Mathf.Min(seconds, 1f), A.DrenchSlow);
            }
        }

        /// <summary>The cursed, kept up: Drench's soak and slow, Static's crackle; lapsed ones let go.</summary>
        void TickCurses()
        {
            if (_cursed.Count == 0) return;
            if (Time.time < _curseTickAt) return;
            _curseTickAt = Time.time + A.StaticPeriod;
            for (int i = _cursed.Count - 1; i >= 0; i--)
            {
                var h = _cursed[i];
                var st = h != null && !h.IsDead ? h.GetComponent<StatusEffects>() : null;
                if (st == null || !st.Cursed) { _cursed.RemoveAt(i); continue; }
                switch (st.CurseElement)
                {
                    case ElementType.Water:
                        Pc.Soak(h, 1f, Tuning.Elements.Water.SoakVulnerability);
                        st.ApplySlow(A.StaticPeriod + 0.1f, A.DrenchSlow);
                        break;
                    case ElementType.Air:
                        SpellHit(h, A.StaticHitUnits * A.StaticPeriod, Vector2.zero, 0f, tick: true);
                        // JOLT (a rewrite): every second tick stuns for a moment.
                        if (Syn("rw.jolt") && (++st.CurseStacks & 1) == 0) st.ApplySlow(0.2f, 0.02f);
                        if (((i * 31 + Time.frameCount) & 3) == 0) TexelFx.Bolts(h.transform.position + Vector3.up * 0.6f, Tuning.ReleaseFx.Gust, 2);
                        break;
                }
            }
        }

        /// <summary>A weapon hit landed on a body (any of the player's hit paths; never a spell's own):
        /// the spells that answer hits.</summary>
        void OnWeaponHit(Health target, DamageInfo info, float amount)
        {
            if (Element == ElementType.Water && Spell == MetalKind.Tin && AuraOn)
            {
                var ws = target.GetComponent<StatusEffects>();
                if (ws != null && ws.Soaked) _fontSoakedHitAt = Time.time;
            }
            var st = target.GetComponent<StatusEffects>();
            RuneWeaponHit(target, info, amount, st);
            if (st == null || !st.Cursed) { CurseDeath(target, st); return; }
            switch (st.CurseElement)
            {
                case ElementType.Fire:
                    if (!target.IsDead) Pc.Burn(target, amount * A.KindleBurnShare, A.KindleBurnSeconds);
                    break;
                case ElementType.Water:
                    // DROWN (a rewrite): hits on the drenched heal you, up to 5% a floor.
                    if (Syn("rw.drown") && Pc.Health != null)
                    {
                        float heal = Mathf.Min(amount * 0.1f, 0.05f * Pc.Health.Max - _rallyHealed);
                        if (heal > 0f) { Pc.HealWithinLimit(heal); _rallyHealed += heal; }
                    }
                    break;
                case ElementType.Earth:
                    if (target.IsDead) break;
                    if (st.Petrified && st.CurseStacks >= A.PetrifyHits)
                    {
                        // The shatter (FRACTURE, a rewrite: double on a staggered body; HEALSTONE: it leaves a stone).
                        st.CurseStacks = 0;
                        SpellHit(target, A.ShatterHit * (Syn("rw.fracture") && st.Staggered ? 2f : 1f), (Vector2)target.transform.position - Me, 2f);
                        if (Syn("rw.healstone")) StartCoroutine(Healstone(target.transform.position));
                        if (!target.IsDead) Pc.Stagger(target, A.ShatterStagger);
                        TexelFx.Rubble(target.transform.position, TexelFx.RubbleOf(), 0.6f, 14, 1.2f);
                        break;
                    }
                    if (++st.CurseStacks >= A.PetrifyHits)
                    {
                        // Bosses only crust and slow.
                        if (target.GetComponent<Bosses.Boss>() != null) { st.ApplySlow(A.PetrifySeconds * 2f, 0.6f); st.CurseStacks = 0; }
                        else
                        {
                            st.ApplyPetrify(A.PetrifySeconds);
                            TexelFx.Puff(target.transform.position, TexelFx.Stone, 8, 6f, 0.4f);
                            // STATUE (a rewrite): the stone body stands as cover that stops shots.
                            if (Syn("rw.statue")) MudWall.Raise(target.transform.position, Vector2.right, 0.45f, 3f, Drawn(target.transform.position));
                        }
                    }
                    else if (st.CurseStacks % 3 == 0) TexelFx.Chips(target.transform.position, TexelFx.Stone, Vector2.up, 1f, 4);
                    break;
            }
            CurseDeath(target, st);
        }

        /// <summary>A cursed body killed: Petrify's stone passes on (half, to the cursed near it), and at the
        /// third distillation the curse spreads to the nearest body.</summary>
        void CurseDeath(Health target, StatusEffects st)
        {
            if (!target.IsDead || st == null || !st.Cursed) return;
            RuneCursedDeath();
            // PYRE'S MARK (a rewrite): a burning cursed body that dies sets its neighbours alight.
            if (st.CurseElement == ElementType.Fire && st.Burning && Syn("rw.pyres-mark"))
                foreach (var h in Bodies(target.transform.position, 2f)) Pc.Burn(h, A.KindleBurnShare * Unit * 3f, A.KindleBurnSeconds);
            Vector2 at = target.transform.position;
            if (st.CurseElement == ElementType.Earth && st.CurseStacks >= 2)
            {
                int pass = st.CurseStacks / 2;
                foreach (var h in Bodies(at, CurseRadius))
                {
                    var o = h.GetComponent<StatusEffects>();
                    if (o != null && o.Cursed) o.CurseStacks = Mathf.Min(A.PetrifyHits - 1, o.CurseStacks + pass);
                }
            }
            if (Lv >= 3)
            {
                var next = Nearest(at, CurseRadius * 2f, NotCursed(at));
                if (next != null)
                {
                    Curse(next, Mathf.Max(1f, st.CurseRemaining));
                    TexelFx.Mote(at, next.transform.position, Ramp, 0.2f, null, TexelFx.Air);
                }
            }
        }

        /// <summary>HEALSTONE: a stone where the shattered body stood; walking over it heals 2% (the floor's 5% cap shared with Drown and Rally).</summary>
        IEnumerator Healstone(Vector2 at)
        {
            TexelFx.Rubble(Drawn(at), TexelFx.RubbleOf(), 0.2f, 4, 0.3f);
            for (float t = 0f; t < 8f; t += 0.1f)
            {
                if (Pc == null || Pc.Health == null) yield break;
                if ((Me - at).sqrMagnitude < 0.5f)
                {
                    float heal = Mathf.Min(0.02f * Pc.Health.Max, 0.05f * Pc.Health.Max - _rallyHealed);
                    if (heal > 0f) { Pc.Health.Heal(heal); _rallyHealed += heal; TexelFx.Plus(Feet + Vector2.up, Tuning.ReleaseFx.Water, TexelFx.Air); }
                    yield break;
                }
                if (((int)(t * 10f)) % 5 == 0) TexelFx.Glint(Drawn(at), TexelFx.Stone, 3, 0.1f);
                yield return new WaitForSeconds(0.1f);
            }
        }

        List<Health> NotCursed(Vector2 at)
        {
            var skip = new List<Health>();
            foreach (var h in Bodies(at, CurseRadius * 2f))
            {
                var o = h.GetComponent<StatusEffects>();
                if (o != null && o.Cursed) skip.Add(h);
            }
            return skip;
        }
    }
}
