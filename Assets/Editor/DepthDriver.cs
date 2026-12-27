using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Convergence.Core;
using Convergence.Player;

namespace Convergence.EditorTools
{
    /// <summary>
    /// DEV: plays a scripted string of presses on the combat depth prototype (COMBAT-DEPTH.md) in Play mode, at
    /// exact game times, and logs the meter after each. From eval:
    /// <c>return Convergence.EditorTools.DepthDriver.Run("t t t h0.62 a");</c> then read
    /// <c>DepthDriver.Log</c>. Steps: t = a tap, hN = hold attack N seconds, a = the art button, wN = wait N
    /// seconds, d = the defensive (a dash), p / e / l = a heavy let go in its perfect window / early / late (the charge's own clock). Before each press the player is set beside the nearest enemy, facing it, so the hit can land.
    /// </summary>
    public static class DepthDriver
    {
        static readonly List<(char kind, float secs)> _steps = new();
        static int _at = -1;
        static float _stepStart, _gap;
        static bool _down, _sawCharge;
        static string _pending;
        static readonly StringBuilder _log = new();

        public static string Log => _log.ToString();

        /// <summary>Freeze the game (timeScale 0) once a heavy has charged this long, for a still; -1 never.
        /// <see cref="Resume"/> lets it go.</summary>
        public static float FreezeAtCharge = -1f;
        public static string Resume()
        {
            FreezeAtCharge = -1f;
            if (_frozenBy != null) GamePause.Release(_frozenBy);
            _frozenBy = null;
            return "resumed";
        }
        static Object _frozenBy;
        public static bool Done => _at < 0;
        /// <summary>Where the player is set from the enemy before each press; and only before a string's first press.</summary>
        public static Vector2 StandOff = Vector2.left * 0.9f;
        public static bool ApproachOnce;
        /// <summary>Lock on to the body approached; off for a test of what picks its own targets (Dancer).</summary>
        public static bool LockOn = true;
        /// <summary>Set to an existing folder outside the project before Run: CaptureFrames stills go there.</summary>
        public static string CaptureDir;
        public static int CaptureFrames = 60;
        /// <summary>Stills of the figure close up, by a camera of their own (quick); false: the whole screen, UI and all.</summary>
        public static bool Close = true;
        /// <summary>The close frame: half its height in units, and its width over height.</summary>
        public static float Half = 1.55f, Aspect = 1.6f;
        static int _shots, _shotFrame;

        public static string Run(string script, float gap = 0.5f)
        {
            _steps.Clear();
            _log.Clear();
            foreach (var tok in script.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
            {
                char k = tok[0];
                float s = tok.Length > 1 ? float.Parse(tok.Substring(1), System.Globalization.CultureInfo.InvariantCulture)
                        : k == 't' || k == 'a' || k == 'd' ? 0.06f : 0.5f;
                _steps.Add((k, s));
            }
            _gap = gap;
            _at = 0;
            _stepStart = Time.time + 0.2f;
            _down = false;
            _pending = null;
            _shots = 0; _shotFrame = -1;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            return "started " + _steps.Count;
        }

        static PlayerController Player => Object.FindAnyObjectByType<PlayerController>();

        static void Tick()
        {
            if (!Application.isPlaying || _at < 0) { EditorApplication.update -= Tick; return; }
            var p = Player;
            if (p == null) return;
            float now = Time.time;
            if (FreezeAtCharge >= 0f && p.HeavyCharging && p.HeavyChargeElapsed >= FreezeAtCharge)
            {
                _frozenBy = p;
                GamePause.Hold(p);   // GamePause owns Time.timeScale
                FreezeAtCharge = -1f;
                return;
            }
            TraceEnder(p);
            // Stills of a string as it plays: every rendered frame from its second press, at a fixed 60 a second.
            if (CaptureDir != null && (_at > 1 || (_at == 1 && _down) || (Close && _down)))
            {
                Time.captureFramerate = 60;
                if (Time.frameCount != _shotFrame && _shots < CaptureFrames)
                {
                    _shotFrame = Time.frameCount;
                    string file = System.IO.Path.Combine(CaptureDir, $"f_{_shots++:D3}.png");
                    if (Close) FrameGrab.Player(file, Half, Aspect, 1, 0.1f);
                    else ScreenCapture.CaptureScreenshot(file);
                }
                if (_shots >= CaptureFrames) { CaptureDir = null; Time.captureFramerate = 0; }
            }
            if (now < _stepStart) return;
            if (_pending != null) { Write(p, _pending); _pending = null; }
            if (_at >= _steps.Count) { _at = -1; EditorApplication.update -= Tick; return; }
            var (kind, secs) = _steps[_at];
            if (!_down)
            {
                _down = true;
                if ((kind is 't' or 'h' or 'a' or 'p' or 'e' or 'l') && (!ApproachOnce || _at == 0)) Approach(p);
                _pressReal = Time.realtimeSinceStartup;
                _pressPos = p.transform.position;
                if (kind is 't' or 'h' or 'p' or 'e' or 'l') Controls.DevAttack = true;
                if (kind == 'a') Controls.DevArt = true;
                if (kind == 'd') Controls.DevGuard = true;
                return;
            }
            if (kind is 'p' or 'e' or 'l')
            {
                // Let go by the charge's own clock, whatever it opened on; a beat lost while still held counts as let go.
                float at = kind == 'p' ? p.HeavyOpen + Tuning.CombatDepth.PerfectWindow * 0.5f : kind == 'e' ? p.HeavyOpen * 0.7f : p.HeavyOpen + Tuning.CombatDepth.PerfectWindow + 0.09f;
                if (p.HeavyCharging) _sawCharge = true;
                if (p.HeavyCharging ? p.HeavyChargeElapsed < at : !_sawCharge && now - _stepStart < 3f) return;
                _sawCharge = false;
                _log.Append(kind).Append(": ").Append(p.HeavyChargeElapsed.ToString("0.000")).Append(" of ").Append(p.HeavyOpen.ToString("0.00")).Append('\n');
            }
            else if (now - _stepStart < secs) return;
            Controls.DevAttack = false;
            Controls.DevArt = false;
            Controls.DevGuard = false;
            _down = false;
            _pending = kind + (kind == 'h' || kind == 'w' ? secs.ToString("0.00") : "");
            _at++;
            _stepStart = now + (kind == 'w' ? 0f : kind is 'p' or 'e' or 'l' ? 0.05f : _gap);
        }

        // The light combo's last hit, traced: the freeze's real start and length, and the step taken to it.
        static bool _wasStop, _wasDash;
        static Vector2 _dashFrom;
        static float _stopAt, _pressReal;
        static Vector2 _pressPos;
        static void TraceEnder(PlayerController p)
        {
            bool stop = Combat.Hitstop.IsActive;
            float real = Time.realtimeSinceStartup;
            if (stop && !_wasStop)
            {
                _stopAt = real;
                _log.Append("  freeze at +").Append((real - _pressReal).ToString("0.000")).Append("s after the press, stepped ")
                    .Append(((Vector2)p.transform.position - _pressPos).magnitude.ToString("0.00")).Append(" combo ").Append(p.ComboIndex).Append('\n');
            }
            if (!stop && _wasStop) _log.Append("  freeze held ").Append((real - _stopAt).ToString("0.000")).Append("s\n");
            _wasStop = stop;
            bool dash = p.Dashing;
            if (dash && !_wasDash) { _dashFrom = p.transform.position; _log.Append("  dash starts, combo ").Append(p.ComboIndex).Append(' ').Append(MotionOf(p)).Append('\n'); }
            if (!dash && _wasDash) _log.Append("  dash ends: moved ").Append(((Vector2)p.transform.position - _dashFrom).ToString("0.00")).Append('\n');
            _wasDash = dash;
        }

        static object MotionOf(PlayerController p) => p.Rig is Art.Gear.PrimitiveCharacterRig rig
            ? typeof(Art.Gear.PrimitiveCharacterRig).GetField("_motion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(rig) : null;

        static void Write(PlayerController p, string label)
        {
            _log.Append(label)
                .Append(": meter ").Append(p.ArtMeter.ToString("0.00"))
                .Append(" hp ").Append(EnemyHp().ToString("0"))
                .Append(" verdict ").Append(p.LastHeavyVerdict).Append(" beat ").Append(p.CadenceBeat)
                .Append(" perfect ").Append(typeof(PlayerController).GetField("_lastHeavyPerfect",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(p))
                .Append(" arts ").Append(p.ArtSerial)
                .Append(" combo ").Append(p.ComboIndex)
                .Append(" window ").Append(((float)typeof(PlayerController).GetField("_comboTimer",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(p)).ToString("0.00"))
                .Append(" next ").Append(p.ActiveMoveset?.DisplayName)
                .Append(" cost ").Append(p.NextArtCost.ToString("0.0"))
                .Append(" banked ").Append(p.ArtBanked)
                .Append(" pos ").Append(((Vector2)p.transform.position).ToString("0.00"))
                .Append(" t=").Append(Time.time.ToString("0.00")).Append('\n');
        }

        static float EnemyHp()
        {
            float sum = 0f;
            foreach (var e in Object.FindObjectsByType<Enemies.EnemyController>(FindObjectsSortMode.None))
            {
                var h = e.GetComponent<Combat.Health>();
                if (h != null && !h.IsDead) sum += h.Current;
            }
            return sum;
        }

        /// <summary>Set the player beside the nearest live enemy, facing it.</summary>
        static void Approach(PlayerController p)
        {
            Combat.Health best = null;
            float bd = float.MaxValue;
            foreach (var e in Object.FindObjectsByType<Enemies.EnemyController>(FindObjectsSortMode.None))
            {
                var h = e.GetComponent<Combat.Health>();
                if (h == null || h.IsDead) continue;
                float d = ((Vector2)e.transform.position - (Vector2)p.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = h; }
            }
            if (best == null) return;
            Vector2 at = best.transform.position;
            Vector2 from = at + StandOff;
            p.transform.position = from;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = from; rb.linearVelocity = Vector2.zero; }
            // Locked on, so the swing goes at it and not at the editor's mouse (the aim).
            var targeting = p.Targeting;
            if (targeting != null && LockOn)
                typeof(PlayerTargeting).GetProperty("Locked").GetSetMethod(true).Invoke(targeting, new object[] { best });
        }
    }
}
