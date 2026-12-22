using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Convergence.Core;
using Convergence.Player;

namespace Convergence.UI
{
    /// <summary>
    /// In-run HUD - MINIMAL since 2026-12-20 (the user's picks over three mock rounds, ui1-ui3): everything the
    /// player tracks is one corner cluster (<see cref="HudCluster"/>: the element's seal, armour, health, the phial,
    /// the weapon art), bottom left on keys and pad and top left under the touch overlay; FLOOR at top right; the
    /// boss bar at top centre. No controls line (the pause screen has it: <see cref="ControlsHint"/>), no enemy count
    /// (the last two enemies off screen get an arrow at the edge instead), no armour line (the run sheet's header).
    /// The bottom-centre seal with its crescents and the rotation wheel are retired; their pictures live on in the
    /// cluster.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        PlayerController _player;

        HudCluster _cluster;
        Text _waveText;

        System.Func<float> _armorCondition;

        /// <summary>
        /// Weapon condition is deliberately not a parameter any more: weapon degradation is
        /// switched off (see <c>Durability</c>) and may return as a different mechanic, so the
        /// HUD should not keep a hook for it that silently reports a constant.
        ///
        /// <paramref name="damageMultiplier"/> is the REAL, live incoming-damage multiplier
        /// (wear penalty x Resilience), read rather than recomputed here - the label used to
        /// reconstruct this number from the condition fraction alone, using a copy of the wear
        /// penalty's own formula that had drifted from the real one it was supposed to describe.
        /// </summary>
        public void SetWearSource(System.Func<float> armor) => _armorCondition = armor;

        /// <summary>The enemies alive, for the edge arrows (GameBootstrap's list, read each frame).</summary>
        public void SetEnemySource(System.Func<List<Enemies.EnemyController>> alive) => _enemies = alive;

        System.Func<List<Enemies.EnemyController>> _enemies;

        /// <summary>The OATHS' line (GameBootstrap.OathLine): sworn oaths and their progress, under the
        /// floor panel. Null hides it.</summary>
        public void SetOathSource(System.Func<string> line) => _oathLine = line;

        System.Func<string> _oathLine;
        Text _oath;
        string _oathShown;

        void TickOath()
        {
            string line = _oathLine?.Invoke();
            if (line == _oathShown) return;
            _oathShown = line;
            if (_oath == null && line != null && _root != null)
            {
                var rt = UiKit.Rect(_root.transform as RectTransform, "oaths", new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-760f, -128f), new Vector2(-380f, -96f));
                _oath = UiKit.Label(rt, "", 18, new Color(0.92f, 0.62f, 0.55f), TextAnchor.MiddleRight);
                UiKit.Legible(_oath);
            }
            if (_oath == null) return;
            _oath.gameObject.SetActive(line != null);
            if (line != null) UiKit.SetText(_oath, line);
        }

        GameObject _root;

        /// <summary>
        /// Everything this HUD creates goes under one root that the component owns, so destroying
        /// the component takes the UI with it. Parenting straight onto the canvas leaked a whole
        /// HUD per run - invisible while the opaque select screen covered it, but they stacked up
        /// and drew over each other the moment anything showed through.
        /// </summary>
        void OnDestroy()
        {
            if (_root) Destroy(_root);
        }

        /// <summary>The element seal (the meter) on screen, for the full meter's hint.</summary>
        public Vector2? SealScreen => _cluster != null ? _cluster.SealScreen : (Vector2?)null;

        public void Build(PlayerController player, Transform canvasRoot)
        {
            _root = new GameObject("HudRoot", typeof(RectTransform));
            _root.transform.SetParent(canvasRoot, false);
            var rootRt = (RectTransform)_root.transform;
            rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;
            var canvas = _root.transform;

            _player = player;

            // ---------- the corner cluster: the seal, armour, health, the phial, the art ----------
            // Bottom left on keys and pad, top left under the touch overlay (Place).
            _clusterRt = UiKit.Rect(canvas, "cluster", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _cluster = HudCluster.Build(_clusterRt, player);

            // ---------- the hourglass (the Short Descent's run clock) ----------
            // Top left on keys and pad; top centre under the touch overlay, where the cluster takes the top left.
            // It shows itself only when it has something to say (UI.Hourglass).
            _glassRt = UiKit.Rect(canvas, "hourglass", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(70, -260), new Vector2(370, -40));
            Hourglass.Build(_glassRt);

            // ---------- the floor, top right ----------
            // Left of GEAR and MENU while the touch overlay shows them; in the corner otherwise.
            _waveRt = UiKit.Rect(canvas, "wave", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-768, -80), new Vector2(-380, -26));
            _waveText = UiKit.Label(_waveRt, "", 24, new Color(0.8f, 0.83f, 0.9f), TextAnchor.UpperRight);
            UiKit.Legible(_waveText);

            // What the controls line said now lives on the pause screen (ControlsHint).
            ArtButtonLive = player != null && player.DepthActive;
            Place();
        }

        /// <summary>Whether the last HUD built has the weapon art on its own button (the combat depth prototype's
        /// greatsword) - for the controls line the pause screen shows.</summary>
        public static bool ArtButtonLive;

        /// <summary>
        /// THE CONTROLS LINE, for the pause screen (the user's pick, 2026-12-20: the run's screen no longer carries
        /// it): every action and its key, per device - keys, touch, pad.
        /// </summary>
        public static Text ControlsHint(RectTransform rt, int size, Color colour)
        {
            bool art = ArtButtonLive;
            return UiKit.Legible(UiKit.Hint(rt,
                art ? "WASD move    -    LMB / SPACE attack (hold: heavy)    -    RMB weapon art    -    SHIFT / E element ability    -    [Q] guard    -    [F] phial    -    [TAB] lock on    -    [C] loadout"
                    : "WASD move    -    LMB / SPACE attack    -    RMB / E element ability    -    [Q] guard    -    [F] phial    -    [TAB] lock on    -    [C] loadout",
                art ? "stick to move    -    ATTACK (hold: heavy)    -    ART    -    ABILITY    -    GUARD    -    PHIAL"
                    : "stick to move    -    ATTACK    -    ABILITY    -    GUARD    -    PHIAL",
                size, colour, TextAnchor.MiddleCenter,
                GamepadGlyphs.Move + " move    -    " + GamepadGlyphs.Attack + " attack    -    "
                + (art ? GamepadGlyphs.Art + " weapon art    -    " : "")
                + GamepadGlyphs.Release + " element ability    -    " + GamepadGlyphs.Guard + " guard    -    "
                + GamepadGlyphs.Phial + " phial    -    " + GamepadGlyphs.Interact + " use    -    " + GamepadGlyphs.Inventory + " loot"));
        }

        /// <summary>
        /// The boss bar, and it says TWO things rather than one.
        ///
        /// Health is the obvious half. The other half is whether the boss can currently be HIT,
        /// which for a fight built around one narrow window is the more urgent question - a player
        /// swinging at an immune boss is not making a mistake about damage, they are making one
        /// about timing, and nothing else on screen tells them. The bar dims and names the
        /// movement while it is shut.
        ///
        /// Pass a negative fraction to hide it. Built lazily so an ordinary floor pays nothing.
        /// </summary>
        public void SetBoss(float fraction01, string bossName, string movement, bool enraged, bool immune)
        {
            if (fraction01 < 0f)
            {
                if (_bossRoot != null) _bossRoot.gameObject.SetActive(false);
                return;
            }

            if (_bossRoot == null) BuildBossBar();
            _bossRoot.gameObject.SetActive(true);

            UiKit.SetFill(_bossFill, Mathf.Clamp01(fraction01));
            var tint = enraged ? new Color(1f, 0.35f, 0.30f) : new Color(0.55f, 0.65f, 1f);
            _bossFill.color = immune ? tint * 0.55f : new Color(1f, 0.92f, 0.55f);

            // The name in the title face, the state beside it in the caps face - a Text has one
            // font, so they are two labels on the one row.
            _bossName.text = bossName;
            _bossState.text = immune ? (enraged ? $"ENRAGED  ·  {movement}" : movement) : "OPEN";
            _bossState.color = immune ? new Color(0.62f, 0.66f, 0.74f) : new Color(1f, 0.92f, 0.55f);
        }

        RectTransform _bossRoot;
        Image _bossFill;
        Text _bossName, _bossState;

        /// <summary>
        /// Parts with their own bars, a row under the boss bar (Darwin's spear, shield and helmet - each broken where
        /// you hit it). <paramref name="n"/> 0 hides the row. Built lazily with the bar.
        /// </summary>
        public void SetBossParts(int n)
        {
            if (_bossRoot == null) { if (n <= 0) return; BuildBossBar(); }
            if (n > 0 && _partRoot == null) BuildParts();
            if (_partRoot == null) return;
            for (int i = 0; i < _partRoot.Length; i++) _partRoot[i].gameObject.SetActive(i < n);
        }

        /// <summary>One part's bar: its name, and how much is left (0 = broken: the name reads BROKEN, dimmed).</summary>
        public void SetBossPart(int i, string name, float fill)
        {
            if (_partRoot == null || i < 0 || i >= _partRoot.Length) return;
            UiKit.SetFill(_partFill[i], Mathf.Clamp01(fill));
            bool broken = fill <= 0f;
            string text = broken ? name + "  ·  BROKEN" : name;
            if (_partName[i].text != text) _partName[i].text = text;
            _partName[i].color = broken ? new Color(0.45f, 0.44f, 0.42f) : new Color(0.82f, 0.78f, 0.7f);
        }

        RectTransform[] _partRoot;
        Image[] _partFill;
        Text[] _partName;

        void BuildParts()
        {
            const int N = 3;
            _partRoot = new RectTransform[N]; _partFill = new Image[N]; _partName = new Text[N];
            for (int i = 0; i < N; i++)
            {
                var rt = UiKit.Rect(_bossRoot, "part" + i, new Vector2(i / (float)N, 0f), new Vector2((i + 1) / (float)N, 0f),
                    new Vector2(i == 0 ? 0f : 6f, -40f), new Vector2(i == N - 1 ? 0f : -6f, -6f));
                var barRt = UiKit.Rect(rt, "bar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 7));
                _partFill[i] = UiKit.Bar(barRt, new Color(0.70f, 0.58f, 0.34f), new Color(0.10f, 0.10f, 0.14f, 0.9f));
                var lbl = UiKit.Rect(rt, "lbl", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 9), new Vector2(0, 0));
                _partName[i] = UiKit.Label(lbl, "", 13, new Color(0.82f, 0.78f, 0.7f), TextAnchor.LowerLeft);
                _partName[i].font = UiKit.Caps;
                _partName[i].fontSize = Mathf.RoundToInt(13 * UiKit.CapsScale);
                UiKit.Legible(_partName[i]);
                _partRoot[i] = rt;
            }
        }

        void BuildBossBar()
        {
            _bossRoot = UiKit.Rect(_root.transform as RectTransform, "boss",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-360f, -96f), new Vector2(360f, -40f));

            var barRt = UiKit.Rect(_bossRoot, "bar", new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(0, 0), new Vector2(0, 18));
            _bossFill = UiKit.Bar(barRt, new Color(0.55f, 0.65f, 1f), new Color(0.10f, 0.10f, 0.14f, 0.9f));

            var lblRt = UiKit.Rect(_bossRoot, "lbl", new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(0, 20), new Vector2(0, 0));
            _bossName = UiKit.Label(lblRt, "", 30, new Color(0.95f, 0.92f, 0.85f), TextAnchor.LowerLeft);
            _bossName.font = UiKit.Title;
            UiKit.Legible(_bossName);
            _bossState = UiKit.Label(lblRt, "", 16, new Color(0.62f, 0.66f, 0.74f), TextAnchor.LowerRight);
            _bossState.font = UiKit.Caps;
            _bossState.fontSize = Mathf.RoundToInt(16 * UiKit.CapsScale);
            UiKit.Legible(_bossState);
        }

        /// <summary>
        /// A short banner for something the player just gained. Fades on its own.
        ///
        /// Deliberately not a queue: two of these in the same second would be a notification
        /// system, and there is exactly one thing in the game that uses it.
        /// </summary>
        public void Flash(string text)
        {
            if (_flashLabel == null)
            {
                var rt = UiKit.Rect(_root.transform as RectTransform, "flash",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(-320f, 168f), new Vector2(320f, 216f));
                _flashLabel = UiKit.Label(rt, "", 26, new Color(0.80f, 0.72f, 1f), TextAnchor.MiddleCenter);
                UiKit.Legible(_flashLabel);
            }
            _flashLabel.gameObject.SetActive(true);
            _flashLabel.text = text;
            _flashUntil = Time.unscaledTime + 2.2f;
        }

        Text _flashLabel;
        float _flashUntil;

        void TickFlash()
        {
            if (_flashLabel == null || !_flashLabel.gameObject.activeSelf) return;
            float left = _flashUntil - Time.unscaledTime;
            if (left <= 0f) { _flashLabel.gameObject.SetActive(false); return; }
            var c = _flashLabel.color;
            _flashLabel.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(left / 0.6f));
        }

        /// <summary>The "a Rift is open" call to action. Built lazily; hidden by default.</summary>
        public void SetRiftPrompt(bool on)
        {
            if (!on)
            {
                if (_riftPrompt != null) _riftPrompt.gameObject.SetActive(false);
                return;
            }
            if (_riftPrompt == null)
            {
                var rt = UiKit.Rect(_root.transform as RectTransform, "rift",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(-320f, 96f), new Vector2(320f, 148f));
                _riftPrompt = UiKit.Hint(rt, "A RIFT HAS OPENED   -   [ E ] at the tear to leave",
                    "A RIFT HAS OPENED   -   INTERACT at the tear to leave", 24,
                    new Color(0.80f, 0.72f, 1f));
            }
            _riftPrompt.gameObject.SetActive(true);
        }

        Text _riftPrompt;

        /// <summary>
        /// A dormant Red Rift's call to action: its seal is broken only when the player chooses to.
        /// Shares the open Rift prompt's spot - the two never show at once, since this one is only
        /// up while the tear is shut and its guard has not been called.
        /// </summary>
        public void SetRedRiftPrompt(bool on)
        {
            if (!on)
            {
                if (_redRiftPrompt != null) _redRiftPrompt.gameObject.SetActive(false);
                return;
            }
            if (_redRiftPrompt == null)
            {
                var rt = UiKit.Rect(_root.transform as RectTransform, "redrift",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(-320f, 96f), new Vector2(320f, 148f));
                _redRiftPrompt = UiKit.Hint(rt, "A RED RIFT   -   [ E ] at the tear to break its seal",
                    "A RED RIFT   -   INTERACT at the tear to break its seal", 24,
                    new Color(1f, 0.55f, 0.42f));
            }
            _redRiftPrompt.gameObject.SetActive(true);
        }

        Text _redRiftPrompt;

        /// <summary>
        /// The Collapsing Rift's countdown, in exact seconds - the player is owed the real number
        /// for a check this tight. Negative hides it. Shares the prompt's spot: the two never show
        /// at once, since the prompt only appears once the Rift has stabilised.
        /// </summary>
        public void SetRiftTimer(float seconds)
        {
            if (seconds < 0f)
            {
                if (_riftTimer != null) _riftTimer.gameObject.SetActive(false);
                return;
            }
            if (_riftTimer == null)
            {
                var rt = UiKit.Rect(_root.transform as RectTransform, "rift-timer",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(-360f, 96f), new Vector2(360f, 148f));
                _riftTimer = UiKit.Label(rt, "", 26, new Color(0.80f, 0.72f, 1f), TextAnchor.MiddleCenter);
                UiKit.Legible(_riftTimer);
            }
            if (!_riftTimer.gameObject.activeSelf) _riftTimer.gameObject.SetActive(true);
            bool urgent = seconds < Core.Tuning.CollapsingRift.UrgentSeconds;
            UiKit.SetText(_riftTimer, $"THE RIFT IS COLLAPSING   {seconds:0.0}s   -   clear the floor");
            UiKit.SetColor(_riftTimer, urgent ? new Color(1f, 0.52f, 0.42f) : new Color(0.80f, 0.72f, 1f));
        }

        Text _riftTimer;

        /// <summary>
        /// A puzzle's clock (the labyrinth's), as M:SS in the puzzle panel's lower half - never
        /// below it, where the screen-centred player's head is. Large, since the
        /// close view leaves the player nothing else to judge time by. Turns red and grows under
        /// Tuning.Puzzle.MazeUrgentSeconds. Negative hides it. Rewritten only when the shown
        /// second changes.
        /// </summary>
        public void SetCountdown(float seconds)
        {
            if (seconds < 0f)
            {
                if (_countdown != null) _countdown.gameObject.SetActive(false);
                _countdownShown = -1;
                return;
            }
            if (_countdown == null)
            {
                var rt = UiKit.Rect(_root.transform as RectTransform, "puzzle-countdown",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-200f, -322f), new Vector2(200f, -236f));
                _countdown = UiKit.Label(rt, "", 64, new Color(0.95f, 0.85f, 0.60f), TextAnchor.MiddleCenter);
                UiKit.Legible(_countdown);
            }
            if (!_countdown.gameObject.activeSelf) _countdown.gameObject.SetActive(true);
            int s = Mathf.CeilToInt(seconds);
            if (s == _countdownShown) return;
            _countdownShown = s;
            bool urgent = seconds < Core.Tuning.Puzzle.MazeUrgentSeconds;
            UiKit.SetText(_countdown, $"{s / 60}:{s % 60:00}");
            UiKit.SetColor(_countdown, urgent ? new Color(1f, 0.42f, 0.34f) : new Color(0.95f, 0.85f, 0.60f));
            _countdown.fontSize = urgent ? 76 : 64;
        }

        Text _countdown;
        int _countdownShown = -1;

        /// <summary>
        /// A puzzle floor's instructions, top centre: the puzzle's name and its live state
        /// (clues, steps left, progress). Null hides it. Text is only rewritten when it changes,
        /// since the puzzle is polled every frame.
        /// </summary>
        public void SetPuzzle(string title, string body)
        {
            if (title == null)
            {
                if (_puzzlePanel != null) _puzzlePanel.gameObject.SetActive(false);
                return;
            }
            if (_puzzlePanel == null)
            {
                _puzzlePanel = UiKit.Panel(_root.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-440f, -330f), new Vector2(440f, -96f), new Color(0.04f, 0.04f, 0.07f, 0.72f));
                _puzzleTitle = UiKit.Label(UiKit.Rect(_puzzlePanel, "t", new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(20f, -46f), new Vector2(-20f, -10f)),
                    "", 26, new Color(0.95f, 0.85f, 0.60f), TextAnchor.MiddleCenter);
                _puzzleBody = UiKit.Label(UiKit.Rect(_puzzlePanel, "b", Vector2.zero, Vector2.one,
                    new Vector2(24f, 12f), new Vector2(-24f, -50f)),
                    "", 19, new Color(0.82f, 0.82f, 0.88f), TextAnchor.UpperCenter);
                _puzzleBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            if (!_puzzlePanel.gameObject.activeSelf) _puzzlePanel.gameObject.SetActive(true);
            if (_puzzleTitle.text != title) UiKit.SetText(_puzzleTitle, title);
            if (_puzzleBody.text != body) UiKit.SetText(_puzzleBody, body);
        }

        RectTransform _puzzlePanel;
        Text _puzzleTitle, _puzzleBody;

        // ---------------------------------------------------------------- placement

        RectTransform _clusterRt, _glassRt, _waveRt;

        /// <summary>The cluster's corner gap, and the floor line's right edge with the pills up and without.</summary>
        static readonly Vector2 ClusterInset = new(36f, 30f);
        const float WaveRightPills = -380f, WaveRightBare = -40f;

        /// <summary>
        /// Where the cluster, the floor line and the hourglass sit, read every frame: the device in hand can change at
        /// any moment. Under the touch overlay the cluster goes top left (the left thumb's stick zone is the bottom
        /// left), the hourglass top centre under the boss bar's band, and the floor line steps left of GEAR and MENU.
        /// </summary>
        void Place()
        {
            if (_clusterRt == null) return;
            bool touch = Controls.OverlayTouch;
            var corner = touch ? new Vector2(0f, 1f) : Vector2.zero;
            _clusterRt.anchorMin = _clusterRt.anchorMax = _clusterRt.pivot = corner;
            _clusterRt.anchoredPosition = touch ? new Vector2(ClusterInset.x, -ClusterInset.y) : ClusterInset;

            if (_glassRt != null)
            {
                var a = touch ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);
                _glassRt.anchorMin = _glassRt.anchorMax = a;
                _glassRt.offsetMin = touch ? new Vector2(-150, -330) : new Vector2(70, -260);
                _glassRt.offsetMax = touch ? new Vector2(150, -110) : new Vector2(370, -40);
            }
            if (_waveRt != null)
            {
                float right = touch ? WaveRightPills : WaveRightBare;
                _waveRt.offsetMin = new Vector2(right - 388f, -80f);
                _waveRt.offsetMax = new Vector2(right, -26f);
            }
        }

        void LateUpdate() => Place();

        /// <summary>The floor line: FLOOR alone (the user's pick, 2026-12-20 - the enemy count went, the last two off
        /// screen get an edge arrow), and the gear left on the floor while there is any: the door leaves it behind.
        /// Kills and the mastery XP earned are on the run sheet.</summary>
        public void SetFloorInfo(int floor, int alive, int kills, int gearOnFloor = 0)
        {
            _alive = alive;
            if (!_waveText) return;
            string gearLine = gearOnFloor > 0 ? $"\n{gearOnFloor} gear on the floor" : "";
            string text = $"FLOOR {floor}{gearLine}";
            if (_waveText.text != text) _waveText.text = text;
        }

        int _alive;

        void Update()
        {
            // Ticked BEFORE the early return: a banner fires on a kill, and the player being dead
            // or mid-transition is exactly when the return below trips - so a flash left behind
            // that way would hang on screen until something else happened to clear it.
            TickFlash();

            if (_player == null || _player.Resource == null) return;
            TickOath();

            var hp = _player.Health;
            if (hp && _cluster != null)
                _cluster.Tick(hp.Current, hp.Max,
                    _armorCondition != null ? _armorCondition() : 1f,
                    _player.Resource != null && Core.Tuning.Alchemy.On ? _player.Resource.Arsenal.Toll : 0f,
                    _alive);
            TickArrows();
        }

        // ---------------------------------------------------------------- the edge arrows

        /// <summary>
        /// THE LAST ENEMIES (the user's pick, 2026-12-20: the count went from the corner, so the stragglers point): with
        /// <see cref="ArrowsFrom"/> or fewer alive, each off screen gets a small red arrow at the screen's edge, in its
        /// direction.
        /// </summary>
        const int ArrowsFrom = 2;
        const float ArrowInset = 44f, ArrowTexel = 3f;
        readonly List<Image> _arrows = new();
        static Sprite _arrowSprite;

        void TickArrows()
        {
            var list = _enemies?.Invoke();
            var cam = Camera.main;
            int shown = 0;
            if (list != null && cam != null && _root != null && list.Count > 0 && list.Count <= ArrowsFrom)
            {
                var root = (RectTransform)_root.transform;
                Vector2 half = root.rect.size * 0.5f;
                foreach (var e in list)
                {
                    if (e == null || !e.isActiveAndEnabled) continue;
                    Vector3 vp = cam.WorldToViewportPoint(e.transform.position);
                    if (vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f) continue;
                    var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
                    if (d.sqrMagnitude < 1e-6f) continue;
                    var to = new Vector2(d.x * half.x * 2f, d.y * half.y * 2f);
                    // Out along the direction until the inset edge is met.
                    float sx = (half.x - ArrowInset) / Mathf.Max(1e-3f, Mathf.Abs(to.x));
                    float sy = (half.y - ArrowInset) / Mathf.Max(1e-3f, Mathf.Abs(to.y));
                    var at = to * Mathf.Min(sx, sy);
                    var img = Arrow(shown++);
                    img.rectTransform.anchoredPosition = at;
                    img.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
                }
            }
            for (int i = 0; i < _arrows.Count; i++)
                if (_arrows[i] != null && _arrows[i].gameObject.activeSelf != (i < shown)) _arrows[i].gameObject.SetActive(i < shown);
        }

        Image Arrow(int i)
        {
            while (_arrows.Count <= i)
            {
                var go = new GameObject("edge.arrow", typeof(Image));
                go.transform.SetParent(_root.transform, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = _arrowSprite != null ? _arrowSprite : _arrowSprite = ArrowSprite();
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(13f, 13f) * ArrowTexel;
                _arrows.Add(img);
            }
            if (!_arrows[i].gameObject.activeSelf) _arrows[i].gameObject.SetActive(true);
            return _arrows[i];
        }

        /// <summary>An 11-texel arrow pointing right, red with a dark outline, in a 13-texel square.</summary>
        static Sprite ArrowSprite()
        {
            string[] rows =
            {
                "....X......", "....XX.....", "....XXX....", "....XXXX...", "XXXXXXXXX..", "XXXXXXXXXX.",
                "XXXXXXXXX..", "....XXXX...", "....XXX....", "....XX.....", "....X......",
            };
            const int N = 13;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave, name = "edge.arrow" };
            var px = new Color32[N * N];
            bool On(int x, int y) => x >= 1 && y >= 1 && x <= 11 && y <= 11 && rows[11 - y][x - 1] == 'X';
            var red = new Color32(0xe0, 0x5a, 0x4a, 255);
            var dark = new Color32(0x14, 0x0c, 0x10, 255);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool near = false;
                for (int j = -1; j <= 1 && !near; j++) for (int k = -1; k <= 1; k++) if (On(x + k, y + j)) { near = true; break; }
                px[y * N + x] = On(x, y) ? red : near ? dark : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
