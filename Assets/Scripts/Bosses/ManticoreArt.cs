using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Manticore;

namespace Convergence.Bosses
{
    /// <summary>How the Manticore stands in one drawn frame: the look page's pose, plus the gait's phase.</summary>
    public struct ManticorePose
    {
        public enum Legs { Walk, Crouch, Gallop, Slump, Rear, Stand }
        public float Tilt, Drop, HeadX, HeadY, HeadTilt, Wing, Tail, Mouth, Phase;
        public Legs Gait;
        public bool Closed;   // eyes shut (stunned): drawn by the overlay as crosses

        public static ManticorePose Of(Legs gait, float tilt, float drop, float hx, float hy, float ht, float wing, float tail, float mouth, float phase = 0f)
            => new() { Gait = gait, Tilt = tilt, Drop = drop, HeadX = hx, HeadY = hy, HeadTilt = ht, Wing = wing, Tail = tail, Mouth = mouth, Phase = phase };
    }

    /// <summary>
    /// The Manticore drawn - LOOK 2 as signed off (2026-12-04): a lion's face, ash pelt, a black spiky mane swept
    /// back, ram's horns curled behind the eye, a pale scar across the eye, black chitin tail with a bone sting and a
    /// bead of venom, leather wings. A port of the look page's painter (BOSSES-PLANNED.md, look URL), at its density
    /// (<see cref="Tuning.Manticore.Ppu"/>): rounded shapes shaded from the upper left in four-step ramps, short fur
    /// strokes, a dark outline. Drawn facing right; the view flips it. The eyes are NOT painted here - they are the
    /// charge's tell and change every step, so the overlay draws them at <see cref="Painted.Eye"/>.
    /// </summary>
    public static class ManticorePainter
    {
        public const int FW = 400, FH = 330, Foot = 22;
        const float U = T.Ppu;
        static readonly float OX = FW * 0.55f, OY = FH - Foot;

        public struct Painted { public Sprite Sprite; public Vector2 Eye; }

        static Color32 Hex(string h) => new(System.Convert.ToByte(h.Substring(0, 2), 16), System.Convert.ToByte(h.Substring(2, 2), 16), System.Convert.ToByte(h.Substring(4, 2), 16), 255);
        static Color32[] Ramp(params string[] hs) { var r = new Color32[hs.Length]; for (int i = 0; i < hs.Length; i++) r[i] = Hex(hs[i]); return r; }

        static readonly Color32[] Pelt = Ramp("8a8478", "5c574f", "3a3631", "1f1c1a");
        static readonly Color32[] Mane = Ramp("3c3a40", "26252a", "18171b", "0c0b0e");
        static readonly Color32[] Chitin = Ramp("5a6478", "343a48", "1e222c", "0e1016");
        static readonly Color32[] Bone = Ramp("efe6d2", "cfc3a8", "a39678", "6e634c");
        static readonly Color32[] Leather = Ramp("6e4a44", "533632", "3a2422", "231514");
        static readonly Color32[] Horn = Ramp("dcd8cc", "aaa496", "767064", "46413a");
        static readonly Color32[] Scar = Ramp("c9a49a", "a87e76", "7e5a54", "54403c");
        static readonly Color32[] Mouth = Ramp("6e1e1e", "501414", "320c0c", "1a0606");
        static readonly Color32[] Nose = Ramp("281a16", "1e1210", "140c0a", "0c0806");
        static readonly Color32 Claw = Hex("e2dccc"), Out = Hex("160e0c"), Venom = Hex("96d646"), Tooth = Hex("f5f0e1");

        // the buffer: y DOWN (the look page's), turned over into the texture at the end
        static Color32[] _px;
        static byte[] _filled;
        static ManticorePose _p;

        // ------------------------------------------------------------------ noise (the page's, so the fur matches)

        static float Hash(int x, int y, int s)
        {
            int h = unchecked(x * 374761393 + y * 668265263 + s * 1442695041);
            h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
            h ^= (int)((uint)h >> 16);
            return (uint)h / 4294967296f;
        }

        static float Vn(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            float top = a + (b - a) * u, bot = c + (d - c) * u;
            return top + (bot - top) * v;
        }

        // ------------------------------------------------------------------ primitives

        static void Set(float fx, float fy, Color32 c, float a = 1f)
        {
            int x = Mathf.RoundToInt(fx), y = Mathf.RoundToInt(fy);
            if (x < 0 || y < 0 || x >= FW || y >= FH) return;
            int i = y * FW + x;
            if (a >= 1f) { _px[i] = c; _filled[i] = 1; return; }
            if (_filled[i] == 0) { _px[i] = new Color32(c.r, c.g, c.b, (byte)(255 * a)); _filled[i] = 2; return; }
            _px[i] = Color32.Lerp(_px[i], new Color32(c.r, c.g, c.b, _px[i].a), a);
        }

        static Vector2 P(float x, float y) => new(OX + x * U, OY - y * U);

        static int ShadeOf(float nx, float ny, float bias) => Mathf.Clamp(Mathf.FloorToInt((0.55f + nx * 0.35f - ny * 0.55f + bias) * 4f), 0, 3);

        static void Ellipse(float cx, float cy, float rx, float ry, float rot, Color32[] R, float bias = 0f, float noise = 0f, int seed = 1, float fur = 0f)
        {
            var p = P(cx, cy);
            float RX = rx * U, RY = ry * U, c = Mathf.Cos(rot), s = Mathf.Sin(rot), m = Mathf.Max(RX, RY) + 2;
            for (int y = Mathf.FloorToInt(p.y - m); y <= p.y + m; y++)
                for (int x = Mathf.FloorToInt(p.x - m); x <= p.x + m; x++)
                {
                    float dx = x - p.x, dy = p.y - y, u = (dx * c + dy * s) / RX, v = (-dx * s + dy * c) / RY;
                    float d = u * u + v * v;
                    if (noise > 0f) d += (Vn(x * 0.12f, y * 0.12f, seed) - 0.5f) * noise;
                    if (d > 1f) continue;
                    int k = ShadeOf(u, v, bias);
                    if (fur > 0f && Hash(x >> 2, y >> 1, seed == 1 ? 3 : seed) < fur * 0.6f) k = Mathf.Min(3, k + 1);
                    Set(x, y, R[k]);
                }
        }

        static void Capsule(Vector2 a0, Vector2 b0, float r0, float r1, Color32[] R, float bias = 0f, float fur = 0f)
        {
            var a = P(a0.x, a0.y); var b = P(b0.x, b0.y);
            float A = r0 * U, Bb = r1 * U, mr = Mathf.Max(A, Bb) + 1;
            float vx = b.x - a.x, vy = b.y - a.y, L2 = vx * vx + vy * vy; if (L2 < 1e-6f) L2 = 1f;
            for (int y = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - mr); y <= Mathf.Max(a.y, b.y) + mr; y++)
                for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - mr); x <= Mathf.Max(a.x, b.x) + mr; x++)
                {
                    float t = Mathf.Clamp01(((x - a.x) * vx + (y - a.y) * vy) / L2), qx = a.x + vx * t, qy = a.y + vy * t, r = A + (Bb - A) * t;
                    float dx = x - qx, dy = y - qy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    int k = ShadeOf(dx / r, -dy / r, bias);
                    if (fur > 0f && Hash(x >> 2, y >> 1, 9) < fur * 0.6f) k = Mathf.Min(3, k + 1);
                    Set(x, y, R[k]);
                }
        }

        static readonly List<Vector2> _poly = new();
        static void Poly(IList<Vector2> pts, Color32[] R, float bias = 0f, int fixedK = -1)
        {
            _poly.Clear();
            float minx = 1e9f, maxx = -1e9f, miny = 1e9f, maxy = -1e9f;
            foreach (var q in pts) { var p = P(q.x, q.y); _poly.Add(p); minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); miny = Mathf.Min(miny, p.y); maxy = Mathf.Max(maxy, p.y); }
            for (int y = Mathf.FloorToInt(miny); y <= maxy; y++)
                for (int x = Mathf.FloorToInt(minx); x <= maxx; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = _poly.Count - 1; i < _poly.Count; j = i++)
                    {
                        var pi = _poly[i]; var pj = _poly[j];
                        if ((pi.y > y) != (pj.y > y) && x < (pj.x - pi.x) * (y - pi.y) / (pj.y - pi.y) + pi.x) inside = !inside;
                    }
                    if (!inside) continue;
                    int k = fixedK >= 0 ? fixedK : Mathf.Clamp(Mathf.FloorToInt((y - miny) / (maxy - miny + 1) * 2.4f + bias), 0, 3);
                    Set(x, y, R[k]);
                }
        }

        static void Outline()
        {
            for (int y = 1; y < FH - 1; y++)
                for (int x = 1; x < FW - 1; x++)
                {
                    int i = y * FW + x;
                    if (_filled[i] != 0) continue;
                    if (_filled[i - 1] == 1 || _filled[i + 1] == 1 || _filled[i - FW] == 1 || _filled[i + FW] == 1) { _px[i] = Out; _filled[i] = 3; }
                }
        }

        static Color32[] Dark(Color32[] R, int by)
        {
            var r = new Color32[4];
            for (int i = 0; i < 4; i++) r[i] = R[Mathf.Min(3, i + by)];
            return r;
        }

        // ------------------------------------------------------------------ the beast

        static Vector2 Rot(float x, float y, float hipX, float hipY)
        {
            float dx = x - hipX, dy = y - hipY, c = Mathf.Cos(_p.Tilt), s = Mathf.Sin(_p.Tilt);
            return new Vector2(hipX + dx * c - dy * s, hipY + dx * s + dy * c);
        }

        /// <summary>Paint one pose: a sprite (pivot at the feet, facing right) and where its eye is, in units from the feet.</summary>
        public static Painted Paint(ManticorePose pose)
        {
            _px ??= new Color32[FW * FH];
            _filled ??= new byte[FW * FH];
            System.Array.Clear(_px, 0, _px.Length);
            System.Array.Clear(_filled, 0, _filled.Length);
            _p = pose;

            float hipX = -0.95f, hipY = 1.05f - pose.Drop, shX = 0.65f, shY = 1.12f - pose.Drop;
            var sh = Rot(shX, shY, hipX, hipY);
            Vector2 eye = Vector2.zero;

            void Leg(bool far, float x0, float y0, float kx, float ky, float fx, float fy)
            {
                float off = far ? -0.14f : 0f;
                var R = far ? Dark(Pelt, 1) : Pelt;
                Capsule(new(x0 + off, y0), new(kx + off, ky), 0.2f, 0.15f, R, fur: 0.12f);
                Capsule(new(kx + off, ky), new(fx + off, fy), 0.15f, 0.12f, R, fur: 0.1f);
                Ellipse(fx + off + 0.08f, fy + 0.07f, 0.17f, 0.1f, 0f, R);
                if (!far) { var c = P(fx + off + 0.22f, fy + 0.02f); for (int k = 0; k < 3; k++) { Set(c.x + k * 3, c.y, Claw); Set(c.x + k * 3 + 1, c.y + 1, Claw); Set(c.x + k * 3 + 1, c.y + 2, Out); } }
            }

            void Legs(bool far)
            {
                float sw = far ? 1f : -1f, sX = sh.x, sY = sh.y;
                switch (pose.Gait)
                {
                    case ManticorePose.Legs.Walk:
                    {
                        // the walk: front and hind on a side opposite, the swinging foot lifted
                        float ph = Mathf.Sin(pose.Phase * Mathf.PI * 2f) * (far ? -1f : 1f), lift = Mathf.Max(0f, Mathf.Cos(pose.Phase * Mathf.PI * 2f) * (far ? -1f : 1f)) * 0.1f;
                        Leg(far, sX, sY - 0.15f, sX + 0.08f + 0.1f * ph, 0.5f + lift, sX + 0.05f + 0.22f * ph, 0.03f + lift);
                        Leg(far, hipX, hipY - 0.1f, hipX - 0.25f, 0.55f + (0.1f - lift), hipX - 0.05f - 0.22f * ph, 0.03f + (0.1f - lift) * 0.8f);
                        break;
                    }
                    case ManticorePose.Legs.Crouch:
                        Leg(far, sX, sY - 0.15f, sX + 0.35f, 0.35f, sX + 0.15f + 0.1f * sw, 0.03f);
                        Leg(far, hipX, hipY - 0.1f, hipX - 0.45f, 0.35f, hipX - 0.1f, 0.03f);
                        break;
                    case ManticorePose.Legs.Gallop:
                    {
                        // two frames: stretched (front reaching, hind thrown back) and gathered (all four under it)
                        float g = pose.Phase;
                        Leg(far, sX, sY - 0.15f, sX + Mathf.Lerp(0.45f, 0.1f, g) + 0.15f * sw, Mathf.Lerp(0.45f, 0.4f, g), sX + Mathf.Lerp(0.85f, -0.15f, g) + 0.2f * sw, Mathf.Lerp(0.12f, 0.08f, g));
                        Leg(far, hipX, hipY - 0.1f, hipX - Mathf.Lerp(0.5f, 0.05f, g), Mathf.Lerp(0.5f, 0.4f, g), hipX - Mathf.Lerp(0.95f, -0.45f, g) - 0.15f * sw, Mathf.Lerp(0.15f, 0.05f, g));
                        break;
                    }
                    case ManticorePose.Legs.Slump:
                        Leg(far, sX, sY - 0.1f, sX + 0.4f, 0.15f, sX + 0.85f + 0.15f * sw, 0.04f);
                        Leg(far, hipX, hipY - 0.05f, hipX - 0.4f, 0.12f, hipX - 0.75f - 0.1f * sw, 0.04f);
                        break;
                    case ManticorePose.Legs.Rear:
                        Leg(far, sX, sY - 0.1f, sX + 0.35f, sY + 0.05f, sX + 0.55f + 0.12f * sw, sY + 0.3f + 0.1f * sw);
                        Leg(far, hipX, hipY - 0.1f, hipX - 0.1f, 0.55f, hipX + 0.1f + 0.15f * sw, 0.03f);
                        break;
                    default:   // Stand: square on all four
                        Leg(far, sX, sY - 0.15f, sX + 0.06f, 0.5f, sX + 0.06f + 0.08f * sw, 0.03f);
                        Leg(far, hipX, hipY - 0.1f, hipX - 0.22f, 0.55f, hipX - 0.04f + 0.08f * sw, 0.03f);
                        break;
                }
            }

            void Wing(bool front)
            {
                // a bat's wing: the arm up and back to the wrist, the fingers fanning back, the membrane between
                var r0 = Rot(0.15f, 1.42f - pose.Drop, hipX, hipY);
                float sp = Mathf.Clamp(pose.Wing, -0.4f, 1f), k = front ? 1f : 0.88f, dk = front ? 0f : 0.7f;
                float armA = Mathf.PI * (0.62f - 0.12f * sp) + pose.Tilt, armL = (0.55f + 0.55f * Mathf.Max(0f, sp + 0.3f)) * k;
                var w = new Vector2(r0.x + Mathf.Cos(armA) * armL, r0.y + Mathf.Sin(armA) * armL);
                var pts = new List<Vector2> { r0, w };
                var fingers = new Vector2[4];
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.PI * (0.78f + (0.1f + 0.12f * Mathf.Max(0f, sp + 0.3f)) * i) + pose.Tilt - 0.25f * sp;
                    float l = (1.25f - 0.16f * i) * (0.75f + 0.45f * Mathf.Max(0f, sp)) * k;
                    fingers[i] = new Vector2(w.x + Mathf.Cos(a) * l, w.y + Mathf.Sin(a) * l);
                    pts.Add(fingers[i]);
                }
                pts.Add(Rot(-1.05f, 1.32f - pose.Drop, hipX, hipY));
                Poly(pts, front ? Leather : Dark(Leather, 1), 0.4f + dk);
                var bone = front ? new[] { Bone[1], Bone[2], Bone[2], Bone[3] } : new[] { Bone[2], Bone[3], Bone[3], Bone[3] };
                Capsule(r0, w, 0.07f, 0.05f, bone);
                foreach (var f in fingers) Capsule(w, f, 0.035f, 0.015f, bone);
                Ellipse(w.x, w.y, 0.07f, 0.07f, 0f, bone);
            }

            void Tail()
            {
                // a curve from the rump up over the back, the sting forward
                float c = pose.Tail;
                var b = Rot(-1.45f, 1.2f - pose.Drop, hipX, hipY);
                var pts = new Vector2[23];
                for (int i = 0; i <= 22; i++)
                {
                    float q = i / 22f, a = Mathf.PI * (0.62f - 1.05f * q * c) + pose.Tilt;
                    float r = 0.15f + 0.95f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, q * 0.95f)) * (0.3f + 0.7f * c);
                    pts[i] = new Vector2(b.x - 0.25f * q + Mathf.Cos(a) * r * 1.1f + 0.8f * q * c, b.y + 0.15f + Mathf.Sin(a) * r + 0.9f * q * c * 0.9f);
                }
                for (int i = 0; i < pts.Length; i++)
                {
                    float r = 0.17f - i * 0.0042f;
                    Ellipse(pts[i].x, pts[i].y, r, r * 0.9f, 0f, Chitin, -0.1f);
                    if (i % 2 == 0) { var p = P(pts[i].x, pts[i].y); for (int k = -2; k <= 1; k++) Set(p.x - r * U * 0.35f + k, p.y - r * U * 0.55f, Chitin[0]); }   // a sheen on every other plate
                }
                Vector2 e = pts[22], d = pts[21];
                float ang = Mathf.Atan2(e.y - d.y, e.x - d.x) - 0.9f;
                var sting = new[] { new Vector2(e.x - 0.08f, e.y + 0.05f), new Vector2(e.x + Mathf.Cos(ang) * 0.42f, e.y + Mathf.Sin(ang) * 0.42f), new Vector2(e.x + 0.1f, e.y - 0.08f) };
                Poly(sting, Bone, 0f, 1);
                var tip = P(sting[1].x, sting[1].y);
                for (int yy = 0; yy < 4; yy++) for (int xx = 0; xx < 3; xx++) Set(tip.x + xx - 1, tip.y + yy + 1, Venom);
            }

            void Head()
            {
                var h = Rot(1.35f + pose.HeadX, 1.6f - pose.Drop + pose.HeadY, hipX, hipY);
                float ht = pose.HeadTilt + pose.Tilt, hc = Mathf.Cos(ht), hs = Mathf.Sin(ht);
                Vector2 At(float x, float y) => new(h.x + x * hc + y * hs, h.y - x * hs + y * hc);

                void HornOf(bool far)
                {
                    // ram's horn, ridged, curled down behind the eye
                    float dx = far ? 0.07f : 0f, dy = far ? 0.04f : 0f;
                    var R = far ? new[] { Horn[2], Horn[2], Horn[3], Horn[3] } : Horn;
                    var ring = new[] { R[1], R[2], R[3], R[3] };
                    for (int i = 0; i <= 26; i++)
                    {
                        float q = i / 26f, a = Mathf.PI * (0.3f + 1.6f * q), r = 0.25f * (1f - 0.4f * q);
                        var p = At(-0.36f + Mathf.Cos(a) * r + dx, 0.17f + Mathf.Sin(a) * r + dy);
                        float rr = (0.1f - 0.078f * q) * (far ? 0.9f : 1f);
                        Ellipse(p.x, p.y, rr, rr, ht, i % 4 == 3 ? ring : R, -0.1f);
                    }
                }

                void Spikes(float cx0, float cy0, float r0, float from, float to, int n, float len, int seed)
                {
                    // the mane's spikes, tips swept back
                    var tri = new Vector2[3];
                    for (int i = 0; i < n; i++)
                    {
                        float a = Mathf.PI * (from + (to - from) * (i + 0.5f) / n) + (Hash(i, seed, 2) - 0.5f) * 0.18f;
                        float l = len * (0.6f + 0.7f * Hash(i, seed, 3)), w = 0.1f + 0.05f * Hash(i, seed, 4);
                        float bx = cx0 + Mathf.Cos(a) * r0, by = cy0 + Mathf.Sin(a) * r0, sw = 0.35f;
                        tri[0] = At(bx + Mathf.Cos(a + 1.57f) * w, by + Mathf.Sin(a + 1.57f) * w);
                        tri[1] = At(cx0 + Mathf.Cos(a + sw) * (r0 + l), cy0 + Mathf.Sin(a + sw) * (r0 + l));
                        tri[2] = At(bx - Mathf.Cos(a + 1.57f) * w, by - Mathf.Sin(a + 1.57f) * w);
                        Poly(tri, Mane, 0.3f + Hash(i, seed, 5) * 0.8f);
                    }
                }

                HornOf(true);
                Spikes(-0.22f, 0f, 0.52f, 0.3f, 1.75f, 15, 0.38f, 11);
                Spikes(-0.3f, -0.5f, 0.36f, 0.95f, 1.55f, 6, 0.3f, 12);
                Ellipse(h.x - 0.2f, h.y - 0.15f, 0.64f, 0.68f, ht, Mane, noise: 0.5f, seed: 5, fur: 0.3f);
                Ellipse(h.x - 0.35f, h.y - 0.58f, 0.46f, 0.46f, ht, Mane, noise: 0.45f, seed: 6, fur: 0.3f);
                // the face in planes: a flat brow, a hard stop, a long square muzzle, a cheekbone and a jaw angle
                Poly(new[] { At(0.02f, 0.27f), At(-0.06f, 0.5f), At(-0.16f, 0.26f) }, Pelt, 0.2f);   // an ear, pointed, ahead of the horn
                Poly(new[] { At(-0.36f, 0.1f), At(-0.26f, 0.27f), At(0.1f, 0.3f), At(0.26f, 0.19f), At(0.5f, 0.07f), At(0.57f, -0.02f),
                             At(0.52f, -0.13f), At(0.38f, -0.2f), At(0.02f, -0.29f), At(-0.3f, -0.13f) }, Pelt, -0.2f);
                Poly(new[] { At(-0.2f, -0.06f), At(0.06f, -0.02f), At(0.36f, -0.1f), At(0.36f, -0.2f), At(0.02f, -0.29f), At(-0.3f, -0.13f) }, Pelt, 0f, 2);   // the cheek's shadow plane
                Poly(new[] { At(0.12f, 0.06f), At(0.48f, 0.0f), At(0.36f, -0.1f), At(0.06f, -0.02f) }, Pelt, 0f, 1);   // the muzzle's side
                Capsule(At(-0.06f, 0.19f), At(0.24f, 0.15f), 0.032f, 0.022f, new[] { Pelt[3], Pelt[3], Pelt[3], Pelt[3] });   // the brow's hard line
                Poly(new[] { At(0.47f, 0.07f), At(0.58f, -0.01f), At(0.5f, -0.06f) }, Nose, 0f, 1);   // the nose
                float m = pose.Mouth;
                if (m > 0.05f)
                {
                    Poly(new[] { At(0.1f, -0.17f), At(0.5f, -0.13f), At(0.42f, -0.2f - 0.13f * m), At(0.12f, -0.22f - 0.06f * m) }, Mouth, 0f, 2);
                    // fangs: a long one at the front of each jaw, smaller teeth behind
                    var T = new[] { Tooth, Tooth, Claw, Claw };
                    for (int i = 0; i < 4; i++)
                    {
                        float x = 0.42f - i * 0.085f, q = (x - 0.1f) / 0.4f, w = i == 0 ? 0.035f : 0.025f, l = i == 0 ? 0.12f : 0.065f;
                        float top = -0.17f + 0.04f * q, bot = -0.22f - 0.06f * m + (0.02f - 0.07f * m) * q;
                        Poly(new[] { At(x - w, top + 0.01f), At(x + w, top + 0.01f), At(x + 0.005f, top - l) }, T, 0f, 0);          // upper
                        if (i < 3) Poly(new[] { At(x - 0.04f - w, bot - 0.01f), At(x - 0.04f + w, bot - 0.01f), At(x - 0.045f, bot + l * 0.8f) }, T, 0f, 2);   // lower
                    }
                }
                HornOf(false);
                Capsule(At(0.025f, 0.23f), At(0.145f, -0.03f), 0.026f, 0.02f, Scar);   // the scar, across the eye
                eye = At(0.08f, 0.1f);
            }

            // back to front
            Wing(false); Legs(true); Tail();
            var cb = Rot(-0.15f, 1.1f - pose.Drop, hipX, hipY);
            Ellipse(cb.x, cb.y, 1.15f, 0.47f, pose.Tilt, Pelt, fur: 0.15f);                                // the body
            var hn = Rot(-0.95f, 1.1f - pose.Drop, hipX, hipY); Ellipse(hn.x, hn.y, 0.52f, 0.5f, pose.Tilt, Pelt, fur: 0.15f);   // the haunch
            Ellipse(sh.x, sh.y + 0.02f, 0.55f, 0.55f, pose.Tilt, Pelt, fur: 0.15f);                         // the chest
            Ellipse(cb.x - 0.1f, cb.y - 0.32f, 0.8f, 0.12f, pose.Tilt, new[] { Pelt[2], Pelt[2], Pelt[3], Pelt[3] });   // the belly's shadow
            if (pose.Gait == ManticorePose.Legs.Slump) { Legs(false); Head(); } else { Head(); Legs(false); }   // slumped, the head lies over the forelegs
            Wing(true);
            Outline();

            // turned over into a texture (the buffer is y down)
            var tex = new Texture2D(FW, FH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var flip = new Color32[FW * FH];
            for (int y = 0; y < FH; y++) System.Array.Copy(_px, y * FW, flip, (FH - 1 - y) * FW, FW);
            tex.SetPixels32(flip);
            tex.Apply(false, false);   // kept readable: the hit flash is its silhouette
            var sprite = Sprite.Create(tex, new Rect(0, 0, FW, FH), new Vector2(OX / FW, (float)Foot / FH), U, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return new Painted { Sprite = sprite, Eye = eye };
        }
    }
}
