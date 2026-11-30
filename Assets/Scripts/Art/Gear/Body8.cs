using System.Collections.Generic;
using UnityEngine;

namespace Convergence.Art.Gear
{
    /// <summary>
    /// EIGHT DIRECTIONS, PHASE 3 (RIG.md): the whole figure below the head as ONE picture per pose - the legs and arms
    /// posed on the 3D skeleton (<see cref="Locomotion8"/>, the arms swinging as the approved mock8 has them) and drawn as
    /// capsules, and every worn torso piece from its baked view (<see cref="Body8Art"/>), all in one depth buffer: the
    /// nearest texel wins, then each part is outlined and stacked by its mean depth exactly as the mock's compose()
    /// does. So any mix of slots, and any swing of the arms past the body, is the mock's own picture.
    ///
    /// The baked pieces lean with the gait (pivoting at the pelvis) and ride its bob. Pictures are cached per pose
    /// (direction, gait, frame, stride size, what is worn) and the oldest are dropped past <see cref="CacheSize"/>.
    /// </summary>
    public static partial class Body8
    {
        public const int CanvasW = 128, CanvasH = 216, GroundX = 64, GroundY = 200;
        /// <summary>The pelvis at rest (texels above the soles): the baked pieces lean about it.</summary>
        const float Pelvis = 66f, RestHip = 62f;
        /// <summary>The arms, from the mock: shoulder 41 above the hips, 15 out; upper arm 21, forearm 17.</summary>
        const float ShoulderUp = 41f, ShoulderOut = 15f, UpperArm = 21f, ForeArm = 17f;
        const int LimbOutline = 2;
        /// <summary>Limb gear is worn ON the limb: its depth leads the limb's by this much (texels), so a trouser leg a
        /// shade thinner than the drawn thigh still covers it.</summary>
        const float StripOnLimb = 1.5f;
        /// <summary>The head's nearest surface toward the camera (texels; the mock's head is ~14 deep about the neck):
        /// a swing's weapon nearer than this is laid over the head (<see cref="LastOver"/>).</summary>
        const float HeadFront = 9f;
        /// <summary>How far before the head's middle (texels, toward the camera) a back piece must lie to cover it.</summary>
        const float CoverMargin = 6f;
        /// <summary>The ink a piece covering the head draws over it (texels): the head's own line, not the gear's 4.</summary>
        const int CoverInk = 2;
        /// <summary>The last uncached (swing) Draw's weapon texels in front of the head, or null - the caller's.</summary>
        public static Sprite LastOver;

        /// <summary>Asked before a draw (Penumbra through a weapon art): the picture's arm piece and weapon are
        /// lifted out again on their own, recoloured violet (ArmPieces.Afterimage), into <see cref="LastGhost"/>.
        /// Only an uncached draw (key null) makes one.</summary>
        public static bool WantGhost;
        /// <summary>The last draw's afterimage of the arm and weapon, or null.</summary>
        public static Sprite LastGhost;
        static Color[] _ghostPx;
        /// <summary>THE FREE-RUN ARMS (out of combat, the user's pick "Tucked", 2026-11-18, off the Anime Run Lab
        /// https://claude.ai/artifact/R1P8e13PfTyBazrw3b3QH2): 0..1, set by the rig before a draw. An empty hand goes to a
        /// fist held in before the stomach, pumping a little from the elbow, keeping a fifth of the body's bounce.</summary>
        public static float Tuck;
        /// <summary>The tucked fist: out from the middle, up from the soles (standing texels), forward; its pump fore and
        /// aft at full stride, and the share of the bounce it keeps (lagging by a tenth of a cycle).</summary>
        public const float TuckOut = 10f, TuckUp = 82f, TuckFwd = 14f, TuckPump = 4f, TuckKeep = 0.2f, TuckLag = 0.1f;
        /// <summary>Set by the rig before a draw: the stride's smear (the anime run) - where the swinging boot travels more
        /// than <see cref="SmearFrom"/> texels between two pictures, a pale ghost of its shin and boot at three moments
        /// between them, under everything else.</summary>
        public static bool Smear;
        const float SmearFrom = 16f;

        /// <summary>The cape at rest: its top and its hem (texels above the soles), and its flutter at the hem.</summary>
        const float CapeTop = 104f, CapeHem = 30f, CapeFlutter = 1.5f;
        /// <summary>Pictures kept. Was 192: walking every way needs more than that (8 directions x the stride's frames x
        /// the gait's sizes), so it replaced pictures it was about to reuse - about 10 MB at 192 on a phone, so 384 is
        /// about 20 MB (2026-11-15, the user's call).</summary>
        const int CacheSize = 384;

        static readonly Color Outline = new Color32(0x14, 0x12, 0x1C, 0xFF);

        /// <summary>Where the gait's lean carries a point <paramref name="height"/> texels above the soles, in screen
        /// texels (x right, y UP) - for the head, which the rig places itself.</summary>
        public static Vector2 LeanAt(Locomotion8.Pose pose, float height)
        {
            float s = Mathf.Max(0f, height - Pelvis) * Mathf.Tan(pose.Lean * Mathf.Deg2Rad);
            return new Vector2(pose.Forward.x * s, -pose.Forward.z * Locomotion8.DepthY * s);
        }

        // ------------------------------------------------------------- the cache
        static Dictionary<string, Sprite> _cache;
        /// <summary>A cached picture's overlay (what lies in front of the head), when it has one.</summary>
        static Dictionary<string, Sprite> _cacheOver;
        /// <summary>A cached picture's arm piece segments (<see cref="LastArm"/>).</summary>
        static Dictionary<string, Frame[]> _cacheArm;
        static Frame[] _drawnArm;
        /// <summary>The texels where a picture's arm piece shows (<see cref="SeenKey"/>, sorted), cached with it.</summary>
        static Dictionary<string, int[]> _cacheArmSeen;
        static int[] _drawnArmSeen;
        static Dictionary<string, Sprite> _cacheArmOver;
        static Sprite _drawnArmOver;
        static Color[] _armOver;
        /// <summary>The arm piece alone (with its ink) in the last picture drawn or fetched, or null: laid over a hood.</summary>
        public static Sprite LastArmOver;
        /// <summary>Set by the caller around a draw that wants <see cref="LastArmOver"/> (a hood is worn).</summary>
        public static bool WantArmOver;
        static int _armParts0, _armParts1;
        static List<int> _seenScratch;
        /// <summary>The arm piece's visible texels in the last picture drawn or fetched (or null: no arm piece).</summary>
        public static int[] LastArmSeen;
        static int SeenKey(int x, int up) => (x + 512) * 1024 + (up + 512);

        /// <summary>Does the arm piece show within <paramref name="r"/> texels of (x across from the ground point, up)
        /// in the last picture? True when nothing is known.</summary>
        public static bool ArmShowsAt(float x, float up, int r = 2)
        {
            var seen = LastArmSeen;
            if (seen == null) return true;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(up);
            for (int dx = -r; dx <= r; dx++)
            {
                int lo = SeenKey(cx + dx, cy - r), hi = SeenKey(cx + dx, cy + r);
                int i = System.Array.BinarySearch(seen, lo); if (i < 0) i = ~i;
                if (i < seen.Length && seen[i] <= hi) return true;
            }
            return false;
        }
        static LinkedList<string> _order;

        /// <summary>The cached picture for <paramref name="key"/> (and its overlay in <see cref="LastOver"/>), or null.</summary>
        public static Sprite Cached(string key)
        {
            if (key == null || _cache == null || !_cache.TryGetValue(key, out var s) || s == null) return null;
            _order.Remove(key); _order.AddLast(key);
            LastOver = _cacheOver != null && _cacheOver.TryGetValue(key, out var o) ? o : null;
            LastArm = _cacheArm != null && _cacheArm.TryGetValue(key, out var a) ? a : null;
            LastArmSeen = _cacheArmSeen != null && _cacheArmSeen.TryGetValue(key, out var sn) ? sn : null;
            LastArmOver = _cacheArmOver != null && _cacheArmOver.TryGetValue(key, out var ao) ? ao : null;
            return s;
        }

        static void Keep(string key, Sprite sprite, Sprite over, Frame[] arm)
        {
            _cache ??= new Dictionary<string, Sprite>();
            _cacheOver ??= new Dictionary<string, Sprite>();
            _cacheArm ??= new Dictionary<string, Frame[]>();
            _cacheArmSeen ??= new Dictionary<string, int[]>();
            if (arm != null) _cacheArm[key] = arm;
            if (_drawnArmSeen != null) _cacheArmSeen[key] = _drawnArmSeen;
            _cacheArmOver ??= new Dictionary<string, Sprite>();
            if (_drawnArmOver != null) _cacheArmOver[key] = _drawnArmOver;
            _order ??= new LinkedList<string>();
            _cache[key] = sprite; _order.AddLast(key);
            if (over != null) _cacheOver[key] = over;
            while (_order.Count > CacheSize)
            {
                string old = _order.First.Value; _order.RemoveFirst(); _statEvicted++;
                if (_cache.TryGetValue(old, out var s) && s != null) { Object.Destroy(s.texture); Object.Destroy(s); }
                if (_cacheOver.TryGetValue(old, out var o) && o != null) { Object.Destroy(o.texture); Object.Destroy(o); }
                if (_cacheArmOver.TryGetValue(old, out var ao) && ao != null) { Object.Destroy(ao.texture); Object.Destroy(ao); }
                _cache.Remove(old); _cacheOver.Remove(old); _cacheArm.Remove(old); _cacheArmSeen.Remove(old); _cacheArmOver.Remove(old);
            }
        }

        // ------------------------------------------------------------- drawing
        sealed class Part { public int OutR; public double DepthSum; public int Count; public float Bias, Alpha = 1f; public bool OverHead, Covers, NoInk, Ghost, Lines, Cloth, Fronts; public List<int> Won; }

        static float[] _z;
        static int[] _owner;
        static bool[] _under;   // texels that give way to any other part (PutUnder)
        static Color[] _col;
        /// <summary>The composed picture and its over-the-head overlay, reused draw to draw (FromPixels copies them).</summary>
        static Color[] _out, _over;
        /// <summary>The draw's parts, their order and their texel lists, reused draw to draw.</summary>
        static List<Part> _parts, _order8;
        static List<List<int>> _won;
        /// <summary>This picture's canvas: the plain one, or a bigger one for a weapon (a greatsword reaches 130 texels).</summary>
        static int _W = CanvasW, _H = CanvasH, _GX = GroundX, _GY = GroundY;
        const int HeldW = 288, HeldH = 320, HeldGX = 144, HeldGY = 290;

        /// <summary>The figure for <paramref name="pose"/>: <paramref name="view"/> the baked view (Body8Art.Front ..
        /// Back), <paramref name="mirrored"/> the character's mirror image (facing left: the rig mirrors the picture).
        /// The pivot is the ground point under the hips.</summary>
        public static Sprite Draw(string key, Locomotion8.Pose pose, Locomotion8.Gait gait, float phase, float size, int view,
                                  bool mirrored, IReadOnlyList<Body8Art.Piece> pieces, IReadOnlyList<Body8Art.Strip> strips,
                                  Dictionary<char, Color> suit, float ppu, Weapon8.Held held = null, Extras extras = null)
        {
            var hit = Cached(key);
            if (hit != null) { _statReused++; return hit; }
            if (key != null) _statDrawn++; else _statFrames++;
            LastOver = null;
            _drawnArm = null; _drawnArmSeen = null; _armParts0 = _armParts1 = 0;

            bool big = held?.Art != null || CapeSwung;   // a dash's swung cape reaches past the small canvas
            _W = big ? HeldW : CanvasW; _H = big ? HeldH : CanvasH; _GX = big ? HeldGX : GroundX; _GY = big ? HeldGY : GroundY;

            int n = _W * _H;
            if (_z == null || _z.Length != n) { _z = new float[n]; _owner = new int[n]; _col = new Color[n]; _under = new bool[n]; }
            for (int i = 0; i < n; i++) { _z[i] = float.NegativeInfinity; _owner[i] = -1; _under[i] = false; }
            var parts = _parts ??= new List<Part>(); parts.Clear();

            // ---- the worn pieces, leaning and bobbing with the gait
            float lift = pose.HipY - RestHip, lean = Mathf.Tan(pose.Lean * Mathf.Deg2Rad);
            var f = pose.Forward;
            float c = -f.z * Locomotion8.DepthY * lean;           // screen height gained per texel above the pelvis
            // the cape's trail at its hem (mock8: the gait's trail and a flutter at twice the stride), none at the shoulders
            float hem = (gait.Trail + CapeFlutter * Mathf.Sin(4f * Mathf.PI * phase)) * size;
            float trailAt(float h) => hem * Mathf.Clamp01((CapeTop - h) / (CapeTop - CapeHem));
            // an arm piece takes its arm's pauldron off: the right one, which facing left (the figure drawn mirrored) is
            // the baked LEFT one's place unless the slot has its own mirror pictures
            foreach (var piece in pieces)
            {
                if (extras?.Arm != null && piece.Slot == GearSlot.Shoulders
                    && piece.Name == (!mirrored || piece.Mirror != null ? "pauldronR" : "pauldronL")) continue;
                var v = piece.For(view, mirrored);
                if (v == null || v.Depth == null) continue;
                int id = parts.Count; parts.Add(new Part { OutR = piece.OutR, Bias = piece.DepthBias, OverHead = piece.OverHead || piece.CoversHead, Covers = piece.CoversHead, NoInk = piece.Name == "bib", Lines = piece.Name == "collar" || piece.Living, Cloth = piece.Slot == GearSlot.Back });
                bool trails = piece.Trails && size > 0f;
                bool living = piece.Living && Cape.On;
                float hTop = Body8Art.Top - v.Y0, hBot = Body8Art.Top - (v.Y0 + v.H);
                float capeBottom = hBot;
                if (trails) hBot -= 6f;   // room for the hem to swing down into (trailing toward the camera)
                if (living) hBot -= LiveRoom;   // and for its points to reach
                float push = piece.PushBack * Mathf.Abs(f.z) * Locomotion8.DepthY;
                hTop += push; hBot -= push;   // and the rows a pushed piece moves into
                float Map(float hb) => hb + lift + (hb > Pelvis ? c * (hb - Pelvis) : 0f);
                if (living && CapeSwung) { LiveSwung(piece, v, id, lift, c, lean, f, suit); continue; }   // a dash: drawn forward, tethered at the shoulders
                int rTop = Mathf.FloorToInt(_GY - Map(hTop)) - 1, rBot = Mathf.CeilToInt(_GY - Map(hBot)) + 1;
                for (int R = Mathf.Max(0, rTop); R <= Mathf.Min(_H - 1, rBot); R++)
                {
                    float hd = _GY - R - 0.5f - lift;
                    float hb = hd > Pelvis ? Pelvis + (hd - Pelvis) / (1f + c) : hd;
                    // a cape trails behind the stride, more toward its hem: back along the facing, which lifts it on
                    // the screen as it goes away from the camera (solved for the source row, one step)
                    float trail = 0f;
                    if (trails)
                    {
                        trail = trailAt(hb);
                        trail = trailAt(hb - f.z * Locomotion8.DepthY * trail);
                    }
                    trail += piece.PushBack;   // hung on a pack: back along the facing, as the cape's trail goes
                    float liveTrail = 0f;
                    if (living) { var lv = LiveRow(hb, pose.Right.x); trail += lv.trail; liveTrail = lv.trail; hb -= lv.lift; }
                    hb -= f.z * Locomotion8.DepthY * trail;
                    if (living) { LiveSpan(piece, v, id, R, hb, hd, trail, liveTrail, lean, f, pose.Right.x, capeBottom, suit); continue; }
                    int r = Mathf.FloorToInt(Body8Art.Top - hb) - v.Y0;
                    if (r < 0 || r >= v.H) continue;
                    float s = hb > Pelvis ? (hb - Pelvis) * lean : 0f;
                    int dx = Mathf.RoundToInt(f.x * s - f.x * trail);
                    float dz = f.z * s - f.z * trail;
                    for (int x = 0; x < v.W; x++)
                    {
                        char ch = v.Cols[r * v.W + x];
                        if (ch == '.') continue;
                        int X = _GX + v.X0 + x + dx;
                        if (X < 0 || X >= _W) continue;
                        float z = v.Depth[r * v.W + x] * 0.5f - 64f + dz;
                        Color col;
                        if (piece.Suit) { if (!suit.TryGetValue(ch, out col)) continue; }
                        else if (!piece.Palette.TryGetValue(ch, out col)) continue;
                        Put(X, R, z, col, id);
                    }
                }
            }

            // ---- the limbs on the skeleton (the undersuit)
            char Tone(int i) => "ksdblh"[Mathf.Clamp(i, 0, 5)];
            int Shade(float s) => s < -0.45f ? 4 : s > 0.5f ? 2 : 3;
            void Limb(Vector3 a, Vector3 b, float rad, System.Func<float, float, char> tone, bool fronts = false)
            {
                int id = parts.Count; parts.Add(new Part { OutR = LimbOutline, Fronts = fronts });
                Capsule(a, b, rad, (u, s) => suit.TryGetValue(tone(u, s), out var col) ? col : Color.magenta, id);
            }
            foreach (var leg in new[] { pose.A, pose.B })
            {
                Limb(leg.Hip, leg.Knee, 5f, (u, s) => Tone(Shade(s) + (u < 0.15f ? -1 : 0)));
                Limb(leg.Knee, leg.AnkleJoint, 4.6f, (u, s) => Tone(Shade(s)));
                Limb(leg.Heel, leg.Toe, 2.6f, (u, s) => Tone(1 + (s < 0f ? 0 : 1)));
            }
            if (Smear && size > 0f && gait.Planted) SmearLegs(pose, gait, phase, size, suit, parts);
            var r3 = pose.Right; var up = Vector3.up;
            var pelvis = new Vector3(0f, pose.HipY + 4f, 0f);
            Vector3 Up(float h) => pelvis + up * h + f * (h * lean);
            float swing = gait.ArmAt(phase) * size;
            float steady = Tuck > 0f ? TuckKeep * gait.Height(phase - TuckLag) * size - gait.Height(phase) * size : 0f;
            var fore = new (Vector3, Vector3)[2];

            // ---- the weapon at rest (phase 3c): the mock's body frame (x the character's LEFT) into the drawn frame,
            // riding the lean and bob like the torso; mirrored, the left hand is the drawn figure's right
            Weapon8.Grip grip = default;
            if (held?.Art != null)
            {
                var left = mirrored ? r3 : -r3;
                Vector3 Body(Vector3 q) => Up(q.y - Pelvis) + left * q.x + f * q.z;
                Vector3 Vec(Vector3 q) => left * q.x + (up + f * lean) * q.y + f * q.z;   // sheared with the lean, as Up() is
                grip = held.Live ?? Weapon8.Pose(held, Body, Vec, mirrored ? 0 : 1);
                // a swing just leaving the stance: eased from the stance's grip, built here in the same frame
                if (held.Live.HasValue && held.From?.Art != null && held.FromW > 0f)
                    Weapon8.Blend(grip, Weapon8.Pose(held.From, Body, Vec, mirrored ? 0 : 1), held.FromW);
                if (held.Quiver != null) grip.Cards.Add(Weapon8.QuiverCard(held.Quiver, Body, Vec, mirrored));
            }

            var reachShort = new Vector3[2];   // where a held hand fell short of its target (a swing's card follows it)
            var shoulders = new Vector3[2];
            // an arm piece replaces the arm it is worn on: the character's right, the drawn figure's index 0 (1 mirrored)
            int pieceArm = extras?.Arm != null ? (mirrored ? 1 : 0) : -1;
            foreach (int side in new[] { 1, -1 })
            {
                float sw = side * swing * Mathf.Deg2Rad;
                var sh = Up(ShoulderUp - 4f) + r3 * (side * ShoulderOut);
                Vector3 el, wr, d2;
                var target = grip.Hand?[side > 0 ? 0 : 1];
                float reach = grip.HandW?[side > 0 ? 0 : 1] ?? 1f;
                if (!target.HasValue && Tuck > 0f)
                {
                    // tucked: an empty hand eased from its hang to the fist before the stomach
                    target = Up(TuckUp - Pelvis + steady) + r3 * (side * TuckOut) + f * (TuckFwd + TuckPump * side * swing / TuckArm);
                    reach = Tuck;
                }
                Vector3 hel = default;
                if (target.HasValue && reach < 1f)
                {
                    // part way from its hang (a hand going to the hilt): from where the hanging wrist would be
                    var hd1 = -up * Mathf.Cos(sw) + f * Mathf.Sin(sw);
                    hel = sh + hd1 * UpperArm + r3 * (side * 1.5f);
                    float hb = sw + gait.Elbow * size * Mathf.Deg2Rad;
                    var hang = hel + (-up * Mathf.Cos(hb) + f * Mathf.Sin(hb)) * ForeArm + r3 * (-side * 2.5f);
                    target = Vector3.Lerp(hang, target.Value, reach);
                }
                if (target.HasValue)
                {
                    // the arm reaches the hand's place, the elbow out and back (views.js arm())
                    wr = target.Value;
                    var d = wr - sh; float L = Mathf.Min(d.magnitude, UpperArm + ForeArm - 0.01f);
                    var dn = d.normalized; wr = sh + dn * L;
                    reachShort[side > 0 ? 0 : 1] = wr - target.Value;
                    float a = (UpperArm * UpperArm - ForeArm * ForeArm + L * L) / (2f * L);
                    float h = Mathf.Sqrt(Mathf.Max(0f, UpperArm * UpperArm - a * a));
                    var hint = r3 * (side * 0.6f) - up * 0.1f - f;
                    var pole = (hint - dn * Vector3.Dot(hint, dn)).normalized;
                    el = sh + dn * a + pole * h;
                    // ...and the elbow with it: the reach's own elbow (out and back) would poke a hand near the hip
                    // out through the cape behind
                    if (reach < 1f) el = Vector3.Lerp(hel, el, reach);
                    d2 = (wr - el).normalized;
                }
                else
                {
                    var d1 = -up * Mathf.Cos(sw) + f * Mathf.Sin(sw);
                    el = sh + d1 * UpperArm + r3 * (side * 1.5f);
                    float b = sw + gait.Elbow * size * Mathf.Deg2Rad;
                    d2 = -up * Mathf.Cos(b) + f * Mathf.Sin(b);
                    wr = el + d2 * ForeArm + r3 * (-side * 2.5f);
                }
                if (pieceArm != (side > 0 ? 0 : 1))
                {
                    Limb(sh, el, 4.2f, (u, s) => Tone(Shade(s)), fronts: true);
                    Limb(el, wr + d2 * 2f, 3.9f, (u, s) => Tone(Shade(s) + (u > 0.85f ? -1 : 0)), fronts: true);
                }
                fore[side > 0 ? 0 : 1] = (el, wr);
                shoulders[side > 0 ? 0 : 1] = sh;
            }

            // ---- the limb gear, swept along the posed limbs (phase 3b)
            if (strips != null)
                foreach (var st in strips)
                {
                    var sv = st.For(view);
                    if (sv == null) continue;
                    switch (st.Limb)
                    {
                        case Limb8.Thigh: foreach (var leg in new[] { pose.A, pose.B }) Sweep(st, sv, leg.Hip, leg.Knee, null, parts); break;
                        case Limb8.Shin: foreach (var leg in new[] { pose.A, pose.B }) Sweep(st, sv, leg.Knee, leg.AnkleJoint, null, parts); break;
                        case Limb8.Fore: for (int k = 0; k < 2; k++) if (k != pieceArm) { Sweep(st, sv, fore[k].Item1, fore[k].Item2, null, parts); parts[parts.Count - 1].Fronts = true; } break;
                        case Limb8.Upper: for (int k = 0; k < 2; k++) if (k != pieceArm) { Sweep(st, sv, shoulders[k], fore[k].Item1, null, parts); parts[parts.Count - 1].Fronts = true; } break;
                        case Limb8.Foot:
                            foreach (var leg in new[] { pose.A, pose.B })
                            {
                                var toe = (leg.Toe - leg.Heel).normalized;
                                var footUp = (Vector3.up - toe * Vector3.Dot(Vector3.up, toe)).normalized;
                                // the strip's heel and toe are the mock's (3 behind the ankle, 9 ahead), the game's the same
                                Sweep(st, sv, leg.Heel, leg.Toe, footUp, parts);
                            }
                            break;
                    }
                }

            // ---- the extras: the scarf's tail, the wraps' tails, an arm piece (Body8.Extras.cs)
            if (extras != null)
            {
                var leftV = mirrored ? r3 : -r3;
                Vector3 BodyX(Vector3 q) => Up(q.y - Pelvis) + leftV * q.x + f * q.z;
                if (extras.ScarfTones != null) ScarfTail(extras, BodyX, leftV, f, gait, size, size > 0f ? phase : extras.ScarfStand, parts);
                if (extras.WrapTones != null) WrapTails(extras, fore, r3, leftV, f, parts);
                if (extras.Live != null) DrawLive(extras.Live, BodyX, leftV, f, parts);
                if (extras.Arm != null)
                {
                    _armParts0 = parts.Count; _armParts1 = int.MaxValue;   // open while it draws (Put: over the cloth)
                    ArmPiece(extras, BodyX, leftV, f, shoulders[pieceArm], fore[pieceArm].Item1, fore[pieceArm].Item2, parts);
                    _armParts1 = parts.Count;
                    for (int j = _armParts0; j < _armParts1; j++) parts[j].Fronts = true;
                }
            }

            // ---- the weapon cards: a part of their own, laid on LAST (the mock's z 999) with no outline of their own -
            // the game art carries it - so no body outline is drawn over a blade it lies in front of
            Part cardPart = null;
            if (grip.Cards != null && grip.Cards.Count > 0)
            {
                cardPart = new Part { OutR = 0, Ghost = true, Fronts = true };
                int id = parts.Count; parts.Add(cardPart);
                foreach (var cd in grip.Cards)
                {
                    var placed = cd;
                    if (placed.FollowsHand > 0) placed.O += reachShort[placed.FollowsHand - 1];
                    DrawCard(placed, id);
                }
            }

            // ---- each part outlined and laid on in the order of its mean depth (compose())
            // each part's texels go in a list kept from draw to draw (a swing draws a picture a frame)
            _won ??= new List<List<int>>();
            for (int j = 0; j < parts.Count; j++)
            {
                if (j == _won.Count) _won.Add(new List<int>());
                parts[j].Won = _won[j]; _won[j].Clear();
            }
            for (int i = 0; i < n; i++)
            {
                int o = _owner[i]; if (o < 0) continue;
                var p = parts[o]; p.Won.Add(i); p.DepthSum += _z[i]; p.Count++;
            }
            var order = _order8 ??= new List<Part>(); order.Clear(); order.AddRange(parts);
            order.RemoveAll(p => p.Count == 0);
            order.Sort((p, q) => (p.DepthSum / p.Count + p.Bias).CompareTo(q.DepthSum / q.Count + q.Bias));
            if (cardPart != null && order.Remove(cardPart)) order.Add(cardPart);
            // the picture's buffers are kept between draws (a swing draws one a frame): cleared, not reallocated
            if (_out == null || _out.Length != n) _out = new Color[n]; else System.Array.Clear(_out, 0, n);
            var outCol = _out;
            var neck = Locomotion8Screen(Up(HeadCentre - Pelvis));
            foreach (var p in order)
            {
                // a part's own texels are those it owns on the canvas (its Won)
                int own = _owner[p.Won[0]];
                int R = p.OutR, R2 = R * R + 2;
                foreach (int i in p.Won)
                {
                    int x = i % _W, y = i / _W;
                    for (int dy = -R; dy <= R; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        if (dx * dx + dy * dy > R2) continue;
                        int X = x + dx, Y = y + dy;
                        if (X < 0 || Y < 0 || X >= _W || Y >= _H) continue;
                        int k = Y * _W + X;
                        // a collar's ring falling on nothing under the head's lower half (the neck the head's picture
                        // stops short of) is the collar's inside in shade, not ink: inked it showed as a black notch
                        // between the hair and the collar
                        if (p.Lines && _owner[k] < 0 && Y > neck.y + NeckBelow && Mathf.Abs(X + 0.5f - neck.x) < NeckHalf)
                        { if (outCol[k].a == 0f || outCol[k] == Outline) outCol[k] = _col[i] * InsideShade + Color.black * (1f - InsideShade); continue; }
                        if (_owner[k] != own) outCol[k] = p.Alpha < 1f ? Over(outCol[k], Outline, p.Alpha) : Outline;
                    }
                }
                if (p.Alpha < 1f) foreach (int i in p.Won) outCol[i] = Over(outCol[i], _col[i], p.Alpha);
                else foreach (int i in p.Won) outCol[i] = _col[i];
            }

            // where the arm piece shows in the picture (its own texels that won), for its lights: one under a cape or
            // behind the body is not lit (PlaceGlows8)
            int[] armSeen = null;
            if (_drawnArm != null && _armParts1 > _armParts0)
            {
                var seen = _seenScratch ??= new List<int>(); seen.Clear();
                for (int i = 0; i < n; i++)
                {
                    int o = _owner[i];
                    if (o >= _armParts0 && o < _armParts1 && outCol[i] != Outline) seen.Add(SeenKey(i % _W - _GX, _GY - i / _W));
                }
                seen.Sort(); armSeen = seen.ToArray();
            }
            _drawnArmSeen = armSeen;
            // the arm piece again, alone with its ink: laid over a hood (whose picture carries its cloak's top over the
            // shoulders) so the arm sticks out of the cloak there too (the user's call, 2026-11-17)
            _drawnArmOver = null;
            if (WantArmOver && armSeen != null && armSeen.Length > 0)
            {
                if (_armOver == null || _armOver.Length != n) _armOver = new Color[n]; else System.Array.Clear(_armOver, 0, n);
                for (int i = 0; i < n; i++)
                {
                    int o = _owner[i];
                    if (o < _armParts0 || o >= _armParts1 || outCol[i] == Outline) continue;
                    _armOver[i] = outCol[i];
                    int x = i % _W, y = i / _W;
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int X = x + dx, Y = y + dy;
                        if (X < 0 || Y < 0 || X >= _W || Y >= _H) continue;
                        int k = Y * _W + X;
                        if (outCol[k] == Outline && _armOver[k].a == 0f) _armOver[k] = Outline;
                    }
                }
                _drawnArmOver = PixelSprite.FromPixels(_armOver, _W, _H, new Vector2Int(_GX, _GY), ppu, crop: true);
            }
            var sprite = PixelSprite.FromPixels(outCol, _W, _H, new Vector2Int(_GX, _GY), ppu, crop: true);

            // Penumbra's afterimage: the arm and weapon texels as they show in the picture, violet
            LastGhost = null;
            if (WantGhost && key == null)
            {
                if (_ghostPx == null || _ghostPx.Length != n) _ghostPx = new Color[n]; else System.Array.Clear(_ghostPx, 0, n);
                bool anyGhost = false;
                foreach (var p in order)
                {
                    if (!p.Ghost) continue;
                    foreach (int i in p.Won) { _ghostPx[i] = ArmPieces.Afterimage(outCol[i]); anyGhost = true; }
                }
                if (anyGhost) LastGhost = PixelSprite.FromPixels(_ghostPx, _W, _H, new Vector2Int(_GX, _GY), ppu, crop: true);
            }

            // A swing's weapon nearer the camera than the front of the head: the head is its own sprite ABOVE this
            // picture, so those texels go again on an overlay the rig sorts over the head (else a sweep passing
            // before the face vanishes under it and reads as cutting through the neck). An accessory's texels in
            // front of the head (the banner's pole and the hourglass's finials seen from behind) likewise.
            LastOver = null;
            Color[] overPx = null;
            Color[] OverPx()
            {
                if (overPx != null) return overPx;
                if (_over == null || _over.Length != n) _over = new Color[n]; else System.Array.Clear(_over, 0, n);
                return overPx = _over;
            }
            if (key == null && cardPart != null)
                foreach (int i in cardPart.Won) if (_z[i] > HeadFront) { OverPx(); overPx[i] = outCol[i]; }
            var headC = Locomotion8Screen(Up(HeadCentre - Pelvis));
            float headCz = Up(HeadCentre - Pelvis).z;
            // ARMS AND WEAPONS IN FRONT OF THE HEAD (the user, 2026-11-17: "arms and swords on top when appropriate"):
            // the head is its own sprite above this picture, so an arm, a glove's forearm, an arm piece or the held weapon
            // lying nearer the camera than the head's surface goes on the overlay too - at rest as in a swing (a guard's
            // fists before the face were hidden behind it)
            foreach (var p in order)
            {
                if (!p.OverHead && !p.Fronts) continue;
                foreach (int i in p.Won)
                {
                    int x = i % _W, y = i / _W;
                    // a back piece round the head (a collar, the hilts) covers it wherever it is well nearer than the head's
                    // middle (CoverMargin): the surface test lets the head's lower edge show through a collar standing
                    // close round it, and the bare middle took a cape's shoulders over the jaw's corners from the front
                    // an ARM (a limb or its gear, not the weapon) goes over the head only across the head itself: off it, the
                    // fallback (nearer than the head's centre) held every shoulder seen from behind, and the pauldron's and
                    // cloak's ink beside it went over a helm's lower rim as black ticks (the user, 2026-11-28, the great helm)
                    bool arm = p.Fronts && !p.Ghost;
                    if (p.Covers ? _z[i] <= headCz + CoverMargin : !InFrontOfHead(x, y, _z[i], headC, headCz, offHead: !arm)) continue;
                    OverPx();
                    int R = p.Covers ? Mathf.Min(p.OutR, CoverInk) : p.OutR, R2 = R * R + 2;   // over the face a fine line, as the head's own
                    overPx[i] = outCol[i];
                    if (p.NoInk) continue;   // a bib meets the face as cloth on skin: no ink between them (the hood's rule)
                    for (int dy = -R; dy <= R; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        if (dx * dx + dy * dy > R2) continue;
                        if (p.Covers && dy > 0) continue;   // nor under its lower edge: there it meets the head, cloth on hair (the bib's rule)
                        int X = x + dx, Y = y + dy;
                        if (X < 0 || Y < 0 || X >= _W || Y >= _H) continue;
                        int k = Y * _W + X;
                        // a collar's ring only where it lies on nothing (where the head is): its ink on the body
                        // below is the neckline's, and laid over the head it was a black tick on the chin
                        if (outCol[k] == Outline && _owner[k] != _owner[i] && (!p.Covers || _owner[k] < 0)) overPx[k] = Outline;
                    }
                }
            }
            Sprite overSprite = overPx != null ? PixelSprite.FromPixels(overPx, _W, _H, new Vector2Int(_GX, _GY), ppu, crop: true) : null;
            if (key != null) Keep(key, sprite, overSprite, _drawnArm);
            LastArm = _drawnArm;   // a swing's frames (key null) are the caller's, not cached
            LastArmSeen = _drawnArmSeen;
            LastArmOver = _drawnArmOver;
            LastOver = overSprite;
            return sprite;
        }

        /// <summary>A strip of limb gear along <paramref name="a"/>..<paramref name="b"/> (3D): a disc per half step, at the
        /// strip's radius and centre there, coloured across it - across the screen for a limb, top to sole for the foot
        /// (<paramref name="footUp"/>, the foot's own up).</summary>
        static void Sweep(Body8Art.Strip st, Body8Art.StripView sv, Vector3 a, Vector3 b, Vector3? footUp, List<Part> parts)
        {
            int id = parts.Count; parts.Add(new Part { OutR = st.OutR });
            int K = Body8Art.StripK;
            for (int j = 0; j < sv.N * 2; j++)
            {
                int i = j / 2;
                float r = sv.Rad[i];
                if (r <= 0f || sv.Cols[i * K] == '.') continue;
                float t = st.T0 + (st.T1 - st.T0) * (j + 0.5f) / (sv.N * 2);
                var P = Vector3.LerpUnclamped(a, b, t);
                Vector2 C;
                if (footUp.HasValue) { P += footUp.Value * (sv.Off[i] - 5f); C = Locomotion8Screen(P); }
                else C = Locomotion8Screen(P) + new Vector2((sv.Off[i] - 5f), 0f);
                for (int y = Mathf.FloorToInt(C.y - r); y <= Mathf.CeilToInt(C.y + r); y++)
                for (int x = Mathf.FloorToInt(C.x - r); x <= Mathf.CeilToInt(C.x + r); x++)
                {
                    if (x < 0 || y < 0 || x >= _W || y >= _H) continue;
                    float dx = x + 0.5f - C.x, dy = y + 0.5f - C.y, d2 = dx * dx + dy * dy;
                    if (d2 > r * r) continue;
                    float s = Mathf.Clamp((footUp.HasValue ? dy : dx) / r, -1f, 1f);
                    char ch = sv.Cols[i * K + Mathf.RoundToInt((s + 1f) * 0.5f * (K - 1))];
                    if (!st.Palette.TryGetValue(ch, out var col)) continue;
                    Put(x, y, P.z + Mathf.Sqrt(r * r - d2) + StripOnLimb, col, id);
                }
            }
        }

        /// <summary>A weapon card (views.js card()), flat - one with a form has its thickness (DrawSlab): each texel of the canvas finds the card texel under it through the
        /// card's projected axes; seen nearly edge-on the card is its middle column walked down its length, a strip
        /// ~2 texels wide.</summary>
        static void DrawCard(Weapon8.Card cd, int id)
        {
            // a weapon with its thickness (Body8.Thick); an overlay, or art with no form, stays a flat card
            if (!cd.Blend && DrawSlab(cd, id)) return;
            var art = cd.Art;
            var O = Locomotion8Screen(cd.O);
            Vector2 Us = new Vector2(cd.U.x, -cd.U.y + cd.U.z * Locomotion8.DepthY), Vs = new Vector2(cd.V.x, -cd.V.y + cd.V.z * Locomotion8.DepthY);
            float det = Us.x * Vs.y - Us.y * Vs.x;
            bool edge = Mathf.Abs(det) < 0.09f * Us.magnitude * Vs.magnitude;
            // the screen box of the card's corners
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var (a, b) in new[] { (0f, 0f), (art.W, 0f), (0f, art.H), (art.W, art.H) })
            {
                var c = O + Us * (a - art.Pivot.x) + Vs * (b - art.Pivot.y);
                minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x); minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
            }
            float vl2 = Mathf.Max(1e-6f, Vs.sqrMagnitude), vl = Mathf.Sqrt(vl2);
            for (int y = Mathf.Max(0, Mathf.FloorToInt(minY) - 2); y <= Mathf.Min(_H - 1, Mathf.CeilToInt(maxY) + 2); y++)
            for (int x = Mathf.Max(0, Mathf.FloorToInt(minX) - 2); x <= Mathf.Min(_W - 1, Mathf.CeilToInt(maxX) + 2); x++)
            {
                float px = x + 0.5f - O.x, py = y + 0.5f - O.y;
                Color32 c; float z;
                if (!edge)
                {
                    float a = (px * Vs.y - py * Vs.x) / det, b = (Us.x * py - Us.y * px) / det;
                    c = art.At(Mathf.FloorToInt(art.Pivot.x + a), Mathf.FloorToInt(art.Pivot.y + b));
                    z = cd.O.z + cd.U.z * a + cd.V.z * b;
                    if (cd.Blend)
                    {
                        // over the card beneath, where it is what shows here
                        int k = y * _W + x;
                        if (c.a > 0 && _owner[k] == id && Mathf.Abs(_z[k] - z) < 1.5f + Weapon8.MaxHalf) _col[k] = Over(_col[k], c, c.a / 255f);
                        continue;
                    }
                    if (c.a < 128) continue;
                }
                else
                {
                    if (cd.Blend) continue;
                    float b = (px * Vs.x + py * Vs.y) / vl2, side = (px * Vs.y - py * Vs.x) / vl;
                    if (Mathf.Abs(side) > 1.2f) continue;
                    int v = Mathf.FloorToInt(art.Pivot.y + b);
                    c = default;
                    for (int u = art.Mid; u >= 0; u--) { c = art.At(u, v); if (c.a >= 128) break; }
                    if (c.a < 128) continue;
                    z = cd.O.z + cd.V.z * b;
                }
                Put(x, y, z, c, id);
            }
        }

        /// <summary>The head with a helm on (views.js: Hoplite's helm, centre 122.5, half 19 x 16 x 17.5, rounded) as an
        /// ellipsoid: is a texel at (x, y), depth z, in front of it? Beside it (the ray misses), it is when nearer the camera
        /// than the head's centre: the helm's picture is wider than this ellipsoid, and would hide the hourglass's posts
        /// standing beside it seen from behind, which the mock's depth shows.</summary>
        const float HeadCentre = 122f, HeadRx = 20f, HeadRy = 17f, HeadRz = 18f;
        /// <summary>Under the head (screen texels below its centre, half across): where a collar's inside shows round the
        /// neck, and how dark it is there.</summary>
        const float NeckBelow = 4f, NeckHalf = 15f, InsideShade = 0.6f;
        /// <param name="offHead">What a texel off the head's ellipse answers: nearer than the head's centre (an accessory's post
        /// beside a wide helm), or never (an arm).</param>
        static bool InFrontOfHead(int x, int y, float z, Vector2 c, float cz, bool offHead = true)
        {
            // the ray through the texel: drawn (px, py, pz) with py = DepthY * pz - sy (sy the screen offset, down)
            float u = (x + 0.5f - c.x) / HeadRx, sy = y + 0.5f - c.y, k = Locomotion8.DepthY;
            // the centre's height on the ray at the centre's depth is 0, so solve about it: dy = k * dz - sy
            float A = (k / HeadRy) * (k / HeadRy) + 1f / (HeadRz * HeadRz), B = -2f * k * sy / (HeadRy * HeadRy), C = (sy / HeadRy) * (sy / HeadRy) + u * u - 1f;
            float disc = B * B - 4f * A * C;
            if (disc < 0f) return offHead && z > cz;
            float dz = (-B + Mathf.Sqrt(disc)) / (2f * A);
            return z > cz + dz;
        }

        static Color Over(Color under, Color c, float a)
        {
            float oa = a + under.a * (1f - a);
            if (oa <= 0f) return Color.clear;
            var rgb = ((Vector4)c * a + (Vector4)under * (under.a * (1f - a))) / oa;
            return new Color(rgb.x, rgb.y, rgb.z, oa);
        }

        static void Put(int x, int y, float z, Color col, int id)
        {
            int k = y * _W + x;
            if (_under[k] && _owner[k] != id) { _under[k] = false; _z[k] = z; _col[k] = col; _owner[k] = id; return; }
            // an arm piece sticks out OVER a back piece's cloth (the user's call, 2026-11-17), whatever the depth
            if (_armParts1 > _armParts0 && id >= _armParts0 && id < _armParts1)
            {
                int o = _owner[k];
                if (o >= 0 && (o < _armParts0 || o >= _armParts1) && _parts[o].Cloth) { _z[k] = z; _col[k] = col; _owner[k] = id; return; }
            }
            if (z <= _z[k]) return;
            _z[k] = z; _col[k] = col; _owner[k] = id;
        }

        /// <summary>A texel that gives way to everything else (a dash's swung cape carried across the body): drawn only
        /// on nothing, and any other part's texel later takes its place whatever the depth.</summary>
        static void PutUnder(int x, int y, float z, Color col, int id)
        {
            int k = y * _W + x;
            if (_owner[k] >= 0 && _owner[k] != id && !_under[k]) return;
            if (_owner[k] == id && z <= _z[k]) return;
            _z[k] = z; _col[k] = col; _owner[k] = id; _under[k] = true;
        }

        /// <summary>A limb from <paramref name="a"/> to <paramref name="b"/> (3D, texels), its depth the axis's plus the
        /// round of the limb; coloured by (along 0..1, across -1..1 lit from the left).</summary>
        /// <summary>The swing a tucked fist's pump is measured against (degrees, the Dash lean's arm at 4.6).</summary>
        public const float TuckArm = 30f;

        /// <summary>The smear: each swinging leg whose boot moved far since the last picture leaves its shin and boot,
        /// dithered pale, at three moments between - thinner the older - drawn under every other part.</summary>
        static void SmearLegs(Locomotion8.Pose pose, Locomotion8.Gait gait, float phase, float size, Dictionary<char, Color> suit, List<Part> parts)
        {
            float step = 1f / Mathf.Max(1, gait.Frames), facing = Mathf.Atan2(-pose.Forward.z, pose.Forward.x) * Mathf.Rad2Deg;
            var was = Locomotion8.PoseAt(facing, gait, phase - step, size);
            suit.TryGetValue('l', out var light); suit.TryGetValue('h', out var bright);
            for (int n = 0; n < 2; n++)
            {
                if (Mathf.Repeat(phase + n * 0.5f, 1f) < gait.Stance) continue;   // planted: no smear
                var now = n == 0 ? pose.A : pose.B; var then = n == 0 ? was.A : was.B;
                if ((Locomotion8Screen(now.Toe) - Locomotion8Screen(then.Toe)).magnitude < SmearFrom) continue;
                int id = parts.Count; parts.Add(new Part { OutR = 0, Bias = -1000f });
                foreach (float q in new[] { 0.25f, 0.5f, 0.75f })
                {
                    var g = Locomotion8.PoseAt(facing, gait, phase - step * q, size);
                    var leg = n == 0 ? g.A : g.B;
                    float thin = 1f - 0.4f * q;
                    GhostCapsule(leg.Knee, leg.AnkleJoint, 3.6f * thin, light, bright, id);
                    GhostCapsule(leg.Heel, leg.Toe, 2.4f * thin, light, bright, id);
                }
            }
        }

        static void GhostCapsule(Vector3 a, Vector3 b, float rad, Color c0, Color c1, int id)
        {
            var A = Locomotion8Screen(a); var B = Locomotion8Screen(b);
            float dx = B.x - A.x, dy = B.y - A.y, l2 = Mathf.Max(1e-6f, dx * dx + dy * dy);
            for (int y = Mathf.FloorToInt(Mathf.Min(A.y, B.y) - rad); y <= Mathf.CeilToInt(Mathf.Max(A.y, B.y) + rad); y++)
            for (int x = Mathf.FloorToInt(Mathf.Min(A.x, B.x) - rad); x <= Mathf.CeilToInt(Mathf.Max(A.x, B.x) + rad); x++)
            {
                if (x < 0 || y < 0 || x >= _W || y >= _H) continue;
                float px = x + 0.5f - A.x, py = y + 0.5f - A.y;
                float u = Mathf.Clamp01((px * dx + py * dy) / l2);
                float qx = px - u * dx, qy = py - u * dy;
                if (qx * qx + qy * qy > rad * rad) continue;
                PutUnder(x, y, -1000f, ((x + y) & 1) == 0 ? c0 : c1, id);   // a checker of the two light tones
            }
        }

        static void Capsule(Vector3 a, Vector3 b, float rad, System.Func<float, float, Color> col, int id)
        {
            var A = Locomotion8Screen(a); var B = Locomotion8Screen(b);
            float dx = B.x - A.x, dy = B.y - A.y, l2 = Mathf.Max(1e-6f, dx * dx + dy * dy);
            for (int y = Mathf.FloorToInt(Mathf.Min(A.y, B.y) - rad); y <= Mathf.CeilToInt(Mathf.Max(A.y, B.y) + rad); y++)
            for (int x = Mathf.FloorToInt(Mathf.Min(A.x, B.x) - rad); x <= Mathf.CeilToInt(Mathf.Max(A.x, B.x) + rad); x++)
            {
                if (x < 0 || y < 0 || x >= _W || y >= _H) continue;
                float px = x + 0.5f - A.x, py = y + 0.5f - A.y;
                float u = Mathf.Clamp01((px * dx + py * dy) / l2);
                float qx = px - u * dx, qy = py - u * dy, d2 = qx * qx + qy * qy;
                if (d2 > rad * rad) continue;
                float s = (x + 0.5f - (A.x + u * dx)) / rad;
                float z = Mathf.Lerp(a.z, b.z, u) + Mathf.Sqrt(rad * rad - d2);
                Put(x, y, z, col(u, s), id);
            }
        }

        static Vector2 Locomotion8Screen(Vector3 p) => new Vector2(_GX + p.x, _GY - p.y + p.z * Locomotion8.DepthY);
    }
}
