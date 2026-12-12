using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Fortuna;
using FP = Convergence.Bosses.FortunaPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Fortuna at the player's density (<see cref="FortunaPainter"/>, the redraw signed off 2026-12-11): her figure in seven
    /// cached layers - the shadow and cape, the tail, the legs, the body, the head, the arms, the band and mask - each
    /// painted over the layers beneath it at rest, laid together every frame from the look her fight sets
    /// (<see cref="FortunaFigure.Look"/>). Each layer is cached by what it shows (the tail by mood and loop frame, the legs
    /// by the hips' sway step, the head by a tell's step, the arms by the Bluff's raise and the hand to the band, the band
    /// by its slip and the ribbons' frame); a frame not painted yet is queued and the last one stays up meanwhile, painted
    /// ahead within <see cref="T.PaintBudgetMs"/> a frame. A lasting change (a piece broken off, the cloth torn, the
    /// bikini, the cape or band down) starts the caches again. Sorted by her feet, never over the player.
    /// Walking (rounds 42-43) she shows one whole-figure frame instead, turned to the way she goes, bobbing on her steps;
    /// a view's frames are shown only once all of them are painted (till then the layers stand in, face on).
    /// The bust rides its springs (<see cref="FP.JigState"/>): walking, the walk frames carry the cycle's own bounce; stopped,
    /// the springs run live from there, thrown by the stop, and the body layer is cached at each texel they reach.
    /// </summary>
    public class FortunaRig : MonoBehaviour
    {
        const int N = (int)FP.Layer.All, WalkL = N;   // the walk frames: cache and renderer after the seven layers

        [SerializeField] FortunaFigure _source;
        [SerializeField] Transform _player;
        [SerializeField] SpriteRenderer[] _r;
        [SerializeField] FP.Outfit _outfit;
        [SerializeField] SpriteRenderer _fallBand, _fallCape;   // the band and the cape on their way to the floor (each under its own pivot)
        Sprite _fallBandS, _fallCapeS;
        FP.Design _d;
        Dictionary<long, Sprite>[] _cache;
        List<long> _queue; HashSet<long> _queued;
        HashSet<Sprite> _retired;
        Sprite[] _shown;
        Dictionary<long, float> _bob;
        FP.JigState _jigL, _jigR;     // the bust's springs, live
        Vector2 _lastAt; float _lastVx; bool _placed, _walkShown;
        long _lasting = -1;
        FortunaLook _o;
        int _paintedFrame = -1;

        public static FortunaRig Build(Transform parent, FortunaFigure source, Transform player, FP.Outfit outfit)
        {
            var go = new GameObject("rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<FortunaRig>();
            rig._source = source; rig._player = player; rig._outfit = outfit;
            rig._r = new SpriteRenderer[N + 1];
            for (int i = 0; i <= N; i++)
            {
                var p = new GameObject(i == WalkL ? "Walk" : ((FP.Layer)i).ToString());
                p.transform.SetParent(go.transform, false);
                rig._r[i] = p.AddComponent<SpriteRenderer>();
            }
            SpriteRenderer Faller(string name)
            {
                var pivot = new GameObject(name).transform; pivot.SetParent(go.transform, false);
                var p = new GameObject("sprite"); p.transform.SetParent(pivot, false);
                var r = p.AddComponent<SpriteRenderer>(); r.enabled = false; return r;
            }
            rig._fallBand = Faller("FallBand"); rig._fallCape = Faller("FallCape");
            rig.LateUpdate();
            return rig;
        }

        void Init()
        {
            _d ??= FP.Of(_outfit);
            if (_cache == null || _cache.Length != N + 1) { _cache = new Dictionary<long, Sprite>[N + 1]; for (int i = 0; i <= N; i++) _cache[i] = new Dictionary<long, Sprite>(); }
            _queue ??= new List<long>(); _queued ??= new HashSet<long>(); _retired ??= new HashSet<Sprite>(); _bob ??= new Dictionary<long, float>();
            if (_shown == null || _shown.Length != N + 1) _shown = new Sprite[N + 1];
        }

        // ------------------------------------------------------------------ what each layer shows

        static int Step(float v, int n) => Mathf.RoundToInt(Mathf.Clamp01(v) * n);
        float TellAmt(int tell) => _o.Tell == tell ? _o.TellAmt : 0f;
        static int TailFrames(FP.Mood m) => Mathf.Max(4, Mathf.RoundToInt(FP.MoodLoop(m) * T.TailFps));

        static long Twentieths(float v) => (long)(uint)Mathf.RoundToInt(Mathf.Clamp01(v) * 20f);

        const long CapeDown = 1L << 30, BandDown = 1L << 31;   // landed: the floor pictures (64 / 128: gone from her)

        /// <summary>What lasts: the tatter, the bikini, the cape down, the band down, the pieces off, the cloth's tear and holes.</summary>
        long Lasting() => Twentieths(_o.Tatter) | (_o.Bikini ? 32L : 0L) | (_o.CapeDrop > 0f ? 64L : 0L) | (_o.Fall > 0f ? 128L : 0L)
                        | (_o.CapeDrop >= 1f ? CapeDown : 0L) | (_o.Fall >= 1f ? BandDown : 0L)
                        | (long)(uint)_o.Off << 8 | Twentieths(_o.Tear) << 20 | Twentieths(_o.Holes) << 25;

        /// <summary>Off her and falling (0.5: the painter draws neither it on her nor its floor picture), or landed (1).</summary>
        static float Gone(float k) => k >= 1f ? 1f : k > 0f ? 0.5f : 0f;

        /// <summary>The pose everything lasting is drawn in: the pieces off lie on the floor where they fell.</summary>
        FP.Pose LastingPose() => LastingOf(_o, Gone(_o.CapeDrop), Gone(_o.Fall));

        /// <summary>Everything lasting in <paramref name="o"/>, the cape and band at the given drop (0 on, 0.5 falling, 1 down).</summary>
        public static FP.Pose LastingOf(in FortunaLook o, float capeDrop, float fall)
        {
            var P = new FP.Pose { Tatter = o.Tatter, Bikini = o.Bikini, CapeDrop = capeDrop, Fall = fall, Tear = o.Tear, Holes = o.Holes };
            for (int i = 0; i < FortunaPiece.Keys.Length; i++) if (FortunaPiece.IsOff(o.Off, i)) { P.Off.Add(FortunaPiece.Keys[i]); P.Floor.Add(FortunaPiece.Keys[i]); }
            return P;
        }

        /// <summary>The key layer <paramref name="l"/> wants this frame (within the lasting state).</summary>
        long Want(int l)
        {
            switch ((FP.Layer)l)
            {
                case FP.Layer.Tail:
                {
                    var m = (FP.Mood)Mathf.Clamp(_o.Mood, 0, 5); int n = TailFrames(m);
                    float ph = Mathf.Repeat(_o.Clock / FP.MoodLoop(m), 1f); int f = Mathf.Min(n - 1, Mathf.FloorToInt(ph * n));
                    int tongue = Step(TellAmt(FortunaTell.Serpent), T.TellSteps);
                    return (((long)(int)m * 256 + f) * 8 + tongue) * 2 + (tongue > 0 && _o.Fake ? 1 : 0);
                }
                case FP.Layer.Legs: return Step((Mathf.Sin(_o.Clock * 1.1f) + 1f) * 0.5f, T.SwaySteps - 1);
                case FP.Layer.Body: return _walkShown ? JigKey(default) * JigKeys + JigKey(default) : JigKey(_jigL) * JigKeys + JigKey(_jigR);   // hidden under a walk frame: at rest
                case FP.Layer.Head:
                {
                    int ear = Step(TellAmt(FortunaTell.Ear), T.TellSteps), smirk = Step(TellAmt(FortunaTell.Smirk), T.TellSteps);
                    int kind = ear > 0 ? 1 : smirk > 0 ? 2 : 0, k = ear > 0 ? ear : smirk;
                    return (kind * 16 + k) * 2 + (kind > 0 && _o.Fake ? 1 : 0);
                }
                case FP.Layer.Arms:
                {
                    int raise = Step(_o.Raise, T.RaiseSteps), claws = Step(_o.Claws, T.ClawSteps), hand = Step(_o.Hand, T.HandSteps), sleeve = TellAmt(FortunaTell.Sleeve) > 0.3f ? 1 : 0;
                    return ((((long)raise * 8 + claws) * 8 + hand) * 2 + sleeve) * 2 + (sleeve > 0 && _o.Fake ? 1 : 0);
                }
                case FP.Layer.Band:
                {
                    bool slipTell = _o.Tell == FortunaTell.Slip;
                    int slip = Step(_o.Slip, T.SlipSteps), mask = Step(TellAmt(FortunaTell.Mask), T.MaskSteps);   // the coin-flip's step: over and back
                    int rib = Mathf.FloorToInt(Mathf.Repeat(_o.Clock * 3f / (2f * Mathf.PI), 1f) * T.RibbonFrames) % T.RibbonFrames;
                    return (((long)slip * (T.MaskSteps + 1) + mask) * 16 + rib) * 4 + (slipTell ? 2 : 0) + ((slipTell || mask > 0) && _o.Fake ? 1 : 0);
                }
                default: return 0;
            }
        }

        /// <summary>The pose that paints layer <paramref name="l"/> at <paramref name="key"/>.</summary>
        FP.Pose PoseOf(int l, long key)
        {
            var P = LastingPose();
            switch ((FP.Layer)l)
            {
                case FP.Layer.Tail:
                {
                    bool fake = (key & 1) != 0; int tongue = (int)(key >> 1 & 7); long mf = key >> 4; int f = (int)(mf % 256); var m = (FP.Mood)(mf / 256);
                    P.Mood = m; P.Tt = f / (float)TailFrames(m) * FP.MoodLoop(m);
                    if (tongue > 0) { P.Tell = FP.Tell.Serpent; P.Tongue = tongue / (float)T.TellSteps; P.Fake = fake; }
                    break;
                }
                case FP.Layer.Legs: P.Sway = key / (float)(T.SwaySteps - 1) * 2f - 1f; break;
                case FP.Layer.Body: P.Jig = new[] { JigAt(key / JigKeys), JigAt(key % JigKeys) }; break;
                case FP.Layer.Head:
                {
                    bool fake = (key & 1) != 0; int kind = (int)(key >> 1) / 16, k = (int)(key >> 1) % 16;
                    if (kind == 1) { P.Tell = FP.Tell.Ear; P.EarK = k / (float)T.TellSteps; }
                    if (kind == 2) { P.Tell = FP.Tell.Smirk; P.SmirkK = k / (float)T.TellSteps; }
                    P.Fake = fake && kind > 0;
                    break;
                }
                case FP.Layer.Arms:
                {
                    bool fake = (key & 1) != 0; long r = key >> 1; int sleeve = (int)(r & 1); r >>= 1;
                    int hand = (int)(r % 8); r /= 8; int claws = (int)(r % 8); int raise = (int)(r / 8);
                    P.Raise = raise / (float)T.RaiseSteps; P.Claws = claws / (float)T.ClawSteps; P.Hand = hand / (float)T.HandSteps;
                    if (sleeve > 0) { P.Tell = FP.Tell.Sleeve; P.Fake = fake; }
                    break;
                }
                case FP.Layer.Band:
                {
                    bool fake = (key & 1) != 0, slipTell = (key & 2) != 0; long r = key >> 2; int rib = (int)(r % 16); r /= 16;
                    int mask = (int)(r % (T.MaskSteps + 1)); int slip = (int)(r / (T.MaskSteps + 1));
                    P.Slip = slip / (float)T.SlipSteps; P.T = rib / (float)T.RibbonFrames * 2f * Mathf.PI / 3f;
                    if (mask > 0) { P.Tell = FP.Tell.Mask; P.MaskTurn = mask / (float)T.MaskSteps; } else if (slipTell) P.Tell = FP.Tell.Slip;
                    P.Fake = fake;
                    break;
                }
            }
            return P;
        }

        // ------------------------------------------------------------------ painting

        static long Job(int l, long key) => key * 8 + l;
        const int TailL = (int)FP.Layer.Tail, Legs = (int)FP.Layer.Legs, HeadL = (int)FP.Layer.Head, ArmsL = (int)FP.Layer.Arms, BandL = (int)FP.Layer.Band;

        // ------------------------------------------------------------------ the springs

        /// <summary>The body layer is cached at whole texels of each side's springs: across then down.</summary>
        static int JigNx => Mathf.RoundToInt(T.JigMaxX / T.JigStep);
        static int JigNy => Mathf.RoundToInt(T.JigMaxY / T.JigStep);
        static int JigKeys => (2 * JigNx + 1) * (2 * JigNy + 1);
        static int JigKey(FP.JigState q)
        {
            int ix = Mathf.Clamp(Mathf.RoundToInt(q.Ox / T.JigStep), -JigNx, JigNx), iy = Mathf.Clamp(Mathf.RoundToInt(q.Oy / T.JigStep), -JigNy, JigNy);
            return (ix + JigNx) * (2 * JigNy + 1) + iy + JigNy;
        }
        static Vector3 JigAt(long k)
        {
            int ix = (int)(k / (2 * JigNy + 1)) - JigNx, iy = (int)(k % (2 * JigNy + 1)) - JigNy;
            float dy = Mathf.Clamp(iy * T.JigStep, -T.JigMaxY, T.JigMaxY);
            return new Vector3(Mathf.Clamp(ix * T.JigStep, -T.JigMaxX, T.JigMaxX), dy, dy * T.JigSquash);
        }

        /// <summary>The springs this frame: walking they ride the cycle's bounce; stopped they run on from there, thrown by
        /// the change in her speed across (body units: her walk in the world, 28.125 to a unit).</summary>
        void Springs()
        {
            float dt = Time.deltaTime; Vector2 at = transform.position;
            if (!_placed || dt <= 0f) { _lastAt = at; _placed = true; return; }
            float vx = (at.x - _lastAt.x) / dt * (T.Ppu / 4f);
            _lastAt = at;
            if (_o.Walking) { _jigL = FP.WalkJig(_o.Walk, -1); _jigR = FP.WalkJig(_o.Walk, 1); _lastVx = vx; return; }
            FP.JigKick(ref _jigL, vx - _lastVx); FP.JigKick(ref _jigR, vx - _lastVx); _lastVx = vx;
            int n = Mathf.Min(64, Mathf.CeilToInt(dt / T.JigDt)); float h = dt / n;
            for (int i = 0; i < n; i++) { FP.JigStep(ref _jigL, -1, 0f, 0f, h); FP.JigStep(ref _jigR, 1, 0f, 0f, h); }
        }

        /// <summary>A walk frame's key: the view and the frame of the cycle.</summary>
        static long WalkKey(int view, int frame) => view * 16L + frame;
        int WalkFrame => Mathf.FloorToInt(Mathf.Repeat(_o.Walk, 1f) * T.WalkFrames) % T.WalkFrames;

        Sprite Paint(int l, long key)
        {
            if (l == WalkL)
            {   // the whole figure, at rest but for the walk (she walks between the games: no tell, no Bluff arm)
                var P = LastingPose(); P.Walk = (key % 16) / (float)T.WalkFrames; P.T = 1.3f; P.Jig = FP.WalkJigOffsets(P.Walk);
                var w = FP.WalkSprite(_d, P, (FP.View)(key / 16), "walk." + key, out float bob);
                _bob[key] = bob; _cache[l][key] = w;
                return w;
            }
            var s = FP.LayerSprite(_d, PoseOf(l, key), (FP.Layer)l, _lasting, (FP.Layer)l + "." + key);
            _cache[l][key] = s;
            return s;
        }

        void Ask(long job, bool first)
        {
            if (!_queued.Add(job)) { if (first) { _queue.Remove(job); _queue.Insert(0, job); } return; }
            if (first) _queue.Insert(0, job); else _queue.Add(job);
        }

        /// <summary>What she will likely show next, behind what she shows now: the idle (the tail's sway loop, the legs'
        /// sway, the ribbons), the Bluff's raise, the band's slip and the hand to it, the tells, then the other moods.</summary>
        void WarmUp()
        {
            for (int k = 0; k < T.SwaySteps; k++) Ask(Job(Legs, k), false);
            foreach (int v in new[] { 3, 1, 2, 0 }) for (int f = 0; f < T.WalkFrames; f++) Ask(Job(WalkL, WalkKey(v, f)), false);   // up to the table first
            void Tail(FP.Mood m) { int n = TailFrames(m); for (int f = 0; f < n; f++) Ask(Job(TailL, (((long)(int)m * 256 + f) * 8) * 2), false); }
            Tail(FP.Mood.Sway);
            for (int f = 0; f < T.RibbonFrames; f++) Ask(Job(BandL, f * 4L), false);
            for (int r = 1; r <= T.RaiseSteps; r++) for (int c = 0; c <= T.ClawSteps; c += T.ClawSteps) Ask(Job(ArmsL, ((((long)r * 8 + c) * 8) * 2) * 2), false);
            for (int s = 1; s <= T.SlipSteps; s++) Ask(Job(BandL, (((long)s * (T.MaskSteps + 1)) * 16) * 4 + 2), false);
            for (int m = 1; m <= T.MaskSteps; m++) Ask(Job(BandL, ((long)m * 16) * 4), false);
            for (int h = 1; h <= T.HandSteps; h++) Ask(Job(ArmsL, (((long)h) * 2) * 2), false);
            for (int k = 1; k <= T.TellSteps; k++) { Ask(Job(HeadL, (16 + k) * 2L), false); Ask(Job(HeadL, (32 + k) * 2L), false); }
            Tail(FP.Mood.Flick); Tail(FP.Mood.Alert); Tail(FP.Mood.Lash); Tail(FP.Mood.Low); Tail(FP.Mood.Puff);
        }

        void Update() => PaintAhead();

        /// <summary>Paints queued layers until the frame's budget is spent (always one).</summary>
        void PaintAhead()
        {
            if (_queue == null || _queue.Count == 0 || Time.frameCount == _paintedFrame) return;
            _paintedFrame = Time.frameCount;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (_queue.Count > 0)
            {
                long job = _queue[0]; _queue.RemoveAt(0); _queued.Remove(job);
                int l = (int)(job & 7); long key = job >> 3;
                if (_cache[l].ContainsKey(key)) continue;
                Paint(l, key);
                if (sw.Elapsed.TotalMilliseconds >= T.PaintBudgetMs) break;
            }
        }

        /// <summary>DEV/tests: every queued layer, now.</summary>
        public void PaintAllNow() { while (_queue != null && _queue.Count > 0) { _paintedFrame = -1; PaintAhead(); } }
        public int Remaining => _queue?.Count ?? 0;

        void LateUpdate()
        {
            if (_source == null || _r == null) return;
            Init();
            _o = _source.Look;
            Springs();
            long lasting = Lasting();
            if (lasting != _lasting)
            {
                bool first = _lasting < 0; long was = _lasting;
                if (!first && (lasting & 128L) != 0 && (was & 128L) == 0) _fallBandS = FP.FallingSprite(_d, PoseBefore(), FP.Falling.Band, "fall.band");   // as she wore it
                if (!first && (lasting & 64L) != 0 && (was & 64L) == 0) _fallCapeS = FP.FallingSprite(_d, PoseBefore(), FP.Falling.Cape, "fall.cape");
                _lasting = lasting;
                for (int l = 0; l <= N; l++) { foreach (var s in _cache[l].Values) if (s != null) _retired.Add(s); _cache[l].Clear(); }
                _bob.Clear();
                _queue.Clear(); _queued.Clear();
                FP.ForgetContexts();
                if (first) for (int l = 0; l < N; l++) Paint(l, Want(l));   // what she shows the moment she appears
                else
                {   // what fell or landed shows at once (not a frame of the band both on her and falling)
                    if (((was ^ lasting) & (128L | BandDown)) != 0) Show(BandL, Paint(BandL, Want(BandL)));
                    if (((was ^ lasting) & (64L | CapeDown)) != 0) Show(0, Paint(0, Want(0)));
                }
                WarmUp();
            }
            bool walking = _walkShown = _o.Walking && WalkReady(_o.View);
            for (int l = 0; l < N; l++)
            {
                long key = Want(l);
                if (_cache[l].TryGetValue(key, out var s)) Show(l, s);
                else { Ask(Job(l, key), true); if (_shown[l] == null) Show(l, Paint(l, key)); }
                _r[l].enabled = !walking && _shown[l] != null;
            }
            if (walking)
            {
                long wk = WalkKey(_o.View, WalkFrame);
                Show(WalkL, _cache[WalkL][wk]);
                _r[WalkL].transform.localPosition = new Vector3(0f, -_bob[wk], 0f);
            }
            _r[WalkL].enabled = walking && _shown[WalkL] != null;
            Falls();
            Sort();
        }

        // ------------------------------------------------------------------ the enrage: the band and the cape falling

        /// <summary>The pose just before a fall: everything lasting as it is, the band and cape still on.</summary>
        FP.Pose PoseBefore() { var P = LastingPose(); P.Fall = 0f; P.CapeDrop = 0f; P.Slip = _o.Slip; return P; }

        /// <summary>The band drops from her brow, tumbling and flattening onto the floor at her feet; the cape crumples down
        /// onto the floor where it hung. Their floor pictures take over as each lands (body units: 28.125 to a unit).</summary>
        void Falls()
        {
            const float U = 1f / 28.125f;
            float e = _o.Fall; bool on = e > 0f && e < 1f && _fallBandS != null;
            if (on)
            {
                Vector2 c = new Vector2(1.5f, 53.5f) * U, end = new Vector2(2f, 0.4f) * U;
                float g = e * e, sm = e * e * (3f - 2f * e);
                Place(_fallBand, _fallBandS, Vector2.Lerp(c, end, g) + new Vector2(T.FallDrift * Mathf.Sin(Mathf.PI * e), 0f), c,
                      -T.FallTumble * e, new Vector2(1f, Mathf.Lerp(1f, T.FallFlat, sm)));
            }
            else { _fallBand.enabled = false; if (e <= 0f || e >= 1f) Drop(ref _fallBandS, _fallBand); }
            e = _o.CapeDrop; on = e > 0f && e < 1f && _fallCapeS != null;
            if (on) { float g = e * e * (3f - 2f * e); Place(_fallCape, _fallCapeS, Vector2.zero, Vector2.zero, 0f, new Vector2(Mathf.Lerp(1f, T.CapeSpread, g), Mathf.Lerp(1f, T.CapeCrumple, g))); }
            else { _fallCape.enabled = false; if (e <= 0f || e >= 1f) Drop(ref _fallCapeS, _fallCape); }
        }
        /// <summary>A falling piece: its pivot at <paramref name="at"/>, turned and scaled about the point <paramref name="c"/> of the picture.</summary>
        static void Place(SpriteRenderer r, Sprite s, Vector2 at, Vector2 c, float deg, Vector2 scale)
        {
            var pivot = r.transform.parent;
            pivot.localPosition = at; pivot.localRotation = Quaternion.Euler(0f, 0f, deg); pivot.localScale = new Vector3(scale.x, scale.y, 1f);
            r.transform.localPosition = -c; r.sprite = s; r.enabled = true;
        }
        static void Drop(ref Sprite s, SpriteRenderer r) { if (s == null) return; r.sprite = null; Kill(s); s = null; }

        /// <summary>Every frame of a view painted (asking for the missing ones first, this frame's first of all).</summary>
        bool WalkReady(int view)
        {
            bool all = true;
            for (int i = T.WalkFrames - 1; i >= 0; i--)   // backwards, each to the queue's front: the next frame ends up first
            {
                int f = (WalkFrame + i) % T.WalkFrames;
                if (!_cache[WalkL].ContainsKey(WalkKey(view, f))) { all = false; Ask(Job(WalkL, WalkKey(view, f)), true); }
            }
            return all;
        }

        void Show(int l, Sprite s)
        {
            var old = _shown[l];
            if (old == s) return;
            _shown[l] = s;
            _r[l].sprite = s; _r[l].enabled = s != null;
            if (old != null && _retired.Remove(old) && System.Array.IndexOf(_shown, old) < 0) Kill(old);
        }

        static void Kill(Sprite s) { if (s == null) return; var t = s.texture; Destroy(s); if (t != null) Destroy(t); }

        void OnDestroy()
        {
            if (_cache != null) foreach (var c in _cache) if (c != null) foreach (var s in c.Values) Kill(s);
            if (_retired != null) foreach (var s in _retired) Kill(s);
            Kill(_fallBandS); Kill(_fallCapeS);
            FP.ForgetContexts();
        }

        /// <summary>Sorted by her feet, never over the player.</summary>
        void Sort()
        {
            int top = SortingOrders.ForDepth(transform.position.y);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int baseO = top - 2 * N - 4;
            for (int i = 0; i < _r.Length; i++) if (_r[i] != null) _r[i].sortingOrder = baseO + i * 2;
            if (_fallCape != null) _fallCape.sortingOrder = baseO + 1;          // over the shadow, under the tail and her
            if (_fallBand != null) _fallBand.sortingOrder = baseO + 2 * N + 1;  // in front, as the band on the floor is
        }
    }
}
