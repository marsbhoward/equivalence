using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Convergence.Art;
using Convergence.Art.Gear;
using Convergence.Chain;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.EditorTools
{
    /// <summary>
    /// The element motion styles (PrimitiveCharacterRig.Style, a prototype) side by side on one real
    /// chain, captured frame by frame for the mock sheet. Play mode, like GearSheet. Every figure's
    /// behaviours are switched off and stepped HERE on a fixed clock (PrimitiveCharacterRig.DevDt),
    /// so the capture can span several eval calls without the Editor's own frames moving anything:
    ///
    ///     unity command eval --code 'return Convergence.EditorTools.MotionSheet.Setup("sword");'
    ///     unity command eval --code 'return Convergence.EditorTools.MotionSheet.Advance("/tmp/ms", 20);'   (repeat until "done")
    ///     unity command eval --code 'return Convergence.EditorTools.MotionSheet.Teardown();'
    ///
    /// One PNG per frame (1/30 s), every style in one row, today's first.
    /// </summary>
    public static partial class MotionSheet
    {
        const string RootName = "motion-sheet";
        static readonly Vector2 Origin = new(7000f, 5000f);
        static float CellW => _weapon == "heavy" ? 3.4f : _weapon == "ender" ? 3.0f : _weapon == "discender" ? 5.5f : _weapon == "bowender" ? (BowRound == 8 ? 4.4f : BowRound >= 3 ? 5.4f : 7.0f) : 2.6f;
        // The heavy mock's strikes reach into the ground in front: a taller cell, set lower.
        static bool Wide => _weapon == "heavy" || _weapon == "ender" || _weapon == "discender" || _weapon == "bowender";
        static bool Eight => _weapon == "bowender" && BowRound >= 3;   // the bow's eight directions slide up and down too
        static float CellH => Eight && BowRound == 8 ? 6.0f : Eight ? 4.6f : Wide ? 2.4f : 1.9f;
        static float Lift => Eight ? 0.1f : Wide ? 0.05f : 0.3f;
        const float Step = 1f / 120f;
        static float FrameEvery => _weapon == "ender" || _weapon == "discender" || _weapon == "bowender" ? 1f / 60f : 1f / 30f;

        static readonly string[] Armour =
        {
            "tier_hauberk_head", "tier_hauberk_shoulders", "tier_hauberk_torso", "tier_hauberk_gloves",
            "tier_hauberk_belt", "tier_hauberk_legs", "tier_hauberk_boots", "tier_hauberk_back",
        };

        struct Beat { public float At; public System.Action<PrimitiveCharacterRig> Act; public bool Styled; }

        static readonly List<PrimitiveCharacterRig> _rigs = new();
        static readonly List<(MonoBehaviour b, MethodInfo up, MethodInfo late)> _ticks = new();
        static List<Beat> _plan;
        static float _t, _nextFrame, _length;
        static int _frame, _beat;
        static string _weapon;

        /// <param name="final">The picks as built: five figures - today, then Fire, Water, Earth and
        /// Air, each with its element's motion style (SetArtElement) and its picture on the weapon
        /// (Combat.ElementArtFx, at full meter). Otherwise the mock round's thirteen styles.</param>
        public static string Setup(string weapon, bool final = false, bool perfect = false)
        {
            Teardown();
            _weapon = weapon;
            _final = final;
            _perfect = perfect;
            var root = new GameObject(RootName);
            string weaponId = weapon switch { "disc" or "discender" => "tier_hauberk_disc", "bow" or "bowender" => "tier_hauberk_bow", _ => "tier_hauberk_greatsword" };
            int n = weapon == "ender" ? Enders.Length : weapon == "discender" ? DiscEnders.Length : weapon == "bowender" ? BowEnders.Length : weapon == "heavy" ? HeavyPairs.GetLength(0) : final ? 1 + Elements.Length : PrimitiveCharacterRig.MotionStyleNames.Length;
            for (int s = 0; s < n; s++)
            {
                var go = new GameObject($"style.{s}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(Origin.x + s * CellW, Origin.y, 0f);
                var rig = CharacterRigFactory.Build(go, ElementType.Fire, 0);
                rig.SetAppearance(new Appearance());
                var loadout = new Loadout();
                foreach (var id in Armour) { var it = GearCatalog.Get(id); if (it != null) loadout.Set(it.Slot, it.ItemId); }
                var w = GearCatalog.Get(weaponId); if (w != null) loadout.Set(w.Slot, w.ItemId);
                rig.Apply(loadout);
                // What CharacterRigFactory.Paint adds for a bow: the quiver and its arrow, and the
                // stringless picture with the nocks, so the string draws back to the arrow.
                rig.SetVialCount(0);
                var (quiver, arrow) = DemoGear.BowKit(w);
                rig.SetQuiver(quiver, arrow);
                bool strung = w != null && w.Class == WeaponClass.Bow && w.BowStringless != null;
                rig.SetBowString(strung ? w.BowStringless : null, strung ? w.BowNockTop : Vector2.zero,
                                 strung ? w.BowNockBottom : Vector2.zero, strung ? w.BowStringColor : Color.black);
                rig.SetContactShadow(true);
                rig.SetFacing(Vector2.right);
                // The heavy mock draws as the arena's player does: the eight views (a turn shows its back and sides).
                if (weapon == "heavy" || weapon == "ender" || weapon == "discender" || weapon == "bowender") { rig.SetAimViews(PrimitiveCharacterRig.DevEightDir); ((PrimitiveCharacterRig)rig).DevTravelOwn = Vector2.right; }
                _rigs.Add((PrimitiveCharacterRig)rig);
            }
            if (weapon == "heavy") MakeRings(root);
            // Every behaviour under the sheet is stepped by hand from here on - scanned again after
            // the first frames, because the rig adds some itself (the cape's ClothBend) on its first Update.
            _plan = weapon == "ender" ? EnderPlan() : weapon == "discender" ? DiscEnderPlan() : weapon == "bowender" ? BowEnderPlan() : PlanFor(weapon);
            _t = 0f; _nextFrame = 0f; _frame = 0; _beat = 0;
            PrimitiveCharacterRig.DevDt = Step;
            Scan(root);
            for (int i = 0; i < 6; i++) Tick();
            Scan(root);
            // Settle the cloth and the carry before the chain starts.
            for (int i = 0; i < 84; i++) Tick();
            return $"{n} figures, {_weapon}, {_ticks.Count} behaviours stepped, hold {_hold:F2}s, {_length:F2}s";
        }

        // The real chains, on PlayerController's own timing: an opener and the lead-in at the basic
        // interval, then the finisher. Its hold is the bar's shortfall (BeginStrike's pad): the bar
        // (BarSecondsFor the weight) less the strike's own delay (StrikeDelay) - the whole bar for a
        // plain chop, a sliver for the Cleaver (struck partway into its swing), and NONE for a bow,
        // whose draw outlasts the bar: the bar times the draw, and the loose is the strike. A bow's
        // arrow leaves at the end of the draw (ReleaseArrow, LooseArrow) - the rig holds full draw
        // until then.
        // ---- MOCK round heavy1 (COMBAT-DEPTH.md): one figure per candidate heavy pair. Each plays the
        // HEAVY COMBO (charge, release, charge, release), then the LIGHT COMBO (Crescent, Rise, Crescent)
        // with the first heavy straight after - the mix string. The charge is the motion's first key held
        // by HoldSwingStart; released at the perfect beat (HeavyCharge + half the window).
        // Round heavy3 (the user's pair): a poke, then a full spin into a crash - A the mid-height Drive,
        // B a low lunging poke.
        // heavy3 picks: the Drive, then the spin crash - and the spin crash is also the heavy after a light combo.
        static readonly AttackMotion[,] HeavyPairs =
        {
            { AttackMotion.HeavyDrive, AttackMotion.HeavyCrash },
        };
        /// <summary>Round heavy5: the second heavy's CHARGE is a spin (HeavySpinRise) arriving on the crash's
        /// first key, then held; the release is the crash alone. Seconds into the charge the spin takes.</summary>
        /// <summary>The two-sided wind-ups' check: the light string ends on the backhand (Cut, Rise) and the spin
        /// charge is HeavySpinRiseBack. Set from eval before Setup("heavy").</summary>
        public static bool SpinBackhand;
        static bool _spinBack;
                const float SpinRiseSeconds = 0.50f;
        /// <summary>A small REAL step with each strike (the user: "a bit", never dash-like), units, per pair.</summary>
        static readonly float[,] HeavyTravel = { { 0.40f, 0.30f, 0.22f } };   // [2]: the step into the spin
        const float TravelSeconds = 0.22f;
        static readonly List<(float t0, int k)> _moves = new();
        static float _moveReset;
        static readonly List<Vector3> _homes = new();
        /// <summary>Seconds to full charge, the perfect window after it, and a heavy swing's length (mock).</summary>
        public const float HeavyCharge = 0.55f, HeavyWindow = 0.10f, HeavySwing = 1.0f;
        /// <summary>When each charge started (seconds into the plan) - the page's overlay reads them.</summary>
        public static readonly List<float> HeavyChargeStarts = new();

        // The heavy's CHARGE PICTURE (mock): a ring on the ground round the feet closing in on a fixed
        // inner mark over the charge; when it meets the mark it turns white for the perfect window.
        // Distinct from the art's timing arc (beside the figure, filling upward).
        static readonly List<(SpriteRenderer ring, SpriteRenderer mark)> _rings = new();
        const float RingFrom = 0.95f, RingTo = 0.34f, FeetDrop = 0.43f;
        static Sprite _ringThin, _ringThick;

        static Sprite RingSprite(int thick)
        {
            const int N = 96; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - N / 2f) * (x + 0.5f - N / 2f) + (y + 0.5f - N / 2f) * (y + 0.5f - N / 2f));
                px[y * N + x] = d <= N / 2f && d > N / 2f - thick ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);   // one unit across
        }

        static void MakeRings(GameObject root)
        {
            _rings.Clear();
            _ringThin ??= RingSprite(3); _ringThick ??= RingSprite(6);
            foreach (var rig in _rigs)
            {
                SpriteRenderer Make(string name, int order)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(root.transform, true);
                    go.transform.position = rig.transform.position + Vector3.down * FeetDrop;
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _ringThin; sr.sortingOrder = order; sr.enabled = false;
                    return sr;
                }
                _rings.Add((Make("charge-ring", 2), Make("charge-mark", 1)));
            }
        }

        static void TickTravel()
        {
            if (_homes.Count != _rigs.Count) { _homes.Clear(); foreach (var r in _rigs) _homes.Add(r.transform.position + Vector3.left * 0.35f); }
            for (int i = 0; i < _rigs.Count; i++)
            {
                float off = 0f;
                foreach (var (t0, k) in _moves)
                {
                    if (_moveReset >= 0f && _t >= _moveReset && t0 < _moveReset) continue;
                    float u = Mathf.Clamp01((_t - t0) / TravelSeconds);
                    off += HeavyTravel[i, k] * u * u * (3f - 2f * u);
                }
                _rigs[i].transform.position = _homes[i] + Vector3.right * off;
                var (ring, mark) = _rings.Count > i ? _rings[i] : (null, null);
                if (ring != null) { var feet = _rigs[i].transform.position + Vector3.down * FeetDrop; ring.transform.position = feet; mark.transform.position = feet; }
            }
        }

        static void TickRings()
        {
            float hold = HeavyCharge + HeavyWindow * 0.5f, p = -1f;
            foreach (var s0 in HeavyChargeStarts) if (_t >= s0 && _t < s0 + hold) p = (_t - s0) / HeavyCharge;
            foreach (var (ring, mark) in _rings)
            {
                bool on = p >= 0f;
                ring.enabled = mark.enabled = on;
                if (!on) continue;
                bool perfect = p >= 1f;
                float r = Mathf.Lerp(RingFrom, RingTo, Mathf.Clamp01(p)) * 2f;
                ring.transform.localScale = new Vector3(r, r * 0.5f, 1f);
                ring.sprite = perfect ? _ringThick : _ringThin;
                ring.color = perfect ? Color.white : new Color(0.91f, 0.71f, 0.25f, 0.95f);
                mark.transform.localScale = new Vector3(RingTo * 2f, RingTo, 1f);
                mark.color = new Color(1f, 1f, 1f, perfect ? 0f : 0.35f);
            }
        }

        static List<Beat> HeavyPlan()
        {
            const float basic = 0.5f;
            var p = new List<Beat>();
            HeavyChargeStarts.Clear();
            void At(float t, System.Action<PrimitiveCharacterRig> a) => p.Add(new Beat { At = t, Act = a });
            AttackMotion Pick(PrimitiveCharacterRig r, int k) => HeavyPairs[Mathf.Max(0, _rigs.IndexOf(r)), k];
            float hold = HeavyCharge + HeavyWindow * 0.5f, t = 0f;
            _moves.Clear(); _moveReset = -1f;
            void Heavy(int k)
            {
                _moves.Add((t + hold, k));
                HeavyChargeStarts.Add(t);
                if (k == 1)
                {
                    _moves.Add((t, 2));   // heavy7: the step INTO the spin
                    var spin = _spinBack ? AttackMotion.HeavySpinRiseBack : AttackMotion.HeavySpinRise;
                    At(t, r => { r.SetSwingHop(0f); r.PlayAttack(spin, 0.55f, false); });
                    At(t + SpinRiseSeconds, r => r.HoldSwingStart(Pick(r, k), false, hold - SpinRiseSeconds));
                }
                else At(t, r => { r.SetSwingHop(0f); r.HoldSwingStart(Pick(r, k), false, hold); });
                At(t + hold, r => r.PlayAttack(Pick(r, k), HeavySwing, false));
                t += hold + HeavySwing;
            }
            _spinBack = false;
            Heavy(0); Heavy(1);
            t += 0.5f;
            _moveReset = t;   // the figures step back to their marks before the light combo (a mock cut)
            At(t, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.CrescentCut, basic, false); }); t += basic;
            At(t, r => r.PlayAttack(AttackMotion.CrescentRise, basic, true)); t += basic;
            if (!SpinBackhand) { At(t, r => r.PlayAttack(AttackMotion.CrescentCut, basic, false)); t += basic; }
            _spinBack = SpinBackhand;   // the backhand wind-up: two lights ending behind, then the spin
            Heavy(1);   // after a light combo the heavy is the pair's SECOND (the user, heavy3: the spin crash)
            _length = t + 0.45f;
            _hold = hold; _strikeIn = hold;
            return p;
        }

        static List<Beat> PlanFor(string weapon)
        {
            if (weapon == "heavy") return HeavyPlan();
            const float basic = 0.5f;   // BaseInterval / GlobalTempo, near enough
            var p = new List<Beat>();
            void At(float t, System.Action<PrimitiveCharacterRig> a, bool styled = false) => p.Add(new Beat { At = t, Act = a, Styled = styled });
            AttackMotion open, lead, fin; float openHop, delay, finLength, finHop; FinisherWeight weight;
            bool bow = weapon == "bow";
            switch (weapon)
            {
                case "disc":   // Heavy Cleaver on the default melee pair
                    open = AttackMotion.DiscChop; openHop = 0.12f; lead = AttackMotion.DiscWindUp;
                    fin = AttackMotion.DiscCleaverChop; weight = FinisherWeight.Heavy; finLength = basic * 2.5f; finHop = 0f;
                    delay = _rigs[0].StrikeDrawnSeconds(fin, finLength);
                    break;
                case "bow":    // Broadhead: a shot, the roll onto the knee, the kneeling draw
                    open = AttackMotion.Draw; openHop = 0f; lead = AttackMotion.BowKneelRoll;
                    fin = AttackMotion.KneelDraw; weight = FinisherWeight.Medium; finLength = basic * 1.5f; finHop = 0f;
                    delay = AttackMotions.SwingSeconds(finLength);
                    break;
                default:       // Overhand: Chop, Rise, the Overhand chop with its hop
                    open = AttackMotion.Chop; openHop = 0f; lead = AttackMotion.Rise;
                    fin = AttackMotion.Chop; weight = FinisherWeight.Medium; finLength = basic * 1.5f; finHop = 0.52f;
                    delay = 0f;
                    break;
            }
            float hold = Mathf.Max(0f, Tuning.StrikeTiming.BarSecondsFor(weight) - delay);
            _hold = hold;
            _strikeIn = hold + delay;
            At(0f, r => { r.SetSwingHop(openHop); r.PlayAttack(open, basic, false); });
            if (bow) At(AttackMotions.SwingSeconds(basic), r => r.LooseArrow());
            At(basic, r => { r.SetSwingHop(0f); r.PlayAttack(lead, basic, true); });
            float f = basic * 2f;
            if (hold > 0f)
            {
                At(f, r => { r.SetSwingHop(0f); r.HoldSwingStart(fin, false, hold); }, styled: true);
                At(f + hold, r => { r.SetSwingHop(finHop); r.PlayAttack(fin, finLength, false); });
            }
            else At(f, r => { r.SetSwingHop(finHop); r.PlayAttack(fin, finLength, false); }, styled: true);
            if (bow) At(f + AttackMotions.SwingSeconds(finLength), r => { if (_final) Release(r, arrow: true); r.LooseArrow(); });
            // The Cleaver throws its disc at the strike (ThrownDisc): in final mode a stand-in flies
            // off, so the pictures can be seen to move onto it (ElementArtFx.Adopt).
            if (weapon == "disc") At(f + hold + delay, r => { if (_final) Release(r, arrow: false); });
            _length = f + hold + finLength + 0.45f;
            return p;
        }

        static float _hold, _strikeIn;
        static readonly List<(Transform t, Vector2 v, float until)> _flyers = new();

        /// <summary>A thrown disc or loosed arrow's stand-in: the picture, flown straight on, adopted
        /// by the figure's art the way ThrownDisc / ThrownArrow do.</summary>
        static void Release(PrimitiveCharacterRig rig, bool arrow)
        {
            var from = arrow ? rig.NockedArrow : rig.WeaponRenderer;
            if (from == null) return;
            var go = new GameObject(arrow ? "sheet-arrow" : "sheet-disc");
            go.transform.SetParent(GameObject.Find(RootName).transform, true);
            go.transform.position = from.bounds.center;
            go.transform.localScale = from.transform.lossyScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = from.sprite;
            sr.sortingOrder = SortingOrders.Fx - 1;
            if (!arrow) rig.SetWeaponVisible(false);
            _flyers.Add((go.transform, arrow ? new Vector2(9f, 0f) : new Vector2(2.4f, 0.3f), _t + (arrow ? 0.3f : 0.6f)));
            var feet = rig.transform.parent.Find("sheet-feet");
            if (feet != null) ElementArtFx.Adopt(feet.gameObject, sr, disc: !arrow);
        }

        static bool _final, _perfect;
        static float _perfectAt = -1f;   // final mode with a Perfect: when the bar settles
        static readonly ElementType[] Elements = { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Air };

        /// <summary>A final-mode figure's art: its element's style and its picture (figure 0 is today).</summary>
        static void Arm(int i)
        {
            if (i == 0) return;
            var rig = _rigs[i];
            var cls = _weapon switch { "disc" => WeaponClass.Disc, "bow" => WeaponClass.Bow, _ => WeaponClass.Greatsword };
            rig.SetArtElement(Elements[i - 1], cls);
            // The ground under the figure: the rig's root rides above its feet (PICTURES.md: 0.57 at arena scale).
            var feet = rig.transform.Find("sheet-feet");
            if (feet == null)
            {
                feet = new GameObject("sheet-feet").transform;
                feet.SetParent(rig.transform.parent, false);
                feet.position = rig.transform.position + Vector3.down * (0.57f / Tuning.Player.ArenaVisualScale);
            }
            var fx = ElementArtFx.Begin(feet, () => Vector2.right, rig, Elements[i - 1], cls, _strikeIn, 1f, 1f);
            if (_perfect) _perfectAt = _t + _strikeIn;
            if (fx != null) fx.transform.SetParent(GameObject.Find(RootName).transform, true);
        }

        static void Scan(GameObject root)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var b in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (_ticks.Exists(x => x.b == b)) continue;
                var t = b.GetType();
                var up = t.GetMethod("Update", F, null, System.Type.EmptyTypes, null);
                var late = t.GetMethod("LateUpdate", F, null, System.Type.EmptyTypes, null);
                if (up == null && late == null) continue;
                b.enabled = false;
                _ticks.Add((b, up, late));
            }
        }

        static void Tick()
        {
            if (_weapon == "heavy") { TickTravel(); TickRings(); }
            ElementArtFx.DevClock = 1000f + _t; ElementArtFx.DevDt = Step;
            for (int i = _flyers.Count - 1; i >= 0; i--)
            {
                var (t, v, until) = _flyers[i];
                if (t == null) { _flyers.RemoveAt(i); continue; }
                if (_t > until) { Object.Destroy(t.gameObject); _flyers.RemoveAt(i); continue; }
                t.position += (Vector3)(v * Step);
                if (v.y != 0f) t.Rotate(0f, 0f, -1440f * Step);
            }
            foreach (var (b, up, _) in _ticks) if (b != null && up != null) up.Invoke(b, null);
            foreach (var (b, _, late) in _ticks) if (b != null && late != null) late.Invoke(b, null);
        }

        /// <summary>Run the chain on, capturing up to <paramref name="frames"/> frames.</summary>
        public static string Advance(string dir, int frames = 20, int pxPerTexel = 1)
        {
            if (_plan == null || _rigs.Count == 0) return "run Setup first";
            if (_weapon == "ender") return AdvanceEnder(dir, frames, pxPerTexel);
            if (_weapon == "discender") return AdvanceDiscEnder(dir, frames, pxPerTexel);
            if (_weapon == "bowender") return AdvanceBowEnder(dir, frames, pxPerTexel);
            System.IO.Directory.CreateDirectory(dir);
            PrimitiveCharacterRig.DevDt = Step;
            var root = GameObject.Find(RootName);
            if (root != null) Scan(root);
            int shot = 0;
            while (shot < frames && _t <= _length)
            {
                while (_beat < _plan.Count && _plan[_beat].At <= _t + 1e-5f)
                {
                    var beat = _plan[_beat++];
                    for (int i = 0; i < _rigs.Count; i++)
                    {
                        if (beat.Styled && _final) Arm(i);
                        else if (beat.Styled) _rigs[i].SetMotionStyle(i);
                        beat.Act(_rigs[i]);
                    }
                    var sheet = GameObject.Find(RootName);
                    if (sheet != null) Scan(sheet);
                }
                if (_perfectAt >= 0f && _t + 1e-5f >= _perfectAt)
                {
                    _perfectAt = -1f;
                    foreach (var r in _rigs) { var feet = r.transform.parent.Find("sheet-feet"); if (feet != null) ElementArtFx.Perfect(feet); }
                }
                if (_t + 1e-5f >= _nextFrame)
                {
                    Capture(System.IO.Path.Combine(dir, $"{_weapon}_{_frame:D3}.png"), pxPerTexel);
                    _frame++; shot++; _nextFrame += FrameEvery;
                }
                Tick();
                _t += Step;
            }
            return _t > _length ? $"done: {_frame} frames" : $"t={_t:F2} frames={_frame}";
        }

        static void Capture(string path, int pxPerTexel)
        {
            int n = _rigs.Count;
            float ppu = PixelSprite.FinestUnit * pxPerTexel;
            int w = Mathf.RoundToInt(n * CellW * ppu), h = Mathf.RoundToInt(CellH * ppu);
            var camGo = new GameObject("motion-sheet-cam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CellH * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.32f, 0.36f);
            camGo.transform.position = new Vector3(Origin.x + (n - 1) * CellW * 0.5f, Origin.y + Lift, -10f);
            var rt = RenderTexture.GetTemporary(w, h, 16, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Point;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(tex);
        }

        public static string Teardown()
        {
            PrimitiveCharacterRig.DevDt = -1f;
            ElementArtFx.DevClock = ElementArtFx.DevDt = -1f;
            _rings.Clear(); _homes.Clear(); _moves.Clear();
            EnderTeardown();
            DiscEnderTeardown();
            BowEnderTeardown();
            ReshapeTeardown();
            _rigs.Clear(); _ticks.Clear(); _plan = null; _flyers.Clear(); _perfectAt = -1f;
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            return "torn down";
        }
    }
}
