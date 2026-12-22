using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Enemies
{
    /// <summary>
    /// WHEN an enemy gives ground (COMBAT-DEPTH.md, "Enemies answer it"; Tuning.CombatDepth.Retreat*): from band 2
    /// when its last armour bar breaks, from band 3 also after two flinches in a row. <see cref="EnemyRetreat"/> is
    /// the step itself. Every body here is an ordinary enemy or an elite - bosses are not EnemyControllers.
    /// </summary>
    public partial class EnemyController
    {
        EnemyRetreat _retreat;
        EnemyArmor _armour;
        [SerializeField] bool _hadArmour;
        [SerializeField] int _flinchRun;
        [SerializeField] float _flinchedAt = -10f, _stepDueUntil = -10f;

        public bool SteppingBack => _retreat != null && _retreat.Active;

        bool StepsBackFrom(int band) => Tuning.CombatDepth.On && AtBand(band) && EnemyRetreat.Has(Kind);

        /// <summary>Sees the last bar go. Watched rather than told, so whatever spent it - a blow, a burn, the ledger's
        /// Maturation - counts, and the hit's own flinch has already landed.</summary>
        void WatchArmour()
        {
            if (_armour == null) _armour = GetComponent<EnemyArmor>();
            if (_armour == null) return;
            bool has = _armour.Current > 0f;
            if (_hadArmour && !has && StepsBackFrom(Tuning.CombatDepth.RetreatFromBand)) StepDue();
            _hadArmour = has;
        }

        void StepDue()
        {
            _flinchRun = 0;
            _stepDueUntil = Time.time + Tuning.CombatDepth.RetreatDueSeconds;
        }

        /// <summary>It flinched (Flinch): a step under way stops there, and from band 3 the second in a row makes it give
        /// ground once it has reeled.</summary>
        void StepBackFlinched()
        {
            if (SteppingBack) _retreat.Stop();
            if (!StepsBackFrom(Tuning.CombatDepth.RetreatFlinchFromBand)) return;
            float since = Time.time - _flinchedAt;
            if (since < Tuning.CombatDepth.RetreatFlinchGap) return;
            _flinchRun = since <= Tuning.CombatDepth.RetreatFlinchWindow ? _flinchRun + 1 : 1;
            _flinchedAt = Time.time;
            if (_flinchRun >= Tuning.CombatDepth.RetreatFlinches) StepDue();
        }

        /// <summary>Starts a step that is due, and says whether one is under way (nothing else is acted on).</summary>
        bool TickStepBack()
        {
            if (!SteppingBack)
            {
                if (Time.time >= _stepDueUntil) return false;
                if (_unaware || _gated || _droppingTier || (_status && _status.MoveMultiplier <= 0.01f)) return false;
                if (Kind == EnemyKind.Maelstrom && _maelPhase != MaelstromPhase.Surface) return false;
                StepBack(Tuning.CombatDepth.RetreatDistance, Tuning.CombatDepth.RetreatPause);
            }
            // A second whirlpool already marked keeps its time.
            if (Kind == EnemyKind.Maelstrom) TickMaelstromSecond(Time.deltaTime);
            CallCover();
            return SteppingBack;
        }

        /// <summary>Whatever it was winding up is dropped and it gives ground, its kind's way.</summary>
        public void StepBack(float distance, float pause)
        {
            if (_target == null || _health == null || _health.IsDead) return;
            _stepDueUntil = -10f;
            EndAttack();
            _covered = false;
            _retreat = EnemyRetreat.Begin(this, _target.position, distance, pause);
        }

        /// <summary>Each kind's attack ended where it stands, and its turn given back. Shots already loosed still fly.</summary>
        void EndAttack()
        {
            CancelTelegraph();
            _coverUntil = -10f;
            ReleaseToken(0f);
            _lungeTimer = 0f;
            switch (Kind)
            {
                case EnemyKind.Chaser: CancelInvoke(nameof(Riposte)); RiposteDueAt = -10f; break;
                case EnemyKind.Dasher: _dasherPhase = DasherPhase.Approach; _dasherPhaseTimer = 0f; break;
                case EnemyKind.Mortar: EndMortarAction(); break;
                case EnemyKind.Bomb: _bombShotsLeft = 0; _bombSpent = 0f; break;
            }
        }
    }
}
