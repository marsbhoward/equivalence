using UnityEngine;
using Convergence.Combat;

namespace Convergence.Art.Gear
{
    // A ROLL OR FLIP ALONG THE LINE OF TRAVEL (the user's pick off mock round angle1, 2026-12-21, for the bow's roll,
    // its light backflip and Disengage's; COMBAT-DEPTH.md). They turned the figure flat in the picture, which is right
    // with the target to the side and a cartwheel with it above or below. Here the body pitches over the ground line
    // it faces along: its long axis is swung in 3D and drawn as the camera sees it, so it shortens going toward or
    // away from the camera, points down when it is upside down, and shows its other side there. Aimed level it is
    // exactly the flat turn.
    public partial class PrimitiveCharacterRig
    {
        /// <summary>Testing: false turns rolls and flips flat in the picture, as before.</summary>
        [System.NonSerialized] public bool Tumbles = true;

        /// <summary>How long the ground draws against the height, up and down the screen.</summary>
        const float TumbleGround = 0.6f;
        /// <summary>The shortest the figure draws end-on, the roll's own tuck included: a ball, never a line.</summary>
        const float TumbleShortest = 0.5f;

        float _tumbleZ, _tumbleLength = 1f;

        bool Tumbling => Tumbles && _aimViews && _strikeAimSet && _attackTimer > 0f && _attackHold <= 0f
                         && (_motion == AttackMotion.BowRoll || _motion == AttackMotion.FlipDraw);

        void TumbleTurning(float k)
        {
            Vector2 f = _strikeAim.normalized;
            float a = (_motion == AttackMotion.BowRoll ? BowRollDegrees(k) : -FlipDegrees(k)) * Mathf.Deg2Rad;
            float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            var axis = new Vector2(sin * f.x, cos + sin * f.y * TumbleGround);
            _tumbleLength = Mathf.Clamp(axis.magnitude, Mathf.Min(1f, TumbleShortest / BowRollSquash), 1f);
            if (axis.sqrMagnitude > 1e-4f) _tumbleZ = Mathf.Atan2(-axis.x, axis.y) * Mathf.Rad2Deg;
            // Which side of the body the camera sees, against the side it saw standing.
            bool other = Mathf.Abs(f.y) > 0.25f && f.y * (sin * TumbleGround + cos * f.y) < 0f;
            TurnBy(0f);                       // the mirror and the lean from the true aim
            if (!other) return;
            _aimAngle = Mathf.Atan2(-f.y, f.x) * Mathf.Rad2Deg;
            if (!_scriptedAway && _facingAway != -f.y > 0f) ApplyFacingAway(-f.y > 0f);
        }
    }
}
