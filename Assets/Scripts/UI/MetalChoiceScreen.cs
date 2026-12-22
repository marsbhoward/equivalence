using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Convergence.Core;
using RS = Convergence.Core.Tuning.RunStart;

namespace Convergence.UI
{
    /// <summary>
    /// THE METAL CHOICE at the start of a run (mock https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C, settled with the
    /// user 2026-12-18, rounds door1-door6). Through the door, the void: the seven planetary signs circle in an orrery,
    /// spinning every time, and the two on offer step out onto cloth banners in their own metal - the banner
    /// highlighted carries the shards' sheen. One press takes a metal: its sign sinks into the light in a flash of
    /// its colour and the other is put away. Then the stake (StakeScreen), its tablets inlaid with the metal taken.
    ///
    /// Input: hover or the stick/arrows pick, E / Enter / a click takes; on touch the first tap picks and the
    /// second takes; the pad's A takes the focused banner. ESC goes back to the hub with the offer kept.
    /// Holds the pause; on unscaled time.
    /// </summary>
    public class MetalChoiceScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        enum Phase { Reveal, Choose, Take }

        GameObject _root;
        IReadOnlyList<MetalKind> _offer;
        ElementType _element;
        Action<MetalKind> _onTake;
        Action _onCancel;
        Phase _phase;
        float _t0, _reveal;
        int _sel, _taken = -1, _openedFrame = -1, _stepLatch;
        bool _flashed;

        // Not readonly, and rebuilt if found null - the domain reload rules.
        List<Orb> _orbs = new();
        List<Banner> _banners = new();
        List<RectTransform> _focus = new();
        List<(RectTransform Rect, Image Img, float Angle, float Radius, float Period, float Phase)> _motes = new();
        Image _flash, _glow;
        CanvasGroup _hint;

        class Orb { public RectTransform Rt; public CanvasGroup Group; public MetalKind M; public int Index; public int Offer = -1; }
        class Banner
        {
            public RectTransform Root, Lift, Streak;
            public CanvasGroup Group, Face;
            public Image Glow;
            public float Width;
        }

        // ---- the mock's composition, in the canvas's 1920x1080 units ----
        const float OrbitX = 518f, OrbitY = 259f, OrbSize = 115f;
        const float BannerX = 499f, BannerW = 422f, BannerTop = 356f, BannerH = 713f;
        /// <summary>Where a settled sign sits on its banner, and its size there (plain and highlighted).</summary>
        const float SignY = 270f, SignScale = 0.92f, SignScaleSel = 1.02f;

        static readonly Color Ink = new(0.93f, 0.90f, 0.96f);
        static readonly Color Muted = new(0.62f, 0.58f, 0.67f);
        static readonly Color Body = new(0.84f, 0.81f, 0.88f);
        static readonly Color Burden = new(1f, 0.61f, 0.54f);
        static readonly Color TitleInk = new(0.95f, 0.90f, 0.77f);
        static readonly Color RodLight = new(0.94f, 0.82f, 0.48f), RodDark = new(0.54f, 0.42f, 0.13f);

        /// <summary>
        /// Opens the choice. <paramref name="levels"/> are the character's distillations of each metal on offer;
        /// <paramref name="kept"/> says the pair was rolled before (the line under the title says so);
        /// <paramref name="spin"/> false skips the orrery's spin (coming back from the stake).
        /// </summary>
        public void Open(Transform canvas, IReadOnlyList<MetalKind> offer, IReadOnlyList<int> levels, ElementType element,
                         bool kept, bool spin, Action<MetalKind> onTake, Action onCancel)
        {
            if (IsOpen || offer == null || offer.Count == 0) return;
            IsOpen = true;
            _offer = offer;
            _element = element;
            _onTake = onTake;
            _onCancel = onCancel;
            _openedFrame = Time.frameCount;
            _sel = 0; _taken = -1; _flashed = false; _stepLatch = 0;
            _reveal = spin ? RS.RevealSeconds : RS.ShortRevealSeconds;
            GamePause.Hold(this);
            Build(canvas, levels, kept);
            _phase = Phase.Reveal;
            _t0 = Time.unscaledTime;
            Tick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GamePause.Release(this);
            if (_root) Destroy(_root);
            _root = null;
            _orbs?.Clear(); _banners?.Clear(); _motes?.Clear(); _focus?.Clear();
            _onTake = null; _onCancel = null;
        }

        // ------------------------------------------------------------------ build

        void Build(Transform canvas, IReadOnlyList<int> levels, bool kept)
        {
            _orbs ??= new(); _banners ??= new(); _motes ??= new(); _focus ??= new();
            _orbs.Clear(); _banners.Clear(); _motes.Clear();
            _root = new GameObject("MetalChoiceScreen", typeof(RectTransform));
            _root.transform.SetParent(canvas, false);
            var full = (RectTransform)_root.transform;
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = Vector2.zero; full.offsetMax = Vector2.zero;

            // The void beyond the door: dark, a light at its heart, motes drawn slowly in.
            UiKit.Panel(full, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.043f, 0.039f, 0.059f, 1f));
            _glow = Soft(full, Vector2.zero, 980f, new Color(1f, 1f, 1f, 0.10f));
            var motes = UiKit.Rect(full, "motes", Centre, Centre, Vector2.zero, Vector2.zero);
            for (int i = 0; i < 46; i++)
            {
                float size = 4f + ((i * 7) % 4) * 2f;
                var m = UiKit.Panel(motes, Centre, Centre, new Vector2(-size * 0.5f, -size * 0.5f), new Vector2(size * 0.5f, size * 0.5f), Color.white);
                // Fixed by index - hashed, never UnityEngine.Random (an effect's look).
                _motes.Add((m, m.GetComponent<Image>(), (i * 137.5f) % 360f, 380f + (i * 53) % 420,
                            5.5f + ((i * 13) % 9) * 0.6f, (i * 0.61f) % 6f));
            }

            // The signs not on offer circle BEHIND the banners (they shrink and dim there once settled); the two on
            // offer are drawn in front, on their banners.
            var behind = UiKit.Rect(full, "orrery-back", Centre, Centre, Vector2.zero, Vector2.zero);
            for (int k = 0; k < _offer.Count && k < 2; k++)
                _banners.Add(BuildBanner(full, _offer[k], k, levels != null && k < levels.Count ? levels[k] : 0));
            var front = UiKit.Rect(full, "orrery-front", Centre, Centre, Vector2.zero, Vector2.zero);
            for (int i = 0; i < Metals.All.Length; i++)
            {
                var m = Metals.All[i];
                var col = Metals.Colour(m);
                bool offered = false;
                for (int k = 0; k < _offer.Count && k < 2; k++) if (_offer[k] == m) offered = true;
                var rt = UiKit.Rect(offered ? front : behind, m.ToString(), Centre, Centre, new Vector2(-OrbSize * 0.5f, -OrbSize * 0.5f), new Vector2(OrbSize * 0.5f, OrbSize * 0.5f));
                var back = UiKit.Panel(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, col).GetComponent<Image>();
                back.sprite = Spr.Circle;
                var face = UiKit.Panel(rt, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4), new Color(0.15f, 0.13f, 0.18f, 1f)).GetComponent<Image>();
                face.sprite = Spr.Circle;
                var sign = UiKit.Panel(rt, Vector2.zero, Vector2.one, new Vector2(22, 22), new Vector2(-22, -22), col).GetComponent<Image>();
                sign.sprite = MetalArt.Sign(m);
                sign.preserveAspect = true;
                foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                int offerIx = -1;
                for (int k = 0; k < _offer.Count && k < 2; k++) if (_offer[k] == m) offerIx = k;
                _orbs.Add(new Orb { Rt = rt, Group = rt.gameObject.AddComponent<CanvasGroup>(), M = m, Index = i, Offer = offerIx });
            }

            var title = UiKit.Rect(full, "title", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -120), new Vector2(0, -24));
            UiKit.Label(UiKit.Rect(title, "t", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -60), Vector2.zero),
                "YOUR FIRST METAL", 34, TitleInk, TextAnchor.MiddleCenter);
            UiKit.Label(UiKit.Rect(title, "s", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -96), new Vector2(0, -60)),
                (kept ? "Kept from before." : "Rolled for this character.") + " The pair stays until a run ends in a fall or an escape.",
                20, new Color(0.73f, 0.69f, 0.78f), TextAnchor.MiddleCenter);

            var hint = UiKit.Rect(full, "hint", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 14), new Vector2(0, 50));
            _hint = hint.gameObject.AddComponent<CanvasGroup>();
            UiKit.Hint(hint, "[ ◀ ▶ ] choose      [ E ] take      [ ESC ] back to the hub",
                "TAP A METAL, THEN TAP IT AGAIN TO TAKE IT      BACK to the hub", 18, new Color(0.78f, 0.75f, 0.84f),
                TextAnchor.MiddleCenter, "choose, then take      back to the hub");

            _flash = UiKit.Panel(full, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear).GetComponent<Image>();
            _flash.raycastTarget = false;
        }

        Banner BuildBanner(RectTransform full, MetalKind m, int k, int level)
        {
            var col = Metals.Colour(m);
            float x = k == 0 ? -BannerX : BannerX;
            var root = UiKit.Rect(full, "banner-" + m, Centre, Centre,
                new Vector2(x - BannerW * 0.5f, BannerTop - BannerH), new Vector2(x + BannerW * 0.5f, BannerTop));
            var b = new Banner { Root = root, Group = root.gameObject.AddComponent<CanvasGroup>(), Width = BannerW };
            b.Lift = UiKit.Rect(root, "lift", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            b.Lift.pivot = new Vector2(0.5f, 0.5f);

            b.Glow = Soft(b.Lift, Vector2.zero, new Vector2(BannerW * 1.5f, BannerH * 1.2f), new Color(col.r, col.g, col.b, 0f));
            var cloth = UiKit.Panel(b.Lift, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white).GetComponent<Image>();
            cloth.sprite = MetalArt.Banner(m);
            // The sheen: a streak in the metal's light, swept across the highlighted banner (masked to it).
            // Masked to the cloth's own shape (its picture as a stencil), so the streak runs the full height, top edge
            // to tails, and never into the notch - a rectangle cut short of the top left a hard line across the banner.
            var mask = UiKit.Panel(b.Lift, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            mask.name = "sheen";
            var maskImg = mask.GetComponent<Image>();
            maskImg.sprite = cloth.sprite;
            maskImg.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var streak = UiKit.Panel(mask, Centre, Centre, new Vector2(-BannerW * 0.45f, -BannerH * 0.7f), new Vector2(BannerW * 0.45f, BannerH * 0.7f),
                new Color(Mathf.Lerp(col.r, 1f, 0.6f), Mathf.Lerp(col.g, 1f, 0.6f), Mathf.Lerp(col.b, 1f, 0.6f), 0.16f)).GetComponent<Image>();
            streak.sprite = MetalArt.Streak;
            b.Streak = streak.rectTransform;
            // The rod it hangs from.
            UiKit.Panel(b.Lift, new Vector2(0, 1), new Vector2(1, 1), new Vector2(-22, -6), new Vector2(22, 12), RodDark);
            UiKit.Panel(b.Lift, new Vector2(0, 1), new Vector2(1, 1), new Vector2(-22, 3), new Vector2(22, 12), RodLight);

            var faceRt = UiKit.Rect(b.Lift, "face", Vector2.zero, Vector2.one, new Vector2(26, 0), new Vector2(-26, 0));
            b.Face = faceRt.gameObject.AddComponent<CanvasGroup>();
            Text Row(float top, float bottom, string text, int size, Color c)
            {
                var t = UiKit.Label(UiKit.Rect(faceRt, "r", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -bottom), new Vector2(0, -top)),
                    text, size, c, TextAnchor.UpperCenter);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                return t;
            }
            Row(160, 206, Metals.Spell(m).ToUpperInvariant(), 34, Color.white);
            Row(210, 248, Metals.Name(m, _element), 30, col);
            Row(254, 284, $"{Metals.Role(m)} · {Metals.InputWord(m, _element)}".ToUpperInvariant(), 17, Muted);
            Row(296, 520, Metals.Text(m, _element), 24, Body);
            Row(524, 590, "Burden: " + Player.ReleaseArsenal.BurdenText(m), 22, Burden);
            // Distilled: three diamonds, the character's levels filled.
            for (int i = 0; i < Tuning.Alchemy.MaxLevel; i++)
            {
                float px = (i - (Tuning.Alchemy.MaxLevel - 1) * 0.5f) * 30f;
                var pip = UiKit.Panel(faceRt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(px - 8, -612), new Vector2(px + 8, -596), col);
                pip.localRotation = Quaternion.Euler(0, 0, 45f);
                if (i >= level)
                    UiKit.Panel(pip, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3), new Color(0.09f, 0.07f, 0.11f, 1f));
            }
            foreach (var g in root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            b.Group.alpha = 0f;
            return b;
        }

        static readonly Vector2 Centre = new(0.5f, 0.5f);

        static Image Soft(RectTransform parent, Vector2 at, float size, Color c) => Soft(parent, at, Vector2.one * size, c);
        static Image Soft(RectTransform parent, Vector2 at, Vector2 size, Color c)
        {
            var img = UiKit.Panel(parent, Centre, Centre, at - size * 0.5f, at + size * 0.5f, c).GetComponent<Image>();
            img.sprite = Spr.Glow;
            img.raycastTarget = false;
            return img;
        }

        // ------------------------------------------------------------------ tick

        void Update()
        {
            if (!IsOpen) return;
            Tick();
            if (!IsOpen || _phase == Phase.Take) return;

            _focus ??= new();
            _focus.Clear();
            foreach (var b in _banners) _focus.Add(b.Root);
            Controls.SetFocusCandidates(_focus);
            if (Time.frameCount == _openedFrame) return;

            if (Controls.CancelTapped)
            {
                var back = _onCancel;
                Close();
                back?.Invoke();
                return;
            }
            if (_phase != Phase.Choose) return;

            // The pad's focus, the mouse's hover, the stick or arrows: each moves the highlight.
            var focused = Controls.Focused;
            for (int i = 0; i < _banners.Count; i++) if (focused == _banners[i].Root) _sel = i;
            if (!Controls.TouchMode && !Controls.GamepadMode && !Controls.MouseIsGhost)
                for (int i = 0; i < _banners.Count; i++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(_banners[i].Root, Controls.PointerPosition, null)) _sel = i;
            int step = Controls.Move.x > 0.5f ? 1 : Controls.Move.x < -0.5f ? -1 : 0;
            if (step != 0 && step != _stepLatch) _sel = Mathf.Clamp(_sel + step, 0, _banners.Count - 1);
            _stepLatch = step;

            if (Controls.InteractTapped || Controls.ConfirmTapped) { Take(_sel); return; }
            if (!Controls.Tapped(out var at)) return;
            for (int i = 0; i < _banners.Count; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(_banners[i].Root, at, null)) continue;
                // On touch the first tap picks and the second takes - nothing is taken by a stray brush.
                if (Controls.TouchMode && _sel != i) { _sel = i; return; }
                Take(i);
                return;
            }
        }

        void Take(int i)
        {
            if (_phase != Phase.Choose || i < 0 || i >= _banners.Count) return;
            _taken = i;
            _phase = Phase.Take;
            _t0 = Time.unscaledTime;
        }

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        static float EaseIn(float t) => t * t * t;

        /// <summary>Lays out the whole screen for this moment: the orrery, the banners, the take.</summary>
        void Tick()
        {
            float now = Time.unscaledTime, t = now - _t0;
            AnimateMotes(now);

            if (_phase == Phase.Reveal && t >= _reveal) { _phase = Phase.Choose; _t0 = now; t = 0f; }
            float u = _phase == Phase.Reveal ? Mathf.Clamp01(t / _reveal) : 1f;
            bool spun = _reveal > RS.ShortRevealSeconds + 0.01f;
            float spin = spun ? EaseOut(u) * Mathf.PI * 5f : 0f;
            float settle = _phase == Phase.Reveal && spun ? Mathf.Clamp01((u - 0.62f) / 0.38f) : 1f;
            float k = EaseOut(settle);

            foreach (var o in _orbs)
            {
                float a = spin + o.Index / 7f * Mathf.PI * 2f - Mathf.PI * 0.5f;
                var p = new Vector2(OrbitX * Mathf.Cos(a), -OrbitY * Mathf.Sin(a));
                float s = 0.8f + 0.2f * Mathf.Sin(a), alpha = 1f;
                if (o.Offer >= 0)
                {
                    var target = new Vector2(o.Offer == 0 ? -BannerX : BannerX, SignY + (_phase == Phase.Choose && o.Offer == _sel ? BannerH * 0.03f : 0f));
                    float ts = _phase == Phase.Choose && o.Offer == _sel ? SignScaleSel : SignScale;
                    p = Vector2.Lerp(p, target, k);
                    s = Mathf.Lerp(s, ts, k);
                    if (_phase == Phase.Take)
                    {
                        if (o.Offer == _taken)
                        {
                            float c = EaseOut(Mathf.Clamp01(t / 0.6f));
                            p = Vector2.Lerp(target, new Vector2(0f, -11f), c);
                            s = Mathf.Lerp(SignScale, 0.1f, c);
                        }
                        else
                        {
                            float c = EaseIn(Mathf.Clamp01(t / 0.55f));
                            p = Vector2.Lerp(target, Vector2.zero, c);
                            s = Mathf.Lerp(SignScale, 0.05f, c);
                            alpha = 1f - c;
                        }
                    }
                    o.Rt.SetAsLastSibling();
                }
                else
                {
                    s = Mathf.Lerp(s, 0.55f, settle);
                    alpha = Mathf.Lerp(1f, 0.28f, settle);
                    if (_phase == Phase.Take) alpha *= 1f - Mathf.Clamp01(t / 0.5f);
                }
                o.Rt.anchoredPosition = p;
                o.Rt.localScale = Vector3.one * s;
                o.Group.alpha = alpha;
            }
            // Unoffered signs in depth order: the ones at the front of the orbit drawn last.
            if (_phase == Phase.Reveal)
            {
                _orbs.Sort((x, y) => (x.Offer >= 0 ? 1 : 0).CompareTo(y.Offer >= 0 ? 1 : 0) != 0
                    ? (x.Offer >= 0 ? 1 : 0).CompareTo(y.Offer >= 0 ? 1 : 0)
                    : Mathf.Sin(spin + x.Index / 7f * Mathf.PI * 2f - Mathf.PI * 0.5f).CompareTo(Mathf.Sin(spin + y.Index / 7f * Mathf.PI * 2f - Mathf.PI * 0.5f)));
                foreach (var o in _orbs) if (o.Offer < 0) o.Rt.SetAsLastSibling();
            }

            // The banners come up as the signs settle onto them.
            float shown = spun ? Mathf.Clamp01((t - _reveal * 0.72f) / 0.35f) : Mathf.Clamp01(t / 0.2f);
            for (int i = 0; i < _banners.Count; i++)
            {
                var b = _banners[i];
                bool sel = _phase == Phase.Choose && i == _sel;
                float alpha = _phase == Phase.Reveal ? shown : 1f;
                float scale = _phase == Phase.Choose ? (sel ? 1.04f : 0.96f) : 1f;
                float lift = sel ? BannerH * 0.03f : 0f;
                if (_phase == Phase.Choose && !sel) alpha *= 0.7f;
                if (_phase == Phase.Take)
                {
                    if (i == _taken) { b.Face.alpha = 1f - Mathf.Clamp01(t / 0.3f); alpha = 1f - Mathf.Clamp01((t - 0.3f) / 0.5f); }
                    else
                    {
                        float c = EaseIn(Mathf.Clamp01(t / 0.55f));
                        b.Root.anchoredPosition = new Vector2(Mathf.Lerp(0f, i == 0 ? BannerX : -BannerX, c) + (i == 0 ? -BannerX : BannerX), b.Root.anchoredPosition.y);
                        scale = Mathf.Lerp(1f, 0.05f, c);
                        alpha = 1f - c;
                    }
                }
                b.Group.alpha = alpha;
                b.Lift.localScale = Vector3.one * Mathf.Lerp(b.Lift.localScale.x, scale, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
                b.Lift.anchoredPosition = new Vector2(0f, Mathf.Lerp(b.Lift.anchoredPosition.y, lift, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime)));
                var g = b.Glow.color; g.a = sel ? 0.45f : 0f; b.Glow.color = g;
                b.Streak.gameObject.SetActive(sel);
                if (sel)
                {
                    float sweep = Mathf.Repeat(now / RS.SheenSeconds, 1f);
                    b.Streak.anchoredPosition = new Vector2(Mathf.Lerp(1.3f, -1.3f, sweep) * b.Width, 0f);
                }
            }
            if (_hint != null) _hint.alpha = _phase == Phase.Choose ? 1f : 0f;

            if (_phase == Phase.Take)
            {
                var col = Metals.Colour(_offer[_taken]);
                float f = t < 0.52f ? 0f : 0.9f * (1f - Mathf.Clamp01((t - 0.52f) / 0.7f));
                _flash.color = new Color(col.r, col.g, col.b, f);
                if (_glow != null) _glow.color = new Color(Mathf.Lerp(1f, col.r, 0.5f), Mathf.Lerp(1f, col.g, 0.5f), Mathf.Lerp(1f, col.b, 0.5f), 0.10f + 0.12f * Mathf.Clamp01(t / 0.6f));
                if (t >= RS.TakeSeconds)
                {
                    var m = _offer[_taken];
                    var go = _onTake;
                    Close();
                    go?.Invoke(m);
                }
            }
        }

        void AnimateMotes(float now)
        {
            if (_motes == null) return;
            foreach (var (rect, img, angle, radius, period, phase) in _motes)
            {
                float k = Mathf.Repeat((now + phase) / period, 1f);
                float e = k * k * (1.6f - 0.6f * k);
                float a = (angle + 90f * e) * Mathf.Deg2Rad;
                rect.anchoredPosition = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * 0.55f) * (1f - e);
                rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.2f, e);
                var c = img.color; c.a = 0.5f * Mathf.Clamp01(k / 0.15f) * (1f - e * 0.5f); img.color = c;
            }
        }
    }
}
