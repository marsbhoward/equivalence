using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Convergence.Chain;
using Convergence.Core;
using RS = Convergence.Core.Tuning.RunStart;

namespace Convergence.UI
{
    /// <summary>
    /// The question the gate asks before a run: put one equipped piece on the line, or go in with
    /// nothing staked. See <see cref="GearStake"/> for the rules this only shows.
    ///
    /// THE SCREEN IS THE SIGIL DOOR (the user's sketch, mock "Stake D", approved 2026-11-02:
    /// https://claude.ai/artifact/3EDpCosD7j8ok5HmRbkxup). The hub's own door, seen live through a
    /// camera of the hub's tilt, in plain stone with no mark lit, swinging open like French doors
    /// as the screen opens (SigilDoor.Stage). Only its LEFT half is filmed; the right half is the
    /// same picture mirrored. Between the parted doors a VOID pulls white motes into itself - and is
    /// also where a Rift Box goes to insure the stake. THE VOID IS THE LIGHT (the user's pick E1,
    /// 2026-11-03, mock https://claude.ai/artifact/6mSUyc4brwWBCrJ2cVVExe).
    ///
    /// THE TABLETS AND THE EMPTY SLOT (the run start, settled with the user 2026-12-18, mock
    /// https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C): the stake comes AFTER the metal choice
    /// (MetalChoiceScreen), and RISK and REWARD stand on two slabs of the door's stone that rise either
    /// side of it with the metal taken poured into them - its sign, the word, a rim, and one straight line in
    /// from the rim to each side of the item box that runs round it in the element's character (MetalArt.Line),
    /// the banners' sheen sweeping across in the metal's colour. NOTHING IS ASSUMED STAKED: the risk slot
    /// starts empty, and choosing it opens a RING of the pieces worn round it (NONE takes the stake off).
    /// ONE ENTER goes through staked or not; entering staked flares the metal. ESC goes back to the metals.
    ///
    /// Opened only when the player HAS something stakeable, and never on a character's first run
    /// (GameBootstrap.EnterGate). EVERY TERM IS STATED once a piece is chosen: the floor, the payout,
    /// that a death loses the piece.
    /// </summary>
    public class StakeScreen : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        GameObject _root;
        int _openedFrame = -1;
        Action<MintedGearRecord, bool> _onChoose;
        Action _onCancel;
        IReadOnlyList<MintedGearRecord> _candidates;
        MintedGearRecord _picked;
        bool _insured;
        int _riftBoxes;
        MetalKind _metal;
        ElementType _element;
        float _t0, _leaveAt = -1f;
        int _stepLatch;

        Hub.HubRoom _hub;
        Hub.SigilDoor _door;
        Camera _cam;
        RenderTexture _rt;

        // Not readonly, and rebuilt if found null - see the domain reload rules.
        List<(RectTransform Rect, Action OnClick)> _hits = new();
        List<RectTransform> _focusRects = new();
        List<(RectTransform Rect, Image Img, float Angle, float Radius, float Period, float Phase)> _moteList = new();
        List<Tablet> _tablets = new();
        List<Sprite> _made = new();
        List<(RectTransform Rect, int Index)> _ringItems = new();
        CanvasGroup _doorway, _spill;
        Image _halo, _voidRim;
        Text _gateLine, _voidLine, _boxLine, _enterSub;
        RectTransform _boxIcon, _riskSlot, _ring;
        Text _ringLabel;
        int _ringHi;
        Canvas _canvas;

        class Tablet
        {
            public RectTransform Body, Slot;
            public CanvasGroup Group;
            public Image Rim, Sign, LineL, LineR, Edge, Art, Streak;
            public Text Word, Plus, Name, Stars, Terms, Mark;
            public bool Risk;
        }

        static readonly Vector2 Centre = new(0.5f, 0.5f);
        static readonly Color Gold = new(0.85f, 0.71f, 0.35f, 0.95f);
        static readonly Color GoldBright = new(0.94f, 0.84f, 0.54f, 1f);
        static readonly Color InkOnGold = new(0.10f, 0.08f, 0.03f);
        static readonly Color Muted = new(0.65f, 0.63f, 0.71f);
        static readonly Color Coral = new(1f, 0.54f, 0.48f);
        /// <summary>The words carved into the stone, and their kinds.</summary>
        static readonly Color StoneInk = new(0.114f, 0.106f, 0.133f), StoneMuted = new(0.231f, 0.224f, 0.259f),
                              StoneRisk = new(0.416f, 0.118f, 0.086f), StoneGain = new(0.086f, 0.290f, 0.173f),
                              StoneNone = new(0.180f, 0.173f, 0.204f);
        static readonly Color Well = new(0.243f, 0.251f, 0.282f), WellEdge = new(0.173f, 0.180f, 0.208f);
        static readonly Color Bronze = new(0.69f, 0.48f, 0.23f);
        /// <summary>The lit doorway around the void, and the words on it.</summary>
        static readonly Color Pale = new(0.80f, 0.80f, 0.84f, 1f);
        static readonly Color InkOnPale = new(0.10f, 0.09f, 0.12f);
        static readonly Color MutedOnPale = new(0.22f, 0.21f, 0.27f);
        static readonly Color InsuredOnPale = new(0.10f, 0.40f, 0.47f);
        static readonly Color RimOnPale = new(0.20f, 0.62f, 0.72f);

        // ---- the door's picture, in the canvas's 1920x1080 units ----
        // The mock's composition: the camera films 1.357 world units either side of the door's
        // middle (the left half filmed, the right mirrored), 2.0 tall.
        const float ViewW = 1344f, ViewH = 990f, ViewTop = 480f;
        const float HalfWorld = 1.357f, OrthoHalf = 1.0f;
        static float PerUnit => ViewW / (HalfWorld * 2f);
        /// <summary>The clear doorway between the swung leaves, either side of the middle, in world units:
        /// where the open leaves' free edges stand, less their slabs' edges (Hub.DoorSlabs).</summary>
        static float ClearHalf
        {
            get
            {
                float t = Tuning.Hub.DoorSwingDegrees * Mathf.Deg2Rad;
                return Tuning.Hub.DoorHalfWidth * (1f - Mathf.Cos(t)) - Tuning.Hub.DoorSlabThickness * Mathf.Sin(t);
            }
        }
        // The tablets stand in the bays either side of the door, as the hub's wall draws them.
        const float BayX0 = 53.8f, BayTop = 121f;
        /// <summary>A tablet in texels (MetalArt.Texel canvas units each), its item box, the box's top, the rim's inset.</summary>
        const int TabW = 76, TabH = 248, BoxTex = 42, BoxTopTex = 77, RimInset = 3;
        const float VoidSize = 165f;
        /// <summary>The ring of pieces round the risk slot: its radii and an item's size.</summary>
        const float RingRX = 250f, RingRY = 248f, RingItem = 134f;

        /// <summary>The empty risk slot, on screen - for the stake's first hint.</summary>
        public Vector2? HintAnchor => _riskSlot != null ? (Vector2)_riskSlot.position : (Vector2?)null;

        /// <summary>
        /// Opens the stake for a run carrying <paramref name="metal"/> in <paramref name="element"/>: the tablets are
        /// inlaid with the metal, their line drawn in the element's character. Nothing is staked until a piece is chosen.
        /// </summary>
        public void Open(Transform canvas, IReadOnlyList<MintedGearRecord> candidates, int riftBoxes,
                         Hub.HubRoom hub, MetalKind metal, ElementType element,
                         Action<MintedGearRecord, bool> onChoose, Action onCancel)
        {
            if (IsOpen || candidates == null || candidates.Count == 0) return;
            IsOpen = true;
            _candidates = candidates;
            _picked = null;
            _riftBoxes = riftBoxes;
            _insured = false;
            _metal = metal;
            _element = element;
            _openedFrame = Time.frameCount;
            _t0 = Time.unscaledTime;
            _leaveAt = -1f;
            _onChoose = onChoose;
            _onCancel = onCancel;
            _hub = hub;
            _door = hub != null ? hub.Door : null;
            GamePause.Hold(this);

            _door?.Stage(true);
            _hub?.HideAvatar(true);
            Build(canvas);
            StartCamera();
            Paint();
            AnimateTablets(0f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GamePause.Release(this);
            if (_door != null) _door.Stage(false);
            if (_hub != null) _hub.HideAvatar(false);
            if (_cam != null) Destroy(_cam.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _cam = null; _rt = null;
            if (_root) Destroy(_root);
            _root = null;
            if (_made != null) { foreach (var s in _made) MetalArt.Free(s); _made.Clear(); }
            _hits?.Clear();
            _moteList?.Clear();
            _tablets?.Clear();
            _ringItems?.Clear();
            _ring = null;
            _onChoose = null;
            _onCancel = null;
        }

        // ------------------------------------------------------------------ the camera

        /// <summary>A camera like the hub's - its tilt, its renderer - filming the door's LEFT half.</summary>
        void StartCamera()
        {
            var main = Camera.main;
            if (_door == null || main == null) return;
            float scale = _canvas != null ? _canvas.scaleFactor : 1f;
            int w = Mathf.Max(2, Mathf.RoundToInt(ViewW * 0.5f * scale));
            int h = Mathf.Max(2, Mathf.RoundToInt(ViewH * scale));
            _rt = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, name = "stake-door" };

            var go = new GameObject("stake-door-camera");
            _cam = go.AddComponent<Camera>();
            _cam.CopyFrom(main);
            _cam.transform.rotation = main.transform.rotation;
            var centre = _door.Centre + new Vector3(-HalfWorld * 0.5f, 0f, 0f);
            _cam.transform.position = centre - _cam.transform.forward * 10f;
            _cam.orthographic = true;
            _cam.orthographicSize = OrthoHalf;
            _cam.targetTexture = _rt;
            _cam.aspect = HalfWorld / (OrthoHalf * 2f);
            _cam.depth = main.depth - 1;
            foreach (var img in _root.GetComponentsInChildren<RawImage>()) img.texture = _rt;
        }

        // ------------------------------------------------------------------ build

        void Build(Transform canvas)
        {
            _hits ??= new(); _moteList ??= new(); _focusRects ??= new(); _tablets ??= new(); _made ??= new(); _ringItems ??= new();
            _hits.Clear(); _moteList.Clear(); _tablets.Clear(); _ringItems.Clear();
            _root = new GameObject("StakeScreen", typeof(RectTransform));
            _root.transform.SetParent(canvas, false);
            var full = (RectTransform)_root.transform;
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = Vector2.zero; full.offsetMax = Vector2.zero;
            _canvas = full.GetComponentInParent<Canvas>();

            UiKit.Panel(full, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.03f, 0.05f, 0.98f));
            UiKit.Label(UiKit.Rect(full, "t", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -56), new Vector2(0, -8)),
                "THE STAKE", 30, Gold, TextAnchor.MiddleCenter);
            UiKit.Label(UiKit.Rect(full, "ts", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -84), new Vector2(0, -56)),
                "Only what you wear. Stake nothing and go in as you are." + (RunFormat.Showcase ? " Gear stops at Bronze 3 stars in the showcase." : ""),
                17, Muted, TextAnchor.MiddleCenter);

            // ---- the door: the left half filmed, the right the same picture mirrored ----
            var view = UiKit.Rect(full, "door", Centre, Centre,
                new Vector2(-ViewW * 0.5f, ViewTop - ViewH), new Vector2(ViewW * 0.5f, ViewTop));
            Picture(view, "left", 0f, 0.5f, new Rect(0f, 0f, 1f, 1f));
            Picture(view, "right", 0.5f, 1f, new Rect(1f, 0f, -1f, 1f));

            BuildDoorway(view);
            float tw = TabW * MetalArt.Texel;
            _tablets.Add(BuildTablet(view, risk: true));
            _tablets.Add(BuildTablet(view, risk: false));
            var col = Metals.Colour(_metal);
            Dashes(view, BayX0 + tw + 8f, ViewW * 0.5f - VoidSize * 0.5f - 10f, col);
            Dashes(view, ViewW * 0.5f + VoidSize * 0.5f + 10f, ViewW - BayX0 - tw - 8f, col);

            // ---- one way through ----
            var enter = UiKit.Panel(full, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-160f, 70f), new Vector2(160f, 128f), GoldBright);
            UiKit.Panel(enter, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3), Gold);
            UiKit.Label(UiKit.Rect(enter, "l", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "ENTER", 24, InkOnGold, TextAnchor.MiddleCenter);
            _hits.Add((enter, Enter));
            _enterSub = UiKit.Label(UiKit.Rect(full, "es", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 38), new Vector2(0, 68)),
                "", 16, Muted, TextAnchor.MiddleCenter);

            float bx = ViewW * 0.5f + 20f;
            var boxRow = UiKit.Rect(full, "boxes", Centre, Centre, new Vector2(bx, -40f), new Vector2(bx + 250f, 30f));
            BoxIcon.Add(boxRow, Convergence.Art.BoxArt.Kind.Rift, false, new Vector2(0f, 0.5f), new Vector2(28f, -22f));
            _boxLine = UiKit.Label(UiKit.Rect(boxRow, "l", Vector2.zero, Vector2.one, new Vector2(74, 0), Vector2.zero),
                "", 16, Muted, TextAnchor.MiddleLeft);
            _boxLine.horizontalOverflow = HorizontalWrapMode.Wrap;

            UiKit.Hint(UiKit.Rect(full, "h", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(0, 34)),
                "[ CLICK ] the empty slot to stake a piece      [ E ] enter      [ ESC ] back to the metals",
                "TAP THE EMPTY SLOT TO STAKE A PIECE      BACK to the metals", 17, new Color(0.45f, 0.47f, 0.54f),
                TextAnchor.MiddleCenter, "the slot to stake a piece      back to the metals");
        }

        static void Picture(RectTransform view, string name, float x0, float x1, Rect uv)
        {
            var go = new GameObject(name, typeof(RawImage));
            go.transform.SetParent(view, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(x0, 0f); rt.anchorMax = new Vector2(x1, 1f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<RawImage>();
            img.uvRect = uv;
            img.raycastTarget = false;
        }

        /// <summary>
        /// The doorway between the parted leaves: the light, the void and its motes, the words.
        /// Masked to the clear opening, and faded in only as the doors finish opening - drawn over
        /// the film, it would otherwise sit on the shut doors. The light it throws onto the open
        /// leaves (the spill) lies outside the mask, under it, and fades in with it.
        /// </summary>
        void BuildDoorway(RectTransform view)
        {
            float halfW = ClearHalf * PerUnit;
            float halfH = Tuning.Hub.DoorHeight * 0.5f * Mathf.Cos(Tuning.Hub.CameraTiltDegrees * Mathf.Deg2Rad) * PerUnit;

            var spill = UiKit.Rect(view, "spill", Centre, Centre, Vector2.zero, Vector2.zero);
            _spill = spill.gameObject.AddComponent<CanvasGroup>();
            _spill.alpha = 0f;
            _spill.blocksRaycasts = false;
            Soft(spill, Vector2.zero, new Vector2(900f, 1150f), new Color(1f, 1f, 1f, 0.35f));
            Soft(spill, Vector2.zero, new Vector2(620f, 1000f), new Color(1f, 1f, 1f, 0.35f));

            var way = UiKit.Panel(view, Centre, Centre, new Vector2(-halfW, -halfH), new Vector2(halfW, halfH), Pale);
            way.gameObject.AddComponent<RectMask2D>();
            _doorway = way.gameObject.AddComponent<CanvasGroup>();
            _doorway.alpha = 0f;
            _doorway.blocksRaycasts = false;

            // The void's light: a wide bloom and a bright middle, under the motes.
            Soft(way, Vector2.zero, 560f, Color.white);
            Soft(way, Vector2.zero, 308f, Color.white);
            Soft(way, Vector2.zero, 240f, Color.white);

            // Dark on the light: no outline (UiKit.Legible's dark edge smudges dark type).
            _gateLine = UiKit.Label(UiKit.Rect(way, "gate", new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -150), new Vector2(-14, -40)),
                "", 18, InkOnPale, TextAnchor.UpperCenter);
            _gateLine.horizontalOverflow = HorizontalWrapMode.Wrap;

            var motes = UiKit.Rect(way, "motes", Centre, Centre, Vector2.zero, Vector2.zero);
            for (int i = 0; i < 40; i++)
            {
                float size = 4f + ((i * 7) % 4) * 3f;
                var m = UiKit.Panel(motes, Centre, Centre, new Vector2(-size * 0.5f, -size * 0.5f), new Vector2(size * 0.5f, size * 0.5f), Color.white);
                // Fixed by index - hashed, never UnityEngine.Random (an effect's look).
                _moteList.Add((m, m.GetComponent<Image>(), (i * 137.5f) % 360f, 135f + (i * 29) % 75,
                               2.4f + ((i * 13) % 9) * 0.25f, (i * 0.37f) % 3f));
            }

            _halo = Soft(way, Vector2.zero, VoidSize * 1.9f, new Color(1f, 1f, 1f, 0.6f));
            _voidRim = UiKit.Panel(way, Centre, Centre, new Vector2(-VoidSize * 0.5f - 5f, -VoidSize * 0.5f - 5f),
                new Vector2(VoidSize * 0.5f + 5f, VoidSize * 0.5f + 5f), Color.clear).GetComponent<Image>();
            _voidRim.sprite = Spr.Circle;
            var v = UiKit.Panel(way, Centre, Centre, new Vector2(-VoidSize * 0.5f, -VoidSize * 0.5f),
                new Vector2(VoidSize * 0.5f, VoidSize * 0.5f), Color.white);
            v.GetComponent<Image>().sprite = Spr.Circle;
            _hits.Add((v, ToggleInsurance));
            _boxIcon = UiKit.Rect(v, "box", Centre, Centre, Vector2.zero, Vector2.zero);
            BoxIcon.Add(_boxIcon, Convergence.Art.BoxArt.Kind.Rift, false, Centre, new Vector2(0f, -26f));

            _voidLine = UiKit.Label(UiKit.Rect(way, "void", new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 60), new Vector2(-14, 190)),
                "", 16, MutedOnPale, TextAnchor.UpperCenter);
            _voidLine.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        static Image Soft(RectTransform parent, Vector2 at, float size, Color c) => Soft(parent, at, Vector2.one * size, c);

        static Image Soft(RectTransform parent, Vector2 at, Vector2 size, Color c)
        {
            var img = UiKit.Panel(parent, Centre, Centre, at - size * 0.5f, at + size * 0.5f, c).GetComponent<Image>();
            img.sprite = Spr.Glow;   // a soft pool, falling off to nothing
            return img;
        }

        /// <summary>
        /// A slab of the door's stone in a bay beside it, holding one side of the wager, the metal taken inlaid:
        /// its sign, the word, a rim and the line (MetalArt). Built in texels so the stone, rim and line agree.
        /// </summary>
        Tablet BuildTablet(RectTransform view, bool risk)
        {
            float T = MetalArt.Texel, w = TabW * T, h = TabH * T;
            float x0 = risk ? BayX0 : ViewW - BayX0 - w;
            var col = Metals.Colour(_metal);
            var t = new Tablet { Risk = risk };
            var spot = UiKit.Rect(view, risk ? "risk" : "reward", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x0, -BayTop - h), new Vector2(x0 + w, -BayTop));
            t.Body = UiKit.Rect(spot, "body", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.Group = t.Body.gameObject.AddComponent<CanvasGroup>();
            t.Group.blocksRaycasts = false;

            UiKit.Panel(t.Body, Vector2.zero, Vector2.one, new Vector2(10, -24), new Vector2(10, -10), new Color(0f, 0f, 0f, 0.45f));
            Img(t.Body, "stone", Made(MetalArt.Stone(TabW, TabH)), Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.Rim = Img(t.Body, "rim", Made(MetalArt.Rim(TabW, TabH, RimInset)), col, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Pour(t.Rim, Image.FillMethod.Vertical, (int)Image.OriginVertical.Top);

            // The sheen: a streak in the metal's light, swept across the face, masked to the slab.
            var mask = UiKit.Rect(t.Body, "sheen", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mask.gameObject.AddComponent<RectMask2D>();
            t.Streak = Img(mask, "streak", MetalArt.Streak, new Color(Mathf.Lerp(col.r, 1f, 0.3f), Mathf.Lerp(col.g, 1f, 0.3f), Mathf.Lerp(col.b, 1f, 0.3f), 0.28f),
                Centre, Centre, new Vector2(-w * 0.5f, -h * 0.75f), new Vector2(w * 0.5f, h * 0.75f));

            // The line: the item box's left and right halves, each pouring in from its own rim.
            int bx = (TabW - BoxTex) / 2;
            var (l, r) = MetalArt.Line(_element, TabW, TabH, new RectInt(bx, BoxTopTex, BoxTex, BoxTex), RimInset);
            Made(l); Made(r);
            t.LineL = Img(t.Body, "line-l", l, col, Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            t.LineR = Img(t.Body, "line-r", r, col, new Vector2(0.5f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            Pour(t.LineL, Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Left);
            Pour(t.LineR, Image.FillMethod.Horizontal, (int)Image.OriginHorizontal.Right);

            // The sign and the word, inlaid at the head.
            t.Sign = Img(t.Body, "sign", MetalArt.Sign(_metal), col, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-30, -134), new Vector2(30, -74));
            t.Sign.preserveAspect = true;
            Pour(t.Sign, Image.FillMethod.Vertical, (int)Image.OriginVertical.Top);
            Carve(t.Sign.gameObject);
            t.Word = UiKit.Label(UiKit.Rect(t.Body, "word", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -182), new Vector2(0, -142)),
                risk ? "RISK" : "REWARD", 28, col, TextAnchor.MiddleCenter);
            Carve(t.Word.gameObject);

            // The item box.
            float bt = BoxTopTex * T, bs = BoxTex * T;
            var edge = UiKit.Panel(t.Body, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-bs * 0.5f, -bt - bs), new Vector2(bs * 0.5f, -bt), WellEdge);
            t.Edge = edge.GetComponent<Image>();
            var well = UiKit.Panel(edge, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4), Well);
            UiKit.Panel(well, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), Vector2.zero, new Color(0f, 0f, 0f, 0.35f));
            t.Slot = edge;
            t.Art = Img(well, "art", null, Color.white, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18));
            t.Art.preserveAspect = true;
            if (risk)
            {
                t.Plus = UiKit.Label(UiKit.Rect(well, "plus", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "+", 64, Coral, TextAnchor.MiddleCenter);
                t.Plus.font = UiKit.Caps;
                _riskSlot = edge;
                _hits.Insert(0, (edge, OpenRing));
            }
            else
                t.Mark = UiKit.Label(UiKit.Rect(edge, "m", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -34), new Vector2(-8, -6)),
                    "", 18, new Color(1f, 0.84f, 0.40f), TextAnchor.MiddleRight);

            float below = bt + bs + 46f;   // clear of the line round the box
            t.Name = Carved(t.Body, below, below + 44f, 16, StoneInk);
            t.Stars = Carved(t.Body, below + 44f, below + 74f, 22, StoneMuted);
            t.Stars.supportRichText = true;
            t.Terms = Carved(t.Body, below + 78f, below + 150f, 17, risk ? StoneRisk : StoneGain);
            foreach (var g in t.Body.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            return t;
        }

        Sprite Made(Sprite s) { _made.Add(s); return s; }

        static Image Img(RectTransform parent, string name, Sprite sprite, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var img = UiKit.Panel(parent, aMin, aMax, oMin, oMax, c).GetComponent<Image>();
            img.name = name;
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        static void Pour(Image img, Image.FillMethod method, int origin)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = method;
            img.fillOrigin = origin;
            img.fillAmount = 0f;
        }

        /// <summary>Set into the stone: a dark edge under it, as the mock's inlay drops its shadow.</summary>
        static void Carve(GameObject go)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(0f, -2f);
        }

        static Text Carved(RectTransform body, float top, float bottom, int size, Color c)
        {
            var t = UiKit.Label(UiKit.Rect(body, "c", new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -bottom), new Vector2(-14, -top)),
                "", size, c, TextAnchor.UpperCenter);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        /// <summary>The dashes from a tablet to the void, in the metal's colour, on the item boxes' line.</summary>
        static void Dashes(RectTransform view, float from, float to, Color c)
        {
            float y = -BayTop - (BoxTopTex + BoxTex * 0.5f) * MetalArt.Texel;
            for (float x = from; x + 14f <= to; x += 24f)
                UiKit.Panel(view, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - 2f), new Vector2(x + 14f, y + 2f), c);
        }

        /// <summary>A piece's own art and tint, as the circle and the gear picker draw it; null without art.</summary>
        static (Sprite Sprite, Color Tint, Convergence.Art.Gear.GearItem Item) PieceLook(MintedGearRecord r)
        {
            var item = r != null ? Convergence.Art.Gear.GearCatalog.Get(r.InstanceId) : null;
            var layer = item != null ? Hub.GearDisplay.Represent(item) : null;
            return (layer?.Sprite, layer?.Tint ?? Color.white, item);
        }

        /// <summary>A piece's art in a cell (the ring's items).</summary>
        static void PieceArt(RectTransform parent, MintedGearRecord r, float inset)
        {
            var (sprite, tint, item) = PieceLook(r);
            if (sprite == null)
            {
                UiKit.Label(UiKit.Rect(parent, "n", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
                    Convergence.Art.Gear.GearSlots.Label(r.Slot).ToUpper(), 13, Muted, TextAnchor.MiddleCenter);
                return;
            }
            var art = UiKit.Rect(parent, "art", Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
            var img = art.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
            KindledImage.On(img, item);
        }

        // ------------------------------------------------------------------ paint

        void Paint()
        {
            var col = Metals.Colour(_metal);
            bool has = _picked != null;
            var (sprite, tint, item) = PieceLook(_picked);
            int max = Convergence.Art.Gear.GearRoller.MaxLevel;
            int lit = has ? Mathf.Clamp(_picked.UpgradeLevel, 0, max) : 0;
            bool promotes = has && _picked.UpgradeLevel >= max;

            foreach (var t in _tablets)
            {
                t.Art.sprite = sprite;
                t.Art.color = tint;
                t.Art.enabled = has && sprite != null;
                if (t.Art.enabled) KindledImage.On(t.Art, item);
                if (t.Risk)
                {
                    t.Plus.enabled = !has;
                    t.Name.text = has ? (item?.DisplayName ?? _picked.DisplayName).ToUpperInvariant() : "NOTHING STAKED";
                    t.Name.color = has ? StoneInk : StoneNone;
                    t.Stars.text = has ? new string('★', lit) + "<color=#5a5864>" + new string('★', max - lit) + "</color>" : "";
                    t.Terms.text = has ? "Die, and it is lost." : "Choose the empty slot to risk a piece you wear.";
                    t.Terms.color = has ? StoneRisk : StoneNone;
                }
                else
                {
                    t.Mark.text = has ? (promotes ? "TIER UP" : "+1★") : "";
                    t.Name.text = has ? "A MATCHING PIECE" : "";
                    t.Stars.text = "";
                    t.Terms.text = has ? "Combine the two at the Forge." : "Stake a piece to see its reward.";
                    t.Terms.color = has ? StoneGain : StoneNone;
                    var w = t.Word.color; w.a = has ? 1f : 0.45f; t.Word.color = w;
                    t.Edge.color = has ? WellEdge : new Color(WellEdge.r, WellEdge.g, WellEdge.b, 0.5f);
                }
            }

            _gateLine.text = has ? $"Extract after floor {GearStake.GateFloor(_picked.UpgradeLevel)} and it is " + (promotes ? "promoted." : "upgraded.")
                                 : "Nothing on the line.";
            bool can = _riftBoxes >= Tuning.GearRoll.StakeInsuranceRiftBoxCost;
            _voidLine.text = !has ? ""
                           : _insured ? "Insured: a death brings it home."
                           : can ? "Tap the void to insure it with a Rift Box."
                           : "No Rift Box to insure it with.";
            _voidLine.color = _insured ? InsuredOnPale : MutedOnPale;
            _voidRim.color = _insured ? RimOnPale : Color.clear;
            _boxIcon.gameObject.SetActive(_insured);
            _boxLine.text = _insured ? $"1 of your {_riftBoxes} Rift Boxes in the void"
                          : _riftBoxes == 1 ? "You have 1 Rift Box" : $"You have {_riftBoxes} Rift Boxes";
            _enterSub.text = has ? "Staking the " + (item?.DisplayName ?? _picked.DisplayName) + (_insured ? ", insured" : "") : "Nothing staked";
        }

        void ToggleInsurance()
        {
            if (_picked == null) return;
            if (!_insured && _riftBoxes < Tuning.GearRoll.StakeInsuranceRiftBoxCost) return;
            _insured = !_insured;
            Paint();
        }

        // ------------------------------------------------------------------ the ring

        /// <summary>The pieces worn, in a ring round the empty slot (the user's pick, 2026-12-18): the middle names the
        /// one highlighted; NONE takes the stake off. A tap off the ring, or ESC, closes it.</summary>
        void OpenRing()
        {
            if (_ring != null || _leaveAt >= 0f || _riskSlot == null) return;
            var full = (RectTransform)_root.transform;
            _ring = UiKit.Rect(full, "ring", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiKit.Panel(_ring, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.027f, 0.024f, 0.039f, 0.82f));
            Vector2 c = full.InverseTransformPoint(_riskSlot.TransformPoint(_riskSlot.rect.center));
            var size = full.rect.size;
            c.x = Mathf.Clamp(c.x, -size.x * 0.5f + RingRX + RingItem, size.x * 0.5f - RingRX - RingItem);
            c.y = Mathf.Clamp(c.y, -size.y * 0.5f + RingRY + RingItem, size.y * 0.5f - RingRY - RingItem);
            int n = _candidates.Count + 1;
            _ringItems.Clear();
            _ringHi = _picked != null ? Mathf.Max(0, IndexOf(_picked)) : 0;
            for (int k = 0; k < n; k++)
            {
                float a = -Mathf.PI * 0.5f + k / (float)n * Mathf.PI * 2f;
                var at = c + new Vector2(RingRX * Mathf.Cos(a), -RingRY * Mathf.Sin(a));
                var cell = UiKit.Panel(_ring, Centre, Centre, at - Vector2.one * RingItem * 0.5f, at + Vector2.one * RingItem * 0.5f, Bronze);
                cell.GetComponent<Image>().sprite = Spr.Circle;
                var inner = UiKit.Panel(cell, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5), new Color(0.13f, 0.11f, 0.16f, 1f));
                inner.GetComponent<Image>().sprite = Spr.Circle;
                if (k < _candidates.Count)
                {
                    PieceArt(inner, _candidates[k], 30f);
                    int max = Convergence.Art.Gear.GearRoller.MaxLevel, lit = Mathf.Clamp(_candidates[k].UpgradeLevel, 0, max);
                    UiKit.Label(UiKit.Rect(cell, "s", new Vector2(0, 0), new Vector2(1, 0), new Vector2(-20, -30), new Vector2(20, -4)),
                        new string('★', lit) + new string('☆', max - lit), 15, new Color(0.91f, 0.71f, 0.25f), TextAnchor.MiddleCenter);
                }
                else
                    UiKit.Label(UiKit.Rect(inner, "n", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), "NONE", 17, Muted, TextAnchor.MiddleCenter);
                _ringItems.Add((cell, k < _candidates.Count ? k : -1));
            }
            _ringLabel = UiKit.Label(UiKit.Rect(_ring, "label", Centre, Centre, c + new Vector2(-150, -60), c + new Vector2(150, 60)),
                "", 18, Color.white, TextAnchor.MiddleCenter);
            _ringLabel.font = UiKit.Caps;
            _ringLabel.supportRichText = true;
            _ringLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            PaintRing();
        }

        int IndexOf(MintedGearRecord r)
        {
            for (int i = 0; i < _candidates.Count; i++) if (_candidates[i] == r) return i;
            return -1;
        }

        void PaintRing()
        {
            if (_ring == null) return;
            for (int k = 0; k < _ringItems.Count; k++)
            {
                var (rect, ix) = _ringItems[k];
                bool hi = k == _ringHi, cur = ix >= 0 && _picked == _candidates[ix];
                rect.GetComponent<Image>().color = hi ? Coral : cur ? new Color(1f, 0.70f, 0.62f) : ix < 0 ? new Color(0.42f, 0.38f, 0.46f) : Bronze;
                rect.localScale = Vector3.one * (hi ? 1.08f : 1f);
            }
            int at = _ringItems[_ringHi].Index;
            if (at >= 0)
            {
                var r = _candidates[at];
                var (_, _, item) = PieceLook(r);
                int max = Convergence.Art.Gear.GearRoller.MaxLevel, lit = Mathf.Clamp(r.UpgradeLevel, 0, max);
                _ringLabel.text = (item?.DisplayName ?? r.DisplayName).ToUpperInvariant() + "\n<size=14><color=#a9a1b4>"
                                  + new string('★', lit) + new string('☆', max - lit) + "  RISK IT</color></size>";
            }
            else _ringLabel.text = "NOTHING\n<size=14><color=#a9a1b4>ENTER WITH NOTHING STAKED</color></size>";
        }

        void CloseRing()
        {
            if (_ring != null) Destroy(_ring.gameObject);
            _ring = null;
            _ringItems?.Clear();
        }

        void ChooseFromRing(int k)
        {
            if (k < 0 || k >= _ringItems.Count) return;
            int ix = _ringItems[k].Index;
            _picked = ix >= 0 ? _candidates[ix] : null;
            if (_picked == null) _insured = false;
            CloseRing();
            Paint();
            _popAt = Time.unscaledTime;
        }

        float _popAt = -10f;

        // ------------------------------------------------------------------ tick

        void Update()
        {
            if (!IsOpen) return;

            // The doorway's picture shows only once the leaves are out of its way.
            float open = _door != null ? _door.OpenEased : 1f;
            if (_doorway != null) _doorway.alpha = Mathf.InverseLerp(0.75f, 1f, open);
            if (_spill != null) _spill.alpha = _doorway != null ? _doorway.alpha : 1f;
            AnimateVoid();
            AnimateTablets(Time.unscaledTime - _t0);

            // Entering staked: the metal flares, then the gate is gone through.
            if (_leaveAt >= 0f)
            {
                if (Time.unscaledTime >= _leaveAt) Finish(_picked);
                return;
            }
            if (FirstRunHints.Blocking) return;   // the stake hint over the door: its press is not a pick

            _focusRects ??= new();
            _focusRects.Clear();
            if (_ring != null) foreach (var (rect, _) in _ringItems) _focusRects.Add(rect);
            else foreach (var (rect, _) in _hits) _focusRects.Add(rect);
            Controls.SetFocusCandidates(_focusRects);

            // The gate is used with the same press that could read as a tap on this frame.
            if (Time.frameCount == _openedFrame) return;

            if (_ring != null) { RingInput(); return; }

            if (Controls.CancelTapped)
            {
                var back = _onCancel;
                Close();
                back?.Invoke();
                return;
            }
            if (Controls.InteractTapped || Controls.ConfirmTapped) { Enter(); return; }

            if (!Controls.Tapped(out var at)) return;
            foreach (var (rect, onClick) in _hits)
            {
                if (rect == null || !RectTransformUtility.RectangleContainsScreenPoint(rect, at, null)) continue;
                onClick?.Invoke();
                return;
            }
        }

        void RingInput()
        {
            if (Controls.CancelTapped) { CloseRing(); return; }
            var focused = Controls.Focused;
            for (int k = 0; k < _ringItems.Count; k++)
                if (focused == _ringItems[k].Rect && _ringHi != k) { _ringHi = k; PaintRing(); }
            if (!Controls.TouchMode && !Controls.GamepadMode && !Controls.MouseIsGhost)
                for (int k = 0; k < _ringItems.Count; k++)
                    if (_ringHi != k && RectTransformUtility.RectangleContainsScreenPoint(_ringItems[k].Rect, Controls.PointerPosition, null)) { _ringHi = k; PaintRing(); }
            var mv = Controls.Move;
            int step = mv.x > 0.5f || mv.y < -0.5f ? 1 : mv.x < -0.5f || mv.y > 0.5f ? -1 : 0;
            if (step != 0 && step != _stepLatch)
            {
                _ringHi = (_ringHi + step + _ringItems.Count) % _ringItems.Count;
                PaintRing();
            }
            _stepLatch = step;
            if (Controls.InteractTapped || Controls.ConfirmTapped) { ChooseFromRing(_ringHi); return; }
            if (!Controls.Tapped(out var at)) return;
            for (int k = 0; k < _ringItems.Count; k++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_ringItems[k].Rect, at, null)) { ChooseFromRing(k); return; }
            CloseRing();   // a tap off the ring
        }

        /// <summary>The one way through: staked or not. Staked, the metal flares first.</summary>
        void Enter()
        {
            if (_leaveAt >= 0f) return;
            _leaveAt = Time.unscaledTime + (_picked != null ? 0.6f : 0f);
            _flareAt = Time.unscaledTime;
        }

        float _flareAt = -10f;

        /// <summary>The tablets rise; the metal pours into the rim and the sign, then along the line; the sheen sweeps.</summary>
        void AnimateTablets(float t)
        {
            if (_tablets == null) return;
            var col = Metals.Colour(_metal);
            float now = Time.unscaledTime;
            float flare = _picked != null && now - _flareAt < 0.6f ? Mathf.Sin(Mathf.Clamp01((now - _flareAt) / 0.6f) * Mathf.PI * 2f) : 0f;
            var lit = Color.Lerp(col, Color.white, Mathf.Abs(flare) * 0.7f);
            for (int i = 0; i < _tablets.Count; i++)
            {
                var tb = _tablets[i];
                float d = i * 0.12f;
                float rise = Mathf.Clamp01((t - d) / RS.TabletRiseSeconds);
                float e = 1f - (1f - rise) * (1f - rise) * (1f - rise);
                tb.Group.alpha = e;
                tb.Body.anchoredPosition = new Vector2(0f, -(1f - e) * tb.Body.rect.height * 0.4f);
                float p0 = RS.PourDelaySeconds + d;
                tb.Rim.fillAmount = Mathf.Clamp01((t - p0 - 0.15f) / (RS.RimPourSeconds * 2.4f));
                tb.Sign.fillAmount = Mathf.Clamp01((t - p0) / RS.RimPourSeconds);
                float line = Mathf.Clamp01((t - p0 - 0.33f) / RS.LinePourSeconds);
                tb.LineL.fillAmount = tb.LineR.fillAmount = line * line * (3f - 2f * line);
                // The word sets as the metal reaches it, flaring white and cooling to the metal.
                float set = Mathf.Clamp01((t - p0 - 0.3f) / 0.6f);
                var wc = Color.Lerp(Color.white, lit, set);
                wc.a = set * (tb.Risk || _picked != null ? 1f : 0.45f);
                tb.Word.color = wc;
                tb.Rim.color = tb.Sign.color = tb.LineL.color = tb.LineR.color = lit;
                float sweep = Mathf.Repeat((now - _t0 + i * RS.SheenSeconds * 0.5f) / RS.SheenSeconds, 1f);
                tb.Streak.enabled = t > p0 + 0.5f;
                tb.Streak.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(1.4f, -1.4f, sweep) * tb.Body.rect.width, 0f);
                if (tb.Risk)
                {
                    float pop = Mathf.Clamp01((now - _popAt) / 0.38f);
                    tb.Slot.localScale = Vector3.one * (pop < 1f ? Mathf.Lerp(1.35f, 1f, 1f - (1f - pop) * (1f - pop)) : 1f);
                    // The empty slot breathes in coral until something is staked.
                    tb.Edge.color = _picked == null
                        ? Color.Lerp(new Color(Coral.r, Coral.g, Coral.b, 0.55f), Coral, 0.5f + 0.5f * Mathf.Sin(now * Mathf.PI * 2f / 1.8f))
                        : WellEdge;
                }
            }
        }

        /// <summary>The motes spiral in and shrink as they are drawn to the middle; the halo breathes.
        /// On unscaled time - the screen holds the pause.</summary>
        void AnimateVoid()
        {
            if (_moteList == null) return;
            float now = Time.unscaledTime;
            foreach (var (rect, img, angle, radius, period, phase) in _moteList)
            {
                float k = Mathf.Repeat((now + phase) / period, 1f);
                float e = k * k * (1.6f - 0.6f * k);   // slow at the rim, quickening inward
                float a = (angle + 200f * e) * Mathf.Deg2Rad;
                rect.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * (1f - e);
                rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, e);
                var c = img.color; c.a = Mathf.Clamp01(k / 0.12f); img.color = c;
            }
            if (_halo != null)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(now * Mathf.PI * 2f / 3.2f);
                _halo.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 0.7f, breath));
                _halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, breath);
            }
        }

        void Finish(MintedGearRecord chosen)
        {
            var go = _onChoose;
            bool insured = chosen != null && _insured;
            Close();
            go?.Invoke(chosen, insured);
        }
    }
}
