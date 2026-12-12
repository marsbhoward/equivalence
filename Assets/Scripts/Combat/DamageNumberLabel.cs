using UnityEngine;
using UnityEngine.UI;
using Convergence.Core;

namespace Convergence.Combat
{
    /// <summary>
    /// Drives one floating damage number (pop and hold, the user's pick 2026-12-07): placed in WORLD space and is reprojected onto its
    /// Screen Space - Overlay canvas every frame, because an overlay canvas has no world
    /// position of its own to parent onto - the label has to be told where it is in screen terms
    /// every frame it moves, the same reprojection every world-anchored overlay element in this
    /// project needs. Fades out over its life and destroys itself; nothing outside DamageNumbers
    /// holds a reference, so a torn-down run simply stops spawning new ones and lets the rest
    /// finish fading (or Teardown clears the canvas outright).
    /// </summary>
    public class DamageNumberLabel : MonoBehaviour
    {
        Vector3 _worldPos;
        float _t;
        bool _crit;
        Text _text;
        RectTransform _rect;
        RectTransform _canvasRect;
        Color _base;

        public void Begin(Vector3 worldPos, bool crit = false)
        {
            _worldPos = worldPos;
            _crit = crit;
            _text = GetComponent<Text>();
            _rect = (RectTransform)transform;
            _canvasRect = (RectTransform)transform.parent;
            _base = _text.color;
            _rect.localScale = Vector3.one * (_crit ? Tuning.DamageNumbers.CritPopScale : Tuning.DamageNumbers.PopScale);
            _edges = GetComponents<Shadow>();   // Outline is a Shadow too
        }

        Shadow[] _edges;

        void Update()
        {
            _t += Time.deltaTime;
            float life = Tuning.DamageNumbers.LifeSeconds;
            if (_t >= life) { Destroy(gameObject); return; }

            var cam = Camera.main;
            if (cam == null) return;

            // POP AND HOLD (the user's pick, 2026-12-07): it barely rises, eased out, and stays where it landed
            float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t / Tuning.DamageNumbers.RiseSeconds), 3f);
            var worldNow = _worldPos + Vector3.up * (Tuning.DamageNumbers.RiseDistance * rise);
            var screen = cam.WorldToScreenPoint(worldNow);
            if (screen.z < 0f) { Destroy(gameObject); return; }   // behind the camera - never here, but cheap to guard

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var local))
                _rect.anchoredPosition = local;

            // it spawns oversized and eases back to 1x: the pop; a crit's is bigger and slower
            float popT = _crit ? Tuning.DamageNumbers.CritPopSeconds : Tuning.DamageNumbers.PopSeconds;
            float pop = _crit ? Tuning.DamageNumbers.CritPopScale : Tuning.DamageNumbers.PopScale;
            _rect.localScale = Vector3.one * (_t < popT ? Mathf.Lerp(pop, 1f, _t / popT) : 1f);

            // full strength through the hold, then gone over the rest of its life
            float hold = Tuning.DamageNumbers.HoldSeconds;
            float a = _t < hold ? 1f : 1f - (_t - hold) / (life - hold);
            var c = _base; c.a = Mathf.Clamp01(a);
            _text.color = c;
            if (_edges != null) foreach (var e in _edges) { var ec = e.effectColor; ec.a = c.a; e.effectColor = ec; }
        }
    }
}
