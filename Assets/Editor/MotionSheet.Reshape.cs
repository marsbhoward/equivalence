using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Art;
using Convergence.Chain;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Player;

namespace Convergence.EditorTools
{
    // MOCK round reshape1 (EXCHANGE-DEPTH.md sections 10-11): the greatsword's RESHAPES, one clip each - level I, then the
    // steps a Refine may roll at level II. Every clip is a script (Clips) on one figure among straw posts, cut from
    // motions the rig already has. Play mode: Reshape("thrown1"), AdvanceReshape(dir, 40) until "done", Teardown().
    public static partial class MotionSheet
    {
        const float RBasic = 0.5f, RHeavy = 1.0f, RHold = HeavyCharge + HeavyWindow * 0.5f;
        const float RViewW = 7.68f, RViewH = 3.2f, RHomeX = 1.95f, RPpu = 112.5f;

        sealed class Post { public Transform T; public SpriteRenderer Sr; public float Flash, X0, Shove, Y0; public bool Carried; }
        sealed class Fade { public SpriteRenderer Sr; public RigSilhouette Sil; public float Born, Life, From, To, Thick; public bool Grow; }
        struct Tween { public float T0, T1; public System.Action<float> Do; public System.Action End; }

        static PrimitiveCharacterRig _rr;
        static Transform _rfig, _rroot;
        static Vector3 _rhome;
        static Vector2 _rpos;       // from home
        static float _rwait, _rstop, _rair, _rworld;
        static IEnumerator<float> _rscript;
        static readonly List<Tween> _rtweens = new();
        static readonly List<Post> _posts = new();
        static readonly List<Fade> _fades = new();
        static Transform _rblade;
        static SpriteRenderer _rring, _rmark;
        static float _rchargeAt = -1f, _rend = -1f;
        static Sprite _strawSprite, _strawWhite, _floorSprite, _dot;

        public static string Reshape(string clip)
        {
            Teardown();
            foreach (var g in Object.FindObjectsByType<GroundCracks>(FindObjectsInactive.Include)) Object.DestroyImmediate(g.gameObject);
            _weapon = "reshape";
            var root = new GameObject(RootName);
            _rroot = root.transform;
            _rhome = new Vector3(Origin.x, Origin.y, 0f);
            var go = new GameObject("style.0");
            go.transform.SetParent(root.transform, false);
            go.transform.position = _rhome;
            var rig = CharacterRigFactory.Build(go, ElementType.Fire, 0);
            rig.SetAppearance(new Appearance());
            var loadout = new Loadout();
            foreach (var id in Armour) { var it = GearCatalog.Get(id); if (it != null) loadout.Set(it.Slot, it.ItemId); }
            var w = GearCatalog.Get("tier_hauberk_greatsword"); if (w != null) loadout.Set(w.Slot, w.ItemId);
            rig.Apply(loadout);
            rig.SetContactShadow(true);
            rig.SetFacing(Vector2.right);
            rig.SetAimViews(PrimitiveCharacterRig.DevEightDir);
            _rr = (PrimitiveCharacterRig)rig;
            _rr.DevTravelOwn = Vector2.right;
            _rigs.Add(_rr);
            _rfig = go.transform;
            Floor();
            _rring = Dot("charge-ring", 2); _rmark = Dot("charge-mark", 1);
            _ringThin ??= RingSprite(3); _ringThick ??= RingSprite(6);
            _rring.sprite = _rmark.sprite = _ringThin; _rring.enabled = _rmark.enabled = false;
            _rpos = Vector2.zero; _rwait = 0.35f; _rstop = 0f; _rair = 0f; _rworld = 0f; _rchargeAt = -1f; _rend = -1f;
            _rscript = Clips(clip);
            if (_rscript == null) return "no clip " + clip;
            _plan = new List<Beat>();
            _t = 0f; _nextFrame = 0f; _frame = 0; _length = 99f;
            PrimitiveCharacterRig.DevDt = Step;
            Scan(root);
            for (int i = 0; i < 6; i++) Tick();
            Scan(root);
            for (int i = 0; i < 84; i++) Tick();
            _rscript.MoveNext();     // up to the first wait: the posts are set out
            return clip + " set";
        }

        public static string AdvanceReshape(string dir, int frames)
        {
            System.IO.Directory.CreateDirectory(dir);
            var root = _rroot != null ? _rroot.gameObject : null;
            if (root == null) return "no clip";
            int shot = 0;
            while (shot < frames && (_rend < 0f || _t <= _rend))
            {
                SwingSmear.DevClock = 1000f + _rworld;
                if (_rstop <= 0f)
                {
                    while (_rwait <= 1e-5f && _rend < 0f)
                    {
                        if (!_rscript.MoveNext()) { _rend = _t + 0.55f; break; }
                        _rwait += _rscript.Current;
                    }
                }
                Scan(root);
                if (_t + 1e-5f >= _nextFrame)
                {
                    CaptureReshape(System.IO.Path.Combine(dir, $"f_{_frame:D3}.png"));
                    _frame++; shot++; _nextFrame += 1f / 30f;
                }
                bool frozen = _rstop > 0f;
                for (int i = 0; i < _rtweens.Count && !frozen; i++)
                {
                    var tw = _rtweens[i];
                    if (_rworld < tw.T0) continue;
                    float u = Mathf.Clamp01((_rworld - tw.T0) / Mathf.Max(1e-4f, tw.T1 - tw.T0));
                    tw.Do?.Invoke(u);
                    if (u >= 1f) { _rtweens.RemoveAt(i--); tw.End?.Invoke(); }
                }
                _rfig.position = _rhome + (Vector3)_rpos;
                _rr.SetAirborne(_rair);
                TickReshapeWorld();
                PrimitiveCharacterRig.DevDt = frozen ? 0f : Step;
                SwingSmear.DevClock = 1000f + _rworld;
                Tick();
                PrimitiveCharacterRig.DevDt = Step;
                if (frozen) _rstop -= Step; else { _rwait -= Step; _rworld += Step; }
                _t += Step;
            }
            return _rend >= 0f && _t > _rend ? $"done: {_frame} frames" : $"t={_t:F2} frames={_frame}";
        }

        static void TickReshapeWorld()
        {
            foreach (var p in _posts)
            {
                p.Flash -= Step;
                p.Sr.sprite = p.Flash > 0f ? _strawWhite : _strawSprite;
                p.Shove *= Mathf.Exp(-9f * Step);
                p.T.position = _rhome + new Vector3(p.X0 + p.Shove, p.Y0 - FeetDrop, 0f);
            }
            for (int i = _fades.Count - 1; i >= 0; i--)
            {
                var f = _fades[i];
                float u = (_rworld - f.Born) / f.Life;
                if (u >= 1f) { if (f.Sr != null) Object.DestroyImmediate(f.Sr.gameObject); if (f.Sil != null) Object.DestroyImmediate(f.Sil.gameObject); _fades.RemoveAt(i); continue; }
                if (u < 0f) continue;
                if (f.Sil != null) f.Sil.Recolor((1f - u) * (1f - u));
                if (f.Sr != null)
                {
                    f.Sr.enabled = true;
                    var c = f.Sr.color; c.a = u < 0.4f ? 1f : 1f - (u - 0.4f) / 0.6f; f.Sr.color = c;
                    if (f.Grow) { f.Sr.sprite = GroundRing(Mathf.Lerp(f.From, f.To, 1f - (1f - u) * (1f - u)), f.Thick); }
                }
            }
            bool on = _rchargeAt >= 0f;
            _rring.enabled = _rmark.enabled = on;
            if (on)
            {
                float p = (_rworld - _rchargeAt) / HeavyCharge;
                bool perfect = p >= 1f;
                float r = Mathf.Lerp(RingFrom, RingTo, Mathf.Clamp01(p)) * 2f;
                var feet = _rfig.position + Vector3.down * FeetDrop;
                _rring.transform.position = _rmark.transform.position = feet;
                _rring.transform.localScale = new Vector3(r, r * 0.5f, 1f);
                _rring.sprite = perfect ? _ringThick : _ringThin;
                _rring.color = perfect ? Color.white : new Color(0.91f, 0.71f, 0.25f, 0.95f);
                _rmark.transform.localScale = new Vector3(RingTo * 2f, RingTo, 1f);
                _rmark.color = new Color(1f, 1f, 1f, perfect ? 0f : 0.35f);
            }
        }

        // ---- the script's words ----

        static float Go(AttackMotion m, float len, bool alt = false, bool smear = true, float hop = 0f)
        {
            _rchargeAt = -1f;
            _rr.SetSwingHop(hop);
            _rr.PlayAttack(m, len, alt);
            if (smear) SwingSmear.Play(_rr, _rfig, AttackMotions.SwingSeconds(len), false);
            return _rr.StrikeDrawnSeconds(m, len);
        }
        static float Starts(AttackMotion m, float len) => _rr.StrikeStartSeconds(m, len);
        static void Charge(AttackMotion hold) { _rchargeAt = _rworld; _rr.SetSwingHop(0f); _rr.HoldSwingStart(hold, false, RHold); }
        static void ChargeSpin()
        {
            _rchargeAt = _rworld; _rr.SetSwingHop(0f);
            _rr.PlayAttack(AttackMotion.HeavySpinRise, 0.55f, false);
            After(SpinRiseSeconds, () => _rr.HoldSwingStart(AttackMotion.HeavyCrash, false, RHold - SpinRiseSeconds));
            Move(0.22f, 0.22f);
        }
        static void After(float s, System.Action a) => _rtweens.Add(new Tween { T0 = _rworld + s, T1 = _rworld + s, End = a });
        static void Over(float s, System.Action<float> a, float delay = 0f, System.Action end = null)
            => _rtweens.Add(new Tween { T0 = _rworld + delay, T1 = _rworld + delay + s, Do = a, End = end });
        static float Smooth(float u) => u * u * (3f - 2f * u);
        static void Move(float dx, float secs, float delay = 0f, bool even = false)
        {
            float last = 0f;
            Over(secs, u => { float e = (even ? u : Smooth(u)) * dx; _rpos.x += e - last; last = e; }, delay);
        }
        static void Face(bool right) { _rr.SetFacing(right ? Vector2.right : Vector2.left); _rr.DevTravelOwn = right ? Vector2.right : Vector2.left; }
        static void Leap(float dx, float secs, float peak, float delay = 0f)
        {
            Move(dx, secs, delay, even: true);
            Over(secs, u => _rair = peak * 4f * u * (1f - u), delay, () => _rair = 0f);
        }
        static void Ghosts(float secs, int n, Color? tint = null)
        {
            for (int i = 0; i < n; i++) After(secs * i / n, () =>
            {
                var g = new GameObject("ghost"); g.transform.SetParent(_rroot, true);
                var sil = RigSilhouette.Create(g.transform, _rr.transform);
                if (sil == null) return;
                sil.SetColor(tint ?? new Color(0.75f, 0.82f, 0.95f, 0.45f)); sil.SetOrder(3); sil.SetVisible(true); sil.Sync();
                sil.enabled = false;
                _fades.Add(new Fade { Sil = sil, Born = _rworld, Life = 0.28f });
            });
        }
        static Post At(float x, float y = 0f)
        {
            Sprites();
            var go = new GameObject("post"); go.transform.SetParent(_rroot, true);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = _strawSprite; sr.sortingOrder = y < 0f ? SortingOrders.Fx - 1 : 4;
            var p = new Post { T = go.transform, Sr = sr, X0 = x, Y0 = y, Flash = -1f };
            go.transform.position = _rhome + new Vector3(x, y - FeetDrop, 0f);
            _posts.Add(p); return p;
        }
        static void Hit(Post p, float shove = 0.12f, float stop = 0f)
        {
            p.Flash = 0.09f; p.Shove += shove; _rstop = Mathf.Max(_rstop, stop);
            Cut(p.X0 + p.Shove, p.Y0 + 0.05f, 0.62f, 35f * (shove < 0f ? -1f : 1f), 0.16f);
        }
        /// <summary>Everything within the span (from home) struck.</summary>
        static void HitSpan(float a, float b, float shove = 0.12f, float stop = 0f)
        { foreach (var p in _posts) if (p.X0 + p.Shove >= a && p.X0 + p.Shove <= b) Hit(p, shove, stop); }
        static void HitAhead(float reach, float shove = 0.12f, float stop = 0f, float back = 0f) => HitSpan(_rpos.x - back, _rpos.x + reach, shove, stop);
        /// <summary>As the thing passes: each post struck when the reading goes over it.</summary>
        static System.Action Passing(System.Func<float> x, float shove, float stop = 0f)
        {
            float last = x();
            return () => { float now = x(); foreach (var p in _posts) { float px = p.X0 + p.Shove * 0f; if ((last - px) * (now - px) <= 0f && last != now) Hit(p, shove, stop); } last = now; };
        }
        static void Cut(float x, float y, float len, float deg, float life, Color? c = null, float delay = 0f)
        {
            Sprites();
            var sr = Dot("cut", SortingOrders.Fx); sr.color = c ?? Color.white; sr.enabled = false;
            sr.transform.position = _rhome + new Vector3(x, y, 0f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, deg);
            sr.transform.localScale = new Vector3(len / 0.64f, 1f, 1f);
            _fades.Add(new Fade { Sr = sr, Born = _rworld + delay, Life = life });
        }
        static void Ring(float x, float from, float to, float life, Color c, bool thick = true)
        {
            var sr = Dot("ring", 3); sr.enabled = false; sr.color = c;
            sr.transform.position = _rhome + new Vector3(x, _rpos.y - FeetDrop, 0f);
            _fades.Add(new Fade { Sr = sr, Born = _rworld, Life = life, Grow = true, From = from, To = to, Thick = thick ? 4f : 2f });
        }
        static void Cracks(float x0, float x1, float spread, float life = 0.9f)
        {
            Sprites();
            int n = Mathf.Max(3, Mathf.RoundToInt(Mathf.Abs(x1 - x0) / 0.3f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, x = Mathf.Lerp(x0, x1, u);
                int h = (i * 7919 + 13) % 17;
                Cut(x, -FeetDrop + (h - 8) / 8f * spread, 0.42f, (h % 2 == 0 ? 14f : -18f), life, new Color(0.10f, 0.08f, 0.10f), 0.02f * i);
                Cut(x, -FeetDrop + (h - 8) / 8f * spread + 0.02f, 0.26f, (h % 2 == 0 ? 14f : -18f), life * 0.5f, new Color(1f, 0.86f, 0.55f), 0.02f * i);
            }
        }

        // the thrown sword: its own picture, out of the hand
        static Vector2 _bat; static float _bspin;
        static void Out(float x, float secs, float shove = 0.12f, bool spin = true, float deg = -90f)
        {
            _rr.SetWeaponVisible(false);
            if (_rblade != null) Object.DestroyImmediate(_rblade.gameObject);
            _rr.TryGetWeaponVisual(out var sprite, out var tint, out var size);
            var hold = new GameObject("blade"); hold.transform.SetParent(_rroot, true);
            var pic = new GameObject("pic"); pic.transform.SetParent(hold.transform, false);
            var sr = pic.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.color = tint; sr.sortingOrder = SortingOrders.Fx - 1;
            var n = sprite.bounds.size; var s = new Vector3(size.x / n.x, size.y / n.y, 1f);
            pic.transform.localScale = s;
            pic.transform.localPosition = -Vector3.Scale(sprite.bounds.center, s);
            _rblade = hold.transform; _bat = new Vector2(_rpos.x + 0.5f, 0.08f);
            FlyTo(x, secs, shove, spin, deg);
        }
        static void PutBlade(float deg) { _rblade.position = _rhome + (Vector3)_bat; _rblade.rotation = Quaternion.Euler(0f, 0f, deg); }
        static void FlyTo(float x, float secs, float shove, bool spin = true, float endDeg = -90f, System.Action end = null)
        {
            float from = _bat.x, a0 = _bspin;
            var pass = Passing(() => _bat.x, shove);
            int trail = 0;
            Over(secs, u =>
            {
                if (_rblade == null) return;
                _bat.x = Mathf.Lerp(from, x, u);
                _bspin = spin ? a0 - Mathf.Sign(x - from) * 1080f * secs * u : endDeg;
                PutBlade(_bspin);
                pass();
                if (++trail % 4 == 0)
                {
                    var ghost = Object.Instantiate(_rblade.GetComponentInChildren<SpriteRenderer>(), _rroot);
                    ghost.transform.SetPositionAndRotation(_rblade.GetChild(0).position, _rblade.GetChild(0).rotation);
                    ghost.transform.localScale = _rblade.GetChild(0).lossyScale;
                    ghost.color = new Color(0.8f, 0.86f, 1f, 1f); ghost.sortingOrder = 5;
                    _fades.Add(new Fade { Sr = ghost, Born = _rworld - 0.09f, Life = 0.2f });
                }
            }, 0f, () => { if (end != null) end(); });
        }
        static void Catch() { if (_rblade != null) Object.DestroyImmediate(_rblade.gameObject); _rblade = null; _bspin = 0f; _rr.SetWeaponVisible(true); }
        /// <summary>The blade left standing, point down in the ground.</summary>
        static void Stick(float lean) { _bspin = 180f + lean; _bat.y = 0.06f; PutBlade(_bspin); Cracks(_bat.x - 0.25f, _bat.x + 0.25f, 0.06f, 0.6f); }

        // ---- pictures ----

        static SpriteRenderer Dot(string name, int order)
        {
            Sprites();
            var go = new GameObject(name); go.transform.SetParent(_rroot, true);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = _dot; sr.sortingOrder = order; return sr;
        }

        static Sprite Paint(int w, int h, Vector2 pivot, float ppu, System.Func<int, int, Color32> at)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = at(x, y);
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
        }

        static readonly Dictionary<int, Sprite> _groundRings = new();
        /// <summary>A ring lying on the ground, drawn at its own size so its line stays the same few texels wide.</summary>
        static Sprite GroundRing(float radius, float thick)
        {
            int r = Mathf.Max(6, Mathf.RoundToInt(radius * RPpu / 3f) * 3), key = r * 10 + (int)thick;
            if (_groundRings.TryGetValue(key, out var got) && got != null) return got;
            int w = r * 2 + 2, h = Mathf.RoundToInt(r * 1.1f) + 2; float ry = r * 0.55f;
            return _groundRings[key] = Paint(w, h, new Vector2(0.5f, 0.5f), RPpu, (x, y) =>
            {
                float dx = x + 0.5f - w * 0.5f, dy = y + 0.5f - h * 0.5f;
                bool outer = dx * dx / (r * r) + dy * dy / (ry * ry) <= 1f;
                float ri = r - thick, rj = ry - thick * 0.75f;
                bool inner = dx * dx / (ri * ri) + dy * dy / (rj * rj) <= 1f;
                return outer && !inner ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            });
        }

        static void Sprites()
        {
            if (_dot != null && _strawSprite != null) return;
            var none = new Color32(0, 0, 0, 0);
            // a cut: a lens, thick in the middle
            _dot = Paint(72, 7, new Vector2(0.5f, 0.5f), RPpu, (x, y) => Mathf.Abs(y - 3) <= 3.2f * (1f - Mathf.Abs(x - 35.5f) / 36f) ? new Color32(255, 255, 255, 255) : none);
            // a straw post: a stake, a bound body, a sack head
            Color32 Straw(int x, int y, bool white)
            {
                float cx = 27.5f, dx = x - cx;
                bool Body(float g) => y >= 22 - g && y <= 66 + g && Mathf.Abs(dx) <= 13f + g - Mathf.Abs(y - 44) * 0.12f;
                bool Head(float g) => (dx * dx + (y - 80) * (y - 80)) <= (11f + g) * (11f + g);
                bool Stake(float g) => y <= 26 && y >= 0 && Mathf.Abs(dx) <= 3f + g;
                bool Arms(float g) => Mathf.Abs(y - 58) <= 3f + g && Mathf.Abs(dx) <= 24f + g;
                bool ink = Body(1.6f) || Head(1.6f) || Stake(1.6f) || Arms(1.6f);
                if (!ink) return none;
                if (white) return new Color32(255, 255, 255, 255);
                bool fill = Body(0f) || Head(0f) || Stake(0f) || Arms(0f);
                if (!fill) return new Color32(30, 25, 32, 255);
                bool lit = dx < -3f;
                if (Body(0f) && (y == 34 || y == 35 || y == 52 || y == 53)) return new Color32(96, 60, 48, 255);
                if (Body(0f) || Head(0f)) return lit ? new Color32(198, 168, 112, 255) : dx > 6f ? new Color32(128, 102, 70, 255) : new Color32(166, 136, 90, 255);
                return lit || Arms(0f) ? new Color32(116, 88, 66, 255) : new Color32(88, 66, 54, 255);
            }
            _strawSprite = Paint(56, 94, new Vector2(0.5f, 0.02f), RPpu, (x, y) => Straw(x, y, false));
            _strawWhite = Paint(56, 94, new Vector2(0.5f, 0.02f), RPpu, (x, y) => Straw(x, y, true));
        }

        static void Floor()
        {
            // flagstones, so a step reads against the ground
            if (_floorSprite == null)
            {
                int w = Mathf.RoundToInt(RViewW * RPpu), h = Mathf.RoundToInt(RViewH * RPpu);
                _floorSprite = Paint(w, h, new Vector2(0f, 0.5f), RPpu, (x, y) =>
                {
                    int row = y / 81, sx = x % 144, sy = y % 81, k = (x / 144 * 31 + row * 17) % 5;
                    if (sx < 2 || sy < 2) return new Color32(54, 57, 67, 255);
                    byte v = (byte)(62 + k * 2 + (sy > 78 ? 3 : 0));
                    return new Color32(v, (byte)(v + 3), (byte)(v + 12), 255);
                });
            }
            var go = new GameObject("floor"); go.transform.SetParent(_rroot, true);
            go.transform.position = _rhome + new Vector3(-RHomeX, 0.35f, 0f);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = _floorSprite; sr.sortingOrder = -500;
        }

        static void CaptureReshape(string path)
        {
            int w = Mathf.RoundToInt(RViewW * RPpu), h = Mathf.RoundToInt(RViewH * RPpu);
            var camGo = new GameObject("motion-sheet-cam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = RViewH * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.21f, 0.25f);
            camGo.transform.position = _rhome + new Vector3(-RHomeX + RViewW * 0.5f, 0.35f, -10f);
            var rt = RenderTexture.GetTemporary(w, h, 16, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(tex);
        }

        static void ReshapeTeardown()
        {
            SwingSmear.DevClock = -1f;
            _rtweens.Clear(); _posts.Clear(); _fades.Clear(); _rscript = null; _rblade = null; _rr = null; _rfig = _rroot = null;
        }
    }
}
