using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using T = Convergence.Core.Tuning.Fortuna;
using FP = Convergence.Bosses.FortunaPainter;

namespace Convergence.Bosses
{
    /// <summary>
    /// Fortuna's death, "the house folds" (rounds 44-45, page44.js, signed off 2026-12-11). From however the fight left her
    /// she drops to her knees, the shins folding back and splaying out; her deck spills from her hand into a fan in front of
    /// her; the mask falls from her crown spinning like the coin-flip tell and lands on one face, good luck or bad by the
    /// fight's seed; she comes apart from the head down into cards that fly into the spread; the cards turn face down one by
    /// one. The floor as she left it, the spread and the mask stay until the room is left (it lives under the floor root).
    /// The pictures are painted by <see cref="FP"/>: the floor and the standing figure at once, the rest one a frame.
    /// </summary>
    public class FortunaDeath : MonoBehaviour
    {
        const float Px = 1f / T.Ppu, U = FP.S / T.Ppu;   // a texel, a body unit (world units)

        FP.Design _d; FP.Pose _pose; Transform _player; bool _good; float _age;
        Sprite _floor, _maskA, _maskB, _maskL, _maskR, _face, _back, _glint, _shadow;
        Sprite[] _frames;
        SpriteRenderer _floorR, _shadowR, _figR, _maskOne, _halfL, _halfR, _glintR;
        Transform _maskPivot;
        List<System.Action> _jobs;
        List<Flight> _flights;
        List<Cell> _cells; int _nextCell; bool _cut, _dirty, _spilled, _rang;
        Color32[] _px; int _tw, _th;
        int[] _slotRank, _stack;

        sealed class Flight { public float T0, Dur; public Vector2 From; public int Slot, Stack = -1; public SpriteRenderer R; }
        struct Cell { public int X, Y, Tx, Ty, Tw, Th; public bool Card; public float Key, T; public int Slot; }

        public static void At(Vector2 at, FortunaLook last, FP.Outfit outfit, int seed, Transform player)
        {
            var go = new GameObject("fortuna.death");
            if (GameBootstrap.FloorRoot != null) go.transform.SetParent(GameBootstrap.FloorRoot, false);
            go.transform.position = at;
            var d = go.AddComponent<FortunaDeath>();
            d._d = FP.Of(outfit); d._player = player;
            d._good = new System.Random(seed * 7919 + 101).Next(2) == 0;
            // what lasts as she is; anything still falling is down
            var P = FortunaRig.LastingOf(last, last.CapeDrop > 0f ? 1f : 0f, last.Fall > 0f ? 1f : 0f);
            P.Mood = FP.Mood.Low; P.T = 1.3f; P.Sway = 0f;
            d._pose = P;
            d.Build();
        }

        SpriteRenderer R(string name, Transform parent = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent != null ? parent : transform, false);
            var r = g.AddComponent<SpriteRenderer>(); r.enabled = false; return r;
        }

        void Build()
        {
            int n = T.DeathKneelFrames;
            _frames = new Sprite[n];
            _floor = FP.DeathFloor(_d, _pose, "death.floor");
            _frames[0] = FP.DeathFigure(_d, _pose, 0f, "death.kneel0");
            _floorR = R("floor"); _floorR.sprite = _floor; _floorR.enabled = _floor != null;
            _shadowR = R("knees"); _shadow = ShadowSprite(); _shadowR.sprite = _shadow; _shadowR.transform.localPosition = new Vector3(0f, 2f * Px, 0f);
            _figR = R("figure"); _figR.sprite = _frames[0]; _figR.enabled = true;
            _maskOne = R("mask");
            _maskPivot = new GameObject("mask.down").transform; _maskPivot.SetParent(transform, false);
            _halfL = R("left", _maskPivot); _halfR = R("right", _maskPivot);
            _glintR = R("glint"); _glint = GlintSprite(); _glintR.sprite = _glint;

            _jobs = new List<System.Action> { () => _maskA = FP.DeathMask(_d, false, "death.maskA") };
            for (int i = 1; i < n; i++) { int k = i; _jobs.Add(() => _frames[k] = FP.DeathFigure(_d, _pose, k / (float)(n - 1), "death.kneel" + k)); }
            _jobs.Add(() => _face = FP.DeathCard(_d, true, "death.face"));
            _jobs.Add(() => _back = FP.DeathCard(_d, false, "death.back"));
            _jobs.Add(() => _maskB = FP.DeathMask(_d, true, "death.maskB"));

            // the spread's places, ranked back to front
            int S = T.DeathSlots;
            var order = new List<int>(); for (int k = 0; k < S; k++) order.Add(k);
            order.Sort((a, b) => Slot(b).Pos.y.CompareTo(Slot(a).Pos.y));
            _slotRank = new int[S]; for (int i = 0; i < S; i++) _slotRank[order[i]] = i;
            _stack = new int[S];
            _flights = new List<Flight>();
            for (int i = 0; i < T.DeathSpillCards; i++) _flights.Add(new Flight { T0 = T.DeathSpill + i * T.DeathSpillGap, Dur = T.DeathFlight, Slot = i % S });
            Sort();
        }

        /// <summary>A place in the fan in front of her knees, its middle nearest her (local position, degrees).</summary>
        static (Vector2 Pos, float Deg) Slot(int k)
        {
            float u = k / (float)(T.DeathSlots - 1) * 2f - 1f;
            float a = u * 0.55f + (FP.DeathHash(k, 4, 7) - 0.5f) * 0.3f;
            return (new Vector2(u * 14f * U, -(5.6f - 2.2f * (1f - u * u)) * U), -a * Mathf.Rad2Deg);
        }

        static float Sm(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>How far down onto her knees, with a small settle as they land (it dips past 1).</summary>
        float Kneel(float t)
        {
            var k = T.DeathKneel;
            float p = Mathf.Pow(Sm((t - k.x) / (k.y - k.x)), 1.6f);
            if (t > k.y && t < k.y + 0.15f) p += Mathf.Sin((t - k.y) / 0.15f * Mathf.PI) * 0.04f;
            return Mathf.Min(1f, p);
        }
        float Drop(float p) => T.DeathDrop * U * p;

        void Update()
        {
            float dt = Time.deltaTime; _age += dt; float t = _age;
            if (_jobs != null && _jobs.Count > 0) { var j = _jobs[0]; _jobs.RemoveAt(0); j(); }

            // her figure: the latest painted step at or below this one
            float p = Kneel(t); int n = T.DeathKneelFrames, want = Mathf.RoundToInt(Mathf.Clamp01(p) * (n - 1));
            int f = want; while (f > 0 && _frames[f] == null) f--;
            if (!_cut && _frames[n - 1] != null) Cells();
            _figR.sprite = _frames[f];
            _figR.transform.localPosition = new Vector3(0f, -Drop(p), 0f);
            _shadowR.enabled = p > 0.7f;

            // she comes apart, top first
            while (_cells != null && _nextCell < _cells.Count && t >= _cells[_nextCell].T)
            {
                var c = _cells[_nextCell++];
                for (int y = 0; y < c.Th; y++) for (int x = 0; x < c.Tw; x++) _px[(c.Ty + y) * _tw + c.Tx + x] = default;
                _dirty = true;
                if (c.Card) _flights.Add(new Flight { T0 = c.T, Dur = T.DeathCellFlight, Slot = c.Slot, From = new Vector2((c.X + 4 - FP.CX) * Px, (FP.TOP - (c.Y + 6)) * Px - Drop(p)) });
            }
            if (_dirty) { var tex = _frames[n - 1].texture; tex.SetPixels32(_px); tex.Apply(false); _dirty = false; }

            if (!_spilled && t >= T.DeathSpill) { _spilled = true; Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Swipe, (Vector2)transform.position, 0.5f); }
            Mask(t, p);
            Cards(t, p);
            Sort();
        }

        /// <summary>The kneeling figure's card-sized cells (8 by 12 texels on the picture's grid), top first with a ragged edge;
        /// each comes away in turn, the solid ones as cards.</summary>
        void Cells()
        {
            _cut = true;
            var s = _frames[T.DeathKneelFrames - 1]; var tex = s.texture;
            _tw = tex.width; _th = tex.height; _px = tex.GetPixels32();
            int x0 = FP.CX - Mathf.RoundToInt(s.pivot.x), y0 = Mathf.RoundToInt(s.pivot.y) - _th + FP.TOP;   // the texture's top-left on the picture
            const int CW = 8, CH = 12;
            _cells = new List<Cell>();
            for (int gy = Mathf.FloorToInt(y0 / (float)CH) * CH; gy < y0 + _th; gy += CH)
                for (int gx = Mathf.FloorToInt(x0 / (float)CW) * CW; gx < x0 + _tw; gx += CW)
                {
                    int ax = Mathf.Max(gx, x0), bx = Mathf.Min(gx + CW, x0 + _tw), ay = Mathf.Max(gy, y0), by = Mathf.Min(gy + CH, y0 + _th);
                    if (bx <= ax || by <= ay) continue;
                    int cnt = 0;
                    for (int y = ay; y < by; y++) for (int x = ax; x < bx; x++) if (_px[(_th - 1 - (y - y0)) * _tw + x - x0].a > 128) cnt++;
                    bool any = false;
                    for (int y = ay; y < by && !any; y++) for (int x = ax; x < bx; x++) if (_px[(_th - 1 - (y - y0)) * _tw + x - x0].a > 0) { any = true; break; }
                    if (!any) continue;
                    _cells.Add(new Cell { X = gx, Y = gy, Tx = ax - x0, Tw = bx - ax, Ty = _th - (by - y0), Th = by - ay, Card = cnt > CW * CH * 0.15f, Key = gy + FP.DeathHash(gx, gy, 3) * 30f });
                }
            _cells.Sort((a, b) => a.Key.CompareTo(b.Key));
            var A = T.DeathApart; int S = T.DeathSlots, spill = T.DeathSpillCards;
            for (int i = 0; i < _cells.Count; i++)
            {
                var c = _cells[i]; c.T = A.x + (A.y - A.x) * i / _cells.Count; c.Slot = spill + (i * 5) % Mathf.Max(1, S - spill); _cells[i] = c;
            }
        }

        /// <summary>On her crown; then spinning down like a coin; then lying on one face, a glint on it.</summary>
        void Mask(float t, float p)
        {
            var m = T.DeathMask; var land = new Vector2(18f * U, -1.5f * U);
            var crown = new Vector2(0f, 60.6f * U - Drop(p));
            _maskOne.enabled = false; _halfL.enabled = _halfR.enabled = false; _glintR.enabled = false;
            if (_maskA == null) return;
            if (t < m.x) { Place(_maskOne, _maskA, crown, 1f); return; }
            float u = Mathf.Clamp01((t - m.x) / (m.y - m.x));
            if (u < 1f || _maskB == null)
            {
                u = Mathf.Min(u, 0.999f);
                float ph = u * 4.5f * Mathf.PI, cs = Mathf.Cos(ph);
                var at = new Vector2(Mathf.Lerp(crown.x, land.x, u), crown.y + (land.y - crown.y) * u * u + Mathf.Sin(Mathf.PI * u) * 10f * Px);
                Place(_maskOne, cs > 0f || _maskB == null ? _maskA : _maskB, at, Mathf.Max(0.1f, Mathf.Abs(cs)));
                return;
            }
            if (!_rang) { _rang = true; Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Chip, (Vector2)transform.position + land); }
            // down: the face that came up lies wide, the other half tipped away; it rocks once as it settles
            if (_maskL == null) Halves();
            float r = t - m.y, rock = r < 0.35f ? Mathf.Sin(r / 0.35f * Mathf.PI * 2f) * (1f - r / 0.35f) * 0.5f : 0f;
            float tip = 1f - 0.65f * Mathf.Max(0.3f, 1f - Mathf.Abs(rock));
            _maskPivot.localPosition = land; _maskPivot.localScale = new Vector3(1f, 0.72f, 1f);
            _halfL.sprite = _maskL; _halfR.sprite = _maskR; _halfL.enabled = _halfR.enabled = true;
            _halfL.transform.localScale = new Vector3(_good ? 1f : tip, 1f, 1f);
            _halfR.transform.localScale = new Vector3(_good ? tip : 1f, 1f, 1f);
            if (r > 0.35f)
            {
                float a = Mathf.Max(0f, 1f - Mathf.Abs(r - 0.6f) / 0.4f);
                if (a > 0f) { _glintR.enabled = true; _glintR.color = new Color(1f, 1f, 1f, a); _glintR.transform.localPosition = land + new Vector2((_good ? -5f : 5f) * Px, 6f * Px); }
            }
        }
        static void Place(SpriteRenderer r, Sprite s, Vector2 at, float wide)
        {
            r.sprite = s; r.enabled = true;
            r.transform.localPosition = at; r.transform.localScale = new Vector3(wide, 1f, 1f); r.transform.localRotation = Quaternion.identity;
        }
        /// <summary>The mask's two halves (the good-luck white on the left), each pivoted on the middle line.</summary>
        void Halves()
        {
            var tex = _maskA.texture; float mid = _maskA.pivot.x, py = _maskA.pivot.y / tex.height;
            int w = Mathf.RoundToInt(mid);
            _maskL = Sprite.Create(tex, new Rect(0, 0, w, tex.height), new Vector2(1f, py), T.Ppu, 0, SpriteMeshType.FullRect);
            _maskR = Sprite.Create(tex, new Rect(w, 0, tex.width - w, tex.height), new Vector2(0f, py), T.Ppu, 0, SpriteMeshType.FullRect);
        }

        /// <summary>The cards: flying in an arc, turning over and over; lying in the fan; turning face down in order.</summary>
        void Cards(float t, float p)
        {
            if (_face == null || _back == null) return;
            foreach (var f in _flights)
            {
                if (t < f.T0) continue;
                if (f.R == null)
                {
                    f.R = R("card");
                    if (f.Slot < T.DeathSpillCards && f.From == Vector2.zero) f.From = new Vector2(-8.2f * U, 28.5f * U - Drop(p));   // from her right hand
                }
                var S = Slot(f.Slot); float u = Mathf.Clamp01((t - f.T0) / f.Dur);
                var tr = f.R.transform; f.R.enabled = true;
                if (u < 1f)
                {
                    float spin = Mathf.Cos(u * Mathf.PI * 3f);
                    tr.localPosition = new Vector3(Mathf.Lerp(f.From.x, S.Pos.x, u), Mathf.Lerp(f.From.y, S.Pos.y, u) + Mathf.Sin(Mathf.PI * u) * 26f * Px, 0f);
                    tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-0.4f * Mathf.Rad2Deg, S.Deg, u));
                    tr.localScale = new Vector3(Mathf.Max(0.08f, Mathf.Abs(spin)), 1f, 1f);
                    f.R.sprite = spin > 0f ? _face : _back;
                    continue;
                }
                if (f.Stack < 0) f.Stack = Mathf.Min(7, _stack[f.Slot]++);
                float tf = T.DeathFold + f.Slot * T.DeathFoldGap, v = Mathf.Clamp01((t - tf) / T.DeathFoldTurn);
                tr.localPosition = S.Pos; tr.localRotation = Quaternion.Euler(0f, 0f, S.Deg);
                tr.localScale = new Vector3(Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(v * Mathf.PI))), 1f, 1f);
                f.R.sprite = v < 0.5f ? _face : _back;
            }
            // a soft snap as every third place turns
            for (int k = 0; k < T.DeathSlots; k += 3)
            {
                float tf = T.DeathFold + k * T.DeathFoldGap;
                if (t >= tf && t - Time.deltaTime < tf) Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Chip, (Vector2)transform.position + Slot(k).Pos, 0.3f);
            }
        }

        /// <summary>Sorted by where she knelt, never over the player: the floor, the knees' shadow, her, the spread back to
        /// front, the mask, the cards in the air.</summary>
        void Sort()
        {
            int top = SortingOrders.ForDepth(transform.position.y);
            if (_player != null) top = Mathf.Min(top, SortingOrders.ForDepth(ReleaseCanvas.Feet(_player).y) - 5);
            int b = top - 260;
            _floorR.sortingOrder = b; _shadowR.sortingOrder = b + 1; _figR.sortingOrder = b + 2;
            _halfL.sortingOrder = _halfR.sortingOrder = b + 215; _maskOne.sortingOrder = b + 220; _glintR.sortingOrder = b + 221;
            if (_flights != null)
                foreach (var f in _flights)
                    if (f.R != null) f.R.sortingOrder = f.Stack < 0 ? b + 220 : b + 3 + _slotRank[f.Slot] * 8 + f.Stack;
        }

        // ------------------------------------------------------------------ small pictures

        static Sprite Make(int w, int h, Color32[] px, Vector2 pivot, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "fortuna." + name };
            tex.SetPixels32(px); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, T.Ppu, 0, SpriteMeshType.FullRect);
        }
        /// <summary>Where her knees meet the floor: a soft dark ellipse.</summary>
        static Sprite ShadowSprite()
        {
            int w = 45, h = 11; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                if (dx * dx + dy * dy <= 1f) px[y * w + x] = new Color32(13, 11, 14, 115);
            }
            return Make(w, h, px, new Vector2(0.5f, 0.5f), "death.knees");
        }
        /// <summary>The landed mask's glint: a small cross of light.</summary>
        static Sprite GlintSprite()
        {
            var px = new Color32[49]; var c = new Color32(255, 244, 200, 255);
            for (int i = 0; i < 7; i++) { px[3 * 7 + i] = c; px[i * 7 + 3] = c; }
            return Make(7, 7, px, new Vector2(0.5f, 0.5f), "death.glint");
        }

        static void Kill(Sprite s, bool tex = true) { if (s == null) return; var t = s.texture; Destroy(s); if (tex && t != null) Destroy(t); }
        void OnDestroy()
        {
            if (_frames != null) foreach (var s in _frames) Kill(s);
            Kill(_floor); Kill(_maskL, false); Kill(_maskR, false); Kill(_maskA); Kill(_maskB); Kill(_face); Kill(_back); Kill(_glint); Kill(_shadow);
        }
    }
}
