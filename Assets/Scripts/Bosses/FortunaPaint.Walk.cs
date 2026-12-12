using UnityEngine;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the walk (walk.js, signed off rounds 42-43: the strut).
        // Each foot runs a path under the hip: planted and sliding back at the ground's speed, then lifted and swung forward.
        // The knee is solved hip to ankle, bending forward; the hip drops as far as the planted feet need, so she bobs on her
        // own legs. Pose.Bob (body units, down) is the whole picture's shift - the rig moves the sprite - and the feet are
        // drawn back up by it so they stay on the floor. Standing (Pose.Walk NaN) none of this runs.

        // the strut: short steps on one line, near-straight legs, the foot skimming low, the hips swinging over the planted foot
        const float WalkL = 13f, WalkBeta = 0.6f, WalkLift = 1.0f, WalkReach = 0.997f, WalkCross = 0.85f, WalkSway = 1.15f,
                    WalkArm = 1.5f, WalkToe = 0.2f, WalkHeel = -0.08f, WalkTail = 0.16f;
        const float LegThigh = 11.0f, LegShin = 10.9f, AnkleY = -2.4f, WalkHipX = 0.4f, ToeLen = 3.4f;
        /// <summary>How far she travels in one walk cycle (two steps), in game units: one unit is 28.125 of her body units.</summary>
        public static float WalkCycleUnits => 2f * WalkL / 28.125f;

        /// <summary>One profile leg while walking: hip, knee, ankle (the ankle's x is the drawing's, 0.1 ahead), the foot's tilt
        /// (+ heel up) and the thigh's and shin's angles from straight down (+ forward).</summary>
        internal struct WalkLeg { public float Hx, Kx, Ky, Ax, Ay, Tilt, Th, Sh; }

        struct FootAt { public float Dx, Lift, Tilt; public bool Stance; }
        static FootAt FootPath(float f)
        {
            f = ((f % 1f) + 1f) % 1f;
            if (f < WalkBeta)
            {
                float u = f / WalkBeta, tilt = 0f;
                if (u < 0.15f) tilt = WalkHeel * (1f - u / 0.15f);           // the heel strikes
                if (u > 0.72f) tilt = WalkToe * Sm((u - 0.72f) / 0.28f);      // the heel peels up off the toe
                return new FootAt { Dx = WalkL * WalkBeta * (1f - 2f * u), Tilt = tilt, Stance = true };
            }
            float w = (f - WalkBeta) / (1f - WalkBeta);
            return new FootAt { Dx = WalkL * WalkBeta * (2f * Sm(w) - 1f), Lift = WalkLift * Mathf.Sin(Mathf.PI * w), Tilt = Lerp(WalkToe, WalkHeel, Sm(w)) };
        }
        /// <summary>The ankle in the world (y down): a lifted heel pivots on the toe.</summary>
        static Vector2 AnkleOf(FootAt F)
        {
            float heel = F.Tilt > 0f ? F.Tilt : 0f, k = F.Stance ? 1f : 0.5f;
            return V(F.Dx - ToeLen * (1f - Mathf.Cos(heel)) * k, AnkleY - F.Lift - ToeLen * Mathf.Sin(heel) * k);
        }
        static Vector2 RotPt(Vector2 p, Vector2 c, float a)
        {
            float dx = p.x - c.x, dy = p.y - c.y, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            return V(c.x + dx * ca - dy * sa, c.y + dx * sa + dy * ca);
        }
        /// <summary>The knee: the two-bone solution that bends forward (+x).</summary>
        static Vector2 IkFwd(Vector2 a, ref Vector2 b, float l1, float l2)
        {
            float dx = b.x - a.x, dy = b.y - a.y, m = Hyp(dx, dy), reach = l1 + l2 - 0.01f;
            if (m > reach) { b = V(a.x + dx / m * reach, a.y + dy / m * reach); dx = b.x - a.x; dy = b.y - a.y; m = reach; }
            float ca = (l1 * l1 + m * m - l2 * l2) / (2f * l1 * m), bs = Mathf.Atan2(dy, dx), o = Mathf.Acos(Cl(ca, -1f, 1f));
            var e1 = V(a.x + Mathf.Cos(bs + o) * l1, a.y + Mathf.Sin(bs + o) * l1); var e2 = V(a.x + Mathf.Cos(bs - o) * l1, a.y + Mathf.Sin(bs - o) * l1);
            return e1.x > e2.x ? e1 : e2;
        }

        static bool Walking(Pose P) => !float.IsNaN(P.Walk);

        /// <summary>The walk's pose for a view: the bob, the arms' swing, and the legs (the profile's own legs, or the face-on
        /// and back hips, knees and feet). The mock's walkPose.</summary>
        static void WalkPose(Pose P, View view)
        {
            float ph = P.Walk;
            FootAt F0 = FootPath(ph), F1 = FootPath(ph + 0.5f);
            float R = WalkReach * (LegThigh + LegShin), hipY = -99f;
            foreach (var f in new[] { F0, F1 })
            {
                var a = AnkleOf(f);
                if (f.Stance || f.Tilt > 0f && a.y > AnkleY - 1f) hipY = Mathf.Max(hipY, a.y - Mathf.Sqrt(Mathf.Max(0f, R * R - a.x * a.x)));
            }
            float bob = hipY + 24.2f; P.Bob = bob;
            P.Asw = new[] { -F0.Dx / (WalkL * WalkBeta), -F1.Dx / (WalkL * WalkBeta) };   // each arm swings against its own side's leg
            if (view == View.Right || view == View.Left)
            {
                P.Wl = new WalkLeg[2];
                var Fs = new[] { F0, F1 };
                for (int i = 0; i < 2; i++)
                {
                    var a = AnkleOf(Fs[i]); var A = V(WalkHipX + a.x, a.y - bob);   // the figure's coordinates: the hip at -24.2
                    var k = IkFwd(V(WalkHipX, -24.2f), ref A, LegThigh, LegShin);
                    P.Wl[i] = new WalkLeg { Hx = WalkHipX, Kx = k.x, Ky = k.y, Ax = A.x + 0.1f, Ay = A.y, Tilt = Fs[i].Tilt,
                        Th = Mathf.Atan2(k.x - WalkHipX, k.y + 24.2f), Sh = Mathf.Atan2(A.x - k.x, A.y - k.y) };
                }
                return;
            }
            // face on (toward us) and from behind (away): ahead of her is down the screen face on, up it from behind; a planted
            // foot moves with the floor (0.4 of it: more stretches the shin); the strut lands the feet on one line
            float persp = view == View.Front ? 0.4f : -0.4f, hipX = -WalkSway * Mathf.Cos(2f * Mathf.PI * (ph - 0.3f));
            P.HipX = hipX;
            P.Hip = new[] { V(-3.9f * Hp + hipX, -24f), V(3.9f * Hp + hipX, -24f) };
            var F = new[] { F0, F1 };
            P.Foot = new Vector2[2]; P.Knee = new Vector2[2];
            for (int i = 0; i < 2; i++)
            {
                float sd = i == 0 ? -1f : 1f;
                P.Foot[i] = V(sd * Lerp(2.9f, 0.7f, WalkCross) * Hp + hipX * 0.25f, -1f - bob - F[i].Lift - (F[i].Tilt > 0f ? 0.6f * F[i].Tilt : 0f) + persp * F[i].Dx);
                P.Knee[i] = V(Lerp(P.Hip[i].x, P.Foot[i].x, 0.55f) + sd * 0.3f, -13.1f - bob * 0.5f - F[i].Lift * 0.45f + persp * F[i].Dx * 0.55f);
            }
        }

        /// <summary>The profile leg's tube for a walking leg: the standing tube's six points laid along the turned thigh and shin.</summary>
        static Vector3[] SideChain(WalkLeg W)
        {
            Vector2 H = V(W.Hx, -24.2f), K = V(W.Kx, W.Ky), A = V(W.Ax - 0.1f, W.Ay);
            Vector2 nT = V(Mathf.Cos(W.Th), -Mathf.Sin(W.Th)), nS = V(Mathf.Cos(W.Sh), -Mathf.Sin(W.Sh));   // forward across each bone
            Vector3 At(Vector2 a, Vector2 b, float t, Vector2 n, float o, float r) => V3(Lerp(a.x, b.x, t) + n.x * o, Lerp(a.y, b.y, t) + n.y * o, r);
            return new[] { V3(H.x, H.y, 3.6f * Limb), At(H, K, 0.45f, nT, 0.4f, 2.4f * Limb), V3(K.x + nS.x * 0.1f, K.y + nS.y * 0.1f, 1.6f * Limb),
                At(K, A, 0.278f, nS, -0.25f, 1.85f * Limb), At(K, A, 0.713f, nS, 0.1f, 1.2f * Limb), V3(A.x, A.y, 0.85f * Limb) };
        }
        /// <summary>A strap round the walking thigh at standing height y0, square across the bone: the two ends, the centre.</summary>
        static Vector2[] ThighBand(WalkLeg W, float y0)
        {
            float t = Cl01((y0 + 24.2f) / (W.Ky + 24.2f)), w = 2.4f * Limb + 0.2f;
            var c = V(Lerp(W.Hx, W.Kx, t), Lerp(-24.2f, W.Ky, t)); var ax = V(Mathf.Cos(W.Th), -Mathf.Sin(W.Th));
            return new[] { V(c.x - ax.x * w, c.y - ax.y * w), V(c.x + ax.x * w, c.y + ax.y * w), c };
        }
        /// <summary>The knee cop turned with the knee (half the bend).</summary>
        static Vector2[] CopXf(Vector2[] poly, WalkLeg? W)
        {
            if (W == null) return poly;
            var w = W.Value; var r = new Vector2[poly.Length];
            for (int i = 0; i < poly.Length; i++) r[i] = RotPt(poly[i], V(w.Kx, w.Ky), -(w.Th + w.Sh) / 2f);
            return r;
        }
        /// <summary>The foot's polygon (drawn at the walking ankle's x, the standing floor height) lifted to the ankle and tilted.</summary>
        static Vector2[] FootXf(Vector2[] fp, WalkLeg? W)
        {
            if (W == null) return fp;
            var w = W.Value; var r = new Vector2[fp.Length];
            for (int i = 0; i < fp.Length; i++) r[i] = RotPt(V(fp[i].x, fp[i].y - AnkleY + w.Ay), V(w.Ax - 0.1f, w.Ay), w.Tilt);
            return r;
        }
        static WalkLeg? WalkLegOf(Pose P, int i) => P.Wl != null ? P.Wl[i] : (WalkLeg?)null;
    }
}
