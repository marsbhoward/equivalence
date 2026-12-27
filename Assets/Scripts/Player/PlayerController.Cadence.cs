using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// CADENCE, a heavy's reshape (EXCHANGE-DEPTH.md 12): a PERFECT release leads straight into another heavy that
    /// charges faster, five beats in all, the last a finale. Let go outside the window and the chain breaks: a beat
    /// open, nothing to swing. A dash or the link running out ends it with no penalty, and so does a tap (a light).
    /// Also the heavy's VERDICT, which every class's heavy leaves for <see cref="HeavyChargeRing"/> to show.
    /// </summary>
    public partial class PlayerController
    {
        public enum HeavyVerdict { None, Perfect, Early, Late }

        /// <summary>The last heavy let go: how it was judged, when, how long it had charged, and when its window opened.</summary>
        public HeavyVerdict LastHeavyVerdict { get; private set; }
        public float HeavyVerdictAt { get; private set; } = -99f;
        public float HeavyVerdictElapsed { get; private set; }
        public float HeavyVerdictOpen { get; private set; } = D.ChargeSeconds;

        /// <summary>Seconds of charge at which this heavy's perfect window opens.</summary>
        public float HeavyOpen => CadenceOn ? R.CadenceCharge[Mathf.Clamp(CadenceBeat, 0, R.CadenceBeats - 1)] * ChargePace : D.ChargeSeconds * ChargePace;

        public bool CadenceOn => DepthActive && R.Heavy == HeavyReshape.Cadence && Weapon == Art.Gear.WeaponClass.Greatsword;
        /// <summary>Beats landed perfect in the chain now (0: none).</summary>
        public int CadenceBeat { get; private set; }
        /// <summary>How the last chain ended and with how many beats, for the picture.</summary>
        public float CadenceBrokeAt { get; private set; } = -99f;
        public float CadenceFinishedAt { get; private set; } = -99f;
        public int CadenceEndedWith { get; private set; }

        float _cadenceLinkFrom, _cadenceLinkUntil;
        bool _cadenceForgiven;
        /// <summary>What is left of the time to press again, 1 to 0; whole while a beat charges or swings.</summary>
        public float CadenceLink01 => CadenceBeat == 0 ? 0f : _charging || Time.time < _cadenceLinkFrom ? 1f
            : Mathf.Clamp01((_cadenceLinkUntil - Time.time) / Mathf.Max(0.01f, _cadenceLinkUntil - _cadenceLinkFrom));

        /// <summary>A beat waits on the button: a press charges at once, without the tap's grace.</summary>
        bool CadenceLinked => CadenceOn && CadenceBeat > 0;

        // The perfect release's own weight: its blow freezes the game a moment where it lands (once).
        bool _perfectUnlanded;

        static AttackStep[] _cadenceSteps;
        /// <summary>Beats two to five, each a different blow: a wide sweep, a full turn, a rising cut, the crash. (The first
        /// is the heavy it always was: the Drive, or the spin crash after a light combo.)</summary>
        static AttackStep CadenceStep(int beat)
        {
            _cadenceSteps ??= new[]
            {
                null,
                Beat("Cadence II", AttackMotion.HeavyReap, D.DriveDamage), Beat("Cadence III", AttackMotion.HeavyWhirl, D.CrashDamage),
                Beat("Cadence IV", AttackMotion.HeavyUpheave, D.DriveDamage), Beat("Cadence V", AttackMotion.HeavyCrash, D.CrashDamage),
            };
            int i = Mathf.Clamp(beat, 1, _cadenceSteps.Length - 1);
            _cadenceSteps[i].RangeBonus = R.Has(ReshapeStep.Crescendo) ? R.CrescendoReach * i : 0f;
            return _cadenceSteps[i];
        }
        static AttackStep Beat(string name, AttackMotion motion, float damage)
            => new() { Name = name, Motion = motion, DamageMultiplier = damage, IntervalMultiplier = D.HeavyIntervalMul };

        float CadenceShare(int beat) => beat >= R.CadenceBeats - 1 ? (R.Has(ReshapeStep.Crescendo) ? R.CrescendoFinale : R.CadenceFinaleShare) : R.CadenceBeatShare;

        void TickCadence()
        {
            if (CadenceBeat > 0 && !_charging && Time.time > _cadenceLinkUntil) EndCadence();
        }

        /// <summary>The chain is over with nothing owed: it lapsed, a dash, a tap, a stun.</summary>
        void EndCadence() { CadenceBeat = 0; }

        void JudgeHeavy(float t, out bool perfect)
        {
            float open = HeavyOpen;
            if (_autoRelease)
            {
                // Lead-In let it go: full, and no verdict on a press nobody made.
                perfect = _perfectUnlanded = _brandDue = false;
                LastHeavyVerdict = HeavyVerdict.None;
                Audio.Sfx.Play(Audio.Sound.Good, transform.position, 0.5f);
                return;
            }
            perfect = t >= open && t <= open + D.PerfectWindow;
            LastHeavyVerdict = perfect ? HeavyVerdict.Perfect : t < open ? HeavyVerdict.Early : HeavyVerdict.Late;
            HeavyVerdictAt = Time.time;
            HeavyVerdictElapsed = t;
            HeavyVerdictOpen = open;
            _perfectUnlanded = _brandDue = perfect;
            if (perfect)
            {
                float note = CadenceOn ? R.CadenceNotes[Mathf.Min(CadenceBeat, R.CadenceNotes.Length - 1)] : 1f;
                Audio.Sfx.Play(Audio.Sound.Perfect, -1, transform.position, 0.8f, note: note);
                Art.Lighting.Glow.Flash(transform.position, D.PerfectFlashRadius, Color.white, D.PerfectFlashSeconds);
            }
            else Audio.Sfx.Play(Audio.Sound.Miss, transform.position, 0.7f);
        }

        /// <summary>
        /// The heavy just let go was a beat (<paramref name="contact"/>: when its blow lands): the chain goes on, ends in
        /// its finale, or breaks. Sets the gate the next press waits on.
        /// </summary>
        void CadenceReleased(bool perfect, float contact)
        {
            if (CadenceBeat == 0) _cadenceForgiven = false;
            // Second Chance: the first beat missed in a chain is only that - it waits to be played again.
            bool forgiven = !perfect && CadenceBeat > 0 && !_cadenceForgiven && R.Has(ReshapeStep.SecondChance);
            if (perfect || forgiven)
            {
                if (perfect) CadenceBeat++; else _cadenceForgiven = true;
                if (CadenceBeat >= R.CadenceBeats)
                {
                    CadenceEndedWith = CadenceBeat;
                    CadenceFinishedAt = Time.time;
                    EndCadence();   // the finale: its own swing plays out
                    if (Fx("rs_encore")) _encore = true;
                    if (!R.Has(ReshapeStep.RoundAgain)) return;
                    CadenceBeat = 1;   // Round Again: straight on into the second beat
                }
                // The next beat may start as this one lands.
                _cooldown = contact;
                _lockTimer = Mathf.Min(_lockTimer, contact);
                _cadenceLinkFrom = Time.time + contact;
                _cadenceLinkUntil = _cadenceLinkFrom + R.CadenceLinkSeconds;
                _comboTimer = Mathf.Max(_comboTimer, contact + R.CadenceLinkSeconds + 0.1f);
                return;
            }
            if (CadenceBeat == 0) return;   // no chain to break: an ordinary heavy
            CadenceEndedWith = CadenceBeat;
            CadenceBrokeAt = Time.time;
            _cooldown += R.CadenceStumble;
            EndCadence();
        }

        /// <summary>A perfect heavy reached a body: a weapon art's freeze, once a release.</summary>
        void PerfectHeavyLanded()
        {
            if (!_perfectUnlanded) return;
            _perfectUnlanded = false;
            CatchBreath();
            Hitstop.TriggerLightEnder();
        }

        /// <summary>The finale's blow: the floor cracks under it, hit or not.</summary>
        void CadenceFinale(Vector2 facing)
        {
            GroundCracks.Spawn(Arena.NearestFloor((Vector2)transform.position + facing.normalized * 1.0f, 0.3f));
            Audio.Sfx.Play(Audio.Sound.Slam, transform.position, 0.8f);
        }
    }
}
