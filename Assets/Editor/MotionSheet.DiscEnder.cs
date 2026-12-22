using System.Collections.Generic;
using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.EditorTools
{
    // MOCK round discender1 (the user, 2026-12-21: "let's mock the disc next" - the greatsword's weighted third light,
    // ender1/ender2, for the discs). The light combo is the default moveset's thrown pair (Charge, Brake, Charge); the
    // THIRD throw differs per figure. The slowing is the game's own (ICharacterRig.WeighSwing), so what the page shows
    // is what would ship; only the freeze is the mock's (each figure's clock stops while its disc is in the post).
    // Stand-in discs fly to a post and home to the hand, as ThrownDisc does. Setup("discender"), Advance at 60 fps.
    public static partial class MotionSheet
    {
        struct DiscEnder
        {
            public string Name;
            public bool Slow;      // the greatsword's picks: window x1.7, the gather, the release drawn at half speed
            public bool Impact;    // a finisher's freeze when the disc reaches the post (no camera kick)
            public bool Held;      // the held finish
            public bool Twin;      // both discs leave on the third throw
            public float Lodge;    // the disc stays in the post this long after the freeze, then rips back
        }

        static readonly DiscEnder[] DiscEnders =
        {
            new() { Name = "A today" },
            new() { Name = "B slower throw", Slow = true },
            new() { Name = "C B + impact + held", Slow = true, Impact = true, Held = true },
            new() { Name = "D C + both discs", Slow = true, Impact = true, Held = true, Twin = true },
            new() { Name = "E C + disc lodges", Slow = true, Impact = true, Held = true, Lodge = 0.15f },
            new() { Name = "F all of it", Slow = true, Impact = true, Held = true, Twin = true, Lodge = 0.15f },
        };

        const float DiscBasic = 0.5f * Tuning.Disc.ThrowIntervalMul;   // the throw cadence's interval
        const float DiscHomeX = -2.0f, DiscPostX = 2.4f, DiscRun = 1.0f;
        const float DiscOut = 17f, DiscBack = 22f;   // ThrownDisc.Speed / ReturnSpeed

        class Flyer
        {
            public Transform T;
            public bool Offhand, Ender, Hit;
            public int State;   // 0 out, 1 lodged, 2 back
            public float Lodge;
            public float Slope;   // y per unit x on the way out: the twin pair fans apart
        }

        static List<Beat>[] _dplans;
        static List<Flyer>[] _dflyers;
        static float[] _dtau, _dstop;
        static int[] _dbeat;
        static Vector3[] _dhome;
        static List<(float t0, float t1, float dist)>[] _druns;
        static Sprite _postSprite;
        public static readonly List<string> DiscEnderTimes = new();

        static List<Beat> DiscEnderPlan()
        {
            int n = _rigs.Count;
            _dplans = new List<Beat>[n]; _dflyers = new List<Flyer>[n];
            _dtau = new float[n]; _dstop = new float[n]; _dbeat = new int[n]; _dhome = new Vector3[n];
            _druns = new List<(float, float, float)>[n];
            DiscEnderTimes.Clear();
            var root = GameObject.Find(RootName);
            float longest = 0f;
            for (int i = 0; i < n; i++)
            {
                var o = DiscEnders[i];
                var rig = _rigs[i];
                var fig = Figure(rig);
                fig.position += Vector3.right * DiscHomeX;
                _dhome[i] = fig.position;
                _dflyers[i] = new List<Flyer>();
                _druns[i] = new List<(float, float, float)>();
                MakePost(root, fig.position + Vector3.right * (DiscPostX - DiscHomeX));

                var p = new List<Beat>();
                void At(float t, System.Action<PrimitiveCharacterRig> a) => p.Add(new Beat { At = t, Act = a });
                int fi = i;
                // Throw 1: Charge, the main hand, running 1 unit to the release.
                float r1 = rig.StrikeDrawnSeconds(AttackMotion.DiscCharge, DiscBasic);
                At(0f, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.DiscCharge, DiscBasic, false); });
                _druns[i].Add((0f, r1, DiscRun));
                At(r1, r => Loose(fi, r, offhand: false, ender: false));
                // Throw 2: Brake, the off hand, standing.
                float r2 = rig.StrikeDrawnSeconds(AttackMotion.DiscBrake, DiscBasic);
                At(DiscBasic, r => { r.ThrowFromOffhandNext(); r.SetSwingHop(0f); r.PlayAttack(AttackMotion.DiscBrake, DiscBasic, false); });
                At(DiscBasic + r2, r => Loose(fi, r, offhand: true, ender: false));
                // Throw 3: Charge again - the one that changes.
                float at = DiscBasic * 2f;
                float w = o.Slow ? DiscBasic * Tuning.CombatDepth.EnderSwingMul : DiscBasic;
                float c = rig.StrikeStartSeconds(AttackMotion.DiscCharge, w), s = rig.StrikeDrawnSeconds(AttackMotion.DiscCharge, w);
                float r3 = o.Slow ? c + Tuning.CombatDepth.EnderGather + (s - c) / Tuning.CombatDepth.EnderStrikeRate : s;
                At(at, r =>
                {
                    r.SetSwingHop(0f);
                    r.PlayAttack(AttackMotion.DiscCharge, w, false);
                    if (o.Slow || o.Held)
                        r.WeighSwing(o.Slow ? Tuning.CombatDepth.EnderGather : 0f, Tuning.CombatDepth.EnderGatherRate,
                                     o.Slow ? Tuning.CombatDepth.EnderStrikeRate : 1f, o.Held ? Tuning.Smear.HeldFinishSeconds : 0f);
                });
                _druns[i].Add((at, at + r3, DiscRun));
                At(at + r3, r =>
                {
                    Loose(fi, r, offhand: false, ender: true, slope: o.Twin ? 0.09f : 0f);
                    if (o.Twin) { r.ThrowFromOffhandNext(); Loose(fi, r, offhand: true, ender: true, slope: -0.09f); }
                });
                _dplans[i] = p;
                float swing = AttackMotions.SwingSeconds(w) + (o.Slow ? (s - c) * (1f / Tuning.CombatDepth.EnderStrikeRate - 1f) + Tuning.CombatDepth.EnderGather : 0f);
                float end = at + swing + (o.Impact ? Tuning.Hitstop.FinisherSeconds : 0f) + o.Lodge + (o.Held ? Tuning.Smear.HeldFinishSeconds : 0f) + 0.35f;
                longest = Mathf.Max(longest, end);
                DiscEnderTimes.Add($"{o.Name}: third throw {at:F2}s, release {at + r3:F2}s (today's {at + rig.StrikeDrawnSeconds(AttackMotion.DiscCharge, DiscBasic):F2}s), swing over {at + swing:F2}s");
            }
            _length = longest + 0.3f;
            return new List<Beat>();   // each figure runs its own plan (AdvanceDiscEnder)
        }

        static void MakePost(GameObject root, Vector3 at)
        {
            if (_postSprite == null)
            {
                const int W = 10, H = 96;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    bool edge = x == 0 || x == W - 1 || y == H - 1;
                    px[y * W + x] = edge ? new Color32(30, 26, 34, 255) : new Color32((byte)(120 + (y % 12 < 2 ? -18 : 0)), 104, 84, 255);
                }
                tex.SetPixels32(px); tex.Apply();
                _postSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 80f);
            }
            var go = new GameObject("sheet-post");
            go.transform.SetParent(root.transform, true);
            go.transform.position = at + Vector3.down * FeetDrop;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _postSprite;
            sr.sortingOrder = SortingOrders.Fx - 2;
        }

        static void Loose(int i, PrimitiveCharacterRig rig, bool offhand, bool ender, float slope = 0f)
        {
            // As ThrownDisc.Throw: the NEXT disc's picture from the rig (the eight-way figure draws the discs itself,
            // so the hand renderers may hold none), flown at FlightScale.
            if (!rig.TryGetDiscVisual(-1, out var sprite, out var tint, out var size) || sprite == null) return;
            var hand = offhand ? rig.OffhandRenderer : rig.WeaponRenderer;
            var go = new GameObject("sheet-disc");
            go.transform.SetParent(Figure(rig), true);
            go.transform.position = hand != null ? hand.transform.position : rig.transform.position;
            var sr = DiscVisual.Add(go);   // the picture on a child, centred, so the disc spins about its middle
            sr.sprite = sprite;
            sr.color = tint;
            var native = sprite.bounds.size;
            Vector2 want = size * ThrownDisc.FlightScale;
            go.transform.localScale = new Vector3(want.x / Mathf.Max(0.0001f, native.x), want.y / Mathf.Max(0.0001f, native.y), 1f);
            sr.sortingOrder = SortingOrders.Fx - 1;
            DiscVisual.Centre(sr);
            rig.SetWeaponVisible(false);
            _dflyers[i].Add(new Flyer { T = go.transform, Offhand = offhand, Ender = ender, Lodge = DiscEnders[i].Lodge, Slope = slope });
        }

        static float RunOffset(int i, float tau)
        {
            float off = 0f;
            foreach (var (t0, t1, d) in _druns[i]) off += d * Mathf.Clamp01((tau - t0) / Mathf.Max(0.01f, t1 - t0));   // a Dash: even speed
            return off;
        }

        static void TickFlyers(int i, float dt)
        {
            var rig = _rigs[i];
            var post = _dhome[i].x + (DiscPostX - DiscHomeX) - 0.06f;
            for (int k = _dflyers[i].Count - 1; k >= 0; k--)
            {
                var f = _dflyers[i][k];
                if (f.T == null) { _dflyers[i].RemoveAt(k); continue; }
                if (f.State == 0)
                {
                    var pos = f.T.position;
                    float nx = Mathf.MoveTowards(pos.x, post, DiscOut * dt);
                    pos.y += (nx - pos.x) * f.Slope;
                    pos.x = nx;
                    f.T.position = pos;
                    f.T.Rotate(0f, 0f, -1440f * dt);
                    if (pos.x >= post - 1e-4f)
                    {
                        f.State = f.Ender && f.Lodge > 0f ? 1 : 2;
                        if (f.Ender && !f.Hit && DiscEnders[i].Impact && _dstop[i] <= 0f) _dstop[i] = Tuning.Hitstop.FinisherSeconds;
                        f.Hit = true;
                    }
                }
                else if (f.State == 1)
                {
                    f.Lodge -= dt;
                    if (f.Lodge <= 0f) f.State = 2;
                }
                else
                {
                    var hand = f.Offhand ? rig.OffhandRenderer : rig.WeaponRenderer;
                    Vector3 home = hand != null ? hand.transform.position : rig.transform.position;
                    f.T.position = Vector3.MoveTowards(f.T.position, home, DiscBack * dt);
                    f.T.Rotate(0f, 0f, -1440f * dt);
                    if ((f.T.position - home).sqrMagnitude < 0.0025f)
                    {
                        Object.DestroyImmediate(f.T.gameObject);
                        _dflyers[i].RemoveAt(k);
                        rig.SetWeaponVisible(true);
                    }
                }
            }
        }

        static string AdvanceDiscEnder(string dir, int frames, int pxPerTexel)
        {
            System.IO.Directory.CreateDirectory(dir);
            var root = GameObject.Find(RootName);
            int shot = 0, n = _rigs.Count;
            while (shot < frames && _t <= _length)
            {
                for (int i = 0; i < n; i++)
                    while (_dbeat[i] < _dplans[i].Count && _dplans[i][_dbeat[i]].At <= _dtau[i] + 1e-5f)
                        _dplans[i][_dbeat[i]++].Act(_rigs[i]);
                if (root != null) Scan(root);
                if (_t + 1e-5f >= _nextFrame)
                {
                    Capture(System.IO.Path.Combine(dir, $"disc_{_frame:D3}.png"), pxPerTexel);
                    _frame++; shot++; _nextFrame += FrameEvery;
                }
                for (int i = 0; i < n; i++)
                {
                    bool frozen = _dstop[i] > 0f;
                    float dt = frozen ? 0f : Step;
                    Figure(_rigs[i]).position = _dhome[i] + Vector3.right * RunOffset(i, _dtau[i]);
                    TickFlyers(i, dt);
                    PrimitiveCharacterRig.DevDt = dt;
                    foreach (var (b, up, _) in _ticks) if (b != null && up != null && FigureOf(b) == i) up.Invoke(b, null);
                    foreach (var (b, _, late) in _ticks) if (b != null && late != null && FigureOf(b) == i) late.Invoke(b, null);
                    _dtau[i] += dt;
                    if (frozen) _dstop[i] -= Step;
                }
                PrimitiveCharacterRig.DevDt = Step;
                _t += Step;
            }
            return _t > _length ? $"done: {_frame} frames\n" + string.Join("\n", DiscEnderTimes) : $"t={_t:F2} frames={_frame}";
        }

        static void DiscEnderTeardown()
        {
            _dplans = null; _dflyers = null;
        }
    }
}
