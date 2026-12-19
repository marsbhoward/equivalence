using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Convergence.UI
{
    /// <summary>
    /// A full-screen black overlay for scene-style transitions - stepping through a floor door,
    /// or through the hub's own sigil door into a run. Its own canvas, ABOVE every screen and the
    /// gamepad cursor (sort order 50 against their 8-20 - see UiKit's other callers), because a
    /// transition has to cover whatever happens to be on screen at the moment it fires, whatever
    /// that turns out to be.
    ///
    /// Not raycast-blocking. Nothing in this project's input layer goes through EventSystem -
    /// every screen and every touch control hit-tests Mouse.current/Controls itself (see the
    /// modal-input notes) - so a raycast-blocking panel here would cost a GraphicRaycaster for
    /// no actual protection. The fades that use this are timed to cover the moment they need to
    /// hide (see GameBootstrap's own callers) rather than relying on this to freeze anything.
    /// Runs on UNSCALED time deliberately - a caller covering a transition with GamePause (so
    /// enemies/physics can't act while the screen is black) would otherwise freeze the fade
    /// itself right along with them, since Time.timeScale = 0 zeroes Time.deltaTime too.
    /// </summary>
    public class ScreenFade : MonoBehaviour
    {
        Image _panel;

        // ---- INTO THE LIGHT (the run start, settled with the user 2026-12-18, mock
        // https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C): the hub's door into a run fades to WHITE, swelling from
        // the middle with the Rift's cyan slivers drawn in (RiftShards' colour and shape), and the first floor comes up
        // out of the white with the slivers blown out. Clear() puts the black back. ----
        bool _light;
        Image _bloom;
        RectTransform _sliverRoot;
        // Not readonly - the domain reload rules; rebuilt lazily.
        List<(RectTransform Rt, Image Img, float Angle, float Radius, float Ex, float Speed)> _slivers;
        static readonly Color SliverCyan = new(0.45f, 0.88f, 1f);

        public static ScreenFade Build(Transform parent)
        {
            var canvas = UiKit.CreateCanvas("screen-fade", 50);
            canvas.transform.SetParent(parent, false);

            var fade = canvas.gameObject.AddComponent<ScreenFade>();
            var rt = UiKit.Panel(canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                                 new Color(0f, 0f, 0f, 0f));
            fade._panel = rt.GetComponent<Image>();
            fade._panel.raycastTarget = false;
            return fade;
        }

        /// <summary>The next fades are into and out of the light (white, with the Rift's slivers), until Clear().</summary>
        public void Light(bool on)
        {
            _light = on;
            if (_panel == null) return;
            var c = on ? Color.white : Color.black;
            c.a = _panel.color.a;
            _panel.color = c;
            if (on) BuildLight();
            if (_bloom != null) _bloom.enabled = on;
            if (_sliverRoot != null) _sliverRoot.gameObject.SetActive(on);
        }

        void BuildLight()
        {
            if (_bloom != null && _sliverRoot != null && _slivers != null) return;
            var parent = _panel.transform.parent;
            _bloom = UiKit.Panel(parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-100, -100), new Vector2(100, 100), new Color(1, 1, 1, 0)).GetComponent<Image>();
            _bloom.sprite = Convergence.Core.Spr.Glow;
            _bloom.raycastTarget = false;
            _bloom.transform.SetSiblingIndex(_panel.transform.GetSiblingIndex());
            _sliverRoot = UiKit.Rect(parent, "slivers", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _slivers = new();
            for (int i = 0; i < 34; i++)
            {
                // Fixed by index - hashed, never UnityEngine.Random (an effect's look); the mock's SLV table.
                float len = 6f * (2 + i % 3);
                var r = UiKit.Panel(_sliverRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3f, -len * 0.5f), new Vector2(3f, len * 0.5f), SliverCyan);
                var img = r.GetComponent<Image>();
                img.raycastTarget = false;
                _slivers.Add((r, img, i * 2.39996f, 0.55f + ((i * 29) % 23) / 23f * 0.6f, 0.75f + ((i * 13) % 11) / 11f * 0.5f, 0.4f + ((i * 61) % 31) / 31f));
            }
        }

        /// <summary>The light's picture at <paramref name="u"/> (0..1) of a fade in (<paramref name="drawIn"/>) or out of it.</summary>
        void PaintLight(float u, bool drawIn)
        {
            if (!_light || _bloom == null || _slivers == null) return;
            if (drawIn)
            {
                float k = u * u * u;
                float size = Mathf.Lerp(80f, 5200f, k);
                _bloom.rectTransform.sizeDelta = Vector2.one * size;
                _bloom.color = new Color(1, 1, 1, Mathf.Clamp01(u * 3f));
                SetAlpha(Mathf.Clamp01((u - 0.55f) / 0.45f));
            }
            else _bloom.color = new Color(1, 1, 1, _panel.color.a);
            foreach (var (rt, img, angle, radius, ex, speed) in _slivers)
            {
                // Drawn in along uneven ellipses, turning as they close; blown out straight from the middle.
                float r, a;
                if (drawIn) { r = Mathf.Lerp(1100f, 30f, u * u) * radius; a = angle + u * 3f * speed; }
                else { r = Mathf.Lerp(40f, 1400f, 1f - (1f - u) * (1f - u)) * radius; a = angle; }
                var p = new Vector2(Mathf.Cos(a) * r * ex, Mathf.Sin(a) * r * 0.62f);
                rt.anchoredPosition = p;
                rt.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + (drawIn ? 0f : 90f));
                // Darker as the white grows, so they read over it.
                var c = Color.Lerp(SliverCyan, new Color(0.12f, 0.36f, 0.52f), drawIn ? u : 1f - u);
                c.a = drawIn ? Mathf.Clamp01(u * 4f) * (u > 0.97f ? 0f : 1f) : Mathf.Clamp01(1f - u * 1.2f);
                img.color = c;
            }
        }

        public IEnumerator FadeOut(float seconds) => Fade(1f, seconds);
        public IEnumerator FadeIn(float seconds) => Fade(0f, seconds);

        /// <summary>
        /// Back to fully visible THIS FRAME, with no fade.
        ///
        /// For a caller unwinding from something that went wrong, where a black screen is the
        /// failure the player is actually looking at - snapping back is ugly, and a permanent
        /// black screen is the end of the session. Never part of a normal transition, which
        /// always has a FadeIn to run.
        /// </summary>
        public void Clear()
        {
            if (_panel != null) SetAlpha(0f);
            if (_light) Light(false);
        }

        IEnumerator Fade(float target, float seconds)
        {
            if (_panel == null) yield break;
            float from = _panel.color.a;
            bool drawIn = target > from;
            if (_light) seconds = drawIn ? Convergence.Core.Tuning.RunStart.LightInSeconds : Convergence.Core.Tuning.RunStart.LightOutSeconds;
            if (seconds <= 0f) { SetAlpha(target); yield break; }

            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / seconds);
                if (_light && drawIn) PaintLight(u, true);
                else
                {
                    SetAlpha(Mathf.Lerp(from, target, _light ? 1f - (1f - u) * (1f - u) : u));
                    PaintLight(u, false);
                }
                yield return null;
            }
            SetAlpha(target);
            if (_light) PaintLight(1f, drawIn);
        }

        void SetAlpha(float a)
        {
            var c = _panel.color;
            c.a = a;
            _panel.color = c;
        }
    }
}
