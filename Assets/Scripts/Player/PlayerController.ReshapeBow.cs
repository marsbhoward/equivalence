using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using D = Convergence.Core.Tuning.CombatDepth;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Player
{
    /// <summary>
    /// THE BOW'S RESHAPES (EXCHANGE-DEPTH.md 19), rough. Their numbers: Tuning.ReshapeDiscBow. What they show on the floor: ReshapeGround.
    ///   PLANTED         each shot comes quicker while the feet stay put.
    ///   WEAK SIDE       one side of the target glows; a shot from there hits far harder, and the glow moves.
    ///   ON THE BEAT     a ring closes on the player; pressed as it touches, each shot hits harder than the last.
    ///   COUNTED ARROWS  six, each worth two, lying where they fall (Combat.FallenArrow) until they are walked over.
    ///   FUSE            the full draw sticks in a body and goes off later (Combat.ArrowFuse); lights on it make it bigger.
    ///   GATE            the full draw stands a gate of light (Combat.ArrowGate); arrows through it hit twice as hard.
    ///   NERVE           the full draw hits harder, and throws further, the nearer its target is at the loose.
    /// </summary>
    public partial class PlayerController
    {
        bool BowShaped => DepthActive && Weapon == Art.Gear.WeaponClass.Bow;
        bool PlantedOn => BowShaped && R.Light == LightReshape.Planted;
        bool WeakOn => BowShaped && R.Light == LightReshape.WeakSide;
        public bool BeatOn => BowShaped && R.Light == LightReshape.OnTheBeat;
        public bool CountedOn => BowShaped && R.Light == LightReshape.CountedArrows;
        bool FuseOn => BowShaped && R.Heavy == HeavyReshape.Fuse;
        public bool GateOn => BowShaped && R.Heavy == HeavyReshape.Gate;
        public bool NerveOn => BowShaped && R.Heavy == HeavyReshape.Nerve;

        // ------------------------------------------------------------------ Planted

        int _planted;
        public float Planted01 => PlantedOn ? _planted / (float)(R.PlantedTime.Length - 1) : 0f;

        // ------------------------------------------------------------------ Weak Side

        Health _weakOf;
        float _weakAt;   // degrees, from the target
        int _weakSeed;
        /// <summary>The body that glows, and on which side of it (degrees).</summary>
        public Health WeakBody => WeakOn && _weakOf != null && !_weakOf.IsDead ? _weakOf : null;
        public float WeakAngle => _weakAt;
        public bool OnWeakSide => WeakBody != null && Mathf.Abs(Mathf.DeltaAngle(_weakAt, AngleFrom(_weakOf))) <= R.WeakHalf;

        float AngleFrom(Health hp)
        {
            var d = (Vector2)transform.position - (Vector2)hp.transform.position;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        /// <summary>The glow goes to another side: somewhere the player could stand, a fair way round from here.</summary>
        void TurnWeakSide(Health hp)
        {
            _weakOf = hp;
            float now = AngleFrom(hp);
            for (int i = 0; i < 8; i++)
            {
                _weakSeed++;
                float k = Mathf.Repeat(_weakSeed * 0.618034f, 1f), way = Mathf.Repeat(_weakSeed * 0.414214f, 1f) < 0.5f ? -1f : 1f;
                _weakAt = now + way * Mathf.Lerp(R.WeakTurnMin, R.WeakTurnMax, k);
                var a = _weakAt * Mathf.Deg2Rad;
                if (Arena.OnFloor((Vector2)hp.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.8f, 0.3f)) return;
            }
        }

        // ------------------------------------------------------------------ On the Beat

        float _beatFrom = -1f, _beatPressAt = -9f, _beatOwed = 1f;
        int _beats, _beatLast;
        public int Beats => _beats;
        /// <summary>0 as the ring sets out, 1 as it touches. -1: nobody near to shoot.</summary>
        public float Beat01 => BeatOn && _beatFrom >= 0f ? Mathf.Repeat((Time.time - _beatFrom) / R.BeatSeconds, 1f) : -1f;
        public float BeatSaidAt { get; private set; } = -9f;
        public bool BeatSaidGood { get; private set; }

        void TickBeat(bool tapped)
        {
            if (!BeatOn) { _beatFrom = -1f; _beats = 0; return; }
            var t = Targeting != null ? Targeting.Target : null;
            if (t == null || t.IsDead)
            {
                if (_beatFrom >= 0f && Time.time > _beatPressAt + 3f) { _beatFrom = -1f; _beats = 0; }
                if (_beatFrom < 0f) return;
            }
            else if (_beatFrom < 0f) { _beatFrom = Time.time; _beatLast = 0; }
            float at = (Time.time - _beatFrom) / R.BeatSeconds;
            int nearest = Mathf.RoundToInt(at);
            float off = Mathf.Abs(at - nearest) * R.BeatSeconds;
            // Gone by with no press: the string is over. A heavy drawing holds it.
            if (_charging || _cooldown > R.BeatSeconds) _beatLast = Mathf.Max(_beatLast, nearest);
            if (_beats > 0 && at > _beatLast + 1 + R.BeatWindow / R.BeatSeconds) _beats = 0;
            if (!tapped) return;
            _beatPressAt = Time.time;
            bool good = nearest >= 1 && off <= R.BeatWindow && nearest != _beatLast;
            if (good) { _beats = _beatLast == nearest - 1 || _beats == 0 ? _beats + 1 : 1; _beatLast = nearest; }
            else _beats = 0;
            BeatSaidAt = Time.time;
            BeatSaidGood = good;
            _beatOwed = good ? 1f + R.BeatStep * Mathf.Min(_beats - 1, R.BeatMost) : R.BeatOff;
            if (good) Audio.Sfx.Play(Audio.Sound.Perfect, -1, transform.position, 0.45f, note: R.CadenceNotes[Mathf.Min(_beats - 1, R.CadenceNotes.Length - 1)]);
        }

        // ------------------------------------------------------------------ Counted Arrows

        int _spent, _arrowSeed;
        public int Quiver => Mathf.Max(0, R.CountedArrows - _spent);
        public float QuiverDryAt { get; private set; } = -9f;

        public void ArrowFetched(Vector2 at)
        {
            _spent = Mathf.Max(0, _spent - 1);
            TexelFx.Glint(at, TexelFx.Gold, 5, 0.14f);
            Audio.Sfx.Play(Audio.Sound.Pickup, at, 0.35f);
        }

        // ------------------------------------------------------------------ the shots

        /// <summary>The bow has nothing to loose (Counted Arrows).</summary>
        bool BowEmpty
        {
            get
            {
                if (!CountedOn || Quiver > 0) return false;
                QuiverDryAt = Time.time;
                Audio.Sfx.Play(Audio.Sound.Miss, transform.position, 0.5f);
                return true;
            }
        }

        float BowPace()
        {
            if (PlantedOn) return 1f / R.PlantedTime[Mathf.Clamp(_planted, 0, R.PlantedTime.Length - 1)];
            // The shot has to be over within its beat.
            if (BeatOn) return Mathf.Max(1f, AttackMotions.CooldownFor(CurrentInterval) / (R.BeatSeconds * 0.82f));
            return 1f;
        }

        /// <summary>A light of the bow's has begun (DepthLightStarted): what its landing is worth to the meter.</summary>
        void BowLightBegun()
        {
            if (!PlantedOn) return;
            _lightShare *= R.PlantedTime[Mathf.Clamp(_planted, 0, R.PlantedTime.Length - 1)];
            _planted = Mathf.Min(_planted + 1, R.PlantedTime.Length - 1);
        }

        /// <summary>What a reshaped light's arrow is worth, read as it leaves.</summary>
        float BowLightWorth(Health target)
        {
            if (PlantedOn) return R.PlantedShare;
            if (CountedOn) return R.CountedShare;
            if (BeatOn) return _beatOwed;
            if (WeakOn)
            {
                if (_weakOf != target) TurnWeakSide(target);
                if (!OnWeakSide) return R.WeakElse;
                TurnWeakSide(target);
                Audio.Sfx.Play(Audio.Sound.Good, transform.position, 0.6f);
                _strongShot = true;
                return R.WeakShare;
            }
            return 1f;
        }
        bool _strongShot;

        /// <summary>An arrow of the player's own is away: 1 a light, 2 the full draw.</summary>
        void ShapeArrow(ThrownArrow arrow, int feed)
        {
            if (!BowShaped || feed == 0) return;
            arrow.Gated = GateOn;
            if (feed == 1)
            {
                if (_strongShot || BeatOn && _beatOwed > 1.5f) { arrow.transform.localScale *= 1.25f; arrow.Tint = new Color(1f, 0.86f, 0.42f); }
                _strongShot = false;
                if (FuseOn) arrow.OnHit += (hp, _) => ArrowFuse.On(hp)?.Add();
                if (CountedOn)
                {
                    _spent++;
                    int seed = ++_arrowSeed;
                    arrow.Ended = (at, along) => { if (this != null && CountedOn) FallenArrow.Drop(transform, ArrowSprite, at, along, seed); };
                }
                return;
            }
            if (NerveOn) { arrow.Flat(); arrow.Knockback = R.NerveThrow * _nerve * _nerve; }
            if (FuseOn)
            {
                float worth = _fuseWorth;
                arrow.OnHit += (hp, _) => ArrowFuse.Stick(hp, ArrowSprite, arrow.Heading, worth, FuseBlast);
            }
        }

        // ------------------------------------------------------------------ the full draws

        float _nerve, _fuseWorth;

        /// <summary>How near the target is, 0 (far) to 1 (as near as counts).</summary>
        public float Nerve01
        {
            get
            {
                var t = Targeting != null ? Targeting.Target : null;
                return t == null || t.IsDead ? 0f : Mathf.InverseLerp(R.NerveFar, R.NerveNear, Vector2.Distance(t.transform.position, transform.position));
            }
        }

        /// <summary>The full draw let go (LooseHeavyArrow): its share, or false when no arrow goes at anyone.</summary>
        bool ShapeDraw(float t, ref float mul)
        {
            if (GateOn) { StandGate(t); return false; }
            if (NerveOn) { _nerve = Nerve01; mul *= Mathf.Lerp(R.NerveLeast, R.NerveMost, _nerve); }
            if (FuseOn) { _fuseWorth = (_chargeSecond ? D.HeavySecondDamage : D.HeavyFirstDamage) * BowShotWorth() * mul * R.FuseBlast; mul *= R.FuseHit; }
            return true;
        }

        void StandGate(float t)
        {
            Vector2 me = transform.position, dir = Facing.normalized;
            float far = Mathf.Lerp(R.GateNear, R.GateFar, Mathf.Clamp01(t / HeavyOpen));
            var target = Targeting != null ? Targeting.Target : null;
            if (target != null && !target.IsDead)
            {
                var to = (Vector2)target.transform.position - me;
                dir = to.normalized;
                far = Mathf.Min(far, Mathf.Max(0.7f, to.magnitude * R.GateShare));
            }
            _cooldown = D.BowLooseRecovery;
            HeavySpent();
            var from = Rig?.LooseArrow() ?? me;
            GetComponent<HiveLoose>()?.Release(null);
            var at = Arena.Clamp(me + dir * far, 0.4f);
            if (Effects != null && !Effects.OnSwing(false)) return;
            BowFlight.Fly(from, at, R.GateSpeed, ArrowSprite, p =>
            {
                ArrowGate.Stand(p, dir);
                Audio.Sfx.Play(Audio.Sound.Place, p, 0.7f);
            });
        }

        void FuseBlast(ArrowFuse f, Vector2 at)
        {
            if (Health == null || Health.IsDead) return;
            float worth = f.Worth + R.FuseLight * BowShotWorth() * f.Lights;
            var ramp = TexelFx.RampOf(ElementInfo.Tint(Resource?.Element ?? ElementType.Fire));
            TexelFx.Shock(at, TexelFx.Gold, TexelFx.Stone, f.Radius);
            TexelFx.Ring(at, ramp, 0.2f, f.Radius, 0.3f);
            Audio.Sfx.Play(Audio.Sound.Explosion, at, 0.8f);
            Hitstop.TriggerLightEnder();
            int n = 0;
            foreach (var hp in PlacedDisc.Bodies(at, f.Radius)) ShapedHit(hp, at, worth, (Vector2)hp.transform.position - at, n++ == 0, false, true);
        }

        // ------------------------------------------------------------------ all of them

        void TickBowShapes(bool tapped)
        {
            if (!BowShaped) { _planted = _beats = 0; _beatFrom = -1f; return; }
            if (IsMoving || Dashing) _planted = 0;
            else if (_planted > 0 && _comboTimer <= 0f) _planted = 0;
            TickBeat(tapped);
            if (WeakOn)
            {
                var t = Targeting != null ? Targeting.Target : null;
                if (t != null && !t.IsDead && t != _weakOf) TurnWeakSide(t);
            }
        }

        /// <summary>A new floor: a full quiver, no gate, nothing burning.</summary>
        void ForgetBowShapes()
        {
            _spent = _planted = _beats = 0;
            _weakOf = null;
            foreach (var a in FallenArrow.All.ToArray()) Destroy(a.gameObject);
            foreach (var f in ArrowFuse.All.ToArray()) f.Gone();
            ArrowGate.Close();
        }
    }
}
