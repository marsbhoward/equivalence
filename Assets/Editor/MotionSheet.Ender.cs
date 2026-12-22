using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Convergence.Art.Gear;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.EditorTools
{
    // MOCK round ender1 (the user, 2026-12-21: "on our combos we need to lengthen the strike on the final
    // hit ... anything else you propose to show weight"): the light combo (Chop, Rise, Chop) on every
    // figure, the THIRD hit different on each. Each figure runs on its own clock so a freeze (hitstop) or
    // a slowed strike only moves that figure's timeline; the camera kick is drawn by shoving the figure
    // for the capture. Setup("ender"), Advance at 60 fps, Teardown - as the other modes.
    public static partial class MotionSheet
    {
        struct Ender
        {
            public string Name;
            public float Len;          // the third swing's interval (the basics' is 0.5)
            public float StrikeRate;   // the rig's clock through the strike phase (0.5 = the strike drawn twice as long)
            public float Gather;       // a hold at the top of the wind-up, seconds
            public float StepIn;       // a real step into the strike, units
            public float Stop;         // hitstop at the contact, seconds (all of the figure freezes)
            public bool Kick;          // the camera's shove with the hit
            public float Held;         // the held finish (a weapon art's), seconds
            public bool Plant;         // the step lands AT the contact (round 1's ran on through the whole strike)
            public float KickDist;     // the kick's distance (0 = Tuning.CameraKick.Distance when Kick)
            public bool KickDown;      // the picture moves down with the chop, not back off the target
        }

        // Round ender2 (the user's picks off ender1: B+C strike, gather, step, impact, held finish; "some jitter
        // on the last hit ... I want to make sure motion is smooth"). The jitter was the step still moving at the
        // contact while the kick (camera toward the target) snapped the figure back, then forward again.
        static Ender Pick(string name, bool kick, bool plant, bool down = false, float dist = 0f) => new()
        {
            Name = name, Len = 0.85f, StrikeRate = 0.5f, Gather = 0.12f, StepIn = 0.30f,
            Stop = Tuning.Hitstop.FinisherSeconds, Held = Tuning.Smear.HeldFinishSeconds,
            Kick = kick, Plant = plant, KickDown = down, KickDist = dist,
        };

        static readonly Ender[] Enders =
        {
            new() { Name = "A today", Len = 0.5f, StrikeRate = 1f },
            Pick("B picks as mocked", kick: true, plant: false),
            Pick("C step lands on hit", kick: true, plant: true),
            Pick("D C, kick down", kick: true, plant: true, down: true),
            Pick("E C, half kick", kick: true, plant: true, dist: Tuning.CameraKick.Distance * 0.5f),
            Pick("F C, no kick", kick: false, plant: true),
        };

        const float EnderBasic = 0.5f, EnderAt = 1.0f, StepSecondsMin = 0.12f, GatherRate = 0.05f;

        static List<Beat>[] _eplans;
        static float[] _tau, _world, _stop, _kickX, _kickV, _gatherLeft;
        static int[] _ebeat;
        static bool[] _gathered, _stopped;
        static float[] _cockAt, _strikeAt, _hitAt;
        static Vector3[] _ehome;
        public static readonly List<string> EnderNames = new();
        /// <summary>When each figure's third swing starts and lands, in sheet seconds (the page's markers).</summary>
        public static readonly List<string> EnderTimes = new();
        /// <summary>Each captured frame: every figure's offset from home (step + kick), x,y in texels at 150 ppu.</summary>
        public static readonly List<string> EnderTrace = new();

        static FieldInfo _fFinish;

        static Transform Figure(PrimitiveCharacterRig r)
        {
            var t = r.transform;
            while (t != null && !t.name.StartsWith("style.")) t = t.parent;
            return t != null ? t : r.transform;
        }

        static int FigureOf(Component b)
        {
            for (var t = b.transform; t != null; t = t.parent)
                if (t.name.StartsWith("style.") && int.TryParse(t.name.Substring(6), out int i)) return i;
            return -1;
        }

        static List<Beat> EnderPlan()
        {
            int n = _rigs.Count;
            _eplans = new List<Beat>[n];
            _tau = new float[n]; _world = new float[n]; _stop = new float[n]; _kickX = new float[n]; _kickV = new float[n]; _gatherLeft = new float[n];
            _ebeat = new int[n]; _gathered = new bool[n]; _stopped = new bool[n];
            _cockAt = new float[n]; _strikeAt = new float[n]; _hitAt = new float[n]; _ehome = new Vector3[n];
            EnderNames.Clear(); EnderTimes.Clear(); EnderTrace.Clear();
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            _fFinish ??= typeof(PrimitiveCharacterRig).GetField("_finishLeft", F);
            float longest = 0f;
            for (int i = 0; i < n; i++)
            {
                var o = Enders[i];
                var rig = _rigs[i];
                var fig = Figure(rig);
                _ehome[i] = fig.position;
                float c = rig.StrikeStartSeconds(AttackMotion.Chop, o.Len), s = rig.StrikeDrawnSeconds(AttackMotion.Chop, o.Len);
                _cockAt[i] = EnderAt + c; _strikeAt[i] = EnderAt + s;
                _hitAt[i] = EnderAt + c + 0.75f * (s - c);
                var p = new List<Beat>();
                void At(float t, System.Action<PrimitiveCharacterRig> a) => p.Add(new Beat { At = t, Act = a });
                float swing = AttackMotions.SwingSeconds(EnderBasic);
                At(0f, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.Chop, EnderBasic, false); SwingSmear.Play(r, Figure(r), swing, false); });
                At(EnderBasic, r => { r.SetSwingHop(0f); r.PlayAttack(AttackMotion.Rise, EnderBasic, true); SwingSmear.Play(r, Figure(r), swing, false); });
                float enderSwing = AttackMotions.SwingSeconds(o.Len);
                float smear = enderSwing + (s - c) * (1f / o.StrikeRate - 1f) + o.Gather;
                At(EnderAt, r =>
                {
                    r.SetSwingHop(0f);
                    r.PlayAttack(AttackMotion.Chop, o.Len, false);
                    if (o.Held > 0f) _fFinish?.SetValue(r, o.Held);
                    SwingSmear.Play(r, Figure(r), smear, false, cutAfter: c + o.Gather);
                });
                _eplans[i] = p;
                // In sheet seconds: the strike phase stretched, the gather, the stop and the held finish.
                float drawn = enderSwing + (s - c) * (1f / o.StrikeRate - 1f) + o.Gather + o.Stop + o.Held;
                longest = Mathf.Max(longest, EnderAt + drawn);
                EnderNames.Add(o.Name);
                float startW = EnderAt, hitW = EnderAt + c + o.Gather + (0.75f * (s - c)) / o.StrikeRate;
                EnderTimes.Add($"{o.Name}: third swing {startW:F2}s, contact {hitW:F2}s, done {EnderAt + drawn:F2}s (today's done {EnderAt + AttackMotions.SwingSeconds(EnderBasic):F2}s)");
            }
            _length = longest + 0.5f;
            return new List<Beat>();   // the shared plan is empty: each figure runs its own (AdvanceEnder)
        }

        static string AdvanceEnder(string dir, int frames, int pxPerTexel)
        {
            System.IO.Directory.CreateDirectory(dir);
            var root = GameObject.Find(RootName);
            int shot = 0, n = _rigs.Count;
            while (shot < frames && _t <= _length)
            {
                for (int i = 0; i < n; i++)
                {
                    var o = Enders[i];
                    var rig = _rigs[i];
                    SwingSmear.DevClock = 1000f + _world[i];
                    while (_ebeat[i] < _eplans[i].Count && _eplans[i][_ebeat[i]].At <= _tau[i] + 1e-5f)
                        _eplans[i][_ebeat[i]++].Act(rig);
                    if (!_gathered[i] && o.Gather > 0f && _tau[i] >= _cockAt[i])
                    {
                        _gathered[i] = true;
                        _gatherLeft[i] = o.Gather;   // the swing all but stops at the top of the wind-up
                    }
                    if (!_stopped[i] && _tau[i] >= _hitAt[i])
                    {
                        _stopped[i] = true;
                        _stop[i] = o.Stop;
                        if (o.Kick) { _kickX[i] = o.KickDist > 0f ? o.KickDist : Tuning.CameraKick.Distance; _kickV[i] = 0f; }
                    }
                }
                if (root != null) Scan(root);
                if (_t + 1e-5f >= _nextFrame)
                {
                    var saved = new Vector3[n];
                    for (int i = 0; i < n; i++)
                    {
                        var fig = Figure(_rigs[i]);
                        saved[i] = fig.position;
                        // The camera shoved along the hit (to the right) draws the figure shoved left.
                        fig.position -= (Enders[i].KickDown ? Vector3.up : Vector3.right) * _kickX[i];
                    }
                    var line = new System.Text.StringBuilder($"{_frame:D3}");
                    for (int i = 0; i < n; i++) { var d = Figure(_rigs[i]).position - _ehome[i]; line.Append($" {d.x * 150f:F1},{d.y * 150f:F1}"); }
                    EnderTrace.Add(line.ToString());
                    Capture(System.IO.Path.Combine(dir, $"ender_{_frame:D3}.png"), pxPerTexel);
                    for (int i = 0; i < n; i++) Figure(_rigs[i]).position = saved[i];
                    _frame++; shot++; _nextFrame += FrameEvery;
                }
                for (int i = 0; i < n; i++)
                {
                    var o = Enders[i];
                    bool frozen = _stop[i] > 0f;
                    bool held = _gatherLeft[i] > 0f;
                    // The gather: the figure's clock nearly stopped (the rig's own wind-up hold turns the
                    // eight-way view mid-swing, so the mock slows the whole figure instead).
                    float rate = frozen ? 0f : held ? GatherRate
                               : _tau[i] >= _cockAt[i] && _tau[i] < _strikeAt[i] ? o.StrikeRate : 1f;
                    // The step in, over the strike (after any gather): on the figure's own clock.
                    float stepEnd = o.Plant ? _hitAt[i] : _strikeAt[i];
                    // Planted: exactly cock to contact, so the feet stop as the blow lands (the minimum would carry it past).
                    float span = o.Plant ? Mathf.Max(1e-3f, stepEnd - _cockAt[i]) : Mathf.Max(StepSecondsMin, stepEnd - _cockAt[i]);
                    float u = o.StepIn > 0f ? Mathf.Clamp01((_tau[i] - _cockAt[i]) / span) : 0f;
                    Figure(_rigs[i]).position = _ehome[i] + Vector3.right * (o.StepIn * u * u * (3f - 2f * u));
                    SwingSmear.DevClock = 1000f + _world[i];
                    PrimitiveCharacterRig.DevDt = Step * rate;
                    foreach (var (b, up, _) in _ticks) if (b != null && up != null && FigureOf(b) == i) up.Invoke(b, null);
                    foreach (var (b, _, late) in _ticks) if (b != null && late != null && FigureOf(b) == i) late.Invoke(b, null);
                    _tau[i] += Step * rate;
                    if (held) _gatherLeft[i] -= Step;
                    if (!frozen) _world[i] += Step; else _stop[i] -= Step;
                    // The camera kick's spring (Combat.CameraKick.Tick), on scaled time: it holds through the freeze.
                    if (!frozen)
                    {
                        _kickV[i] += -_kickX[i] * Tuning.CameraKick.Stiffness * Step;
                        _kickV[i] *= Mathf.Exp(-Tuning.CameraKick.Damping * Step);
                        _kickX[i] += _kickV[i] * Step;
                    }
                }
                PrimitiveCharacterRig.DevDt = Step;
                _t += Step;
            }
            return _t > _length ? $"done: {_frame} frames\n" + string.Join("\n", EnderTimes) : $"t={_t:F2} frames={_frame}";
        }

        static void EnderTeardown()
        {
            SwingSmear.DevClock = -1f;
            _eplans = null;
        }
    }
}
