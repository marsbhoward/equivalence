using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Hazards;

namespace Convergence.Enemies
{
    /// <summary>
    /// COVER FIRE (COMBAT-DEPTH.md, "Enemies answer it"; Tuning.CombatDepth.Cover*; the user's picks, round cover1,
    /// 2026-12-22): from band 3, while one enemy steps back, the nearest ranged one that is free puts a single shot into
    /// the GAP the player would chase through - its own attack with its own tell, on a turn from the shared pool, at
    /// most one every CoverEvery seconds in a room. Three kinds can: the Stinger's bolt, the Salamander's shell, the
    /// Heart's cross shot (the Eye's beam is always on, so it has nothing to add).
    /// </summary>
    public partial class EnemyController
    {
        [SerializeField] Vector2 _coverAt;
        [SerializeField] float _coverUntil = -10f;
        /// <summary>The attack being wound up goes into the gap (<see cref="_coverAt"/>), not at the player.</summary>
        bool CoverShot => Time.time < _coverUntil;

        /// <summary>This step back has had its cover (or was refused it): asked for only while the step lasts.</summary>
        [SerializeField] bool _covered;
        // When cover was last given, by anyone. A reload resets it to the past, which only lets one come early.
        static float _lastCover = -10f;

        public static bool Covers(EnemyKind kind) => kind is EnemyKind.Ranged or EnemyKind.Mortar or EnemyKind.Bomb;

        /// <summary>Asked every frame of a step back until someone shoots for it - a turn may come free part way.</summary>
        void CallCover()
        {
            if (_covered || !SteppingBack || !Tuning.CombatDepth.On || !AtBand(Tuning.CombatDepth.CoverFromBand) || _target == null) return;
            // A last cover in the FUTURE is a stale static from before Time restarted - ignored.
            if (_lastCover <= Time.time && Time.time - _lastCover < Tuning.CombatDepth.CoverEvery) return;

            Vector2 land = _retreat.Landing, toPlayer = (Vector2)_target.position - land;
            Vector2 gap = Arena.Clamp(land + toPlayer.normalized * Mathf.Min(Tuning.CombatDepth.CoverGapFromAlly, toPlayer.magnitude), 0.3f);
            EnemyController best = null;
            float near = float.MaxValue;
            foreach (var e in EnemyRegistry.All)
            {
                if (e == null || e == this) continue;
                float d = Vector2.Distance(e.transform.position, gap);
                if (d < near && e.CanCover(gap, d)) { near = d; best = e; }
            }
            if (best == null || !best.CoverInto(gap)) return;
            _covered = true;
            _lastCover = Time.time;
        }

        /// <summary>Free to shoot, and able to reach <paramref name="gap"/>: never cut short of a rest it owes the player,
        /// never a Dross, never one of the two lit-fuse or mid-attack states.</summary>
        bool CanCover(Vector2 gap, float dist)
        {
            if (!Covers(Kind) || Dross || _health == null || _health.IsDead || Damage <= 0f) return false;
            if (_unaware || _startle > 0f || Flinched || SteppingBack || Recovering || _fellIn || _droppingTier || _telegraphTimer > 0f) return false;
            if (dist < Tuning.CombatDepth.CoverMinRange) return false;
            if (Kind == EnemyKind.Mortar) return !MortarPlanted && dist <= AttackRange;   // lobbed: over a column, over a wall
            if (Kind == EnemyKind.Bomb && (BombCritical || _bombShotsLeft > 0 || _crossThrowsLeft > 0 || _bombSpent > 0f
                                           || dist > Tuning.Enemy.BombCrossRange)) return false;
            if (Kind == EnemyKind.Ranged && dist > AttackRange) return false;
            return HazardQuery.Query(transform.position, gap, gameObject, _target != null ? _target.gameObject : null)
                is not (SightResult.Blocked or SightResult.Nulled);
        }

        /// <summary>Begin the shot into the gap, if a turn is free.</summary>
        bool CoverInto(Vector2 gap)
        {
            if (!TryTakeToken()) return false;
            _coverAt = gap;
            _coverUntil = Time.time + 1f;   // read as the wind-up begins; set to its length below
            switch (Kind)
            {
                case EnemyKind.Ranged: BeginTelegraph(); break;
                case EnemyKind.Mortar: BeginMortarWindup(MortarAction.Lob, TelegraphDuration); break;
                case EnemyKind.Bomb: BeginBombGather(cross: true); break;
            }
            _coverUntil = Time.time + _telegraphTimer + 0.3f;
            return true;
        }
    }
}
