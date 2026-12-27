using System;
using System.Collections.Generic;
using Convergence.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Convergence.UI
{
    /// <summary>
    /// What a door gives an attack (EXCHANGE-DEPTH.md 17; the user's picks on mocks cards1 and cards2). A RESHAPE is a slab of
    /// stone with the attack cut into it; a REFINEMENT is an alchemist's note, standing beside the slab of the attack held, and
    /// the one taken is laid on that slab; anything else is the deal screen's dark slate. The one pointed at comes forward and
    /// its lines are drawn. A click takes; a finger looks first and takes on the second tap.
    /// </summary>
    public class ReshapeScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        public enum Matter { Stone, Note, Slate }

        public class Card
        {
            public Matter Of;
            /// <summary>"LIGHT", "NOTE ON WHIRL", "HUMOUR".</summary>
            public string Tag;
            public string Name, Does, Gives;
            /// <summary>The attack drawn on it, and what a step adds to that drawing (enum names).</summary>
            public string Figure, Step;
            public Sprite Mark;
            public Texture2D Icon;
        }

        class Laid
        {
            public Card Card;
            public RectTransform Rect, Body;
            public Image[] Rim;
            public RawImage Sheet, Shadow;
            public Text Name;
            public Texture2D Figure, SheetTex;
            public CanvasGroup Group;
            public float Lift, DrawnAt = -9f;
        }

        const float Px = 4f, CardW = ReshapeFigures.SheetW * Px, CardH = ReshapeFigures.SheetH * Px, CardTop = 186f, Inset = 34f;
        /// <summary>A press that was already under way when the screen opened takes nothing.</summary>
        const float Deaf = 0.25f;
        const float SlideFor = 0.36f, StoneHold = 0.5f, NoteHold = 0.85f;

        static readonly Color Gold = new(0.89f, 0.73f, 0.36f), LitName = new(1f, 0.89f, 0.63f);

        GameObject _root;
        RectTransform _stage, _leave, _hint;
        List<Laid> _cards;
        List<RectTransform> _focus;
        Laid _held;
        int _on = -1, _taken = -1;
        float _openedAt, _onAt, _takenAt;
        Vector2 _slideFrom;
        Action<int> _onPick;
        Action _onLeave;

        public void Show(Transform canvas, string title, string under, Card held, IList<Card> cards, Action<int> onPick, Action onLeave)
        {
            if (IsOpen) Close();
            IsOpen = true;
            _onPick = onPick;
            _onLeave = onLeave;
            _on = _taken = -1;
            _openedAt = Time.unscaledTime;
            GamePause.Hold(this);

            _root = new GameObject("ReshapeScreen", typeof(RectTransform));
            _root.transform.SetParent(canvas, false);
            var full = (RectTransform)_root.transform;
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            UiKit.Panel(full, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.016f, 0.035f, 0.94f));
            var mid = new Vector2(0.5f, 0.5f);
            _stage = UiKit.Rect(full, "stage", mid, mid, new Vector2(-960, -540), new Vector2(960, 540));

            UiKit.Label(Top("title", 0, 1920, 62, 56), title, 46, Gold, TextAnchor.MiddleCenter);
            UiKit.Label(Top("under", 0, 1920, 122, 40), under, 28, new Color(0.66f, 0.64f, 0.71f), TextAnchor.MiddleCenter);

            _cards = new List<Laid>();
            int n = cards.Count + (held != null ? 1 : 0);
            float gap = n > 3 ? 24f : 44f, x = (1920f - n * CardW - (n - 1) * gap) * 0.5f;
            _held = null;
            if (held != null) { _held = Lay(held, x, 0, true); x += CardW + gap; }
            for (int i = 0; i < cards.Count; i++, x += CardW + gap) _cards.Add(Lay(cards[i], x, i + 1, false));

            bool touch = Controls.TouchMode;
            _leave = Top("leave", 790, 340, 906, touch ? UiKit.TouchTarget : 66);
            Fill(_leave, new Color(0.28f, 0.26f, 0.31f));
            Fill(UiKit.Rect(_leave, "in", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2)), new Color(0.09f, 0.086f, 0.11f));
            UiKit.Label(_leave, "LEAVE THEM", 28, new Color(0.79f, 0.76f, 0.82f), TextAnchor.MiddleCenter);
            _hint = touch ? null : Top("hint", 0, 1920, 996, 40);
            if (_hint)
                UiKit.Hint(_hint, $"[1-{cards.Count}] choose      [ESC] leave them", "tap one to look, and again to take it", 25,
                    new Color(0.56f, 0.54f, 0.61f), TextAnchor.MiddleCenter, "choose, then take      back to leave them");
        }

        // ------------------------------------------------------------------ laying them out

        /// <summary>A rect of the 1920 x 1080 stage by its left and top.</summary>
        RectTransform Top(string name, float x, float w, float y, float h, Transform parent = null)
            => UiKit.Rect(parent != null ? parent : _stage, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y - h), new Vector2(x + w, -y));

        static Image Fill(RectTransform on, Color c)
        {
            var img = on.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        static RawImage Picture(RectTransform on, Texture tex)
        {
            var img = on.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }

        Laid Lay(Card c, float x, int number, bool held)
        {
            var l = new Laid { Card = c, Rect = Top(held ? "held" : "card " + number, x, CardW, CardTop, CardH) };
            l.Group = l.Rect.gameObject.AddComponent<CanvasGroup>();
            int seed = 3 + number * 5 + c.Name.Length;
            bool note = c.Of == Matter.Note;
            if (note) l.Shadow = Picture(Top("shadow", 9, CardW, 9, CardH, l.Rect), null);
            // What lifts when it is pointed at; the rect that is clicked stays where it is.
            l.Body = Top("body", 0, CardW, 0, CardH, l.Rect);
            if (c.Of == Matter.Slate)
            {
                l.Rim = new[] { Fill(Top("rim", 0, CardW, 0, CardH, l.Body), new Color(0.17f, 0.16f, 0.21f)) };
                Fill(Top("face", 3, CardW - 6, 3, CardH - 6, l.Body), new Color(0.09f, 0.086f, 0.11f));
            }
            else
            {
                l.SheetTex = note ? ReshapeFigures.Paper(seed) : ReshapeFigures.Slab(seed);
                l.Sheet = Picture(Top("sheet", 0, CardW, 0, CardH, l.Body), l.SheetTex);
                if (l.Shadow) { l.Shadow.texture = l.SheetTex; l.Shadow.color = new Color(0, 0, 0, 0.45f); }
            }

            if (ReshapeFigures.Has(c.Figure))
            {
                l.Figure = ReshapeFigures.NewTexture(ReshapeFigures.W, ReshapeFigures.H);
                Picture(Top("figure", (CardW - ReshapeFigures.W * Px) * 0.5f, ReshapeFigures.W * Px, 48, ReshapeFigures.H * Px, l.Body), l.Figure);
                Draw(l, false);
            }
            else if (c.Icon != null)
            {
                float size = c.Icon.width * 9f;
                Picture(Top("icon", (CardW - size) * 0.5f, size, 156 - size * 0.5f, size, l.Body), c.Icon);
            }

            Color ink = new(0.18f, 0.13f, 0.09f), soft = note ? new Color(0.35f, 0.27f, 0.19f) : new Color(0.80f, 0.78f, 0.74f);
            if (number > 0) UiKit.Label(Top("number", 30, 60, 26, 30, l.Body), number.ToString(), 24, soft);
            float y = 284f, w = CardW - Inset * 2f, tagX = Inset;
            if (c.Mark != null)
            {
                Fill(Top("mark", Inset - 6, 50, y - 7, 50, l.Body), Color.white).sprite = c.Mark;
                tagX += 54f;
            }
            UiKit.Label(Top("tag", tagX, w, y, 36, l.Body), c.Tag, 23, soft, TextAnchor.MiddleLeft);
            y += 44f;
            l.Name = UiKit.Label(Top("name", Inset, w, y, 46, l.Body), c.Name, 42, note ? new Color(0.56f, 0.14f, 0.09f) : Color.white, TextAnchor.MiddleLeft);
            l.Name.font = UiKit.Font;
            y += 56f;

            // The words, a size down when they would run off the foot.
            float room = CardH - 40f - y;
            for (int size = 29; ; size--)
            {
                var does = Words(l.Body, c.Does, size, note ? ink : new Color(0.93f, 0.91f, 0.88f), y, w);
                float h = does.preferredHeight;
                Text gives = null;
                if (!string.IsNullOrEmpty(c.Gives))
                {
                    gives = Words(l.Body, c.Gives, size, new Color(1f, 0.69f, 0.59f), y + h + 12f, w);
                    h += 12f + gives.preferredHeight;
                }
                if (h <= room || size <= 22) break;
                DestroyImmediate(does.transform.parent.gameObject);
                if (gives) DestroyImmediate(gives.transform.parent.gameObject);
            }
            return l;
        }

        Text Words(RectTransform on, string text, int size, Color c, float y, float w)
        {
            var t = UiKit.Label(Top("words", Inset, w, y, 60, on), text, size, c);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        // ------------------------------------------------------------------ pointing and taking

        void Update()
        {
            if (!IsOpen) return;
            if (_cards == null || _root == null) { Close(); return; }      // a domain reload empties the list
            var room = ((RectTransform)_root.transform).rect;
            float fit = Mathf.Min(1f, Mathf.Min(room.width / 1880f, room.height / 1050f));
            if (!Mathf.Approximately(_stage.localScale.x, fit)) _stage.localScale = new Vector3(fit, fit, 1f);

            if (_taken >= 0) { Settle(); Taking(); return; }

            _focus ??= new List<RectTransform>();
            _focus.Clear();
            foreach (var c in _cards) _focus.Add(c.Rect);
            _focus.Add(_leave);
            Controls.SetFocusCandidates(_focus);

            var focused = Controls.Focused;
            bool mouse = !Controls.TouchMode && !Controls.GamepadMode;
            for (int i = 0; i < _cards.Count; i++)
                if (focused == _cards[i].Rect || mouse && Over(_cards[i].Rect, Controls.PointerPosition)) Point(i);
            Settle();
            if (_on >= 0 && Time.unscaledTime - _cards[_on].DrawnAt >= 1f / 30f) Draw(_cards[_on], true);

            if (Time.unscaledTime - _openedAt < Deaf) return;
            if (Controls.CancelTapped) { Leave(); return; }
            for (int i = 0; i < _cards.Count; i++) if (Controls.DigitTapped(i)) { Take(i); return; }
            if (!Controls.Tapped(out var at)) return;
            for (int i = 0; i < _cards.Count; i++)
                if (Over(_cards[i].Rect, at))
                {
                    if (Controls.TouchMode && _on != i) Point(i); else Take(i);
                    return;
                }
            if (Over(_leave, at)) Leave();
        }

        static bool Over(RectTransform rt, Vector2 at) => RectTransformUtility.RectangleContainsScreenPoint(rt, at, null);

        void Point(int i)
        {
            if (_on == i) return;
            if (_on >= 0) Draw(_cards[_on], false);
            _on = i;
            _onAt = Time.unscaledTime;
        }

        /// <summary>A slab's cut lights along the attack over and over; a note's second ink is drawn on, stands, and is drawn again.</summary>
        void Draw(Laid l, bool live)
        {
            l.DrawnAt = Time.unscaledTime;
            if (l.Figure == null) return;
            float t = Time.unscaledTime - _onAt;
            if (l.Card.Of == Matter.Note) ReshapeFigures.Ink(l.Figure, l.Card.Figure, l.Card.Step, live ? Mathf.Clamp01(Mathf.Repeat(t, 3.6f)) : 1f);
            else ReshapeFigures.Carve(l.Figure, l.Card.Figure, live ? Mathf.Repeat(t / 2.1f, 1.25f) : -1f);
        }

        /// <summary>The one pointed at stands forward; once one is taken the others go dark.</summary>
        void Settle()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _cards.Count; i++)
            {
                var l = _cards[i];
                bool on = i == _on;
                l.Lift = Mathf.MoveTowards(l.Lift, on ? 1f : 0f, dt / 0.1f);
                l.Body.anchoredPosition = new Vector2(l.Body.anchoredPosition.x, -CardH * 0.5f + l.Lift * 12f);
                if (l.Shadow) l.Shadow.rectTransform.anchoredPosition = new Vector2(CardW * 0.5f + 9f, -CardH * 0.5f - 9f - l.Lift * 9f);
                if (l.Card.Of == Matter.Note) l.Sheet.color = Color.Lerp(new Color(0.91f, 0.91f, 0.91f), Color.white, l.Lift);
                else UiKit.SetColor(l.Name, Color.Lerp(Color.white, LitName, l.Lift));
                if (l.Rim != null) l.Rim[0].color = Color.Lerp(new Color(0.17f, 0.16f, 0.21f), Gold, l.Lift);
                l.Group.alpha = Mathf.MoveTowards(l.Group.alpha, _taken >= 0 && _taken != i ? 0.18f : 1f, dt / 0.2f);
            }
        }

        void Take(int i)
        {
            Point(i);
            _taken = i;
            _takenAt = Time.unscaledTime;
            _leave.gameObject.SetActive(false);
            if (_hint) _hint.gameObject.SetActive(false);
            var l = _cards[i];
            l.Rect.SetAsLastSibling();
            _slideFrom = l.Rect.anchoredPosition;
            if (l.Figure != null)
            {
                if (l.Card.Of == Matter.Note) Draw(l, false);
                else ReshapeFigures.Carve(l.Figure, l.Card.Figure, 2f);
            }
            Audio.Sfx.Play(Audio.Sound.DealTaken);
        }

        void Taking()
        {
            float t = Time.unscaledTime - _takenAt;
            var l = _cards[_taken];
            bool pinned = l.Card.Of == Matter.Note && _held != null;
            if (pinned)
                l.Rect.anchoredPosition = Vector2.Lerp(_slideFrom, _held.Rect.anchoredPosition + new Vector2(50, -40), Mathf.SmoothStep(0f, 1f, t / SlideFor));
            if (t < (pinned ? NoteHold : StoneHold)) return;
            int i = _taken;
            var pick = _onPick;
            Close();
            pick?.Invoke(i);
        }

        void Leave()
        {
            var leave = _onLeave;
            Close();
            leave?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GamePause.Release(this);
            if (_cards != null) foreach (var c in _cards) Drop(c);
            if (_held != null) Drop(_held);
            _cards = null;
            _held = null;
            if (_root) Destroy(_root);
            _root = null;

            static void Drop(Laid l) { if (l.Figure) Destroy(l.Figure); if (l.SheetTex) Destroy(l.SheetTex); }
        }

        void OnDisable() => Close();
    }
}
