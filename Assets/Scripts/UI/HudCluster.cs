using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Convergence.Core;
using Convergence.Combat;
using Convergence.Player;
using T = Convergence.Core.Tuning.StrikeTiming;

namespace Convergence.UI
{
    /// <summary>
    /// THE CORNER CLUSTER - the run's HUD in one place (the user's picks over three mock rounds, 2026-12-20:
    /// https://claude.ai/artifact/R7Ppdb7N6tcqfnyBHxzLdG direction B, https://claude.ai/artifact/PBDBZucdU4JvPPmHYLegFv
    /// the moments, https://claude.ai/artifact/A3E6FeVUmFdbwVBAioMCKD the motion). Bottom left on keys and pad, top left
    /// with the touch overlay up (out from under the thumb). It replaces the bottom-centre seal with its health and
    /// armour crescents, and the rotation wheel, and carries everything they did:
    ///
    ///   - THE SEAL (ElementSeal, half size, its labels off): the element's build-up and its full flash, halo and
    ///     turning dashes, as before.
    ///   - ARMOUR, a thin line of ten plates over the health bar: a plate that breaks flashes white and drops shards.
    ///   - HEALTH, the bar: a hit leaves a WHITE chunk that holds, then drains; Alchemy's TOLL (spent health that
    ///     comes back) is ROSE and STRIPED, the stripes drifting toward the fill, so the two never read alike; a heal
    ///     flashes the fill; under a third of health the frame throbs red and the number turns pink. The number
    ///     alone (no max, no armour line: that and the plating are on the run sheet).
    ///   - THE PHIAL, its pips under the bar: they glow, with their key, while health is low.
    ///   - THE ART: the next art's glyph in a box (gilt with a diamond for a signature slot, its weight as notches
    ///     under it), the meter beside it (the combat depth prototype) or the chain's lamps, the perfect streak as a
    ///     row of pips under that (+% crit after them), and the next two arts as small glyphs. Ready: the box
    ///     flashes white, then pulses gold; the art's name pops for a moment; its key (RMB / RB) glints once. Fired:
    ///     the glyph slides out and the next slides in with an overshoot, as the wheel's click did. Fog II clouds it.
    ///   - KEY CAPS (keys and pad only, the button names setting - HudPrefs.NamesShown): the release under the seal,
    ///     F by the phial, the art's key always while it is ready.
    ///
    /// CALM: between waves (no enemies alive) and three seconds with nothing changing, it fades to a quarter; any
    /// change wakes it. Health and the phial stay full while health is below full.
    ///
    /// Drawn texel by texel into one point-filtered texture at the seal's density (2 canvas units a texel), the
    /// glyphs and words laid over it as Images and Texts, as the wheel was.
    /// </summary>
    public class HudCluster : MonoBehaviour
    {
        public const int W = 214, H = 66;
        public const float U = 2f;
        /// <summary>The seal's centre in cluster texels (from the top left), and its scale: half, so a texel of it is
        /// one canvas unit - finer than the cluster, a whole number of screen pixels either way.</summary>
        const float SealX = 24f, SealY = 30f, SealScale = 0.5f;

        // Layout, in texels from the top left.
        const int X0 = 50, BarW = 120;
        const int PlateY = 5, BarY = 11, PhialY = 25, BoxY = 34, BoxS = 18;
        const int MeterX = 74, MeterW = 80, MeterY = 38, StreakY = 47;
        const int NextX = 158, KeyX = 188, KeyW = 24;

        const float CalmSeconds = 3f, CalmAlpha = 0.28f;
        const float LowFraction = 0.3f;
        const float ChipHoldSeconds = 0.4f, ChipDrainPerSecond = 0.6f;
        const float HealFlashSeconds = 0.3f, ShatterSeconds = 0.35f;
        const float BankFlashSeconds = 0.2f, NameSeconds = 1.9f, GlintSeconds = 0.35f, TurnSeconds = 0.32f;
        const float FillFlashSeconds = 0.25f, PopSeconds = 0.18f, BrokenSeconds = 0.6f;

        static readonly Color32 Clear = new(0, 0, 0, 0);
        static readonly Color32 Frame = new(0x0b, 0x0a, 0x0e, 255);
        static readonly Color32 Throb = new(0x9a, 0x1f, 0x33, 255);
        static readonly Color32 Track = new(0x2b, 0x24, 0x30, 255), TrackDk = new(0x1f, 0x1a, 0x24, 255);
        static readonly Color32 RedHi = new(0xff, 0x9a, 0xa8, 255), RedMd = new(0xd9, 0x40, 0x59, 255), RedDk = new(0x8e, 0x23, 0x38, 255);
        static readonly Color32 ChipWhite = new(0xf4, 0xf0, 0xea, 255);
        static readonly Color32 TollHi = new(0xf0, 0xa6, 0xb4, 255), TollLo = new(0x9c, 0x5a, 0x6a, 255);
        static readonly Color32 SteelLt = new(0xc4, 0xd2, 0xe4, 255), SteelMd = new(0x8d, 0x9f, 0xb8, 255);
        static readonly Color32 PlateEmpty = new(0x26, 0x2a, 0x36, 255), Crack = new(0x3a, 0x40, 0x50, 255);
        static readonly Color32 PhialLit = new(0xd6, 0xc2, 0xf0, 255), PhialOff = new(0x3a, 0x34, 0x44, 255);
        static readonly Color32 Well = new(0x1f, 0x1b, 0x26, 255), Ready = new(0xf1, 0xe3, 0xc3, 255);
        static readonly Color32 Gilt = new(0xc9, 0xa2, 0x3a, 255), Gold = new(0xff, 0xd9, 0x5a, 255);
        static readonly Color32 BronzeHi = new(0xe8, 0xc0, 0x80, 255);
        static readonly Color32 LampOn = new(0xf3, 0xea, 0xd8, 255), LampOff = new(0x46, 0x3d, 0x52, 255);
        static readonly Color32 Cloud = new(0x4a, 0x48, 0x58, 255), CloudLt = new(0x62, 0x60, 0x70, 255);
        static readonly Color32 CapFace = new(0x1b, 0x17, 0x20, 255), CapEdge = new(0x6b, 0x60, 0x78, 255);
        static readonly Color GlyphActive = new(0.94f, 0.9f, 0.82f), GlyphBanked = new(1f, 0.85f, 0.35f);
        static readonly Color GlyphRest = new(0.43f, 0.44f, 0.49f), GlyphFar = new(0.33f, 0.33f, 0.38f);
        static readonly Color HpColour = new(0.97f, 0.95f, 0.93f), HpLowColour = new(1f, 0.6f, 0.68f);
        static readonly Color NameGold = new(1f, 0.85f, 0.35f), KeyDim = new(0.85f, 0.8f, 0.71f), CritColour = new(0.70f, 0.95f, 0.78f);

        [SerializeField] RawImage _image;
        [SerializeField] Texture2D _texture;
        [SerializeField] PlayerController _player;
        [SerializeField] RectTransform _rt, _sealRt, _box;
        [SerializeField] CanvasGroup _sealGroup;
        [SerializeField] Text _hp, _name, _crit, _keyRelease, _keyPhial, _keyArt;
        [SerializeField] Image _glyph, _glyphOut, _next1, _next2;

        Color32[] _px;
        float _aFade = 1f, _aVital = 1f;

        // health
        float _chip = -1f, _lastFraction = -1f, _hitAt = -10f, _healAt = -10f;
        int _platesLit = -1, _shatterPlate = -1;
        float _shatterAt = -10f;
        int _phialShown = -1;
        float _drinkAt = -10f;
        int _shownHp = -1;

        // art
        bool _banked;
        float _bankedAt = -10f, _turnAt = -10f, _fillAt = -10f, _meterShow;
        int _rotation = int.MinValue, _lastLit = -1;
        Sprite _prevGlyph;
        int _lastStreak = -1, _brokenFrom;
        float _popAt = -10f, _brokenAt = -10f;
        int _shownCrit = -2;
        string _shownName;

        // calm
        float _lastChange = -10f;
        int _sig;

        /// <summary>The seal on screen, for the full meter's first-run hint.</summary>
        public Vector2 SealScreen => _sealRt != null ? (Vector2)_sealRt.position : (Vector2)transform.position;

        // ---------------------------------------------------------------- building

        /// <summary>The cluster in <paramref name="rt"/> (sized and placed by the HUD: <see cref="W"/> x <see cref="H"/>
        /// texels at <see cref="U"/> units), for <paramref name="player"/>.</summary>
        public static HudCluster Build(RectTransform rt, PlayerController player)
        {
            var c = rt.gameObject.AddComponent<HudCluster>();
            c._player = player;
            c._rt = rt;
            rt.sizeDelta = new Vector2(W * U, H * U);

            // The seal first, so the cluster's texture (clear over it) and its words draw on top.
            float sealSize = ElementSeal.Size * ElementSeal.UnitsPerTexel;
            c._sealRt = UiKit.Rect(rt, "seal", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(-sealSize * 0.5f, -sealSize * 0.5f), new Vector2(sealSize * 0.5f, sealSize * 0.5f));
            c._sealRt.anchoredPosition = new Vector2(SealX * U, -SealY * U);
            c._sealRt.localScale = new Vector3(SealScale, SealScale, 1f);
            ElementSeal.Build(c._sealRt, player.Resource).Compact();
            c._sealGroup = c._sealRt.gameObject.AddComponent<CanvasGroup>();
            c._sealGroup.blocksRaycasts = false;

            var art = UiKit.Rect(rt, "cluster", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            c._image = art.gameObject.AddComponent<RawImage>();
            c._image.raycastTarget = false;
            c._texture = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "hud.cluster",
            };
            c._image.texture = c._texture;

            // The glyph box's inside, clipped, so a glyph sliding out of it is cut at its edge.
            c._box = UiKit.Rect(rt, "box", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2((X0 + 1) * U, -(BoxY + BoxS - 1) * U), new Vector2((X0 + BoxS - 1) * U, -(BoxY + 1) * U));
            c._box.gameObject.AddComponent<RectMask2D>();
            c._glyphOut = c.GlyphImage(c._box, 14);
            c._glyph = c.GlyphImage(c._box, 14);
            c._next1 = c.GlyphImage(rt, 11, NextX + 5.5f, MeterY + 2.5f);
            c._next2 = c.GlyphImage(rt, 11, NextX + 19.5f, MeterY + 2.5f);

            c._hp = c.Words("hp", X0 + BarW + 8, BarY - 4, 60, 18, "", 30, HpColour, TextAnchor.MiddleLeft);
            c._name = c.Words("name", MeterX, PhialY - 3, 110, 10, "", 22, NameGold, TextAnchor.MiddleLeft);
            c._crit = c.Words("crit", MeterX + 52, StreakY - 3, 40, 8, "", 14, CritColour, TextAnchor.MiddleLeft);
            c._keyRelease = c.Words("key.release", SealX - 13, H - 11, 26, 10, "SHIFT", 14, KeyDim, TextAnchor.MiddleCenter);
            c._keyPhial = c.Words("key.phial", X0 + 25, PhialY - 2, 10, 9, "F", 14, KeyDim, TextAnchor.MiddleCenter);
            c._keyArt = c.Words("key.art", KeyX, MeterY - 1, KeyW, 11, "RMB", 14, KeyDim, TextAnchor.MiddleCenter);
            return c;
        }

        Image GlyphImage(RectTransform parent, int texels, float cx = -1f, float cy = -1f)
        {
            var go = new GameObject("glyph", typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            if (cx < 0f) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; }
            else { r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = new Vector2(cx * U, -cy * U); }
            r.sizeDelta = new Vector2(texels * U, texels * U);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        Text Words(string name, float x, float y, float w, float h, string text, int size, Color colour, TextAnchor anchor)
        {
            var r = UiKit.Rect(_rt, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x * U, -(y + h) * U), new Vector2((x + w) * U, -y * U));
            var t = UiKit.Label(r, text, size, colour, anchor);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.04f, 0.04f, 0.06f, 1f);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        // ---------------------------------------------------------------- ticking

        /// <summary>The HUD's numbers each frame: health, its max, armour 0..1, Alchemy's toll, enemies alive.</summary>
        public void Tick(float current, float max, float armour01, float toll, int alive)
        {
            var p = _player;
            if (_texture == null || p == null) return;
            float now = Time.unscaledTime;
            float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            armour01 = Mathf.Clamp01(armour01);
            float pale = max > 0f ? Mathf.Clamp01((current + Mathf.Max(0f, toll)) / max) : 0f;

            // ---- health's chip and heal
            if (_chip < 0f || fraction >= _chip) _chip = fraction;
            if (_lastFraction >= 0f)
            {
                if (fraction < _lastFraction - 0.0001f) _hitAt = now;
                else if (fraction > _lastFraction + 0.0001f) _healAt = now;
            }
            _lastFraction = fraction;
            if (_chip > fraction && now - _hitAt > ChipHoldSeconds)
                _chip = Mathf.Max(fraction, _chip - ChipDrainPerSecond * Time.unscaledDeltaTime);
            int lit = Mathf.FloorToInt(armour01 * 10 + 0.0001f);
            if (_platesLit >= 0 && lit < _platesLit) { _shatterPlate = lit; _shatterAt = now; }
            _platesLit = lit;
            bool low = fraction > 0f && fraction < LowFraction;

            (int charges, int maxCharges) = p.Phial != null ? (p.Phial.Charges, p.Phial.MaxCharges) : (0, 0);
            if (_phialShown >= 0 && charges < _phialShown) _drinkAt = now;
            _phialShown = charges;

            // ---- the art
            bool banked = p.ArtBanked;
            if (banked && !_banked) _bankedAt = now;
            _banked = banked;
            if (p.RotationIndex != _rotation)
            {
                if (_rotation != int.MinValue) { _turnAt = now; _prevGlyph = _glyph.sprite; }
                _rotation = p.RotationIndex;
            }
            float meter = p.DepthActive ? p.ArtMeter : Mathf.Min(p.ComboIndex, Mathf.Max(1, p.BasicsPerChain));
            if (meter > _meterShow + 0.001f) _fillAt = now;
            _meterShow = meter < _meterShow ? Mathf.MoveTowards(_meterShow, meter, Time.unscaledDeltaTime * 6f)
                                            : Mathf.Lerp(_meterShow, meter, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            int streak = p.PerfectStreak;
            if (_lastStreak >= 0)
            {
                if (streak > _lastStreak) _popAt = now;
                else if (streak < _lastStreak) { _brokenAt = now; _brokenFrom = _lastStreak; }
            }
            _lastStreak = streak;

            // ---- calm: no enemies, nothing changing for a while
            var r = p.Resource;
            int sig = Mathf.RoundToInt(current) * 7919 + Mathf.RoundToInt(toll * 10f) * 31 + lit * 131 + charges * 17
                      + Mathf.RoundToInt(meter * 12f) * 101 + streak * 13 + p.RotationIndex * 211
                      + (r != null ? Mathf.RoundToInt(r.Fill01 * 20f) * 53 : 0) + alive * 7;
            if (sig != _sig) { _sig = sig; _lastChange = now; }
            bool calm = alive == 0 && now - _lastChange > CalmSeconds;
            bool hurt = fraction < 0.999f || toll > 0.01f;
            float ease = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            _aFade = Mathf.Lerp(_aFade, calm ? CalmAlpha : 1f, ease);
            _aVital = Mathf.Lerp(_aVital, calm && !hurt ? CalmAlpha : 1f, ease);
            _sealGroup.alpha = _aFade;

            Redraw(p, fraction, pale, armour01, low, charges, maxCharges, banked, now);
            Words(p, current, low, charges, banked, now);
        }

        // ---------------------------------------------------------------- the words and glyphs

        void Words(PlayerController p, float current, bool low, int charges, bool banked, float now)
        {
            int cur = Mathf.CeilToInt(current);
            if (cur != _shownHp) { _shownHp = cur; UiKit.SetText(_hp, cur.ToString()); }
            UiKit.SetColor(_hp, WithA(low ? HpLowColour : HpColour, _aVital));

            bool fog = p.Ledger != null && p.Ledger.HideChainHud;
            var m = p.ActiveMoveset ?? MovesetLibrary.Default;
            var sprite = fog ? null : Glyphs.Get(m.FinisherGlyph);
            UiKit.SetSprite(_glyph, sprite);
            _glyph.enabled = sprite != null;

            // The turn: the old glyph slides out left, the new one in from the right with an overshoot.
            float tt = (now - _turnAt) / TurnSeconds;
            float box = (BoxS - 2) * U;
            if (tt < 1f && _prevGlyph != null && !fog)
            {
                float k = Mathf.Clamp01(tt);
                _glyphOut.enabled = true;
                UiKit.SetSprite(_glyphOut, _prevGlyph);
                _glyphOut.rectTransform.anchoredPosition = new Vector2(-(1f - Mathf.Pow(1f - k, 3f)) * box, 0f);
                UiKit.SetColor(_glyphOut, WithA(GlyphActive, _aFade * (1f - k)));
                float c = 1.7f, b = 1f + (c + 1f) * Mathf.Pow(k - 1f, 3f) + c * Mathf.Pow(k - 1f, 2f);
                _glyph.rectTransform.anchoredPosition = new Vector2((1f - b) * box, 0f);
            }
            else
            {
                _glyphOut.enabled = false;
                _glyph.rectTransform.anchoredPosition = Vector2.zero;
            }
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 6f);
            UiKit.SetColor(_glyph, WithA(banked ? Color.Lerp(new Color(0.79f, 0.64f, 0.23f), GlyphBanked, pulse) : GlyphActive, _aFade));

            int n = p.Slots.Count;
            for (int j = 1; j <= 2; j++)
            {
                var img = j == 1 ? _next1 : _next2;
                if (fog || n <= j) { img.enabled = false; continue; }
                int idx = ((p.RotationIndex + j) % n + n) % n;
                var nm = p.Slots[idx] ?? MovesetLibrary.Default;
                img.enabled = true;
                UiKit.SetSprite(img, Glyphs.Get(nm.FinisherGlyph));
                UiKit.SetColor(img, WithA(j == 1 ? GlyphRest : GlyphFar, _aFade));
            }

            // The name pops as the art is readied, holds, fades.
            float np = now - _bankedAt;
            string name = fog ? "" : m.DisplayName.ToUpperInvariant();
            if (name != _shownName) { _shownName = name; UiKit.SetText(_name, name); }
            float na = !banked || np > NameSeconds ? 0f : np < 0.15f ? np / 0.15f : np > 1.5f ? 1f - (np - 1.5f) / 0.4f : 1f;
            UiKit.SetColor(_name, WithA(NameGold, na));
            _name.rectTransform.anchoredPosition = new Vector2(0f, np < 0.15f ? -(1f - np / 0.15f) * 6f : 0f);

            int crit = p.PerfectStreak > 0 ? Mathf.RoundToInt(p.StreakCritBonus * 100f) : -1;
            if (crit != _shownCrit) { _shownCrit = crit; UiKit.SetText(_crit, crit < 0 ? "" : $"+{crit}%"); }
            UiKit.SetColor(_crit, WithA(p.PerfectStreak >= T.StreakCap ? T.Perfect : CritColour, _aFade));

            // Key caps: keys and pad only (a touch button carries its own name), per the names setting; the art's
            // while it is ready (on its own button: the combat depth prototype), the phial's while health is low.
            bool keys = !Controls.OverlayTouch;
            bool names = keys && HudPrefs.NamesShown;
            bool pad = Controls.GamepadMode;
            bool artKey = keys && p.DepthActive && (banked || names);
            bool phialKey = keys && (names || (low && charges > 0));
            SetKey(_keyRelease, names, pad ? GamepadGlyphs.Release : p.DepthActive ? "SHIFT" : "E", KeyDim, _aFade);
            SetKey(_keyPhial, phialKey, pad ? GamepadGlyphs.Phial : "F", low ? NameGold : KeyDim, low ? 1f : _aVital);
            SetKey(_keyArt, artKey, pad ? GamepadGlyphs.Art : "RMB", banked ? NameGold : KeyDim, banked ? 1f : _aFade);
        }

        static void SetKey(Text t, bool on, string text, Color colour, float alpha)
        {
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            if (!on) return;
            UiKit.SetText(t, text);
            UiKit.SetColor(t, WithA(colour, alpha));
        }

        static Color WithA(Color c, float a) { c.a *= a; return c; }

        // ---------------------------------------------------------------- drawing

        void Redraw(PlayerController p, float fraction, float pale, float armour01, bool low, int charges, int maxCharges,
                    bool banked, float now)
        {
            if (_px == null || _px.Length != W * H) _px = new Color32[W * H];
            for (int i = 0; i < _px.Length; i++) _px[i] = Clear;

            float v = _aVital, f = _aFade;
            bool keys = !Controls.OverlayTouch, names = keys && HudPrefs.NamesShown;

            // ---- armour: ten plates in a framed strip
            float shatter = Mathf.Clamp01(1f - (now - _shatterAt) / ShatterSeconds);
            Rect(X0, PlateY, BarW + 2, 5, Frame, v);
            for (int k = 0; k < 10; k++)
            {
                int px = X0 + 1 + k * 12;
                float fill = Mathf.Clamp01(armour01 * 10f - k);
                for (int x = 0; x < 11; x++)
                for (int y = 0; y < 3; y++)
                {
                    Color32 c;
                    if (x < fill * 11f) c = y == 0 ? SteelLt : SteelMd;
                    else c = fill <= 0f && (x * 3 + y + k * 5) % 7 == 0 ? Crack : PlateEmpty;
                    if (k == _shatterPlate && shatter > 0f) c = Color32.Lerp(c, Color.white, shatter);
                    Put(px + x, PlateY + 1 + y, c, v);
                }
                if (k == _shatterPlate && shatter > 0f)
                    for (int s = 0; s < 3; s++)
                        Put(px + 2 + s * 4, PlateY + 4 + Mathf.RoundToInt((1f - shatter) * 9f * (s + 1) * 0.5f), SteelLt, v * shatter);
            }

            // ---- health: the frame (throbbing when low), the fill, the toll, the chip
            float throb = low ? 0.5f + 0.5f * Mathf.Sin(now * 9f) : 0f;
            float heal = Mathf.Clamp01(1f - (now - _healAt) / HealFlashSeconds);
            Rect(X0, BarY, BarW + 2, 11, Color32.Lerp(Frame, Throb, throb), v);
            int stripe = Mathf.FloorToInt(now * 6f);
            bool fresh = now - _hitAt < 0.08f;
            for (int x = 0; x < BarW; x++)
            {
                float u = (x + 0.5f) / BarW;
                bool notch = x == BarW / 4 || x == BarW / 2 || x == BarW * 3 / 4;
                for (int y = 0; y < 9; y++)
                {
                    Color32 c;
                    if (u < fraction)
                    {
                        c = y == 0 ? RedHi : y >= 7 ? RedDk : RedMd;
                        if (low && y > 0) c = Color32.Lerp(c, RedHi, throb * 0.4f);
                        if (heal > 0f) c = Color32.Lerp(c, Color.white, heal * 0.7f);
                    }
                    else if (u < pale) c = (x + y + stripe) % 4 < 2 ? TollHi : TollLo;
                    else if (u < _chip) c = fresh ? new Color32(255, 255, 255, 255) : ChipWhite;
                    else c = y >= 7 ? TrackDk : Track;
                    if (notch && y >= 7) c = Color32.Lerp(c, Frame, 0.45f);
                    Put(X0 + 1 + x, BarY + 1 + y, c, v);
                }
            }

            // ---- the phial's pips, glowing while health is low
            float glow = 0.5f + 0.5f * Mathf.Sin(now * 6f);
            float drink = Mathf.Clamp01((now - _drinkAt) / 0.3f);
            for (int i = 0; i < maxCharges; i++)
            {
                int x0 = X0 + 1 + i * 8;
                bool has = i < charges;
                if (low && has) Rect(x0 - 1, PhialY - 1, 7, 7, Gold, v * glow);
                Rect(x0, PhialY, 5, 5, Frame, v);
                var c = has ? PhialLit : i == charges && drink < 1f ? Color32.Lerp(PhialLit, PhialOff, drink) : PhialOff;
                Rect(x0 + 1, PhialY + 1, 3, 3, c, v);
            }

            // ---- the art: its box, the meter (or the chain's lamps), the streak
            bool fog = p.Ledger != null && p.Ledger.HideChainHud;
            int slots = p.Slots.Count;
            bool signature = slots > 0 && p.SlotLocked(((p.RotationIndex % slots) + slots) % slots);
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 6f);
            float bf = Mathf.Clamp01(1f - (now - _bankedAt) / BankFlashSeconds);
            Color32 border = banked ? (bf > 0f ? Color32.Lerp(Gold, new Color32(255, 255, 255, 255), bf) : Color32.Lerp(Gilt, Gold, pulse))
                           : signature ? Gilt : Ready;
            if (banked)
                Rect(X0 - 1, BoxY - 1, BoxS + 2, BoxS + 2, Gold, f * (0.35f + 0.4f * pulse));
            Rect(X0, BoxY, BoxS, BoxS, border, f);
            for (int x = 1; x < BoxS - 1; x++)
            for (int y = 1; y < BoxS - 1; y++)
                Put(X0 + x, BoxY + y, fog ? ((((x >> 1) * 7 + (y >> 1) * 3) % 9 < 4) ? CloudLt : Cloud) : Well, f);
            if (signature)
            {
                int cx = X0 + BoxS - 3, cy = BoxY + 2;
                Put(cx, cy - 1, Gilt, f); Put(cx - 1, cy, Gilt, f); Put(cx + 1, cy, Gilt, f); Put(cx, cy + 1, Gilt, f); Put(cx, cy, BronzeHi, f);
            }
            int weight = fog ? 0 : RotationWheel.WeightOf(p.ActiveMoveset ?? MovesetLibrary.Default);
            int nw = weight * 4 - 2, nx = X0 + (BoxS - nw) / 2;
            for (int i = 0; i < weight; i++) Rect(nx + i * 4, BoxY + BoxS + 1, 2, 2, banked ? Gold : Ready, f);

            if (!fog)
            {
                if (p.DepthActive) Meter(p, banked, now, f);
                else Lamps(p, now, f);
                Streak(p.PerfectStreak, now, f);
            }

            // ---- key caps' faces (their letters are Texts): the release under the seal, the phial's, the art's
            if (names) Cap(Mathf.RoundToInt(SealX) - 13, H - 11, 26, false, -1f, f);
            if (keys && (names || (low && charges > 0))) Cap(X0 + 25, PhialY - 2, 10, low, -1f, low ? 1f : v);
            if (keys && p.DepthActive && (banked || names))
            {
                float g = (now - _bankedAt) / GlintSeconds;
                Cap(KeyX, MeterY - 1, KeyW, banked, banked && g < 1f ? g : -1f, banked ? 1f : f);
            }

            _texture.SetPixels32(_px);
            _texture.Apply(false);
        }

        /// <summary>The combat depth prototype's meter: two charges, the price ticked, overcharge shimmering green; a
        /// white edge fades where a hit has just filled it.</summary>
        void Meter(PlayerController p, bool banked, float now, float a)
        {
            float cap = Tuning.CombatDepth.MeterCap;
            int lit = Mathf.RoundToInt(Mathf.Clamp01(_meterShow / cap) * MeterW);
            int price = Mathf.RoundToInt(Mathf.Clamp01(p.NextArtCost / cap) * MeterW);
            Rect(MeterX - 1, MeterY - 1, MeterW + 2, 7, Frame, a);
            int shim = Mathf.FloorToInt(now * 20f);
            for (int x = 0; x < MeterW; x++)
            {
                Color32 c = x >= lit ? LampOff
                          : x < price ? LampOn
                          : (((x - shim) % 6 + 6) % 6 < 2 ? new Color32(0xb8, 0xf5, 0xa8, 255) : (Color32)T.Perfect);
                for (int y = 0; y < 5; y++) Put(MeterX + x, MeterY + y, c, a);
            }
            float ff = (now - _fillAt) / FillFlashSeconds;
            if (ff < 1f && lit > 0) Rect(MeterX + lit - 2, MeterY - 1, 3, 7, new Color32(255, 255, 255, 255), a * (1f - ff));
            int tx = MeterX + Mathf.Clamp(price, 1, MeterW) - 1;
            Rect(tx, MeterY - 2, 2, 9, BronzeHi, a);
        }

        /// <summary>The chain's lamps, for a weapon off the prototype: one per basic, lit as they land, all lit when the
        /// art is next; a newly lit one pops.</summary>
        void Lamps(PlayerController p, float now, float a)
        {
            int lamps = Mathf.Max(1, p.BasicsPerChain);
            int lit = p.FinisherNext ? lamps : Mathf.Min(p.ComboIndex, lamps);
            if (lit > _lastLit && _lastLit >= 0) _fillAt = now;
            _lastLit = lit;
            float pop = Mathf.Clamp01(1f - (now - _fillAt) / FillFlashSeconds);
            for (int i = 0; i < lamps; i++)
            {
                bool on = i < lit;
                var c = on ? (i == lit - 1 && pop > 0f ? Color32.Lerp(LampOn, new Color32(255, 255, 255, 255), pop) : LampOn) : LampOff;
                Rect(MeterX + i * 8 - 1, MeterY - 1, 7, 7, Frame, a);
                Rect(MeterX + i * 8, MeterY, 5, 5, c, a);
            }
        }

        /// <summary>The perfect streak: mint pips filling, the newest popping; pulsing green at the cap; a break flashes
        /// red and drains.</summary>
        void Streak(int streak, float now, float a)
        {
            int cap = T.StreakCap;
            float broken = (now - _brokenAt) / BrokenSeconds;
            float pop = Mathf.Clamp01(1f - (now - _popAt) / PopSeconds);
            float capPulse = 0.5f + 0.5f * Mathf.Sin(now * 5f);
            for (int i = 0; i < cap; i++)
            {
                int x = MeterX + i * 5;
                Color c;
                if (broken < 1f && i < _brokenFrom)
                    c = broken < 0.4f ? T.PipBroken : (i < _brokenFrom * (1f - (broken - 0.4f) / 0.6f) ? T.PipBroken * 0.75f : (Color)PhialOff);
                else if (i < streak)
                {
                    c = streak >= cap ? Color.Lerp(T.Perfect, Color.white, 0.25f * capPulse) : T.PipLit;
                    if (i == streak - 1 && pop > 0f) { Rect(x - 1, StreakY - 1, 4, 4, T.PipPop, a); continue; }
                }
                else c = PhialOff;
                Rect(x, StreakY, 2, 2, c, a);
            }
        }

        /// <summary>A key cap's face: a dark plate, its edge gold when what it presses is ready, a glint crossing it.</summary>
        void Cap(int x, int y, int w, bool lit, float glint, float a)
        {
            var edge = lit ? Gold : CapEdge;
            Rect(x, y, w, 11, edge, a);
            Rect(x + 1, y + 1, w - 2, 9, CapFace, a);
            Rect(x, y + 11, w, 1, Frame, a);
            if (glint >= 0f && glint < 1f)
            {
                int gx = x + Mathf.RoundToInt(glint * (w + 6)) - 3;
                for (int j = 0; j < 11; j++) Put(gx + j / 3, y + j, new Color32(255, 255, 255, 255), a);
            }
        }

        // ---------------------------------------------------------------- texels

        void Rect(int x, int y, int w, int h, Color32 c, float a)
        {
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++) Put(x + i, y + j, c, a);
        }

        /// <summary>One texel, (x, y) from the TOP left; blended over what is there by its alpha times
        /// <paramref name="a"/>.</summary>
        void Put(int x, int y, Color32 c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
            int i = (H - 1 - y) * W + x;
            byte ca = (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * a), 0, 255);
            var under = _px[i];
            if (ca >= 255 || under.a == 0) { c.a = ca; _px[i] = c; return; }
            float t = ca / 255f;
            _px[i] = new Color32((byte)(under.r + (c.r - under.r) * t), (byte)(under.g + (c.g - under.g) * t),
                                 (byte)(under.b + (c.b - under.b) * t), (byte)Mathf.Max(under.a, ca));
        }
    }
}
