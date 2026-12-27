using UnityEngine;
using UnityEngine.UI;

namespace Convergence.UI
{
    /// <summary>
    /// Minimal code-built uGUI helpers. Legacy Text is used deliberately over TextMeshPro:
    /// TMP needs its Essential Resources imported into Assets before it renders, which would
    /// make the scene un-rebuildable from a clean checkout via the CLI.
    /// </summary>
    public static class UiKit
    {
        /// <summary>
        /// The smallest a tap target may be, in CANVAS units.
        ///
        /// Apple asks for 44pt and Android for 48dp; this canvas scales to a 1920x1080 reference
        /// with match 0.5, so a canvas unit is worth a different number of points on every
        /// device. Worked out for the ones that matter, in landscape:
        ///
        ///     device                scaleFactor   1 unit     44pt
        ///     iPhone 14 Pro             1.206     0.402pt    109u
        ///     iPhone SE (3rd gen)       0.695     0.347pt    127u
        ///     Pixel 8                   1.118     0.426pt    103u
        ///     iPad Pro 11               1.386     0.693pt     63u
        ///
        /// 128 covers the worst of them - the small phone, where a canvas unit buys the least -
        /// so anything sized to this is at least a 44pt target everywhere and comfortably more on
        /// a tablet. It is the SMALLEST dimension that matters: a 300x40 button is a 40-unit
        /// target no matter how wide it is.
        /// </summary>
        public const float TouchTarget = 128f;

        /// <summary>
        /// The game's type, "Pixel Rite" (the user's pick from the dialogue &amp; type mock-up,
        /// 2026-10-30). Three faces, all OFL, each beside its licence in Resources/Fonts:
        ///
        ///     Font    Pixelify Sans        sentences, speech, anything with lowercase in it (its 2 and 5
        ///                                 redrawn by Tools/font/digits.py: they read as an 8 and an S)
        ///     Caps    Silkscreen           all-caps labels, key hints, numbers
        ///     Title   IM Fell English SC   boss names and the floor's CLEARED
        ///
        /// <see cref="Label"/> picks Font or Caps from the text it is made with, so the hundreds of
        /// existing call sites change face without being touched. A missing file falls back to the
        /// built-in Arial rather than drawing nothing.
        /// </summary>
        static Font _font, _caps, _title, _builtin;
        public static Font Font => _font ??= Load("Fonts/PixelifySans");
        public static Font Caps => _caps ??= Load("Fonts/Silkscreen");
        public static Font Title => _title ??= Load("Fonts/IMFellEnglishSC");

        /// <summary>
        /// Silkscreen sets about a fifth wider than the Arial every layout was sized against (a third
        /// wider in digits), so a Caps label is drawn this much smaller to keep inside the same box.
        /// </summary>
        public const float CapsScale = 0.85f;

        static Font Load(string path)
        {
            var f = Resources.Load<Font>(path);
            return f != null ? f : (_builtin ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        }

        /// <summary>No lowercase letter and not empty: a label Silkscreen should set.</summary>
        public static bool IsCaps(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text) if (char.IsLower(c)) return false;
            return true;
        }

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform Panel(Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                          Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject("panel", typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        /// <summary>
        /// A dark outline round a label that sits over the WORLD (the run's HUD), so it reads on a
        /// pale floor as on a dark one - the Sky Ruin and the Salt Flats are bright, and white HUD
        /// text vanished on the salt. Menus over their own panels don't need it.
        /// </summary>
        public static T Legible<T>(T label) where T : Text
        {
            if (label == null || label.GetComponent<Outline>() != null) return label;
            var o = label.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.03f, 0.03f, 0.05f, 0.85f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
                                 TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var go = new GameObject("label", typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            bool caps = IsCaps(text);
            t.font = caps ? Caps : Font;
            t.text = text;
            t.fontSize = caps ? Mathf.RoundToInt(size * CapsScale) : size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return t;
        }

        /// <summary>
        /// A row of <paramref name="max"/> star icons centred in <paramref name="parent"/>, the
        /// first <paramref name="lit"/> filled and the rest dim - the Forge's star level. Stars are
        /// sprites, not text (see Spr.Star for why).
        /// </summary>
        public static void Stars(Transform parent, int lit, int max, float size, Color on, Color off)
        {
            float total = max * size;
            for (int i = 0; i < max; i++)
            {
                var go = new GameObject("star", typeof(Image));
                go.transform.SetParent(parent, false);
                var img = go.GetComponent<Image>();
                img.sprite = Core.Spr.Star();
                img.color = i < lit ? on : off;
                img.raycastTarget = false;
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(-total * 0.5f + size * (i + 0.5f), 0f);
            }
        }

        /// <summary>A background track plus a left-anchored fill image. Returns the fill.</summary>
        public static Image Bar(Transform parent, Color fillColor, Color trackColor)
        {
            var track = new GameObject("bar", typeof(Image));
            track.transform.SetParent(parent, false);
            var trt = (RectTransform)track.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            track.GetComponent<Image>().color = trackColor;

            var fillGo = new GameObject("fill", typeof(Image));
            fillGo.transform.SetParent(track.transform, false);
            var frt = (RectTransform)fillGo.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0f, 1f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            var fill = fillGo.GetComponent<Image>();
            fill.color = fillColor;
            return fill;
        }

        /// <summary>
        /// THESE THREE ALL EXIST TO NOT WRITE.
        ///
        /// uGUI has no concept of an assignment that changes nothing: every write to a Graphic's
        /// text or colour, and every anchor write on a RectTransform, marks the canvas dirty and
        /// buys a rebuild of its whole batch at the end of the frame. The Hud sets all three on
        /// something like a dozen elements every frame, and the overwhelming majority of those
        /// frames set a value identical to the one already there - health does not change most
        /// frames, and the attack label changes a few times a chain.
        ///
        /// So the guard is the entire point, and it is a READ rather than a cached copy: reading
        /// .text/.color/.anchorMax is free and dirties nothing, which means no new fields, nothing
        /// to keep in sync, and nothing for a domain reload to empty. Comparing against the live
        /// value cannot go stale by construction - a cache can.
        ///
        /// This does NOT save building the string - an interpolated argument is allocated before
        /// the call. Where that matters the caller guards its INPUTS too; see Hud.Update.
        /// </summary>
        public static void SetFill(Image fill, float t)
        {
            if (fill == null) return;
            var rt = (RectTransform)fill.transform;
            var want = new Vector2(Mathf.Clamp01(t), 1f);
            if (rt.anchorMax == want && rt.offsetMax == Vector2.zero && rt.offsetMin == Vector2.zero)
                return;
            rt.anchorMax = want;
            rt.offsetMax = Vector2.zero;
            rt.offsetMin = Vector2.zero;
        }

        /// <summary>Assigns only if it would change something. See SetFill.</summary>
        public static void SetText(Text label, string value)
        {
            if (label == null || label.text == value) return;
            label.text = value;
        }

        /// <summary>Assigns only if it would change something. See SetFill.</summary>
        public static void SetColor(Graphic graphic, Color value)
        {
            if (graphic == null || graphic.color == value) return;
            graphic.color = value;
        }

        /// <summary>Assigns only if it would change something. See SetFill.</summary>
        public static void SetSprite(Image image, Sprite value)
        {
            if (image == null || image.sprite == value) return;
            image.sprite = value;
        }

        /// <summary>Toggles only if it would change something. See SetFill.</summary>
        public static void SetEnabled(Graphic graphic, bool value)
        {
            if (graphic == null || graphic.enabled == value) return;
            graphic.enabled = value;
        }

        /// <summary>
        /// A hint line that says the right thing for the device in the player's hands.
        ///
        /// Every one of these was written as "[ESC] to close" and built ONCE, at construction -
        /// which on a phone is an instruction to press a key that does not exist. Swapping at
        /// build time would not have been enough either: Controls picks its mode from the last
        /// device actually used, so a touchscreen laptop can change its mind mid-session.
        ///
        /// So the text follows the mode, and it costs one string comparison per frame per hint.
        /// </summary>
        /// <param name="gamepad">
        /// Optional third variant. Trails the signature rather than sitting beside touch so the
        /// existing positional callers keep working; null falls back to the touch string, which is
        /// already written device-neutrally. See <see cref="HintSwap.Gamepad"/>.
        /// </param>
        public static Text Hint(Transform parent, string keyboard, string touch, int size,
                                Color color, TextAnchor anchor = TextAnchor.MiddleCenter,
                                string gamepad = null)
        {
            var label = Label(parent, keyboard, size, color, anchor);
            var swap = label.gameObject.AddComponent<HintSwap>();
            swap.Keyboard = keyboard;
            swap.Touch = touch;
            swap.Gamepad = gamepad;
            return label;
        }

        public static RectTransform Rect(Transform parent, string name,
                                         Vector2 anchorMin, Vector2 anchorMax,
                                         Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        static readonly Vector3[] _paneCorners = new Vector3[4], _itemCorners = new Vector3[4];

        /// <summary>
        /// How far a vertically scrolling list must scroll, in its content's own units, to bring
        /// <paramref name="item"/> fully inside <paramref name="pane"/> - 0 when it already is.
        /// Positive scrolls down (content moves up). For the D-pad: the focused row must never be
        /// one the player can't see.
        /// </summary>
        public static float ScrollToShow(RectTransform pane, RectTransform item, float margin = 12f)
        {
            if (pane == null || item == null) return 0f;
            pane.GetWorldCorners(_paneCorners);
            item.GetWorldCorners(_itemCorners);
            float scale = Mathf.Max(0.0001f, pane.lossyScale.y);
            float m = margin * scale;
            float below = (_paneCorners[0].y + m) - _itemCorners[0].y;
            if (below > 0f) return below / scale;
            float above = _itemCorners[1].y - (_paneCorners[1].y - m);
            if (above > 0f) return -above / scale;
            return 0f;
        }
    }
}
