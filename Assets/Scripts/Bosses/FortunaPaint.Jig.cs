using UnityEngine;
using T = Convergence.Core.Tuning.Fortuna;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the bust on its springs (jig.js, round 22; bouncy signed
        // off round 23). Each side a damped spring hung from the chest: the body's acceleration throws it, it lags, overshoots
        // and settles. The sides' frequencies differ a little so they never move as one block. Body units, y down.

        /// <summary>One side's spring: its offset and speed, across and down.</summary>
        public struct JigState { public float Ox, Vx, Oy, Vy; }

        /// <summary>One integration step: <paramref name="ax"/>, <paramref name="ay"/> the body's acceleration (units/s²).</summary>
        public static void JigStep(ref JigState q, int s, float ax, float ay, float dt)
        {
            float w = 2f * Mathf.PI * T.JigHz * (1f + s * T.JigSpread);
            q.Vx += (-w * w * q.Ox - 2f * T.JigDamp * w * q.Vx - T.JigThrow * T.JigSideThrow * ax) * dt; q.Ox += q.Vx * dt;
            q.Vy += (-w * w * q.Oy - 2f * T.JigDamp * w * q.Vy - T.JigThrow * ay) * dt; q.Oy += q.Vy * dt;
            q.Ox = Mathf.Clamp(q.Ox, -T.JigMaxX, T.JigMaxX); q.Oy = Mathf.Clamp(q.Oy, -T.JigMaxY, T.JigMaxY);
        }
        /// <summary>A sudden change of the body's speed across (units/s): the spring's share of it, at once.</summary>
        public static void JigKick(ref JigState q, float dvx) => q.Vx -= T.JigThrow * T.JigSideThrow * dvx;

        /// <summary>The offsets the painter draws (<see cref="Pose.Jig"/>): across, down, and the squash of the drop.</summary>
        public static Vector3 JigOffset(JigState q) => new(q.Ox, q.Oy, q.Oy * T.JigSquash);

        // the walk's own bounce: the spring's steady state round the cycle, thrown by the bob of her steps at her walking pace
        const int WalkJigSamples = 64;
        static JigState[] _walkJig;   // [sample * 2 + side]
        static void BakeWalkJig()
        {
            float period = WalkCycleUnits / T.WalkSpeed, dt = T.JigDt;
            int n = Mathf.Max(8, Mathf.RoundToInt(period / dt)); dt = period / n;
            var Y = new float[n];
            for (int i = 0; i < n; i++) { var P = new Pose { Walk = i / (float)n }; WalkPose(P, View.Front); Y[i] = P.Bob; }
            var q = new JigState[2]; var o = new JigState[WalkJigSamples * 2];
            for (int lap = 0; lap < 6; lap++)   // laps to settle into the cycle's steady state; the last is kept
            {
                int next = 0;
                for (int i = 0; i < n; i++)
                {
                    float ay = (Y[(i + 1) % n] - 2f * Y[i] + Y[(i - 1 + n) % n]) / (dt * dt);
                    for (int s = 0; s < 2; s++) JigStep(ref q[s], s == 0 ? -1 : 1, 0f, ay, dt);
                    while (lap == 5 && next < WalkJigSamples && next * n <= i * WalkJigSamples) { o[next * 2] = q[0]; o[next * 2 + 1] = q[1]; next++; }
                }
            }
            _walkJig = o;
        }
        /// <summary>The spring's state at a point of the walk cycle (0..1), each side.</summary>
        public static JigState WalkJig(float phase, int side)
        {
            if (_walkJig == null) BakeWalkJig();
            int k = Mathf.FloorToInt(Mathf.Repeat(phase, 1f) * WalkJigSamples) % WalkJigSamples;
            return _walkJig[k * 2 + (side < 0 ? 0 : 1)];
        }
        /// <summary>The walk's offsets at a point of the cycle, for a walk frame.</summary>
        public static Vector3[] WalkJigOffsets(float phase) => new[] { JigOffset(WalkJig(phase, -1)), JigOffset(WalkJig(phase, 1)) };
    }
}
