using UnityEngine;
using Convergence.Core;

namespace Convergence.Combat
{
    /// <summary>
    /// A brief freeze on the player landing a hit - weight, not a combat mechanic. Hooked onto a
    /// body's own Damaged event, the same "attach a listener, keep Health ignorant" shape
    /// DamageNumbers already uses (Attach/SetPlayer/Teardown mirror it exactly, and Source
    /// identity is what decides player-driven here too).
    ///
    /// Deliberately NOT GamePause - that is a reference-counted hold for menus, indefinite until
    /// released. This is a short, self-expiring freeze timed on UNSCALED seconds (Time.timeScale
    /// is what it's setting, so it cannot measure itself with scaled time) that must not fight a
    /// menu pause: Trigger never lowers an already-zero timescale below itself, and Tick only
    /// hands timescale back to 1 when GamePause is not also holding it.
    /// </summary>
    public static class Hitstop
    {
        static GameObject _player;
        static float _remaining;
        static float _playerHitAt = -999f;   // unscaled; the player-hit freeze's cooldown
        static int _discArtFrozen = -1;      // the disc art that has had its one freeze

        /// <summary>
        /// The weapon art now (PlayerController.ArtSerial) when the player fights with DISCS, else -1 - set
        /// by GameBootstrap, so Combat stays ignorant of the player. A disc art freezes on its FIRST hit
        /// only (the user, 2026-11-18): its pair, its return and every other body it passes through are
        /// the same art, and freezing on each stuttered the game the way basics once did.
        /// </summary>
        public static System.Func<int> DiscArtNow;

        /// <summary>True while a freeze is still running - read by GamePause.Release so a screen
        /// closing under a hitstop doesn't cut it short.</summary>
        public static bool IsActive => _remaining > 0f;

        /// <summary>Set once from BuildPlayer. Null-safe elsewhere - no player means no hitstop,
        /// which is also what a torn-down run should look like.</summary>
        public static void SetPlayer(GameObject player) => _player = player;

        /// <summary>
        /// Subscribe a body to freeze on impact whenever the PLAYER hits it. Call once per Health
        /// at creation - EnemyFactory and Boss.CreateBody both do, right alongside
        /// DamageNumbers.Attach.
        /// </summary>
        public static void Attach(Health hp)
        {
            hp.Damaged += info => OnDamaged(info);
        }

        static void OnDamaged(DamageInfo info)
        {
            if (info.Amount <= 0f) return;
            if (_player == null || info.Source != _player) return;
            if (!info.IsFinisher) return;   // basics carry no hitstop - see Tuning.Hitstop
            if (info.SuppressHitstop) return;   // e.g. the katana sequence's pre-cuts
            int discArt = DiscArtNow != null ? DiscArtNow() : -1;
            if (discArt >= 0)
            {
                if (discArt == _discArtFrozen) return;   // this disc art has had its freeze
                _discArtFrozen = discArt;
            }
            Trigger(info.Crit ? Tuning.Hitstop.CritFinisherSeconds : Tuning.Hitstop.FinisherSeconds);
        }

        /// <summary>
        /// Subscribe the PLAYER's body: a blow from an enemy freezes the game (see
        /// Tuning.Hitstop.PlayerHitSeconds) - every blow since 2026-11-18, the cooldown keeping a crowd from stuttering. <paramref name="fromEnemy"/> is the ledger's own test
        /// (Exchange.RunEffects.FromEnemy), passed in so Combat stays ignorant of the ledger.
        /// </summary>
        public static void AttachPlayer(Health hp, System.Func<DamageInfo, bool> fromEnemy)
        {
            hp.Damaged += info =>
            {
                if (hp == null || info.Amount <= 0f || info.Tick || info.Price) return;
                if (fromEnemy != null && !fromEnemy(info)) return;
                if (info.Amount < hp.Max * Tuning.Hitstop.PlayerHitShare) return;
                TriggerPlayerHit(info.Source);
            };
        }

        /// <summary>The player-hit freeze and its camera kick - from AttachPlayer, and from
        /// GameBootstrap when a blow breaks the floor's last plate. Rate-limited, and never
        /// lengthens or follows straight on another freeze.</summary>
        public static void TriggerPlayerHit(GameObject source)
        {
            if (_player == null || IsActive) return;
            float now = Time.unscaledTime;
            if (now - _playerHitAt < Tuning.Hitstop.PlayerHitCooldown) return;
            _playerHitAt = now;
            Trigger(Tuning.Hitstop.PlayerHitSeconds);
            if (source != null)
            {
                Vector2 dir = _player.transform.position - source.transform.position;
                if (dir.sqrMagnitude > 0.0001f) CameraKick.Kick(dir.normalized, Tuning.Hitstop.PlayerHitKick);
            }
        }

        /// <summary>Called directly by a successful parry - it negates the hit rather than
        /// landing one, so there's no Damaged event to hook.</summary>
        public static void TriggerParry() => Trigger(Tuning.Hitstop.ParrySeconds);

        /// <summary>The light combo's last hit landed (COMBAT-DEPTH.md): a finisher's freeze, and no camera kick - the
        /// user's pick off mock ender2, 2026-12-21 (a kick toward the target snapped the picture back against the step).</summary>
        public static void TriggerLightEnder()
        {
            if (_player == null) return;
            Trigger(Tuning.Hitstop.FinisherSeconds);
        }

        /// <summary>Called by a melee clash (Combat.Clash) - two blows meeting, neither landing.</summary>
        public static void TriggerClash() => Trigger(Tuning.Clash.HitstopSeconds);

        static void Trigger(float seconds)
        {
            if (seconds <= _remaining) return;   // keep the longer freeze already running
            _remaining = seconds;
            Time.timeScale = 0f;
        }

        /// <summary>Advanced once a frame, from GameBootstrap.Update - unscaled, since this is
        /// what's driving Time.timeScale itself.</summary>
        public static void Tick()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                if (!GamePause.IsPaused) Time.timeScale = GamePause.BaseScale;   // back to bullet time, if any
            }
        }

        /// <summary>Torn down between runs so a stale freeze can't outlive the run it belongs
        /// to - the same discipline DamageNumbers.Teardown follows.</summary>
        public static void Teardown()
        {
            _player = null;
            _remaining = 0f;
            _playerHitAt = -999f;
            _discArtFrozen = -1;
            DiscArtNow = null;
        }
    }
}
