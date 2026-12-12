using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Lighting;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Colossus;
using P = Convergence.Bosses.ColossusPainter;
using K = Convergence.Bosses.KnightPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// The Colossus on screen: THE KNIGHT (redrawn at the player's density, settled 2026-12-12 - see
    /// <see cref="KnightPainter"/>): the standing legs at each plate stage, the kneel's knees and torso at each wear
    /// tier, the eyes, the arms and fists (closed, the open palms, the clench), the swat's arm, the death and its
    /// ruins, and the ruin it sleeps in. All of it sorts UNDER the player (fixed orders below the depth band).
    ///
    /// Painting is dear (a kneel's body is about a second of work), so every picture is painted in the background a
    /// few milliseconds a frame (<see cref="ColossusStudio"/>) AHEAD of when it is wanted - the next plate stage of
    /// each foot, the next wear tier, the death - and only what is current is kept. Until a picture is ready the one
    /// before it stays on screen (never a hole, never a hitch); only the sleeping ruin is painted at once, at spawn.
    /// It outlives the body: at death it is handed to the floor, drains, crumbles, and keeps the ruins.
    /// </summary>
    public class ColossusLook : MonoBehaviour
    {
        // sorting: over the floor's warnings, under every body (the depth band starts at SortingOrders.DepthBase)
        const int OrdRuin = 20, OrdRuins = 21, OrdLeg = 30, OrdDebris = 34, OrdRubble = 36, OrdKnee = 40, OrdTorso = 50, OrdArm = 60, OrdSwat = 80;

        static readonly Color Teal = new(0.31f, 0.85f, 0.78f);
        static readonly Color32[] MossRamp = { P.Moss[3], P.Moss[2], P.Moss[1], P.Moss[0], P.Moss[0], P.Out };
        static readonly Color32[] Dusty = { new(232, 228, 214, 255), new(206, 200, 182, 255), new(176, 170, 150, 255), new(140, 136, 118, 255), new(100, 98, 86, 255), new(60, 58, 50, 255) };
        static readonly Color32[] Lit = { P.Glow1, P.Glow1, P.Glow0, P.Glow0, new(40, 120, 112, 255), new(20, 60, 56, 255) };
        static readonly Color32 CrackC = new(13, 12, 12, 255);

        [SerializeField] Colossus _boss;
        [SerializeField] ColossusFloor _floor;
        [SerializeField] SpriteRenderer _ground;
        [SerializeField] Glow[] _footGlow = new Glow[2];
        [SerializeField] Glow[] _palmGlow = new Glow[2];
        [SerializeField] Glow _eyeGlow;
        [SerializeField] int _tier = -1, _shownTier = -1;
        [SerializeField] bool _awake, _felled, _crumbled, _deadQueued;
        [SerializeField] float _deathT;
        [SerializeField] Vector2 _deathLean;
        [SerializeField] float _deathKneel;
        [SerializeField] float[] _deathFistZ = new float[2];
        [SerializeField] int[] _stage = { -1, -1 };
        [SerializeField] bool[] _regrow = new bool[2];

        ColossusStudio _studio;
        ColossusStudio Studio => _studio ??= new ColossusStudio();
        /// <summary>DEV: jobs still waiting to paint.</summary>
        public int DevPending => Studio.Pending;

        // the pieces on screen
        ColossusPiece _toppled, _torso, _eyes, _ruins, _deadTorso;
        ColossusPiece[] _rubble = new ColossusPiece[2], _leg = new ColossusPiece[2], _legLit = new ColossusPiece[2], _legFlash = new ColossusPiece[2], _debris = new ColossusPiece[2];
        ColossusPiece[] _knee = new ColossusPiece[2], _deadKnee = new ColossusPiece[2];
        ColossusPiece[] _arm = new ColossusPiece[2], _deadArm = new ColossusPiece[2], _fist = new ColossusPiece[2], _deadFist = new ColossusPiece[2], _crack = new ColossusPiece[2], _fistFlash = new ColossusPiece[2];
        ColossusPiece[] _swatArm = new ColossusPiece[2], _hand = new ColossusPiece[2], _smear = new ColossusPiece[2];

        // what is painted (only what is current, and what is wanted next)
        sealed class LegArt { public ColossusCanvas Leg, Lit, Flash, Debris; }
        sealed class Tier { public ColossusCanvas[] Knee = new ColossusCanvas[2], Arm = new ColossusCanvas[2], Fist = new ColossusCanvas[2]; }
        readonly Dictionary<int, LegArt> _legArt = new();
        readonly Dictionary<int, Tier> _tiers = new();
        readonly Dictionary<int, ColossusCanvas> _torsoOf = new();
        ColossusCanvas _eyesCv, _ruinsCv;
        ColossusCanvas[] _asleepLeg = new ColossusCanvas[2];
        ColossusCanvas[] _lime = new ColossusCanvas[2], _red = new ColossusCanvas[2], _empty = new ColossusCanvas[2];
        readonly bool[] _palmShown = new bool[2];
        ColossusCanvas[] _clenchArm = new ColossusCanvas[2], _clenchFist = new ColossusCanvas[2];
        int _clenchTier = -1;
        ColossusCanvas[] _vamb = new ColossusCanvas[2], _handCv = new ColossusCanvas[2], _smearCv = new ColossusCanvas[2];
        Tier _dead; ColossusCanvas _deadTorsoCv;
        readonly ColossusCanvas[] _showingFist = new ColossusCanvas[2];
        readonly ColossusCanvas[] _showingArm = new ColossusCanvas[2];
        readonly Dictionary<ColossusCanvas, ColossusCanvas> _flashOf = new();
        readonly HashSet<string> _queued = new();

        // ------------------------------------------------------------------ building

        public static ColossusLook Build(Colossus boss, Transform room)
        {
            var go = new GameObject("colossus.look");
            go.transform.SetParent(room, false);
            var look = go.AddComponent<ColossusLook>();
            look._boss = boss;
            look.Make();
            return look;
        }

        void Make()
        {
            _floor = ColossusFloor.Build(transform, _boss);
            _ground = ColossusFloor.Ground(transform);
            _toppled = ColossusPiece.Make(transform, "toppled", OrdRuin);
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "l" : "r";
                _leg[i] = ColossusPiece.Make(transform, "leg." + s, OrdLeg);
                _legLit[i] = ColossusPiece.Make(transform, "leg.lit." + s, OrdLeg + 1);
                _legFlash[i] = ColossusPiece.Make(transform, "leg.flash." + s, OrdLeg + 2);
                _debris[i] = ColossusPiece.Make(transform, "debris." + s, OrdDebris);
                _rubble[i] = ColossusPiece.Make(transform, "rubble." + s, OrdRubble);
                _knee[i] = ColossusPiece.Make(transform, "knee." + s, OrdKnee + i);
                _deadKnee[i] = ColossusPiece.Make(transform, "knee.dead." + s, OrdKnee + 4 + i);
                int a = OrdArm + i * 8;
                _arm[i] = ColossusPiece.Make(transform, "arm." + s, a);
                _deadArm[i] = ColossusPiece.Make(transform, "arm.dead." + s, a + 1);
                _fist[i] = ColossusPiece.Make(transform, "fist." + s, a + 2);
                _deadFist[i] = ColossusPiece.Make(transform, "fist.dead." + s, a + 3);
                _crack[i] = ColossusPiece.Make(transform, "fist.cracks." + s, a + 4);
                _fistFlash[i] = ColossusPiece.Make(transform, "fist.flash." + s, a + 6);
                _swatArm[i] = ColossusPiece.Make(transform, "swat.arm." + s, OrdSwat);
                _smear[i] = ColossusPiece.Make(transform, "smear." + s, OrdSwat + 1);
                _hand[i] = ColossusPiece.Make(transform, "hand." + s, OrdSwat + 2);
                _footGlow[i] = Light("light.foot." + s, 2.4f);
                _footGlow[i].transform.position = (i == 0 ? T.FootL : T.FootR) + Vector2.down * 0.4f;
                _palmGlow[i] = Light("light.palm." + s, 2.2f);
            }
            _torso = ColossusPiece.Make(transform, "torso", OrdTorso);
            _eyes = ColossusPiece.Make(transform, "eyes", OrdTorso + 1);
            _deadTorso = ColossusPiece.Make(transform, "torso.dead", OrdTorso + 2);
            _ruins = ColossusPiece.Make(transform, "ruins", OrdRuins);
            _eyeGlow = Light("light.eyes", 2.6f);
            foreach (var p in AllPieces()) p.Alpha = 0f;

            // the solid block fallen between the feet stays with the ruins, so it lives here
            var block = new GameObject("toppled.body");
            block.transform.SetParent(transform, false);
            var bc = block.AddComponent<BoxCollider2D>();
            bc.offset = T.Toppled.center; bc.size = T.Toppled.size;

            // AT ONCE: what is seen on the first frame - the sleeping ruin (legs, the toppled block, the rubble)
            Run(PaintAsleep());

            // IN THE BACKGROUND, while it sleeps: what the fight wants first, first
            for (int i = 0; i < 2; i++) QueueLeg(i == 0 ? -1 : 1, 0);
            QueueTier(0);
            Queue("eyes", Paint(K.EyesPic, p => p.Helm(0, 0, 1, 0), p => _eyesCv = p.P.Take(255, (x, s) => K.Slit(x, s, 0, 0, true) != 0)));
            for (int i = 0; i < 2; i++) QueuePalms(i);
            for (int i = 0; i < 2; i++) QueueLeg(i == 0 ? -1 : 1, 1);
            for (int i = 0; i < 2; i++) QueueSwat(i);
        }

        /// <summary>A light of its own, moved by hand (a piece's corner is not where its light belongs).</summary>
        Glow Light(string name, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return Glow.Attach(go, radius, Teal, 0f, 0.05f);
        }

        IEnumerable<ColossusPiece> AllPieces()
        {
            for (int i = 0; i < 2; i++)
            {
                yield return _leg[i]; yield return _legLit[i]; yield return _legFlash[i]; yield return _debris[i]; yield return _rubble[i];
                yield return _knee[i]; yield return _deadKnee[i];
                yield return _arm[i]; yield return _deadArm[i]; yield return _fist[i]; yield return _deadFist[i]; yield return _crack[i]; yield return _fistFlash[i];
                yield return _swatArm[i]; yield return _hand[i]; yield return _smear[i];
            }
            yield return _toppled; yield return _torso; yield return _eyes; yield return _deadTorso; yield return _ruins;
        }

        // ------------------------------------------------------------------ painting

        static void Run(IEnumerable steps) { foreach (var _ in steps) { } }

        void Queue(string key, IEnumerable steps, bool first = false)
        {
            if (_queued.Contains(key)) { if (first) Studio.Promote(key); return; }
            _queued.Add(key);
            Studio.Queue(key, null, Done(key, steps), null, first);
        }

        IEnumerable Done(string key, IEnumerable steps)
        {
            foreach (var _ in steps) yield return null;
            _queued.Remove(key);
        }

        /// <summary>A picture: its window made when the job starts (the buffers live only while it paints), designed,
        /// painted a band at a time, then taken apart into the game's canvases.</summary>
        static IEnumerable Paint(Func<KnightPic> pic, Action<K> design, Action<K> take)
        {
            var p = new K(pic());
            design(p); p.Close();
            foreach (var _ in p.Run()) yield return null;
            yield return null;
            take(p);
        }

        IEnumerable PaintAsleep()
        {
            return Paint(K.StandPic, p => p.Asleep(), p =>
            {
                var top = p.P.Take(K.GToppled);
                _toppled.Show(top); _toppled.Alpha = 1f;
                for (int i = 0; i < 2; i++)
                {
                    _asleepLeg[i] = p.P.Take(i == 0 ? K.GLegL : K.GLegR);
                    _leg[i].Show(_asleepLeg[i]); _leg[i].Alpha = 1f;
                    var rb = p.P.Take(i == 0 ? K.GRubbleL : K.GRubbleR);
                    _rubble[i].Show(rb); _rubble[i].Alpha = 1f;
                }
            });
        }

        static int LegKey(int side, int stage) => (side < 0 ? 0 : 10) + stage;

        /// <summary>One leg at a plate stage: painted plain, then lit (the open window's light kept as an overlay of
        /// what changed), and the plate's fall on the floor.</summary>
        void QueueLeg(int side, int stage, bool first = false)
        {
            int key = LegKey(side, stage);
            if (_legArt.ContainsKey(key) || (_queued.Contains("leg" + key) && !first)) return;
            var art = new LegArt();
            IEnumerable Steps()
            {
                ColossusCanvas plain = null;
                foreach (var _ in Paint(() => K.LegPic(side), p => p.Leg(side, stage, false, false), p => plain = p.P.Take(K.GLeg))) yield return null;
                ColossusCanvas lit = null;
                foreach (var _ in Paint(() => K.LegPic(side), p => p.Leg(side, stage, true, false), p => lit = p.P.Take(K.GLeg))) yield return null;
                if (stage >= 2) foreach (var _ in Paint(() => K.LegPic(side), p => p.LegDebris(side, stage), p => art.Debris = p.P.Take(K.GDebris))) yield return null;
                art.Leg = plain;
                art.Lit = Diff(plain, lit);
                art.Flash = Flash(plain, 4.7f);
                _legArt[key] = art;
            }
            Queue("leg" + key, Steps(), first);
        }

        /// <summary>What a lit picture changed over a plain one (the same window): the overlay that fades the light in.</summary>
        static ColossusCanvas Diff(ColossusCanvas plain, ColossusCanvas lit)
        {
            if (plain == null || lit == null || plain.W != lit.W || plain.H != lit.H) return lit;
            var cv = lit.Like();
            for (int k = 0; k < lit.Px.Length; k++)
            {
                Color32 a = plain.Px[k], b = lit.Px[k];
                if (b.a == 0) continue;
                if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 6) cv.Px[k] = b;
            }
            return cv;
        }

        /// <summary>A white silhouette of a canvas below world height <paramref name="below"/> (a struck foot or fist).</summary>
        static ColossusCanvas Flash(ColossusCanvas src, float below = float.MaxValue)
        {
            if (src == null) return null;
            var cv = src.Like();
            var white = new Color32(255, 255, 255, 255);
            float y0 = src.Corner.y;
            for (int y = 0; y < src.H; y++)
            {
                if (y0 + (y + 0.5f) / src.Ppu > below) continue;
                for (int x = 0; x < src.W; x++) { int k = y * src.W + x; if (src.Px[k].a > 0) cv.Px[k] = white; }
            }
            return cv;
        }

        ColossusCanvas FlashOf(ColossusCanvas cv)
        {
            if (cv == null) return null;
            if (!_flashOf.TryGetValue(cv, out var f)) { if (_flashOf.Count > 8) _flashOf.Clear(); _flashOf[cv] = f = Flash(cv); }
            return f;
        }

        static double MossOf(int tier) => 1 - tier * 0.25;   // round 6: the moss thins as it wears

        /// <summary>A wear tier: the knees and torso (one picture), each arm, each closed fist.</summary>
        void QueueTier(int tier, bool first = false)
        {
            if (_tiers.ContainsKey(tier) || (_queued.Contains("tier" + tier) && !first)) return;
            var t = new Tier();
            IEnumerable Steps()
            {
                ColossusCanvas torso = null;
                foreach (var _ in Paint(K.KneelPic, p => { p.MossK = MossOf(tier); p.KneelBody(tier, true); }, p => { t.Knee[0] = p.P.Take(K.GKneeL); t.Knee[1] = p.P.Take(K.GKneeR); })) yield return null;
                foreach (var _ in Paint(K.KneelPic, p => { p.MossK = MossOf(tier); p.Only = K.GTorso; p.KneelBody(tier); }, p => torso = p.P.Take(K.GTorso))) yield return null;
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? -1 : 1, k = i;
                    foreach (var _ in Paint(() => K.HandPic(side, true), p => { p.MossK = MossOf(tier); p.Hand(side, K.HandKind.None, tier); }, p => t.Arm[k] = p.P.Take(K.GArm))) yield return null;
                    foreach (var _ in Paint(() => K.HandPic(side, false), p => { p.MossK = MossOf(tier); p.Only = K.GFist; p.Hand(side, K.HandKind.Closed, tier); }, p => t.Fist[k] = p.P.Take(K.GFist))) yield return null;
                }
                _torsoOf[tier] = torso;
                _tiers[tier] = t;
            }
            Queue("tier" + tier, Steps(), first);
        }

        void QueuePalms(int i)
        {
            int side = i == 0 ? -1 : 1;
            Queue("lime" + i, Paint(() => K.HandPic(side, false), p => { p.Only = K.GFist; p.Hand(side, K.HandKind.Lime, 0); }, p => _lime[i] = p.P.Take(K.GFist)));
            Queue("red" + i, Paint(() => K.HandPic(side, false), p => { p.Only = K.GFist; p.Hand(side, K.HandKind.Red, 0); }, p => _red[i] = p.P.Take(K.GFist)));
            Queue("empty" + i, Paint(() => K.HandPic(side, false), p => { p.Only = K.GFist; p.Hand(side, K.HandKind.Empty, 0); }, p => _empty[i] = p.P.Take(K.GFist)));
        }

        void QueueClench(int side, K.HandKind kind, int tier)
        {
            int i = side < 0 ? 0 : 1;
            IEnumerable Steps()
            {
                ColossusCanvas arm = null, fist = null;
                foreach (var _ in Paint(() => K.HandPic(side, true), p => { p.MossK = MossOf(tier); p.ArmOnly = true; p.Hand(side, kind, tier); }, p => arm = p.P.Take(K.GArm))) yield return null;
                foreach (var _ in Paint(() => K.HandPic(side, false), p => { p.MossK = MossOf(tier); p.Only = K.GFist; p.Hand(side, kind, tier); }, p => fist = p.P.Take(K.GFist))) yield return null;
                _clenchArm[i] = arm; _clenchFist[i] = fist; _clenchTier = tier;
                if (!_palmShown[i]) _showingFist[i] = null;
                _showingArm[i] = null;
            }
            Queue("clench" + i + "." + tier, Steps(), true);
        }

        /// <summary>The swat's arm, swinging toward the middle (dir = -side): the vambrace and the hand.</summary>
        void QueueSwat(int i)
        {
            int dir = i == 0 ? 1 : -1;
            Queue("vamb" + i, Paint(() => K.SwatPic(dir, true), p => { p.MossK = 0.75; p.Swat(dir, true); }, p => _vamb[i] = p.P.Take(K.GVamb)));
            Queue("hand" + i, Paint(() => K.SwatPic(dir, false), p => { p.MossK = 0.75; p.Only = K.GHand; p.Swat(dir); }, p => _handCv[i] = p.P.Take(K.GHand)));
        }

        /// <summary>The death's pictures: the drained kneel (palms up and empty, slit dark, every crystal grey), then
        /// the ruins. Wanted the moment it falls, so painted once the end is near.</summary>
        void QueueDeath(bool first = false)
        {
            if (_deadQueued) return;
            _deadQueued = true;
            var t = new Tier();
            IEnumerable Steps()
            {
                ColossusCanvas torso = null;
                foreach (var _ in Paint(K.KneelPic, p => { p.Dull = 1; p.MossK = 0.5; p.KneelBody(3, true); }, p => { t.Knee[0] = p.P.Take(K.GKneeL); t.Knee[1] = p.P.Take(K.GKneeR); })) yield return null;
                foreach (var _ in Paint(K.KneelPic, p => { p.Dull = 1; p.MossK = 0.5; p.Only = K.GTorso; p.KneelBody(3); }, p => torso = p.P.Take(K.GTorso))) yield return null;
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? -1 : 1, k = i;
                    foreach (var _ in Paint(() => K.HandPic(side, true), p => { p.Dull = 1; p.MossK = 0.5; p.Hand(side, K.HandKind.None, 3); }, p => t.Arm[k] = p.P.Take(K.GArm))) yield return null;
                    foreach (var _ in Paint(() => K.HandPic(side, false), p => { p.Dull = 1; p.MossK = 0.5; p.Only = K.GFist; p.Hand(side, K.HandKind.Empty, 3); }, p => t.Fist[k] = p.P.Take(K.GFist))) yield return null;
                }
                _deadTorsoCv = torso; _dead = t;
                foreach (var _ in Paint(K.RuinsPic, p => p.Ruins(), p => _ruinsCv = p.P.Take(K.GRuins))) yield return null;
            }
            Queue("death", Steps(), first);
        }

        // ------------------------------------------------------------------ the fight's moments

        public void ShedMoss(Colossus.Foot f, float amount)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(10 * amount));
            TexelFx.Sift(f.At + new Vector2(0f, 1.8f + f.Z + (float)P.Hash(n, (int)(f.Z * 100), 5) * 2.5f), MossRamp, 1.4f, 1.6f, n, 0.8f, SortingOrders.DepthBase - 1);
        }

        public void Waking() { }

        /// <summary>The first stomp lands: the moss shakes off both legs, a ring of dust, the cracks light. The legs
        /// turn awake the moment their picture is ready (a beat at worst; the sleeping ones stand till then).</summary>
        public void Woke()
        {
            _awake = true;
            for (int i = 0; i < 2; i++)
            {
                var at = i == 0 ? T.FootL : T.FootR;
                TexelFx.Sift(at + new Vector2(0f, 4.5f), MossRamp, 1.5f, 4f, 30, 1.2f, SortingOrders.DepthBase - 1);
                TexelFx.Shock(at + Vector2.down * 0.6f, Dusty, Dusty, 3.6f, 0.9f, true);
                QueueLeg(i == 0 ? -1 : 1, 0, true);
            }
        }

        public void Landed(Colossus.Foot f)
        {
            Dust(f.At + Vector2.down * 0.7f, 1.3f);
            int i = f.Side < 0 ? 0 : 1;
            if (_regrow[i]) { _regrow[i] = false; Dust(f.At, 1.6f); QueueLeg(f.Side, 1); }   // the new plate closes as the foot comes down
        }

        static int StageOf(int plate) => plate >= T.PlateHits ? 3 : plate >= T.PlateCrumble ? 2 : plate >= T.PlateCrack ? 1 : 0;

        /// <summary>A foot's plate wears: cracked, crumbling, broken off (chips, rubble; the picture follows).</summary>
        public void PlateWorn(Colossus.Foot f)
        {
            var at = f.At + Vector2.up * 0.5f;
            if (f.Bare) TexelFx.Chips(at, TexelFx.RubbleOf(false), Vector2.up, 2.6f, 20, 42f, 0.5f, SortingOrders.DepthBase - 1);
            else if (f.Plate == T.PlateCrack || f.Plate == T.PlateCrumble) TexelFx.Chips(at, Dusty, Vector2.up, 1.8f, 10, 34f, 0.4f, SortingOrders.DepthBase - 1);
            int stage = StageOf(f.Plate);
            QueueLeg(f.Side, stage, true);
            if (stage < 3) QueueLeg(f.Side, stage + 1);
        }

        /// <summary>The plate grows back over a foot while it kneels: it stands up PLATING OVER, and closes on its next stomp.</summary>
        public void Plated(Colossus.Foot f)
        {
            int i = f.Side < 0 ? 0 : 1;
            _regrow[i] = true;
            QueueLeg(f.Side, 4, true);
        }

        public void Dust(Vector2 at, float size)
        {
            TexelFx.Dust(at, Dusty, size);
            TexelFx.Puff(at, Dusty, Mathf.RoundToInt(10 * size), 9f * size, 0.5f, SortingOrders.DepthBase - 1);
        }

        /// <summary>It goes down: the kneel's pictures must be there now (painted on the spot if the background has not
        /// reached them - a hitch, never a hole).</summary>
        public void Kneeling()
        {
            int tier = Mathf.Max(0, _tier);
            if (!_tiers.ContainsKey(tier) && !_tiers.ContainsKey(_shownTier)) NowTier(tier);
        }

        void NowTier(int tier)
        {
            _queued.Remove("tier" + tier);
            var t = new Tier();
            ColossusCanvas torso = null;
            Run(Paint(K.KneelPic, p => { p.MossK = MossOf(tier); p.KneelBody(tier, true); }, p => { t.Knee[0] = p.P.Take(K.GKneeL); t.Knee[1] = p.P.Take(K.GKneeR); }));
            Run(Paint(K.KneelPic, p => { p.MossK = MossOf(tier); p.Only = K.GTorso; p.KneelBody(tier); }, p => torso = p.P.Take(K.GTorso)));
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1, k = i;
                Run(Paint(() => K.HandPic(side, true), p => { p.MossK = MossOf(tier); p.Hand(side, K.HandKind.None, tier); }, p => t.Arm[k] = p.P.Take(K.GArm)));
                Run(Paint(() => K.HandPic(side, false), p => { p.MossK = MossOf(tier); p.Only = K.GFist; p.Hand(side, K.HandKind.Closed, tier); }, p => t.Fist[k] = p.P.Take(K.GFist)));
            }
            _torsoOf[tier] = torso; _tiers[tier] = t;
            Studio.Queue("tier" + tier, null, Done("tier" + tier, Array.Empty<object>()), null);   // drop the queued duplicate
        }

        public void FistsDown(Colossus boss)
        {
            if (boss != null) foreach (var f in boss.Fists) Closed(f);
        }

        int Ix(Colossus.Fist f) => f.Side < 0 ? 0 : 1;

        Tier Shown => _tiers.TryGetValue(_shownTier, out var t) ? t : null;

        bool Clenched(int i) => _boss != null && (_boss.Power || _boss.Speed) && _boss.ClenchSide == (i == 0 ? -1 : 1) && _clenchFist[i] != null;

        public void Closed(Colossus.Fist f)
        {
            int i = Ix(f);
            var cv = Clenched(i) ? _clenchFist[i] : Shown?.Fist[i];
            _palmShown[i] = false;
            ShowFist(i, cv);
            _crack[i].Alpha = 0f;
        }

        void ShowFist(int i, ColossusCanvas cv)
        {
            if (cv == null || _showingFist[i] == cv) return;
            _showingFist[i] = cv;
            _fist[i].Show(cv);
            _fistFlash[i].Show(FlashOf(cv));
        }

        void ShowArm(int i, ColossusCanvas cv)
        {
            if (cv == null || _showingArm[i] == cv) return;
            _showingArm[i] = cv;
            _arm[i].Show(cv);
        }

        static readonly double[][] FistBlows = { new[] { -0.5, 0.5, 841.0 }, new[] { 0.6, -0.1, 842.0 }, new[] { -0.1, -0.5, 843.0 } };

        /// <summary>A closed fist struck: cracks across its plate from each blow so far (dark lines, only on the plate).</summary>
        public void Cracked(Colossus.Fist f)
        {
            int i = Ix(f);
            var src = _showingFist[i];
            if (src == null) return;
            var at = K.FistOf(f.Side);
            var blows = new List<double[]>();
            for (int b = 0; b < Mathf.Min(f.Hits, FistBlows.Length); b++) blows.Add(new[] { at[0] + FistBlows[b][0], at[1] + FistBlows[b][1], 4, FistBlows[b][2], 0.32 });
            var d = K.Cracks6(blows);
            var cv = src.Like();
            var c = src.Corner;
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    int k = y * src.W + x;
                    if (src.Own[k] != K.TagPlate) continue;
                    double wx = c.x + (x + 0.5) / src.Ppu, wy = c.y + (y + 0.5) / src.Ppu;
                    if (d(wx, wy) * KN.G < 1.7) cv.Px[k] = CrackC;
                }
            _crack[i].Show(cv);
            _crack[i].Alpha = 1f;
            TexelFx.Chips(f.At + new Vector2(0f, T.FistH), Dusty, Vector2.up, 1.6f, 9, 34f, 0.35f, SortingOrders.DepthBase - 1);
        }

        public void Opened(Colossus.Fist f)
        {
            int i = Ix(f);
            var cv = f.Mark == P.Mark.Red ? _red[i] : _lime[i];
            if (cv == null)
            {   // not reached yet: paint it now (a hitch, never a hole)
                int side = f.Side; bool red = f.Mark == P.Mark.Red;
                Run(Paint(() => K.HandPic(side, false), p => { p.Only = K.GFist; p.Hand(side, red ? K.HandKind.Red : K.HandKind.Lime, 0); }, p => cv = p.P.Take(K.GFist)));
                if (red) _red[i] = cv; else _lime[i] = cv;
            }
            _palmShown[i] = true;
            ShowFist(i, cv);
            _crack[i].Alpha = 0f;
            TexelFx.Chips(f.At + new Vector2(0f, 0.6f), TexelFx.RubbleOf(false), Vector2.up, 2.4f, 16, 40f, 0.45f, SortingOrders.DepthBase - 1);
        }

        public void Absorbed(Colossus.Fist f) => TexelFx.Motes(f.At + Vector2.up * 0.4f, new[] { P.RedC, P.RedC, P.RedD, P.RedD, P.RedD, P.RedD }, 1.4f, SortingOrders.DepthBase - 1, 10);

        static K.HandKind KindOf(P.Clench c) => c == P.Clench.Mended ? K.HandKind.Mended : c == P.Clench.Split ? K.HandKind.Split : K.HandKind.Closed;

        public void Clenched(Colossus boss)
        {
            int side = boss.ClenchSide;
            QueueClench(side, KindOf(boss.ClenchKind), Mathf.Max(0, _tier));
            if (boss.Speed) TexelFx.Motes(P.FistAt(side), Lit, 2.4f, SortingOrders.DepthBase - 1, 20);
        }

        public void Swatting(Colossus.Fist f, bool on) { }

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            Studio.Tick();
            if (_felled) { Death(Time.deltaTime); return; }
            if (_boss == null) return;

            // wear: the tier the bar is in, shown once painted; the next one painted ahead
            int tier = Mathf.Clamp(Mathf.FloorToInt(_boss.Wear * T.WearTiers), 0, T.WearTiers - 1);
            if (tier != _tier)
            {
                _tier = tier;
                QueueTier(tier, tier > 0);
                if (tier + 1 < T.WearTiers) QueueTier(tier + 1);
                if (_boss.ClenchSide != 0 && (_boss.Power || _boss.Speed) && _clenchTier != tier) QueueClench(_boss.ClenchSide, KindOf(_boss.ClenchKind), tier);
            }
            if (!_tiers.ContainsKey(_tier)) QueueTier(_tier);   // (after a domain reload the pictures are gone: paint them again)
            if (_tiers.ContainsKey(_tier) && _shownTier != _tier)
            {
                int old = _shownTier;
                _shownTier = _tier;
                for (int i = 0; i < 2; i++) { if (!_palmShown[i]) _showingFist[i] = null; _showingArm[i] = null; }
                if (old >= 0 && old < _tier) { _tiers.Remove(old); _torsoOf.Remove(old); }   // only what is current is kept
            }
            if (_boss.Wear >= 1f - T.FistsAt[T.FistsAt.Length - 1] - 0.05f || _tier >= T.WearTiers - 2) QueueDeath();

            Legs();
            Body();
            Arms();
        }

        void Legs()
        {
            float k = _boss.KneelK;
            float show = 1f - Mathf.Clamp01(k / 0.25f);
            for (int i = 0; i < 2; i++)
            {
                var f = _boss.Feet[i];
                int side = i == 0 ? -1 : 1;
                // the picture: the plate's stage once awake (the newest one painted), the sleeping legs till then
                if (_awake)
                {
                    int want = _regrow[i] ? 4 : StageOf(f.Plate);
                    QueueLeg(side, want);
                    int have = _legArt.ContainsKey(LegKey(side, want)) ? want : _stage[i];
                    if (have < 0 && _legArt.ContainsKey(LegKey(side, 0))) have = 0;
                    if (have != _stage[i] && have >= 0)
                    {
                        int was = _stage[i];
                        _stage[i] = have;
                        var art = _legArt[LegKey(side, have)];
                        _leg[i].Show(art.Leg); _legLit[i].Show(art.Lit); _legFlash[i].Show(art.Flash);
                        if (art.Debris != null) { _debris[i].Show(art.Debris); _debris[i].Alpha = 1f; }
                        else _debris[i].Alpha = 0f;
                        if (was > 0) _legArt.Remove(LegKey(side, was));   // stage 0 is kept: it comes back at every kneel
                    }
                }
                var lift = new Vector2(0f, f.Z);
                _leg[i].Offset = lift; _leg[i].Alpha = show;
                bool open = _stage[i] >= 0 && f.Open > 0f && !f.Lifting && !_boss.Dormant;
                float lit = open ? Mathf.Clamp01(f.Open / 0.5f) * (0.55f + 0.45f * Mathf.Clamp01(f.Open / 0.5f)) : 0f;
                _legLit[i].Offset = lift; _legLit[i].Alpha = show * lit;
                _legFlash[i].Offset = lift; _legFlash[i].Alpha = show * Mathf.Clamp01(f.Flash / 0.1f) * (open ? 0.55f : 0.3f);
                _footGlow[i].Intensity = show * lit * 0.7f;
                var tier = Shown;
                if (tier != null && _knee[i].Shown != tier.Knee[i]) _knee[i].Show(tier.Knee[i]);
                _knee[i].Offset = new Vector2(0f, (1f - k) * 2.45f);
                _knee[i].Alpha = _knee[i].Ready ? Mathf.Clamp01(k / 0.25f) : 0f;
            }
        }

        void Body()
        {
            float k = _boss.KneelK;
            var off = new Vector2(_boss.Lean.x, (1f - k) * 6f + _boss.Lean.y);
            if (_torsoOf.TryGetValue(_shownTier, out var tc) && _torso.Shown != tc) _torso.Show(tc);
            _torso.Offset = off; _torso.Alpha = k > 0f && _torso.Ready ? 1f : 0f;
            bool bright = _boss.EyesBright;
            if (_eyesCv != null && _eyes.Shown != _eyesCv) _eyes.Show(_eyesCv);
            if (_eyesCv == null && !_eyes.Ready) Queue("eyes", Paint(K.EyesPic, p => p.Helm(0, 0, 1, 0), p => _eyesCv = p.P.Take(255, (x, s) => K.Slit(x, s, 0, 0, true) != 0)));
            _eyes.Offset = off; _eyes.Alpha = k > 0f && _torso.Ready && _eyes.Ready ? (bright ? 0.85f + 0.15f * Mathf.Sin(Time.time * 9f) : 0.6f) : 0f;
            _eyeGlow.transform.position = new Vector2(off.x, 3.95f + off.y);
            _eyeGlow.Intensity = k > 0.5f ? (bright ? 0.8f : 0.25f) : 0f;
        }

        void Arms()
        {
            var fists = _boss.Fists;
            var tier = Shown;
            for (int i = 0; i < 2; i++)
            {
                Colossus.Fist f = null;
                foreach (var x in fists) if ((x.Side < 0 ? 0 : 1) == i) f = x;
                bool live = f != null && f.St != Colossus.FistSt.Waiting;
                if (!live)
                {
                    _arm[i].Alpha = _fist[i].Alpha = _crack[i].Alpha = _fistFlash[i].Alpha = _swatArm[i].Alpha = _hand[i].Alpha = _smear[i].Alpha = 0f;
                    _palmGlow[i].Intensity = 0f;
                    continue;
                }
                bool swat = f.St == Colossus.FistSt.Sweep || f.St == Colossus.FistSt.Recover;
                if (swat) { Swat(i, f); continue; }
                _swatArm[i].Alpha = _hand[i].Alpha = _smear[i].Alpha = 0f;
                ShowArm(i, Clenched(i) && _clenchArm[i] != null ? _clenchArm[i] : tier?.Arm[i]);
                if (_showingFist[i] == null) Closed(f);
                var lift = new Vector2(0f, f.Z);
                _fist[i].Offset = lift; _fist[i].Alpha = _showingFist[i] != null ? 1f : 0f;
                _crack[i].Offset = lift;
                _fistFlash[i].Offset = lift;
                float flash = Mathf.Clamp01(f.Flash / 0.12f) * 0.5f;
                bool absorbing = f.Absorb > 0f;
                _fistFlash[i].Alpha = absorbing ? 0.35f + 0.3f * Mathf.Sin(Time.time * 30f) : flash;
                _fistFlash[i].Sr.color = absorbing ? new Color(1f, 0.3f, 0.24f, _fistFlash[i].Alpha) : new Color(1f, 1f, 1f, _fistFlash[i].Alpha);
                bool open = f.Open && f.St == Colossus.FistSt.Down;
                _palmGlow[i].Intensity = open ? 0.6f : 0f;
                _palmGlow[i].Color = f.Mark == P.Mark.Red ? new Color(1f, 0.35f, 0.25f) : new Color(0.8f, 0.92f, 0.35f);
                _palmGlow[i].transform.position = f.At + new Vector2(0f, 0.95f + f.Z);
                _arm[i].Offset = lift;
                _arm[i].Alpha = _showingArm[i] != null ? 1f : 0f;
            }
        }

        /// <summary>THE SWAT: the vambrace from the wrist toward the shoulder (out of sight above), the open gauntlet
        /// upright at the floor with its fingers out, the smear behind; sorted over the torso.</summary>
        void Swat(int i, Colossus.Fist f)
        {
            _arm[i].Alpha = _fist[i].Alpha = _crack[i].Alpha = _fistFlash[i].Alpha = 0f;
            _palmGlow[i].Intensity = 0f;
            if (_vamb[i] == null || _handCv[i] == null)
            {   // not reached yet: paint them now
                int dir = i == 0 ? 1 : -1, k = i;
                if (_vamb[i] == null) Run(Paint(() => K.SwatPic(dir, true), p => { p.MossK = 0.75; p.Swat(dir, true); }, p => _vamb[k] = p.P.Take(K.GVamb)));
                if (_handCv[i] == null) Run(Paint(() => K.SwatPic(dir, false), p => { p.MossK = 0.75; p.Only = K.GHand; p.Swat(dir); }, p => _handCv[k] = p.P.Take(K.GHand)));
            }
            if (_swatArm[i].Shown != _vamb[i]) _swatArm[i].ShowPivoted(_vamb[i], PivotOf(_vamb[i], 0f, (float)K.SwatWrist));
            if (_hand[i].Shown != _handCv[i]) _hand[i].ShowPivoted(_handCv[i], PivotOf(_handCv[i], 0f, (float)K.SwatGround));
            if (_smearCv[i] == null) { _smearCv[i] = SmearCanvas(i == 0 ? 1 : -1); _smear[i].ShowPivoted(_smearCv[i], SmearPivot(_smearCv[i])); }
            var ground = new Vector2(f.At.x, f.At.y + f.Z);
            var wrist = ground + new Vector2(0f, (float)(K.SwatWrist - K.SwatGround));
            var shoulder = new Vector2(f.Sh.x, f.Sh.y + f.Sh.z);
            var up = shoulder - wrist;
            float ang = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            _swatArm[i].Offset = wrist;
            _swatArm[i].transform.rotation = Quaternion.Euler(0f, 0f, ang);
            _swatArm[i].Alpha = 1f;
            _hand[i].Offset = ground; _hand[i].Alpha = 1f;
            _smear[i].Offset = ground; _smear[i].Alpha = f.Smear;
        }

        /// <summary>Where a painted point (the mock's units) falls in a canvas, in texels from its bottom-left.</summary>
        static Vector2 PivotOf(ColossusCanvas cv, float x, float s) => new((x - cv.Corner.x) * cv.Ppu, (s - cv.Corner.y) * cv.Ppu);

        const int SmearW = 360, SmearH = 300;
        /// <summary>The smear behind a swatting hand: upright streaks trailing it (75 a unit, as the effects).</summary>
        static ColossusCanvas SmearCanvas(int dir)
        {
            var cv = new ColossusCanvas(Vector2.zero, SmearW, SmearH, P.U);
            var c = new Color32(220, 222, 205, 255);
            void Blend(int x, int y, float a)
            {
                if (x < 0 || y < 0 || x >= SmearW || y >= SmearH || a <= 0f) return;
                int k = y * SmearW + x; var o = cv.Px[k];
                float na = a + o.a / 255f * (1f - a);
                cv.Px[k] = new Color32(c.r, c.g, c.b, (byte)(Mathf.Clamp01(na) * 255f));
            }
            int cx = SmearW / 2;
            for (int k = 1; k <= 5; k++)
            {
                int bx = cx - dir * (30 + k * 30);
                float a = 0.5f / k;
                for (int y = 0; y < SmearH; y++)
                {
                    float fade = Mathf.Clamp01((SmearH - y) / 60f);
                    for (int w = 0; w < 4; w++) Blend(bx + w, y, a * fade);
                    if (y > 20 && y < SmearH - 50) Blend(bx - dir * 14, y, a * 0.7f * fade);
                }
            }
            return cv;
        }

        static Vector2 SmearPivot(ColossusCanvas cv) => new(SmearW / 2f, 0f);

        // ------------------------------------------------------------------ death: kneel, drain, crumble

        /// <summary>The body is gone (GameBootstrap destroys it this frame): this look is handed to the floor and
        /// plays the death - on its knees, palms up and empty, the eyes dark, every crystal draining grey - then
        /// crumbles to the ruins, which stay.</summary>
        public void Felled(Colossus boss)
        {
            _felled = true; _deathT = 0f;
            _deathKneel = boss.KneelK; _deathLean = boss.Lean;
            for (int i = 0; i < 2; i++)
            {
                _deathFistZ[i] = 9f;
                foreach (var f in boss.Fists) if ((f.Side < 0 ? 0 : 1) == i) _deathFistZ[i] = f.Z;
            }
            _boss = null;
            if (GameBootstrap.FloorRoot != null) transform.SetParent(GameBootstrap.FloorRoot, true);
            if (_floor != null) { Destroy(_floor.gameObject); _floor = null; }
            if (_dead == null || _ruinsCv == null)
            {   // not reached yet: paint the rest of it now (a hitch, never a hole)
                Studio.Clear(); _queued.Clear(); _deadQueued = false;
                QueueDeath(true);
                while (Studio.Busy) Studio.Tick();
            }
            int tier = Mathf.Max(0, _shownTier);
            if (Shown == null) NowTier(tier); _shownTier = tier;
            var t = Shown;
            for (int i = 0; i < 2; i++)
            {
                _knee[i].Show(t.Knee[i]); _deadKnee[i].Show(_dead.Knee[i]);
                ShowArm(i, t.Arm[i]); _deadArm[i].Show(_dead.Arm[i]);
                if (_empty[i] == null) { int side = i == 0 ? -1 : 1, k = i; Run(Paint(() => K.HandPic(side, false), p => { p.Only = K.GFist; p.Hand(side, K.HandKind.Empty, 0); }, p => _empty[k] = p.P.Take(K.GFist))); }
                _palmShown[i] = true; ShowFist(i, _empty[i]); _deadFist[i].Show(_dead.Fist[i]);
                _hand[i].Alpha = _smear[i].Alpha = _swatArm[i].Alpha = _crack[i].Alpha = _fistFlash[i].Alpha = 0f;
                _legLit[i].Alpha = _legFlash[i].Alpha = 0f;
                _footGlow[i].Intensity = 0f;
                _palmGlow[i].Intensity = 0.5f; _palmGlow[i].Color = Teal;
            }
            if (_torsoOf.TryGetValue(tier, out var tc)) _torso.Show(tc);
            _deadTorso.Show(_deadTorsoCv);
        }

        void Death(float dt)
        {
            _deathT += dt;
            float drain = Mathf.Max(0f, 1f - _deathT / (T.CrumbleAt * 0.85f));   // drained grey just before it crumbles
            if (!_crumbled)
            {
                // it settles fully onto its knees and straightens, and the light drains out of it
                float p = Mathf.Clamp01(_deathT / 0.8f), e = p * p * (3f - 2f * p);
                float k = Mathf.Lerp(_deathKneel, 1f, e);
                var lean = Vector2.Lerp(_deathLean, Vector2.zero, e);
                for (int i = 0; i < 2; i++)
                {
                    _leg[i].Alpha = 1f - Mathf.Clamp01(k / 0.25f); _debris[i].Alpha = _leg[i].Alpha;
                    var kneeOff = new Vector2(0f, (1f - k) * 2.45f);
                    _knee[i].Offset = _deadKnee[i].Offset = kneeOff;
                    _knee[i].Alpha = Mathf.Clamp01(k / 0.25f); _deadKnee[i].Alpha = _knee[i].Alpha * (1f - drain);
                    _deathFistZ[i] = Mathf.Max(0f, _deathFistZ[i] - dt * 9f);
                    var lift = new Vector2(0f, _deathFistZ[i]);
                    _fist[i].Offset = _deadFist[i].Offset = lift; _fist[i].Alpha = 1f; _deadFist[i].Alpha = 1f - drain;
                    _arm[i].Offset = _deadArm[i].Offset = lift; _arm[i].Alpha = 1f; _deadArm[i].Alpha = 1f - drain;
                    _palmGlow[i].Intensity = 0.5f * drain;
                    _palmGlow[i].transform.position = (Vector2)P.FistAt(i == 0 ? -1 : 1) + new Vector2(0f, 0.95f + _deathFistZ[i]);
                }
                var off = new Vector2(lean.x, (1f - k) * 6f + lean.y);
                _torso.Offset = _deadTorso.Offset = off; _torso.Alpha = 1f; _deadTorso.Alpha = 1f - drain;
                _eyes.Alpha = 0f; _eyeGlow.Intensity = 0f;
                if (_deathT >= T.CrumbleAt) Crumble();
            }
            else for (int i = 0; i < 2; i++) _palmGlow[i].Intensity = 0f;
        }

        /// <summary>THE CRUMBLE (the user's pick): it breaks apart into heaps where the knees and fists were, the helm
        /// propped among them. The heaps stay.</summary>
        void Crumble()
        {
            _crumbled = true;
            Studio.Clear();
            _ruins.Show(_ruinsCv); _ruins.Alpha = 1f;
            foreach (var p in new[] { _torso, _deadTorso, _eyes, _leg[0], _leg[1], _debris[0], _debris[1], _knee[0], _knee[1], _deadKnee[0], _deadKnee[1], _arm[0], _arm[1], _deadArm[0], _deadArm[1], _fist[0], _fist[1], _deadFist[0], _deadFist[1] }) p.Alpha = 0f;
            CameraKick.Kick(Vector2.down, 0.35f);
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Rubble, new Vector2(0f, 2f));
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.ColossusStomp, new Vector2(0f, 2f));
            var stone = TexelFx.RubbleOf(false);
            foreach (var at in new[] { new Vector2(-4.2f, 1.7f), new Vector2(4.2f, 1.7f), T.FistL, T.FistR, new Vector2(0f, 2.6f) })
            {
                TexelFx.Rubble(at, stone, 3.5f, 14, 2.2f);
                Dust(at, 1.6f);
            }
        }

        public void Cease()
        {
            if (_felled) return;          // the ruins stay with the floor
            Studio.Clear();
        }
    }
}
