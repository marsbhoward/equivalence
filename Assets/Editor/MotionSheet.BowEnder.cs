using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.EditorTools
{
    // MOCK round bow1 (the user, 2026-12-21, off disc1: "mock the bow next"). The bow's light combo is the default
    // moveset's (Broadhead): a shot, the roll away, a shot - the THIRD (the second shot) differs per figure. The draw is
    // FireArrow's (Draw over the swing, the arrow loosed at its end); the roll is BowRollStrike's (1.5 back over 0.3 s).
    // Stand-in arrows fly to a post at ThrownArrow's speed; the freeze is the mock's (each figure's clock stops).
    // Setup("bowender"), Advance at 60 fps, Teardown - as the other modes.
    public static partial class MotionSheet
    {
        struct BowEnder
        {
            public string Name;
            public bool Impact;    // a finisher's freeze when the arrow lands, and the loose pose held
            public bool Twin;      // two arrows (half the damage each)
            public bool Recoil;    // the loose kicks the archer back (the bow's recoil hop: 2 units, 0.25 s)
            public bool SlowDraw;  // the greatsword's picks on the draw: the gather at the top, the draw at half speed
            public bool New;       // round bow2: the combo as built - shot, MOVING SHOT, shot (the middle one by the stick)
            public Vector2 Dir;    // bow2/3's stick for the middle shot (x toward the target); zero: none (canted)
            public int Still;      // bow5: the standing middle shot - 0 canted, 1 lob, 2 twin
            public int Kind;       // bow7: the moving shot's motion, as BowMoveKind (+1; 0 = by the round)
            public bool Tumble;    // bow8: the roll or flip over along the aim (PrimitiveCharacterRig.Tumbles)
            public float Roll;     // bow7: the new roll's seconds (0 = Tuning's)
        }

        /// <summary>The moving shot each stick direction gets - the user's map (round bow4, 2026-12-21): toward
        /// the roll (4, the new forward roll), the forward diagonals the slide (0), up or down a spin (5), the
        /// backward diagonals the recoil hop (2), away the backflip (3).</summary>
        static int MappedKind(Vector2 dir)
        {
            if (dir.x > 0.9f) return 4;
            if (dir.x > 0.3f) return 0;
            if (dir.x > -0.3f) return 5;
            if (dir.x > -0.9f) return 2;
            return 3;
        }

        // Round bow7: the new roll at two speeds next to the old, and the spin.
        static readonly BowEnder[] BowClose =
        {
            new() { Name = "old roll", New = true, Impact = true, Dir = new Vector2(1f, 0f), Kind = 2 },
            new() { Name = "roll A", New = true, Impact = true, Dir = new Vector2(1f, 0f), Kind = 5 },
            new() { Name = "roll B", New = true, Impact = true, Dir = new Vector2(1f, 0f), Kind = 5, Roll = 0.55f },
            new() { Name = "spin (up)", New = true, Impact = true, Dir = new Vector2(0f, 1f), Kind = 6 },
        };

        /// <summary>Round bow8 (page round angle1): the target's direction from the archer.</summary>
        public static Vector2 BowTarget = Vector2.down;
        // Toward the target: the roll as built, tumbled along the aim, or the slide in its place; away from it: the
        // backflip as built, tumbled, or the recoil hop.
        static BowEnder[] BowAngles
        {
            get
            {
                var t = BowTarget.normalized;
                return new[]
                {
                    new BowEnder { Name = "roll today", New = true, Impact = true, Dir = t, Kind = 5 },
                    new BowEnder { Name = "roll tumble", New = true, Impact = true, Dir = t, Kind = 5, Tumble = true },
                    new BowEnder { Name = "slide", New = true, Impact = true, Dir = t, Kind = 1 },
                    new BowEnder { Name = "flip today", New = true, Impact = true, Dir = -t, Kind = 4 },
                    new BowEnder { Name = "flip tumble", New = true, Impact = true, Dir = -t, Kind = 4, Tumble = true },
                    new BowEnder { Name = "hop", New = true, Impact = true, Dir = -t, Kind = 3 },
                };
            }
        }

        /// <summary>Which bow round Setup("bowender") draws: 1 the last shot's options, 2 the combo as built.</summary>
        public static int BowRound = 1;
        /// <summary>Round bow3: how much of the dash's body the moving shot shows (1 the dash's own).</summary>
        public static float BowDashShare = 1f;
        /// <summary>Round bow4: the moving shot's motion - 0 the plain slide (snap draw), 1 the roll to the knee and a
        /// shot from it, 2 the recoil hop and a shot leaning away, 3 the backflip (the Disengage art's, at a light's
        /// size) with the shot from the top.</summary>
        public static int BowMoveKind;
        public static readonly string[] BowMoveKindNames = { "slide", "roll", "hop", "flip" };
        static BowEnder[] BowEnders => BowRound == 8 ? BowAngles : BowRound == 7 ? BowClose : BowRound == 5 ? BowStill : BowRound >= 3 ? BowEight : BowRound == 2 ? BowCombo : BowEndersOne;

        /// <summary>Round bow5: the standing shots the middle could be with no stick (Kind: 0 canted, 1 lob, 2 twin).</summary>
        static readonly BowEnder[] BowStill =
        {
            new() { Name = "canted", New = true, Impact = true, Still = 0 },
            new() { Name = "lob", New = true, Impact = true, Still = 1 },
            new() { Name = "twin", New = true, Impact = true, Still = 2 },
        };

        // Round bow3 (the user, 2026-12-21: "before implementing I want to see the full combo and every directional
        // modifier"): the whole combo with no stick and each of the eight directions. The target is to the right.
        static readonly BowEnder[] BowEight =
        {
            new() { Name = "no stick: canted", New = true, Impact = true },
            new() { Name = "toward", New = true, Impact = true, Dir = new Vector2(1f, 0f) },
            new() { Name = "toward + up", New = true, Impact = true, Dir = new Vector2(1f, 1f).normalized },
            new() { Name = "up", New = true, Impact = true, Dir = new Vector2(0f, 1f) },
            new() { Name = "away + up", New = true, Impact = true, Dir = new Vector2(-1f, 1f).normalized },
            new() { Name = "away", New = true, Impact = true, Dir = new Vector2(-1f, 0f) },
            new() { Name = "away + down", New = true, Impact = true, Dir = new Vector2(-1f, -1f).normalized },
            new() { Name = "down", New = true, Impact = true, Dir = new Vector2(0f, -1f) },
            new() { Name = "toward + down", New = true, Impact = true, Dir = new Vector2(1f, -1f).normalized },
        };

        // Round bow2 (the user, 2026-12-21: "shot, moving shot, shot ... if no movement default to canted with a
        // slightly quicker release"), with the last shot as picked in bow1 (B).
        static readonly BowEnder[] BowCombo =
        {
            new() { Name = "A today (Broadhead)" },
            new() { Name = "B no stick: canted", New = true, Impact = true },
            new() { Name = "C stick away", New = true, Impact = true, Dir = new Vector2(-1f, 0f) },
            new() { Name = "D stick toward", New = true, Impact = true, Dir = new Vector2(1f, 0f) },
        };

        static readonly BowEnder[] BowEndersOne =
        {
            new() { Name = "A today" },
            new() { Name = "B impact + held", Impact = true },
            new() { Name = "C B + two arrows", Impact = true, Twin = true },
            new() { Name = "D B + recoil hop", Impact = true, Recoil = true },
            new() { Name = "E B + slower draw", Impact = true, SlowDraw = true },
            new() { Name = "F B + C + D", Impact = true, Twin = true, Recoil = true },
        };

        static float BowHomeX => BowRound >= 3 ? -1.0f : 0.5f;
        static float BowPostX => BowRound >= 3 ? 2.0f : 3.2f;
        const float ArrowSpeed = 15f;   // ThrownArrow.Speed

        class Arrow { public Transform T; public bool Ender, Hit; public float Slope, Stuck, Arc, Flown, Length; public Vector3 Line; }

        static List<Beat>[] _bplans;
        static List<Arrow>[] _barrows;
        static float[] _btau, _bstop;
        static int[] _bbeat;
        static Vector3[] _bhome;
        static List<(float t0, float t1, Vector2 dist, float hop)>[] _bmoves;
        static Rigidbody2D[] _bbody;
        static Sprite _arrowSprite;
        public static readonly List<string> BowEnderTimes = new();

        static List<Beat> BowEnderPlan()
        {
            int n = _rigs.Count;
            _bplans = new List<Beat>[n]; _barrows = new List<Arrow>[n];
            _btau = new float[n]; _bstop = new float[n]; _bbeat = new int[n]; _bhome = new Vector3[n];
            _bmoves = new List<(float, float, Vector2, float)>[n];
            _bbody = new Rigidbody2D[n];
            BowEnderTimes.Clear();
            _arrowSprite = DemoGear.BowKit(GearCatalog.Get("tier_hauberk_bow")).Item2;
            var root = GameObject.Find(RootName);
            float window = 0.5f * Tuning.Bow.AttackIntervalMul;
            float anim = AttackMotions.SwingSeconds(window);
            float longest = 0f;
            for (int i = 0; i < n; i++)
            {
                var o = BowEnders[i];
                var fig = Figure(_rigs[i]);
                if (BowRound == 8)
                {
                    fig.position -= (Vector3)(BowTarget.normalized * 0.8f);
                    _rigs[i].DevTravelOwn = BowTarget.normalized;
                    _rigs[i].SetFacing(BowTarget.normalized);
                }
                else fig.position += Vector3.right * BowHomeX;
                if (BowRound == 8) _rigs[i].Tumbles = o.Tumble;
                _bhome[i] = fig.position;
                _barrows[i] = new List<Arrow>();
                _bmoves[i] = new List<(float, float, Vector2, float)>();
                // A body for the rig to read the slide's velocity off (the dash's lean, toward or away; the eight-way
                // view). Kinematic, no collider: nothing moves it between the sheet's own steps (its velocity is zeroed).
                if (BowRound >= 2)
                {
                    var rb = fig.gameObject.AddComponent<Rigidbody2D>();
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    _bbody[i] = rb;
                }
                if (BowRound == 8) MakeButt(root, BowAim(i));
                else MakePost(root, fig.position + Vector3.right * (BowPostX - BowHomeX));

                int kind = o.Kind > 0 ? o.Kind - 1 : BowRound == 6 ? MappedKind(o.Dir) : BowMoveKind;
                var p = new List<Beat>();
                void At(float t, System.Action<PrimitiveCharacterRig> a) => p.Add(new Beat { At = t, Act = a });
                int fi = i;
                // Shot 1.
                At(0f, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.Draw, anim, false); });
                At(anim, r => LooseShot(fi, r, false, 0f));
                if (!o.New)
                {
                    // The roll away: 1.5 back over 0.3 s.
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.BowKneelRoll, anim, false); });
                    _bmoves[i].Add((window, window + Mathf.Min(Tuning.Bow.RollSeconds, anim), new Vector2(-Tuning.Bow.RollDistance, 0f), 0f));
                }
                else if (o.Dir == Vector2.zero && o.Still == 1)
                {
                    // bow5: the lob - the raised draw, the arrow arcing onto the target.
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.LobDraw, anim, false); });
                    At(window + anim, r => LooseShot(fi, r, false, 0f, arc: Tuning.Bow.LobArc));
                }
                else if (o.Dir == Vector2.zero && o.Still == 2)
                {
                    // bow5: the twin nock - two arrows at once.
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.TwinDraw, anim, false); });
                    At(window + anim, r => { LooseShot(fi, r, false, 0.03f); LooseShot(fi, r, false, -0.03f, again: true); });
                }
                else if (o.Dir == Vector2.zero)
                {
                    // No stick: the canted shot, loosed a little early (PlayerController.MovingShot).
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.CantedDraw, anim, false); });
                    At(window + anim * Tuning.CombatDepth.BowCantedRelease, r => LooseShot(fi, r, false, 0f));
                }
                else if (BowRound >= 4 && kind == 1)
                {
                    // The roll to the knee along the stick (BowKneelRoll, 1.5 over 0.3 s), then a shot from the knee.
                    float roll = Tuning.Bow.RollSeconds;
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.BowKneelRoll, roll / 0.85f, false); r.DevDashing = true; r.SetDashBodyShare(0f); });
                    _bmoves[i].Add((window, window + roll, o.Dir * Tuning.Bow.RollDistance, 0f));
                    At(window + roll, r => { r.DevDashing = false; r.PlayAttack(AttackMotion.KneelDraw, (anim - roll) / 0.85f, false); });
                    At(window + anim, r => LooseShot(fi, r, false, 0f));
                }
                else if (BowRound >= 4 && kind == 2)
                {
                    // The recoil hop along the stick (BowRecoilHop, 2 over 0.25 s, a small hop), then the shot leaning away.
                    float hop = Tuning.Bow.RecoilSeconds;
                    At(window, r => { r.SetSwingHop(Tuning.Bow.RecoilHopHeight); r.PlayAttack(AttackMotion.BowRecoilHop, hop / 0.85f, false); r.DevDashing = true; r.SetDashBodyShare(0f); });
                    _bmoves[i].Add((window, window + hop, o.Dir * Tuning.Bow.RecoilDistance, 0f));
                    At(window + hop, r => { r.DevDashing = false; r.SetSwingHop(0f); r.PlayAttack(AttackMotion.RecoilDraw, (anim - hop) / 0.85f, false); });
                    At(window + anim, r => LooseShot(fi, r, false, 0f));
                }
                else if (BowRound >= 4 && kind == 3)
                {
                    // The backflip (FlipDraw, the Disengage art's - at a light's size: the slide's 1.5, a lower hop),
                    // loosed from the top.
                    float take = anim * Tuning.Disengage.TakeoffAt, land = anim * Tuning.Disengage.LandAt;
                    At(window, r => { r.SetSwingHop(0.4f); r.PlayAttack(AttackMotion.FlipDraw, window, false); });
                    _bmoves[i].Add((window + take, window + land, o.Dir * Tuning.CombatDepth.BowMoveShotDistance, 0f));
                    At(window + anim * Tuning.Disengage.LooseAt, r => LooseShot(fi, r, false, 0f));
                }
                else if (BowRound >= 6 && kind == 4)
                {
                    // The new forward roll (BowRoll: the tuck turned once, up onto the knee), then the shot from the knee.
                    float roll = o.Roll > 0f ? o.Roll : Tuning.CombatDepth.BowRollSeconds;
                    float draw = Mathf.Max(anim - roll, 0.3f);
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.BowRoll, roll / 0.85f, false); });
                    _bmoves[i].Add((window + roll * 0.1f, window + roll * 0.85f, o.Dir * Tuning.CombatDepth.BowMoveShotDistance, 0f));
                    At(window + roll, r => r.PlayAttack(AttackMotion.KneelDraw, draw / 0.85f, false));
                    At(window + roll + draw, r => LooseShot(fi, r, false, 0f));
                }
                else if (BowRound >= 6 && kind == 5)
                {
                    // The spin shot (SpinDraw: a full turn while the bow comes up), loosed onto the target out of it.
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.SpinDraw, anim, false); });
                    _bmoves[i].Add((window, window + anim * 0.62f, o.Dir * Tuning.CombatDepth.BowMoveShotDistance, 0f));
                    At(window + anim, r => LooseShot(fi, r, false, 0f));
                }
                else
                {
                    // The stick held: the snap draw while the body slides along it (a real Dash - the rig's dash body),
                    // loosed as the slide ends.
                    float rel = anim * Tuning.Bow.SnapRelease;
                    At(window, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.SnapDraw, anim, false); r.DevDashing = BowRound >= 3 || o.Dir.x > 0f; r.SetDashBodyShare(BowRound >= 3 ? BowDashShare : 1f); });   // the dash body
                    _bmoves[i].Add((window, window + rel, o.Dir * Tuning.CombatDepth.BowMoveShotDistance, 0f));
                    At(window + rel, r => { r.DevDashing = false; LooseShot(fi, r, false, 0f); });
                }
                // Shot 3: the one that changes.
                float at = window * 2f;
                // The slower draw is the rig's own clock (WeighSwing): the loose waits for it.
                float c = _rigs[i].StrikeStartSeconds(AttackMotion.Draw, anim), s = _rigs[i].StrikeDrawnSeconds(AttackMotion.Draw, anim);
                float anim3 = anim + (o.SlowDraw ? Tuning.CombatDepth.EnderGather + (s - c) * (1f / Tuning.CombatDepth.EnderStrikeRate - 1f) : 0f);
                At(at, r =>
                {
                    r.SetSwingHop(0f);
                    r.PlayAttack(AttackMotion.Draw, anim, false);
                    if (o.Impact || o.SlowDraw)
                        r.WeighSwing(o.SlowDraw ? Tuning.CombatDepth.EnderGather : 0f, Tuning.CombatDepth.EnderGatherRate,
                                     o.SlowDraw ? Tuning.CombatDepth.EnderStrikeRate : 1f, o.Impact ? Tuning.Smear.HeldFinishSeconds : 0f);
                });
                At(at + anim3, r =>
                {
                    LooseShot(fi, r, true, o.Twin ? 0.03f : 0f);
                    if (o.Twin) LooseShot(fi, r, true, -0.03f, again: true);
                });
                if (o.Recoil) _bmoves[i].Add((at + anim3, at + anim3 + Tuning.Bow.RecoilSeconds, new Vector2(-Tuning.Bow.RecoilDistance, 0f), Tuning.Bow.RecoilHopHeight));
                _bplans[i] = p;
                float end = at + anim3 + (o.Impact ? Tuning.Hitstop.FinisherSeconds + Tuning.Smear.HeldFinishSeconds : 0f) + 0.6f;
                longest = Mathf.Max(longest, end);
                BowEnderTimes.Add($"{o.Name}: third shot drawn from {at:F2}s, loosed {at + anim3:F2}s (today's {at + anim:F2}s)");
            }
            _length = longest + 0.3f;
            return new List<Beat>();
        }

        static void LooseShot(int i, PrimitiveCharacterRig rig, bool ender, float slope, bool again = false, float arc = 0f)
        {
            Vector2? nock = again ? null : rig.LooseArrow();
            Vector3 from = nock.HasValue ? (Vector3)nock.Value : rig.transform.position;
            if (again && _barrows[i].Count > 0) from = _barrows[i][_barrows[i].Count - 1].T.position + Vector3.down * Tuning.Bow.TwinSpread;
            if (_arrowSprite == null) return;
            var go = new GameObject("sheet-arrow");
            go.transform.SetParent(GameObject.Find(RootName).transform, true);   // loosed: the world's, not the archer's
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _arrowSprite;
            sr.sortingOrder = SortingOrders.Fx - 1;
            var line = BowAim(i) - from; line.z = 0f;
            _barrows[i].Add(new Arrow { T = go.transform, Ender = ender, Slope = slope, Arc = arc, Line = from, Length = line.magnitude });
        }

        static Sprite _buttSprite;
        /// <summary>A round straw target, seen the same from every side.</summary>
        static void MakeButt(GameObject root, Vector3 at)
        {
            if (_buttSprite == null)
            {
                const int D = 44;
                var tex = new Texture2D(D, D, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var px = new Color32[D * D];
                for (int y = 0; y < D; y++) for (int x = 0; x < D; x++)
                {
                    float r = new Vector2(x - (D - 1) * 0.5f, y - (D - 1) * 0.5f).magnitude;
                    px[y * D + x] = r > 21.5f ? new Color32(0, 0, 0, 0) : r > 19.5f ? new Color32(30, 26, 34, 255)
                        : r > 13f ? new Color32(150, 126, 92, 255) : r > 6f ? new Color32(120, 98, 74, 255) : new Color32(150, 126, 92, 255);
                }
                tex.SetPixels32(px); tex.Apply();
                _buttSprite = Sprite.Create(tex, new Rect(0, 0, D, D), new Vector2(0.5f, 0.5f), 80f);
            }
            var go = new GameObject("sheet-butt");
            go.transform.SetParent(root.transform, true);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _buttSprite;
            sr.sortingOrder = SortingOrders.Fx - 2;
        }

        static Vector3 BowMove(int i, float tau, out Vector2 velocity)
        {
            var off = Vector3.zero; velocity = Vector2.zero;
            foreach (var (t0, t1, d, hop) in _bmoves[i])
            {
                float span = Mathf.Max(0.01f, t1 - t0), u = Mathf.Clamp01((tau - t0) / span);
                off += (Vector3)(d * u);   // a Dash: even speed
                if (tau >= t0 && tau < t1) velocity += d / span;
                if (hop > 0f && u > 0f && u < 1f) off.y += hop * 4f * u * (1f - u);
            }
            return off;
        }

        /// <summary>The target: the post's middle, at the archer's home height.</summary>
        static Vector3 BowAim(int i) => BowRound == 8 ? _bhome[i] + (Vector3)(BowTarget.normalized * 3f) : new(_bhome[i].x + (BowPostX - BowHomeX) - 0.05f, _bhome[i].y, 0f);

        static void TickArrows(int i, float dt)
        {
            float post = _bhome[i].x + (BowPostX - BowHomeX) - 0.05f;
            var aim = BowAim(i);
            for (int k = _barrows[i].Count - 1; k >= 0; k--)
            {
                var a = _barrows[i][k];
                if (a.T == null) { _barrows[i].RemoveAt(k); continue; }
                if (a.Hit)
                {
                    // in the post a moment (the hit), then gone
                    a.Stuck += dt;
                    if (a.Stuck > 0.35f) { Object.DestroyImmediate(a.T.gameObject); _barrows[i].RemoveAt(k); }
                    continue;
                }
                var pos = a.T.position;
                // the arrow's tip is at its right end: it lands when the tip meets the post
                float tip = _arrowSprite != null ? _arrowSprite.bounds.max.x : 0f;
                bool reached;
                if (BowRound >= 3 && a.Arc > 0f)
                {
                    // the lob: along the line from the loose to the target, lifted on an arc of Arc x its length
                    var full = aim - a.Line; full.z = 0f;
                    a.Flown = Mathf.Min(a.Length, a.Flown + ArrowSpeed * dt);
                    float u = a.Length > 1e-4f ? a.Flown / a.Length : 1f;
                    float h = a.Arc * a.Length * 4f * u * (1f - u), dh = a.Arc * a.Length * 4f * (1f - 2f * u);
                    a.T.position = a.Line + full * u + Vector3.up * h;
                    var tangent = full.normalized * a.Length + Vector3.up * dh;
                    a.T.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                    reached = u >= 1f;
                }
                else if (BowRound >= 3)
                {
                    // flown at the target from wherever it was loosed, pointing along its flight
                    var to = aim - pos; to.z = 0f;
                    var dirn = to.sqrMagnitude > 1e-8f ? to.normalized : Vector3.right;
                    a.T.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dirn.y, dirn.x) * Mathf.Rad2Deg);
                    var goal = aim - dirn * tip;
                    a.T.position = Vector3.MoveTowards(pos, goal, ArrowSpeed * dt);
                    reached = (a.T.position - goal).sqrMagnitude < 1e-6f;
                }
                else
                {
                    float nx = Mathf.MoveTowards(pos.x, post - tip, ArrowSpeed * dt);
                    pos.y += (nx - pos.x) * a.Slope;
                    pos.x = nx;
                    a.T.position = pos;
                    reached = pos.x >= post - tip - 1e-4f;
                }
                if (reached)
                {
                    a.Hit = true;
                    if (a.Ender && BowEnders[i].Impact && _bstop[i] <= 0f) _bstop[i] = Tuning.Hitstop.FinisherSeconds;
                }
            }
        }

        static string AdvanceBowEnder(string dir, int frames, int pxPerTexel)
        {
            System.IO.Directory.CreateDirectory(dir);
            var root = GameObject.Find(RootName);
            int shot = 0, n = _rigs.Count;
            while (shot < frames && _t <= _length)
            {
                for (int i = 0; i < n; i++)
                    while (_bbeat[i] < _bplans[i].Count && _bplans[i][_bbeat[i]].At <= _btau[i] + 1e-5f)
                        _bplans[i][_bbeat[i]++].Act(_rigs[i]);
                if (root != null) Scan(root);
                if (_t + 1e-5f >= _nextFrame)
                {
                    Capture(System.IO.Path.Combine(dir, $"bow_{_frame:D3}.png"), pxPerTexel);
                    _frame++; shot++; _nextFrame += FrameEvery;
                }
                for (int i = 0; i < n; i++)
                {
                    bool frozen = _bstop[i] > 0f;
                    float dt = frozen ? 0f : Step;
                    var fig = Figure(_rigs[i]);
                    fig.position = _bhome[i] + BowMove(i, _btau[i], out var vel);
                    if (_bbody != null && _bbody[i] != null) _bbody[i].linearVelocity = frozen ? Vector2.zero : vel;
                    // locked on: the aim follows the target from wherever the slide took the archer
                    if (BowRound >= 3) _rigs[i].SetFacing(((Vector2)(BowAim(i) - fig.position)).normalized);
                    TickArrows(i, dt);
                    PrimitiveCharacterRig.DevDt = dt;
                    foreach (var (b, up, _) in _ticks) if (b != null && up != null && FigureOf(b) == i) up.Invoke(b, null);
                    foreach (var (b, _, late) in _ticks) if (b != null && late != null && FigureOf(b) == i) late.Invoke(b, null);
                    _btau[i] += dt;
                    if (frozen) _bstop[i] -= Step;
                }
                PrimitiveCharacterRig.DevDt = Step;
                _t += Step;
            }
            // nothing may move a body between the sheet's steps
            if (_bbody != null) foreach (var rb in _bbody) if (rb != null) rb.linearVelocity = Vector2.zero;
            return _t > _length ? $"done: {_frame} frames\n" + string.Join("\n", BowEnderTimes) : $"t={_t:F2} frames={_frame}";
        }

        static void BowEnderTeardown()
        {
            _bplans = null; _barrows = null;
        }
    }
}
