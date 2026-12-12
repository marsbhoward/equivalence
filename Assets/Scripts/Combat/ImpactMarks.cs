using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.ImpactMarks;

namespace Convergence.Combat
{
    /// <summary>
    /// What a hit from the PLAYER leaves at the body (the user's picks, hit feedback round 1, 2026-12-07): a STAR at the
    /// point of contact, FLECKS thrown on along the blow, and CUT LINES through the target - one on a basic, two on a
    /// weapon art. Basics carry no freeze (Hitstop), so these carry the hit. Called from <see cref="DamageNumbers"/>'s
    /// listener (the same player-only gate), shown even when Fog hides the numbers.
    /// </summary>
    public static class ImpactMarks
    {
        static int _serial;

        public static void Hit(Health hp, DamageInfo info, GameObject player)
        {
            if (hp == null || info.Tick || info.Price) return;
            Vector2 body = hp.transform.position, from = player != null ? (Vector2)player.transform.position : body + Vector2.left;
            var blow = info.Knockback.sqrMagnitude > 1e-6f ? info.Knockback.normalized : (body - from).sqrMagnitude > 1e-6f ? (body - from).normalized : Vector2.right;
            int n = _serial++;
            var contact = body - blow * T.ContactInset;

            var ramp = info.Crit ? TexelFx.Gold : TexelFx.Steel;
            TexelFx.Star(contact, ramp, info.Crit ? T.CritStarRays : T.StarRays, T.StarSeconds);
            if (!info.Thrown) TexelFx.Chips(contact, ramp, blow, T.FleckSpread, T.Flecks, T.FleckSpeed, T.FleckSeconds);

            // across the blow, tipped one way or the other by the hit
            float tilt = (FireArt.Hash(n, 31, 5) > 0.5f ? 1f : -1f) * T.CutTilt;
            var across = new Vector2(-blow.y, blow.x);
            var cut = (Vector2)(Quaternion.Euler(0f, 0f, tilt * Mathf.Rad2Deg) * across);
            var side = new Vector2(-cut.y, cut.x);
            if (info.IsFinisher)
            {
                TexelFx.Cut(body + side * T.CutGap, TexelFx.Steel, cut, T.CutHalf);
                TexelFx.Cut(body - side * T.CutGap, TexelFx.Steel, cut, T.CutHalf);
            }
            else TexelFx.Cut(body, TexelFx.Steel, cut, T.CutHalf);
        }
    }
}
