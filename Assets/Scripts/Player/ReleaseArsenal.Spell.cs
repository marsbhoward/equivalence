using System.Collections;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using A = Convergence.Core.Tuning.Alchemy;
using R = Convergence.Core.Tuning.Releases;

namespace Convergence.Player
{
    /// <summary>
    /// ALCHEMY'S SPELLS (ALCHEMY.md), behind <see cref="Tuning.Alchemy.On"/>: the release button belongs to
    /// the ONE spell the run carries (<see cref="Spell"/>), and each spell sets its own input (Core.SpellInput):
    ///   Tap     one press, one cast (the Meteor, the Curse).
    ///   Chain   up to three presses, each within the chain window; the cooldown starts when the chain ends
    ///           (the Bolt, the Pull).
    ///   Charge  held to charge, let go to fire; held past full it fires itself (the Push).
    ///   Toggle  a press on, a press off; drains while on (the Aura, Fire's Curse).
    ///   Stick   a press goes where the stick points (the Dash).
    /// Built inside the arsenal because its kinds grow into the spells (Blast into the Meteor, Combo into
    /// the Bolt, Mobility into the Dash, Buff into the Aura, Guard into the Push) and its targeting, damage
    /// and pictures are theirs too.
    ///
    /// THE PRESS COMMITS: a cast pays as it starts, so a meter that drains (Fire's heat) can't slip under
    /// the cost mid-swing and drop a cast already begun.
    ///
    /// THE METER COSTS HEALTH (the user, 2026-12-15): a cast spends its share of the meter and the same share
    /// of <see cref="A.HealthPerBar"/> of max health. That health is the TOLL: drawn pale on the health
    /// crescent, it comes back at <see cref="A.RecoverPerSecond"/> after <see cref="A.RecoverDelay"/> with no
    /// spend and no hit. It never kills (it stops at 1), and it is not a hit: nothing that listens for hits
    /// hears it, so Fire's meter can't refill itself from casting.
    /// </summary>
    public partial class ReleaseArsenal
    {
        /// <summary>The run's spell. Set at the run's start (the Meteor) and by a metal Rift's swap.</summary>
        public MetalKind Spell = Metals.Start;

        /// <summary>The run's distillation of each metal, 0..3 (the profile's, read at the run's start).</summary>
        public System.Func<MetalKind, int> LevelOf;
        int Lv => LevelOf != null ? LevelOf(Spell) : 0;

        /// <summary>Health spent on casting that will come back (the crescent's pale stretch).</summary>
        public float Toll { get; private set; }
        float _tollQuietFrom;
        float _healthSeen = -1f;

        /// <summary>When the spell can be cast again (Time.time).</summary>
        float _spellReadyAt;
        bool _casting;

        /// <summary>A chain's next cast (0..2) and until when it chains (the Bolt, the Pull).</summary>
        int _link;
        float _linkUntil;
        /// <summary>The cooldown owed when an open chain's window runs out unfinished.</summary>
        float _chainCooldown;

        /// <summary>The Push's charge: held, and how far (0..1).</summary>
        bool _charging;
        float _charge01;

        /// <summary>The Aura (or Kindle) is switched on.</summary>
        public bool AuraOn { get; private set; }

        /// <summary>When a weapon art last landed: the Bolt's third follows it.</summary>
        float _artLandedAt = float.NegativeInfinity;

        /// <summary>Seconds of cooldown left, for the seal.</summary>
        public float SpellCooldown => Mathf.Max(0f, _spellReadyAt - Time.time);

        SpellInput InputNow => Metals.Input(Spell, Element);

        /// <summary>The share of a full meter the spell's next press spends (0 for a toggle: it drains instead).</summary>
        public float SpellCost => Spell switch
        {
            MetalKind.Gold => A.Meteor.Cost,
            MetalKind.Iron => LinkNow == 2 ? A.Bolt.ThirdCost : A.Bolt.Cost,
            MetalKind.Silver => A.Push.Cost,
            MetalKind.Quicksilver => FreeDash ? 0f : A.Dash.Cost,
            MetalKind.Copper => A.Pull.Cost,
            MetalKind.Lead => InputNow == SpellInput.Toggle ? 0f : A.Curse.Cost,
            _ => 0f,
        };

        /// <summary>The chain's next link now: the window open, or the Bolt's third right after a weapon art.</summary>
        int LinkNow
        {
            get
            {
                if (Spell == MetalKind.Iron && Time.time - _artLandedAt <= A.Bolt.FollowWindow) return 2;
                return Time.time <= _linkUntil ? _link : 0;
            }
        }

        /// <summary>Whether a press would do something now - what the seal and the touch button light.</summary>
        public bool SpellReady(ElementalResource r)
        {
            if (Pc == null || Pc.Health == null || Pc.Health.IsDead || _casting || _charging) return false;
            if (InputNow == SpellInput.Toggle)
                return AuraOn || (Time.time >= _spellReadyAt && r.Fill01 > 0.05f);
            if (Time.time < _spellReadyAt) return false;
            return r.Fill01 + 0.001f >= SpellCost;
        }

        /// <summary>The spell's name in the run's element, for the seal.</summary>
        public string SpellName(ElementType e) => Metals.Name(Spell, e).ToUpperInvariant();

        /// <summary>What the seal says under the name: a chain's next link, the charge, the aura, the cooldown.</summary>
        public string SpellTag
        {
            get
            {
                if (_charging) return $"{Mathf.RoundToInt(_charge01 * 100f)}%";
                if (AuraOn) return "ON";
                if (InputNow == SpellInput.Chain && Time.time <= _linkUntil && _link > 0) return $"{_link + 1} / 3";
                return SpellCooldown > 0.05f ? $"{SpellCooldown:0.0}s" : null;
            }
        }

        /// <summary>Read the release button for the carried spell (PlayerController.ReadRelease, when Alchemy is on).</summary>
        public void ReadSpell(ElementalResource r)
        {
            _r = r;
            if (InputNow == SpellInput.Charge) { ReadCharge(r); return; }
            if (!Controls.ReleaseTapped) return;
            Cast(r);
        }

        /// <summary>Casts the carried spell if it is ready (the press, or an eval).</summary>
        public void Cast(ElementalResource r)
        {
            _r = r;
            if (Pc == null || Pc.Drinking || !SpellReady(r)) return;
            switch (Spell)
            {
                case MetalKind.Gold: StartCoroutine(CastMeteor()); break;
                case MetalKind.Iron: StartCoroutine(CastBolt(LinkNow)); break;
                case MetalKind.Quicksilver: StartCoroutine(CastDash()); break;
                case MetalKind.Copper: StartCoroutine(CastPull(LinkNow)); break;
                case MetalKind.Silver: BeginCharge(); break;
                case MetalKind.Tin: ToggleAura(); break;
                case MetalKind.Lead:
                    if (InputNow == SpellInput.Toggle) ToggleAura();
                    else StartCoroutine(CastCurse());
                    break;
            }
        }

        /// <summary>Twin Spark, Wellspring: the last full-bar cast once more, spending nothing.</summary>
        public void RepeatSpell()
        {
            switch (Spell)
            {
                case MetalKind.Gold: RepeatMeteor(); break;
                case MetalKind.Silver: StartCoroutine(PushRing(_lastCharge)); break;
                case MetalKind.Lead: if (InputNow == SpellInput.Tap) StartCoroutine(CurseAt(_lastSpot)); break;
                // A chain's link, a dash and a toggle add up to a bar over several casts: no repeat of one.
            }
        }

        /// <summary>The run's spell changes (a metal Rift's swap): whatever the old one held lets go.</summary>
        public void SetSpell(MetalKind m)
        {
            if (AuraOn) AuraOff();
            _charging = false;
            _link = 0;
            _linkUntil = 0f;
            _chainCooldown = 0f;
            Spell = m;
        }

        /// <summary>Opens a chain's next link, or ends the chain and starts its cooldown after the third.</summary>
        void ChainOn(int link, float window, float cooldown)
        {
            if (link >= 2) { _link = 0; _linkUntil = 0f; _chainCooldown = 0f; Cooldown(cooldown); return; }
            _link = link + 1;
            _linkUntil = Time.time + window;
            _chainCooldown = cooldown;
        }

        /// <summary>Spends a cast: its share of the meter, and the same share of the health toll.</summary>
        void PaySpell(float share)
        {
            PrimeCast();
            _r.Spend(share);
            PayToll(share);
        }

        void PayToll(float share)
        {
            var hp = Pc != null ? Pc.Health : null;
            if (hp == null || hp.IsDead || share <= 0f) return;
            float want = share * A.HealthPerBar * hp.Max;
            float paid = Mathf.Min(want, Mathf.Max(0f, hp.Current - 1f));
            if (paid > 0f) hp.Restore(hp.Current - paid);
            Toll += paid;
            _tollQuietFrom = Time.time;
            _healthSeen = hp.Current;
        }

        /// <summary>Starts the spell's cooldown (a chain's starts when the chain ends).</summary>
        void Cooldown(float seconds) => _spellReadyAt = Time.time + seconds;

        void OnEnable() => Health.Landed += OnLanded;
        void OnDisable() => Health.Landed -= OnLanded;

        /// <summary>Every hit that took health, anywhere: the player's weapon hits feed the spells that answer them.</summary>
        void OnLanded(Health target, DamageInfo info, float amount)
        {
            if (!Tuning.Alchemy.On || target == null || Pc == null || info.Price) return;
            if (target == Pc.Health) { if (info.Source != gameObject) OnHitOnMe(info); return; }
            if (info.Source != gameObject) return;
            if (target.IsDead) KillPerk();
            if (info.IsFinisher && !info.Spell) { _artLandedAt = Time.time; PermeationHit(target); }
            if (!info.Spell && !info.Tick) OnWeaponHit(target, info, amount);
            else if (target.IsDead) CurseDeath(target, target.GetComponent<StatusEffects>());
        }

        void Update()
        {
            if (!Tuning.Alchemy.On) return;
            // A chain left open runs out: its cooldown starts now.
            if (_linkUntil > 0f && Time.time > _linkUntil)
            {
                _link = 0;
                _linkUntil = 0f;
                if (_chainCooldown > 0f) { Cooldown(_chainCooldown); _chainCooldown = 0f; }
            }
            if (_charging && _r != null) TickCharge();
            if (Pc != null) StatusEffects.Get(gameObject).ClockScale = StatusOnYouClock;   // Lead III
            if (AuraOn && _r != null) TickAura();
            TickCurses();

            var hp = Pc != null ? Pc.Health : null;
            if (hp == null || Toll <= 0f) { _healthSeen = hp != null ? hp.Current : -1f; return; }
            if (hp.IsDead) { Toll = 0f; return; }
            // A hit restarts the wait: health fell by something other than a cast.
            if (_healthSeen >= 0f && hp.Current < _healthSeen - 0.01f) _tollQuietFrom = Time.time;
            // Healing fills the stretch as usual; it can never hold more than the missing health.
            Toll = Mathf.Min(Toll, hp.Max - hp.Current);
            if (Time.time - _tollQuietFrom >= A.RecoverDelay && Toll > 0f)
            {
                float back = Mathf.Min(Toll, A.RecoverPerSecond * hp.Max * Time.deltaTime);
                hp.Restore(hp.Current + back);
                Toll -= back;
            }
            _healthSeen = hp.Current;
        }

        /// <summary>Movement while a spell holds it (the Push's charge; Air's isn't slowed). The burdens join in Phase 3.</summary>
        public float MoveScale => (_charging && Element != ElementType.Air ? A.Push.ChargeMoveScale : 1f) * BurdenMoveSpeed;

        /// <summary>Where a spell aimed at a spot lands: on the lock, else <paramref name="ahead"/> along the aim.</summary>
        Vector2 SpellSpot(float ahead)
        {
            var locked = Pc != null && Pc.Targeting != null ? Pc.Targeting.Locked : null;
            if (locked != null && !locked.IsDead) return locked.transform.position;
            var at = Me + Asked() * ahead;
            return Arena.NearestFloor(Arena.Clamp(at, 0.3f), 0.3f);
        }

        /// <summary>The aim: toward the lock, else the stick or the facing.</summary>
        Vector2 SpellAim()
        {
            var locked = Pc != null && Pc.Targeting != null ? Pc.Targeting.Locked : null;
            if (locked != null && !locked.IsDead)
            {
                var d = (Vector2)locked.transform.position - Me;
                if (d.sqrMagnitude > 1e-4f) return d.normalized;
            }
            return Asked();
        }

        /// <summary>Plays the spell's body motion toward <paramref name="face"/>; returns when its strike is drawn.</summary>
        IEnumerator CastMotion(Combat.AttackMotion motion, Vector2 face, float window)
        {
            float strike = Pc.PlayReleaseMotion(motion, window, face);
            if (strike > 0f) yield return new WaitForSeconds(strike);
        }

        /// <summary>A spell's hit, in hit units, through the player (PlayerController.ReleaseHit) - the
        /// releases' unit, scaled by the weapon and the run's release scale.</summary>
        void SpellHit(Health h, float units, Vector2 knockDir = default, float knock = 0f, bool tick = false)
        {
            if (h == null || h.IsDead || Pc == null) return;
            // Each element's hits against the shared numbers, as the Combos' are (Tuning.Releases.ComboScale):
            // a hit unit is worth more to Air's quick light swings, and Water's soak is half its worth.
            var info = new DamageInfo(units * Unit * R.ComboScale(Element) * EliteSpellMul(h) * SynSpellMul, Element, gameObject) { Spell = true, Tick = tick };
            if (knock > 0f && knockDir.sqrMagnitude > 1e-4f) info.Knockback = knockDir.normalized * knock;
            Pc.ReleaseHit(h, info);
            if (!tick) TexelFx.Hit(h.transform.position, Element, knockDir.sqrMagnitude > 1e-4f ? knockDir : Vector2.up);
        }

        /// <summary>The element's mark on a body a spell caught: burn, soak, stagger (Air's is its shove).</summary>
        void SpellMark(Health h, float strength = 1f)
        {
            if (h == null || h.IsDead) return;
            switch (Element)
            {
                case ElementType.Fire: Pc.Burn(h, Tuning.Releases.ComboBurnHitUnits * Unit * strength, Tuning.Releases.ComboBurnSeconds); break;
                case ElementType.Water: Pc.Soak(h, Tuning.Releases.ComboSoakSeconds, Tuning.Elements.Water.SoakVulnerability); break;
                case ElementType.Earth: Pc.Stagger(h, Tuning.Releases.ComboStagger * strength); break;
            }
        }
    }
}
