using System;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Lighting;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Colossus;
using P = Convergence.Bosses.ColossusPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// The Colossus on screen: every piece of it (legs, knees, the torso and its eyes, arms, fists, the swat's
    /// hands), the ruin it sleeps in, and the floor's warnings - read off the fight each frame. All of it sorts
    /// UNDER the player (fixed orders below the depth band): the user's call, the player is always drawn in front.
    ///
    /// The pictures are painted by <see cref="ColossusStudio"/> in the background - the sleeping legs and the ruin
    /// at spawn, the rest while it sleeps; wear (1 - health, in <see cref="Tuning.Colossus.WearTiers"/> steps) is
    /// painted again as the bar falls. It outlives the body: at death it is handed to the floor and plays the
    /// kneel, the draining light and the crumble, then keeps the heaps.
    /// </summary>
    public class ColossusLook : MonoBehaviour
    {
        // sorting: over the floor's warnings, under every body (the depth band starts at SortingOrders.DepthBase)
        const int OrdRuin = 20, OrdRuins = 21, OrdLeg = 30, OrdKnee = 40, OrdTorso = 50, OrdArm = 60, OrdSwat = 80;

        static readonly Color Teal = new(0.31f, 0.85f, 0.78f);
        static readonly Color32[] MossRamp = { P.Moss[3], P.Moss[2], P.Moss[1], P.Moss[0], P.Moss[0], P.Out };
        static readonly Color32[] Dusty = { new(232, 228, 214, 255), new(206, 200, 182, 255), new(176, 170, 150, 255), new(140, 136, 118, 255), new(100, 98, 86, 255), new(60, 58, 50, 255) };
        static readonly Color32[] Lit = { P.Glow1, P.Glow1, P.Glow0, P.Glow0, new(40, 120, 112, 255), new(20, 60, 56, 255) };

        [SerializeField] Colossus _boss;
        [SerializeField] ColossusFloor _floor;
        [SerializeField] SpriteRenderer _ground;
        [SerializeField] Glow[] _footGlow = new Glow[2];
        [SerializeField] Glow[] _palmGlow = new Glow[2];
        [SerializeField] Glow _eyeGlow;
        [SerializeField] int _tier = -1, _paintedLegs = -1, _paintedBody = -1;
        [SerializeField] bool _awake, _felled, _crumbled;
        [SerializeField] float _deathT;
        // what the death plays from
        [SerializeField] Vector2 _deathLean;
        [SerializeField] float _deathKneel;
        [SerializeField] float[] _deathFistZ = new float[2];

        ColossusStudio _studio;
        ColossusPiece[] _leg = new ColossusPiece[2], _legLit = new ColossusPiece[2], _legFlash = new ColossusPiece[2], _knee = new ColossusPiece[2];
        ColossusPiece[] _arm = new ColossusPiece[2], _fist = new ColossusPiece[2], _crack = new ColossusPiece[2], _fistFlash = new ColossusPiece[2], _palmLight = new ColossusPiece[2];
        ColossusPiece[] _hand = new ColossusPiece[2], _smear = new ColossusPiece[2], _rubble = new ColossusPiece[2];
        ColossusPiece _torso, _eyes, _toppled, _ruins;
        // the painted canvases
        ColossusCanvas[] _legAwake = new ColossusCanvas[2], _legLitCv = new ColossusCanvas[2];
        ColossusCanvas[] _closed = new ColossusCanvas[2], _red = new ColossusCanvas[2], _lime = new ColossusCanvas[2], _empty = new ColossusCanvas[2], _glowCv = new ColossusCanvas[2], _clench = new ColossusCanvas[2];
        ColossusCanvas[] _handCv = new ColossusCanvas[2], _smearCv = new ColossusCanvas[2];
        ColossusCanvas _eyesDim, _eyesBright, _eyesShown, _forearm, _ruinsCv;
        readonly bool[] _swatting = new bool[2];
        readonly ColossusCanvas[] _showingFist = new ColossusCanvas[2];

        ColossusStudio Studio => _studio ??= new ColossusStudio();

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
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "l" : "r";
                _rubble[i] = ColossusPiece.Make(transform, "rubble." + s, OrdRuin);
                _leg[i] = ColossusPiece.Make(transform, "leg." + s, OrdLeg);
                _legLit[i] = ColossusPiece.Make(transform, "leg.lit." + s, OrdLeg + 1);
                _legFlash[i] = ColossusPiece.Make(transform, "leg.flash." + s, OrdLeg + 2);
                _knee[i] = ColossusPiece.Make(transform, "knee." + s, OrdKnee + i);
                int a = OrdArm + i * 6;
                _arm[i] = ColossusPiece.Make(transform, "arm." + s, a);
                _fist[i] = ColossusPiece.Make(transform, "fist." + s, a + 1);
                _crack[i] = ColossusPiece.Make(transform, "fist.cracks." + s, a + 2);
                _palmLight[i] = ColossusPiece.Make(transform, "palm.light." + s, a + 3);
                _fistFlash[i] = ColossusPiece.Make(transform, "fist.flash." + s, a + 4);
                _hand[i] = ColossusPiece.Make(transform, "hand." + s, OrdSwat + 2);
                _smear[i] = ColossusPiece.Make(transform, "smear." + s, OrdSwat + 1);
                _footGlow[i] = Light("light.foot." + s, 2.4f);
                _footGlow[i].transform.position = (i == 0 ? T.FootL : T.FootR) + Vector2.down * 0.4f;
                _palmGlow[i] = Light("light.palm." + s, 2.2f);
            }
            _toppled = ColossusPiece.Make(transform, "toppled", OrdRuin);
            _torso = ColossusPiece.Make(transform, "torso", OrdTorso);
            _eyes = ColossusPiece.Make(transform, "eyes", OrdTorso + 1);
            _ruins = ColossusPiece.Make(transform, "ruins", OrdRuins);
            _eyeGlow = Light("light.eyes", 2.6f);
            foreach (var p in AllPieces()) p.Alpha = 0f;

            // the solid block fallen between the feet stays with the ruins, so it lives here
            var block = new GameObject("toppled.body");
            block.transform.SetParent(transform, false);
            var bc = block.AddComponent<BoxCollider2D>();
            bc.offset = T.Toppled.center; bc.size = T.Toppled.size;

            // AT ONCE: what is seen on the first frame - the sleeping legs and the ruin
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var cv = LegCanvas(side);
                ColossusStudio.Now(cv, PaintLegs(new P(cv) { Dormant = true }, side));
                _leg[i].Show(cv); _leg[i].Alpha = 1f;
                var rc = RubbleCanvas(side);
                ColossusStudio.Now(rc, new P(rc).Rubble(side * 4.8f, 2.0f, 70 + side, 4));
                _rubble[i].Show(rc); _rubble[i].Alpha = 1f;
            }
            var tc = new ColossusCanvas(P.X(-1.45f), P.Y(4.8f, 0.95f) - 6, P.X(2.2f), P.Y(3.3f) + 6);
            ColossusStudio.Now(tc, new P(tc).Toppled());
            _toppled.Show(tc); _toppled.Alpha = 1f;

            // IN THE BACKGROUND, while it sleeps
            QueueLegs(0);
            QueueBody(0);
            QueueHands();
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
                yield return _leg[i]; yield return _legLit[i]; yield return _legFlash[i]; yield return _knee[i];
                yield return _arm[i]; yield return _fist[i]; yield return _crack[i]; yield return _palmLight[i]; yield return _fistFlash[i];
                yield return _hand[i]; yield return _smear[i]; yield return _rubble[i];
            }
            yield return _toppled; yield return _torso; yield return _eyes; yield return _ruins;
        }

        // ------------------------------------------------------------------ the canvases

        static ColossusCanvas LegCanvas(int side)
        {
            var r = P.FootRect(side);
            return new ColossusCanvas(r.x0 - 8, P.LegTop - 8, r.x1 + 8, r.yf1 + 4);
        }

        static ColossusCanvas KneeCanvas(int side)
        {
            int cx = P.X(side * T.FootR.x);
            return new ColossusCanvas(cx - 142, 138, cx + 142, P.Y(0.8f) + 4);
        }

        static ColossusCanvas TorsoCanvas() => new(P.X(-6.3f) - 44, P.TorsoTop - 6, P.X(6.3f) + 44, P.PlateBot + 6);
        static ColossusCanvas EyesCanvas() => new(P.X(0f) - 66, P.PlateTop + 40, P.X(0f) + 66, P.PlateTop + 76);

        static ColossusCanvas FistCanvas(int side)
        {
            var at = P.FistAt(side);
            return new ColossusCanvas(P.X(at.x - 2.2f), P.Y(at.y + 0.9f, T.FistH) - 6, P.X(at.x + 2.2f), P.Y(at.y - 1.6f) + 6);
        }

        static ColossusCanvas RubbleCanvas(int side)
            => new(P.X(side * 4.8f - 2.9f), P.Y(2.6f, 0.65f) - 6, P.X(side * 4.8f + 2.9f), P.Y(0.6f) + 6);

        const int ArmBase = 1000, ArmTop = 100, ArmCx = 900;
        static ColossusCanvas ArmCanvas() => new(ArmCx - P.ForearmHw - 10, ArmTop - 8, ArmCx + P.ForearmHw + 10, ArmBase + 2);
        static Vector2 ArmPivot(ColossusCanvas cv) => new(ArmCx - cv.X0 + 0.5f, cv.Y0 + cv.H - ArmBase - 0.5f);

        const int HandCx = 1000, HandBy = 1400;
        static ColossusCanvas HandCanvas() => new(HandCx - 180, HandBy - P.SwatHandReach - 10, HandCx + 180, HandBy + 4);
        static Vector2 HandPivot(ColossusCanvas cv) => new(HandCx - cv.X0 + 0.5f, cv.Y0 + cv.H - HandBy - 0.5f);

        static IEnumerable<object> PaintLegs(P p, int side)
        {
            foreach (var _ in p.FootStanding(side)) yield return null;
            foreach (var _ in p.LegStanding(side)) yield return null;
        }

        static System.Collections.IEnumerable Seq(params System.Collections.IEnumerable[] parts)
        {
            foreach (var part in parts) foreach (var _ in part) yield return null;
        }

        static System.Collections.IEnumerable Act(Action a) { a(); yield break; }

        float DmgOf(int tier) => tier / (float)Mathf.Max(1, T.WearTiers - 1);

        void QueueLegs(int tier)
        {
            _paintedLegs = tier;
            float dmg = DmgOf(tier);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1, k = i;
                var cv = LegCanvas(side);
                var lit = LegCanvas(side);
                Studio.Queue("leg" + i, cv, Seq(PaintLegs(new P(cv) { Dmg = dmg }, side), Act(() => new P(lit, cv) { Dmg = dmg }.LegLit(side))), c =>
                {
                    _legAwake[k] = c; _legLitCv[k] = lit;
                    if (_awake) ShowLeg(k);
                }, first: _awake);
            }
        }

        void ShowLeg(int i)
        {
            if (_legAwake[i] == null) return;
            _leg[i].Show(_legAwake[i]);
            _legLit[i].Show(_legLitCv[i]);
            _legFlash[i].Show(Flash(_legAwake[i], P.FootRect(i == 0 ? -1 : 1).yt0 - 8));
        }

        /// <summary>A white silhouette of a canvas below room row <paramref name="fromY"/> - a struck foot or fist.</summary>
        static ColossusCanvas Flash(ColossusCanvas src, int fromY)
        {
            var cv = new ColossusCanvas(src.X0, src.Y0, src.X0 + src.W, src.Y0 + src.H);
            var white = new Color32(255, 255, 255, 255);
            for (int y = Mathf.Max(fromY, src.Y0); y < src.Y0 + src.H; y++)
                for (int x = src.X0; x < src.X0 + src.W; x++)
                {
                    int i = src.Index(x, y);
                    if (src.Px[i].a > 0) cv.Px[i] = white;
                }
            return cv;
        }

        void QueueBody(int tier)
        {
            _paintedBody = tier;
            float dmg = DmgOf(tier);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1, k = i;
                var cv = KneeCanvas(side);
                Studio.Queue("knee" + i, cv, new P(cv) { Dmg = dmg }.Kneeling(side), c => _knee[k].Show(c));
            }
            var tc = TorsoCanvas();
            var dim = EyesCanvas(); var bright = EyesCanvas();
            Studio.Queue("torso", tc, Seq(new P(tc) { Dmg = dmg }.Hips(), Act(() =>
            {
                new P(dim, tc).Eyes(P.X(0f), P.PlateTop, 0.45f);
                new P(bright, tc).Eyes(P.X(0f), P.PlateTop, 1f);
            })), c => { _torso.Show(c); _eyesDim = dim; _eyesBright = bright; _eyesShown = null; });
            var ac = ArmCanvas();
            Studio.Queue("arm", ac, new P(ac) { Dmg = dmg }.Forearm(ArmCx, ArmBase, ArmTop), c =>
            {
                _forearm = c;
                for (int i = 0; i < 2; i++) _arm[i].ShowPivoted(c, ArmPivot(c));
            });
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1, k = i;
                var cc = FistCanvas(side);
                Studio.Queue("closed" + i, cc, new P(cc) { Dmg = dmg }.FistClosed(side, P.Clench.Plain), c => { _closed[k] = c; });
                if (_boss != null && _boss.ClenchSide == side && (_boss.Power || _boss.Speed)) QueueClench(side, dmg);
            }
        }

        void QueueHands()
        {
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1, k = i, dir = -side;
                var red = FistCanvas(side); var lime = FistCanvas(side); var empty = FistCanvas(side); var glow = FistCanvas(side);
                Studio.Queue("red" + i, red, new P(red).PalmOpen(side, P.Mark.Red), c => _red[k] = c);
                Studio.Queue("lime" + i, lime, new P(lime).PalmOpen(side, P.Mark.Lime), c => _lime[k] = c);
                var hc = HandCanvas();
                Studio.Queue("hand" + i, hc, new P(hc).SwatHand(HandCx, HandBy, dir), c => { _handCv[k] = c; _hand[k].ShowPivoted(c, HandPivot(c)); });
                var sc = HandCanvas();
                Studio.Queue("smear" + i, sc, Act(() => Smear(sc, dir)), c => { _smearCv[k] = c; _smear[k].ShowPivoted(c, HandPivot(c)); });
                Studio.Queue("empty" + i, empty, Seq(new P(empty) { Dead = true, Dmg = 1f }.PalmOpen(side, P.Mark.None), Act(() => PalmGlow(glow, empty, side))), c => { _empty[k] = c; _glowCv[k] = glow; });
            }
            var rc = new ColossusCanvas(P.X(-10f), P.Y(4.6f, 1.6f) - 6, P.X(9.6f), P.Y(-2.7f) + 6);
            Studio.Queue("ruins", rc, new P(rc) { Dead = true, Dmg = 1f }.Ruins(), c => _ruinsCv = c);
        }

        void QueueClench(int side, float dmg)
        {
            int k = side < 0 ? 0 : 1;
            var cv = FistCanvas(side);
            var kind = _boss != null ? _boss.ClenchKind : P.Clench.Split;
            Studio.Queue("clench" + k, cv, new P(cv) { Dmg = dmg }.FistClosed(side, kind), c => { _clench[k] = c; }, first: true);
        }

        /// <summary>The smear behind a swatting hand: upright streaks trailing it.</summary>
        static void Smear(ColossusCanvas cv, int dir)
        {
            var p = new P(cv);
            var c = new Color32(220, 222, 205, 255);
            for (int k = 1; k <= 5; k++)
            {
                int bx = HandCx - dir * (30 + k * 36);
                float a = 0.5f / k;
                for (int y = HandBy - 300; y < HandBy; y++)
                {
                    float fade = Mathf.Clamp01((y - (HandBy - 300)) / 60f);
                    for (int w = 0; w < 4; w++) p.Blend(bx + w, y, c, a * fade);
                    if (y > HandBy - 250 && y < HandBy - 20) p.Blend(bx - dir * 14, y, c, a * 0.7f * fade);
                }
            }
        }

        /// <summary>The last of the light in a dead palm, on its own so it can drain away.</summary>
        static void PalmGlow(ColossusCanvas glow, ColossusCanvas palm, int side)
        {
            var p = new P(glow, palm);
            var m = P.MarkAt(side);
            for (int y = -40; y <= 40; y++)
                for (int x = -40; x <= 40; x++)
                {
                    float rr = Mathf.Sqrt(x * x + (y * 1.4f) * (y * 1.4f));
                    if (rr < 40f && p.OwnAt(m.x + x, m.y + y) == 1) p.Blend(m.x + x, m.y + y, P.Glow0, 0.6f * Mathf.Pow(1f - rr / 40f, 1.2f));
                }
            p.Put(m.x, m.y, P.Glow1); p.Put(m.x + 1, m.y, P.Glow1); p.Put(m.x, m.y + 1, P.Glow0); p.Put(m.x + 1, m.y + 1, P.Glow0);
        }

        /// <summary>A canvas needed NOW that the background has not reached: painted on the spot (a hitch, never a hole).</summary>
        ColossusCanvas Need(ref ColossusCanvas cv, Func<ColossusCanvas> make, Func<ColossusCanvas, System.Collections.IEnumerable> paint, string key)
        {
            if (cv != null) return cv;
            var c = make();
            ColossusStudio.Now(c, paint(c));
            Studio.Queue(key, c, Act(() => { }), null);   // drop the queued duplicate
            return cv = c;
        }

        // ------------------------------------------------------------------ the fight's moments

        public void ShedMoss(Colossus.Foot f, float amount)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(10 * amount));
            TexelFx.Sift(f.At + new Vector2(0f, 1.8f + f.Z + (float)P.Hash(n, (int)(f.Z * 100), 5) * 2.5f), MossRamp, 1.4f, 1.6f, n, 0.8f, SortingOrders.DepthBase - 1);
        }

        public void Waking() { }

        /// <summary>The first stomp lands: the moss shakes off both legs, a ring of dust, the cracks light.</summary>
        public void Woke()
        {
            _awake = true;
            for (int i = 0; i < 2; i++)
            {
                if (_legAwake[i] == null)
                {
                    int side = i == 0 ? -1 : 1;
                    var cv = LegCanvas(side); var lit = LegCanvas(side);
                    ColossusStudio.Now(cv, PaintLegs(new P(cv), side));
                    new P(lit, cv).LegLit(side);
                    _legAwake[i] = cv; _legLitCv[i] = lit;
                    Studio.Queue("leg" + i, cv, Act(() => { }), null);
                }
                ShowLeg(i);
                var at = i == 0 ? T.FootL : T.FootR;
                TexelFx.Sift(at + new Vector2(0f, 4.5f), MossRamp, 1.5f, 4f, 30, 1.2f, SortingOrders.DepthBase - 1);
                TexelFx.Shock(at + Vector2.down * 0.6f, Dusty, Dusty, 3.6f, 0.9f, true);
            }
        }

        public void Landed(Colossus.Foot f) => Dust(f.At + Vector2.down * 0.7f, 1.3f);

        public void Dust(Vector2 at, float size)
        {
            TexelFx.Dust(at, Dusty, size);
            TexelFx.Puff(at, Dusty, Mathf.RoundToInt(10 * size), 9f * size, 0.5f, SortingOrders.DepthBase - 1);
        }

        public void Kneeling()
        {
            for (int i = 0; i < 2; i++) if (!_knee[i].Ready) { int side = i == 0 ? -1 : 1; var cv = KneeCanvas(side); ColossusStudio.Now(cv, new P(cv) { Dmg = DmgOf(_paintedBody) }.Kneeling(side)); _knee[i].Show(cv); Studio.Queue("knee" + i, cv, Act(() => { }), null); }
            if (!_torso.Ready)
            {
                var tc = TorsoCanvas(); var dim = EyesCanvas(); var bright = EyesCanvas();
                ColossusStudio.Now(tc, new P(tc) { Dmg = DmgOf(_paintedBody) }.Hips());
                new P(dim, tc).Eyes(P.X(0f), P.PlateTop, 0.45f); new P(bright, tc).Eyes(P.X(0f), P.PlateTop, 1f);
                _torso.Show(tc); _eyesDim = dim; _eyesBright = bright; _eyesShown = null;
                Studio.Queue("torso", tc, Act(() => { }), null);
            }
        }

        public void FistsDown(Colossus boss)
        {
            if (_forearm == null)
            {
                var ac = ArmCanvas();
                ColossusStudio.Now(ac, new P(ac) { Dmg = DmgOf(_paintedBody) }.Forearm(ArmCx, ArmBase, ArmTop));
                _forearm = ac;
                for (int i = 0; i < 2; i++) _arm[i].ShowPivoted(ac, ArmPivot(ac));
                Studio.Queue("arm", ac, Act(() => { }), null);
            }
            if (boss != null) foreach (var f in boss.Fists) Closed(f);
        }

        int Ix(Colossus.Fist f) => f.Side < 0 ? 0 : 1;

        public void Closed(Colossus.Fist f)
        {
            int i = Ix(f), side = f.Side;
            ColossusCanvas cv;
            if (_boss != null && (_boss.Power || _boss.Speed) && _boss.ClenchSide == side && _clench[i] != null) cv = _clench[i];
            else cv = Need(ref _closed[i], () => FistCanvas(side), c => new P(c) { Dmg = DmgOf(_paintedBody) }.FistClosed(side, P.Clench.Plain), "closed" + i);
            ShowFist(i, cv);
            _crack[i].Alpha = 0f;
        }

        void ShowFist(int i, ColossusCanvas cv)
        {
            if (_showingFist[i] == cv) return;
            _showingFist[i] = cv;
            _fist[i].Show(cv);
            _fistFlash[i].Show(Flash(cv, int.MinValue));
        }

        public void Cracked(Colossus.Fist f)
        {
            int i = Ix(f);
            var cv = FistCanvas(f.Side);
            new P(cv, _showingFist[i]).FistStruck(f.Side, f.Hits);
            _crack[i].Show(cv);
            _crack[i].Alpha = 1f;
            TexelFx.Chips(f.At + new Vector2(0f, T.FistH), Dusty, Vector2.up, 1.6f, 9, 34f, 0.35f, SortingOrders.DepthBase - 1);
        }

        public void Opened(Colossus.Fist f)
        {
            int i = Ix(f), side = f.Side;
            var cv = f.Mark == P.Mark.Red
                ? Need(ref _red[i], () => FistCanvas(side), c => new P(c).PalmOpen(side, P.Mark.Red), "red" + i)
                : Need(ref _lime[i], () => FistCanvas(side), c => new P(c).PalmOpen(side, P.Mark.Lime), "lime" + i);
            ShowFist(i, cv);
            _crack[i].Alpha = 0f;
            TexelFx.Chips(f.At + new Vector2(0f, 0.6f), TexelFx.RubbleOf(false), Vector2.up, 2.4f, 16, 40f, 0.45f, SortingOrders.DepthBase - 1);
        }

        public void Absorbed(Colossus.Fist f) => TexelFx.Motes(f.At + Vector2.up * 0.4f, new[] { P.RedC, P.RedC, P.RedD, P.RedD, P.RedD, P.RedD }, 1.4f, SortingOrders.DepthBase - 1, 10);

        public void Clenched(Colossus boss)
        {
            int side = boss.ClenchSide;
            QueueClench(side, DmgOf(_paintedBody));
            if (boss.Speed) TexelFx.Motes(P.FistAt(side), Lit, 2.4f, SortingOrders.DepthBase - 1, 20);
        }

        public void Swatting(Colossus.Fist f, bool on) => _swatting[Ix(f)] = on;

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            Studio.Tick();
            if (_felled) { Death(Time.deltaTime); return; }
            if (_boss == null) return;

            // wear: the bar falling repaints the body a step at a time
            int tier = Mathf.Clamp(Mathf.FloorToInt(_boss.Wear * T.WearTiers), 0, T.WearTiers - 1);
            if (tier != _tier)
            {
                _tier = tier;
                if (tier != _paintedLegs && !_boss.Dormant) QueueLegs(tier);
                if (tier != _paintedBody) QueueBody(tier);
            }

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
                var lift = new Vector2(0f, f.Z);
                _leg[i].Offset = lift; _leg[i].Alpha = show;
                bool open = f.Open > 0f && !f.Lifting && !_boss.Dormant;
                float lit = open ? Mathf.Clamp01(f.Open / 0.5f) * (0.55f + 0.45f * Mathf.Clamp01(f.Open / 0.5f)) : 0f;
                _legLit[i].Offset = lift; _legLit[i].Alpha = show * lit;
                _legFlash[i].Offset = lift; _legFlash[i].Alpha = show * Mathf.Clamp01(f.Flash / 0.1f) * (open ? 0.55f : 0.3f);
                _footGlow[i].Intensity = show * lit * 0.7f;
                _knee[i].Offset = new Vector2(0f, (1f - k) * 2.45f);
                _knee[i].Alpha = Mathf.Clamp01(k / 0.25f);
            }
        }

        void Body()
        {
            float k = _boss.KneelK;
            var off = new Vector2(_boss.Lean.x, (1f - k) * 6f + _boss.Lean.y);
            _torso.Offset = off; _torso.Alpha = k > 0f ? 1f : 0f;
            bool bright = _boss.EyesBright;
            var want = bright ? _eyesBright : _eyesDim;
            if (want != null && want != _eyesShown) { _eyesShown = want; _eyes.Show(want); }
            _eyes.Offset = off; _eyes.Alpha = k > 0f ? (bright ? 0.85f + 0.15f * Mathf.Sin(Time.time * 9f) : 1f) : 0f;
            _eyeGlow.transform.position = new Vector2(off.x, Y2W(P.PlateTop + 56) + off.y);
            _eyeGlow.Intensity = k > 0.5f ? (bright ? 0.8f : 0.25f) : 0f;
        }

        static float Y2W(int roomY) => Arena.HalfExtents.y - roomY / P.U;

        void Arms()
        {
            var fists = _boss.Fists;
            for (int i = 0; i < 2; i++)
            {
                Colossus.Fist f = null;
                foreach (var x in fists) if ((x.Side < 0 ? 0 : 1) == i) f = x;
                bool live = f != null && f.St != Colossus.FistSt.Waiting;
                if (!live)
                {
                    _arm[i].Alpha = _fist[i].Alpha = _crack[i].Alpha = _fistFlash[i].Alpha = _palmLight[i].Alpha = _hand[i].Alpha = _smear[i].Alpha = 0f;
                    _palmGlow[i].Intensity = 0f;
                    continue;
                }
                bool swat = f.St == Colossus.FistSt.Sweep || f.St == Colossus.FistSt.Recover;
                if (swat) { Swat(i, f); continue; }
                _hand[i].Alpha = _smear[i].Alpha = 0f;
                if (_showingFist[i] == null) Closed(f);
                var lift = new Vector2(0f, f.Z);
                _fist[i].Offset = lift; _fist[i].Alpha = 1f;
                _crack[i].Offset = lift;
                _fistFlash[i].Offset = lift;
                float flash = Mathf.Clamp01(f.Flash / 0.12f) * 0.5f;
                bool absorbing = f.Absorb > 0f;
                _fistFlash[i].Alpha = absorbing ? 0.35f + 0.3f * Mathf.Sin(Time.time * 30f) : flash;
                _fistFlash[i].Sr.color = absorbing ? new Color(1f, 0.3f, 0.24f, _fistFlash[i].Alpha) : new Color(1f, 1f, 1f, _fistFlash[i].Alpha);
                _palmLight[i].Alpha = 0f;
                bool open = f.Open && f.St == Colossus.FistSt.Down;
                _palmGlow[i].Intensity = open ? 0.6f : 0f;
                _palmGlow[i].Color = f.Mark == P.Mark.Red ? new Color(1f, 0.35f, 0.25f) : new Color(0.8f, 0.92f, 0.35f);
                _palmGlow[i].transform.position = f.At + new Vector2(0f, 0.3f + f.Z);
                // the forearm, straight down onto the fist from out of sight
                var at = P.FistAt(f.Side);
                float baseY = open ? at.y + 0.85f + 0.5f : at.y + 0.45f + T.FistH;
                _arm[i].Offset = new Vector2(at.x, baseY + f.Z);
                _arm[i].transform.rotation = Quaternion.identity;
                _arm[i].Sr.sortingOrder = OrdArm + i * 6;
                _arm[i].Alpha = _forearm != null ? 1f : 0f;
            }
        }

        /// <summary>THE SWAT: the rigid arm from the shoulder (out of sight above) to the wrist, the hand hanging
        /// from it with the fingers out, the smear behind; sorted over the torso.</summary>
        void Swat(int i, Colossus.Fist f)
        {
            _fist[i].Alpha = _crack[i].Alpha = _fistFlash[i].Alpha = _palmLight[i].Alpha = 0f;
            _palmGlow[i].Intensity = 0f;
            var ground = new Vector2(f.At.x, f.At.y + f.Z);
            var wrist = ground + new Vector2(0f, P.SwatHandReach / P.U);
            var shoulder = new Vector2(f.Sh.x, f.Sh.y + f.Sh.z);
            var up = shoulder - wrist;
            float ang = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            _arm[i].Offset = wrist;
            _arm[i].transform.rotation = Quaternion.Euler(0f, 0f, ang);
            _arm[i].Sr.sortingOrder = OrdSwat;
            _arm[i].Alpha = _forearm != null ? 1f : 0f;
            _hand[i].Offset = ground; _hand[i].Alpha = _handCv[i] != null ? 1f : 0f;
            _smear[i].Offset = ground; _smear[i].Alpha = _smearCv[i] != null ? f.Smear : 0f;
        }

        // ------------------------------------------------------------------ death: kneel, drain, crumble

        /// <summary>The body is gone (GameBootstrap destroys it this frame): this look is handed to the floor and
        /// plays the death - palms up and empty, the eyes dark, the light draining - then crumbles to heaps that stay.</summary>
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
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1, k = i;
                Need(ref _empty[i], () => FistCanvas(side), c => new P(c) { Dead = true, Dmg = 1f }.PalmOpen(side, P.Mark.None), "empty" + i);
                if (_glowCv[i] == null) { _glowCv[i] = FistCanvas(side); PalmGlow(_glowCv[i], _empty[i], side); }
                ShowFist(i, _empty[i]);
                _palmLight[i].Show(_glowCv[i]);
                _hand[i].Alpha = _smear[i].Alpha = _crack[i].Alpha = _fistFlash[i].Alpha = 0f;
                _legLit[i].Alpha = _legFlash[i].Alpha = 0f;
                _footGlow[i].Intensity = 0f;
                _palmGlow[i].Intensity = 0.5f; _palmGlow[i].Color = Teal;
            }
            Kneeling();
            if (_forearm == null) FistsDown(null);
        }

        void Death(float dt)
        {
            _deathT += dt;
            float drain = Mathf.Max(0f, 1f - _deathT / 3f);
            if (!_crumbled)
            {
                // it settles fully onto its knees and straightens
                float p = Mathf.Clamp01(_deathT / 0.8f), e = p * p * (3f - 2f * p);
                float k = Mathf.Lerp(_deathKneel, 1f, e);
                var lean = Vector2.Lerp(_deathLean, Vector2.zero, e);
                for (int i = 0; i < 2; i++)
                {
                    _leg[i].Alpha = 1f - Mathf.Clamp01(k / 0.25f);
                    _knee[i].Offset = new Vector2(0f, (1f - k) * 2.45f); _knee[i].Alpha = Mathf.Clamp01(k / 0.25f);
                    _deathFistZ[i] = Mathf.Max(0f, _deathFistZ[i] - dt * 9f);
                    var at = P.FistAt(i == 0 ? -1 : 1);
                    _fist[i].Offset = new Vector2(0f, _deathFistZ[i]); _fist[i].Alpha = 1f;
                    _palmLight[i].Offset = _fist[i].Offset; _palmLight[i].Alpha = drain;
                    _palmGlow[i].Intensity = 0.5f * drain;
                    _palmGlow[i].transform.position = at + new Vector2(0f, 0.3f + _deathFistZ[i]);
                    _arm[i].Offset = new Vector2(at.x, at.y + 0.85f + 0.5f + _deathFistZ[i]);
                    _arm[i].transform.rotation = Quaternion.identity; _arm[i].Sr.sortingOrder = OrdArm + i * 6;
                    _arm[i].Alpha = 1f;
                }
                var off = new Vector2(lean.x, (1f - k) * 6f + lean.y);
                _torso.Offset = off; _torso.Alpha = 1f;
                _eyes.Alpha = 0f; _eyeGlow.Intensity = 0f;
                if (_deathT >= T.CrumbleAt) Crumble();
            }
            else
            {
                for (int i = 0; i < 2; i++) _palmGlow[i].Intensity = 0f;
            }
        }

        /// <summary>THE CRUMBLE (the user's pick): it breaks apart into heaps where the knees and fists were, the face
        /// plate propped among them. The heaps stay.</summary>
        void Crumble()
        {
            _crumbled = true;
            if (_ruinsCv == null)
            {
                var rc = new ColossusCanvas(P.X(-10f), P.Y(4.6f, 1.6f) - 6, P.X(9.6f), P.Y(-2.7f) + 6);
                ColossusStudio.Now(rc, new P(rc) { Dead = true, Dmg = 1f }.Ruins());
                _ruinsCv = rc;
            }
            Studio.Clear();
            _ruins.Show(_ruinsCv); _ruins.Alpha = 1f;
            foreach (var p in new[] { _torso, _eyes, _leg[0], _leg[1], _knee[0], _knee[1], _arm[0], _arm[1], _fist[0], _fist[1], _palmLight[0], _palmLight[1] }) p.Alpha = 0f;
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
