using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Player;
using F = Convergence.Core.Tuning.ReshapeFx;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.EditorTools
{
    /// <summary>
    /// DEV: an effect of a reshaped attack (EXCHANGE-DEPTH.md 16) played with and without, frame by frame, on standing bodies. In a
    /// greatsword run with Combat Depth on:
    /// <c>ReshapeFxTest.Run("rs_threaded", LightReshape.Needle, HeavyReshape.None, "t w.6 t", "1.4,0 1.9,0")</c>
    /// Script: t tap, hN hold N s, H press and keep, U let go, p a perfect heavy, a the art button, d the defence, wN wait, AN play the held light as it asks to be played for N s (Hands), mX,Y the stick from here on.
    /// Bodies: offsets from the player, "x,y", "x,y,hp" or "x,y,hp,1" (one that is never moved, as an elite). Prints what each body lost and how far it moved, off then on.
    /// </summary>
    public static class ReshapeFxTest
    {
        const BindingFlags N = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        /// <summary>Stills of the second (with) play: every so many frames, into this folder. Null none.</summary>
        public static string Shots;
        public static int ShotEvery = 4;
        public static float Half = 2.6f, Meter = 0f;
        /// <summary>The bodies walk and fight, instead of standing still.</summary>
        public static bool Live;
        public static Vector2 At = new(-0.3f, -4f);
        /// <summary>Private fields of the player to print after each step of the script.</summary>
        public static string Watch = "";

        static FieldInfo Fi(string n) => typeof(PlayerController).GetField(n, N);

        public static string Run(string ids, LightReshape light, HeavyReshape heavy, string script, string bodies)
        {
            var sb = new StringBuilder();
            if (ids[0] == '+') ids = ids.Substring(1);   // only with: a long script twice over outlasts the eval
            else sb.Append(Play("", light, heavy, script, bodies, false));
            sb.Append(Play(ids, light, heavy, script, bodies, Shots != null));
            F.DevHeld.Clear();
            Controls.DevMove = Vector2.zero;
            Controls.DevAttack = Controls.DevArt = Controls.DevGuard = false;
            return sb.ToString();
        }

        static string Play(string ids, LightReshape light, HeavyReshape heavy, string script, string bodies, bool shoot)
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p == null || !p.DepthActive) return "no greatsword run with Combat Depth on";
            var log = new StringBuilder($"[{(ids == "" ? "without" : ids)}]\n");
            GameBootstrap.DevImmune = true;
            foreach (var o in Object.FindObjectsByType<Enemies.EnemyController>(FindObjectsSortMode.None)) Object.DestroyImmediate(o.gameObject);
            Enemies.EnemyRegistry.Prune();
            // An empty room: no columns in the way, nothing left burning from the last script.
            foreach (var c in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None)) if (c != null && c.name.StartsWith("column")) Object.DestroyImmediate(c.gameObject);
            foreach (var c in Object.FindObjectsByType<ResidueField>(FindObjectsSortMode.None)) Object.DestroyImmediate(c.gameObject);
            foreach (var o in CutMarks.All.ToList()) Object.DestroyImmediate(o.gameObject);
            p.SwordToHand(); p.ForgetReshapeGround(); p.CancelHeavyCharge();
            R.Light = light; R.Heavy = heavy; R.LightStep = R.HeavyStep = ReshapeStep.None;
            F.DevHeld.Clear();
            foreach (var id in ids.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)) F.DevHeld.Add(id);
            p.transform.position = At;
            p.GetComponent<Rigidbody2D>().position = At;
            EditorApplication.isPaused = true;
            Time.captureFramerate = 60;
            var hs = new List<Health>();
            var from = new List<Vector2>();
            foreach (var b in bodies.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
            {
                var v = b.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var e = Enemies.EnemyFactory.Spawn(At + new Vector2(v[0], v[1]), Enemies.EnemyKind.Chaser, 1, p.transform, null, elite: false);
                var arm = e.GetComponent<EnemyArmor>();
                if (arm != null) Object.DestroyImmediate(arm);
                e.enabled = Live;
                Enemies.EnemyRegistry.Register(e);   // standing still, but still somebody
                var h = e.GetComponent<Health>();
                float hp = v.Length > 2 ? v[2] : 99999f;
                h.Anchored = v.Length > 3 && v[3] > 0f;
                h.Max = hp;
                typeof(Health).GetProperty("Current").GetSetMethod(true).Invoke(h, new object[] { hp });
                h.Died += x => { if (x != null) Object.Destroy(x.gameObject); };
                hs.Add(h);
                from.Add(At + new Vector2(v[0], v[1]));
            }
            typeof(PlayerTargeting).GetProperty("Locked").GetSetMethod(true).Invoke(p.Targeting, new object[] { light == LightReshape.Dancer ? null : hs[0] });
            for (int i = 0; i < 50; i++) EditorApplication.Step();
            typeof(PlayerController).GetProperty("ArtMeter").GetSetMethod(true).Invoke(p, new object[] { Meter });
            typeof(PlayerController).GetProperty("ComboIndex").GetSetMethod(true).Invoke(p, new object[] { 0 });
            Fi("_heavyIndex").SetValue(p, 0);
            Fi("_defenseCooldown").SetValue(p, 0f);
            var last = hs.Select(h => h.Current).ToArray();
            var max = (float[])last.Clone();
            var gone = new Vector2[hs.Count];
            for (int k = 0; k < hs.Count; k++) gone[k] = from[k];
            int frame = 0, shot = 0;
            float unit = p.HitUnit;
            void Step()
            {
                EditorApplication.Step();
                if (shoot && frame % ShotEvery == 0) FrameGrab.Player(System.IO.Path.Combine(Shots, $"f_{shot++:D3}.png"), Half, 1.6f, 1, 0.1f);
                frame++;
                for (int k = 0; k < hs.Count; k++)
                {
                    if (hs[k] == null) { if (last[k] > 0f) { log.Append($"  f{frame} body{k} gone\n"); last[k] = 0f; } continue; }
                    gone[k] = hs[k].transform.position;
                    if (hs[k].Current < last[k] - 0.01f) { log.Append($"  f{frame} body{k} -{(last[k] - hs[k].Current) / unit:0.00}\n"); last[k] = hs[k].Current; }
                }
            }
            void For(float s) { for (int i = 0; i < Mathf.RoundToInt(s * 60f); i++) Step(); }
            foreach (var tok in script.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
            {
                float s = tok.Length > 1 && tok[0] != 'm' ? float.Parse(tok.Substring(1), System.Globalization.CultureInfo.InvariantCulture) : 0f;
                switch (tok[0])
                {
                    case 't': Controls.DevAttack = true; For(0.05f); Controls.DevAttack = false; For(0.05f); break;
                    case 'h': Controls.DevAttack = true; For(s); Controls.DevAttack = false; For(0.05f); break;
                    case 'H': Controls.DevAttack = true; For(0.05f); break;
                    case 'U': Controls.DevAttack = false; For(0.05f); break;
                    case 'a': Controls.DevArt = true; For(0.05f); Controls.DevArt = false; For(0.05f); break;
                    case 'd': Controls.DevGuard = true; For(0.05f); Controls.DevGuard = false; For(0.05f); break;
                    case 'w': For(s); break;
                    case 'A':
                        for (int i = 0; i < Mathf.RoundToInt(s * 60f); i++) { Hands(p, hs[0]); Step(); }
                        Controls.DevAttack = false; Controls.DevMove = Vector2.zero;
                        break;
                    case 'm':
                        var v = tok.Substring(1).Split(',');
                        Controls.DevMove = new Vector2(float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture));
                        break;
                    case 'p':
                        Controls.DevAttack = true;
                        for (int i = 0; i < 240 && !p.HeavyCharging; i++) Step();
                        for (int i = 0; i < 240 && p.HeavyCharging && p.HeavyChargeElapsed < p.HeavyOpen + 0.03f; i++) Step();
                        Controls.DevAttack = false;
                        For(0.05f);
                        break;
                }
                log.Append($" {tok}: f{frame} combo {p.ComboIndex} meter {p.ArtMeter:0.00} pos {(Vector2)p.transform.position - At:0.0} arts {p.ArtSerial} beat {p.CadenceBeat} cd {p.DefenseCooldown01:0.00}");
                foreach (var w in Watch.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)) log.Append($" {w}={Fi(w)?.GetValue(p) ?? "null"}");
                log.Append('\n');
            }
            Controls.DevMove = Vector2.zero;
            For(0.5f);
            for (int k = 0; k < hs.Count; k++) log.Append($" body{k}: lost {(max[k] - last[k]) / unit:0.00} moved {gone[k] - from[k]:0.0}{(hs[k] == null ? " DEAD" : "")}\n");
            return log.ToString();
        }

        static float _tapAt;

        /// <summary>A player who does what a disc or bow light asks: catches as the ring closes, runs to where a disc falls, stays on the beat,
        /// goes for the glowing side, fetches arrows. Any other light: taps as fast as it goes.</summary>
        public static void Hands(PlayerController p, Health target)
        {
            Vector2 me = p.transform.position;
            float now = Time.time;
            bool gate = (float)Fi("_cooldown").GetValue(p) <= 0f, tap = gate;
            Vector2? go = null;
            if (p.CatchOn) { float k = p.CatchIn01; tap = k < 0f ? gate && !p.Bracing && Fi("_catchDisc").GetValue(p) as ThrownDisc == null : p.CatchReady; }
            else if (R.Light == LightReshape.TossUp)
            {
                TossedDisc next = null;
                foreach (var t in TossedDisc.All) if (t.Falling && (next == null || t.Fall01 > next.Fall01)) next = t;
                if (next != null) go = next.Spot;
            }
            else if (p.BeatOn) { float b = p.Beat01; tap = b >= 0f && (b < 0.05f || b > 0.95f); }
            else if (R.Light == LightReshape.WeakSide && p.WeakBody != null && target != null)
            {
                float a = p.WeakAngle * Mathf.Deg2Rad;
                go = (Vector2)target.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2f;
                // Round, not through.
                var c = (Vector2)target.transform.position;
                var to = me - c;
                float off = Vector2.SignedAngle(to, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                if (Mathf.Abs(off) > 30f) go = me + (Vector2)(Quaternion.Euler(0f, 0f, off > 0f ? 90f : -90f) * to.normalized);
                tap = gate && p.OnWeakSide;
            }
            else if (p.CountedOn && p.Quiver == 0)
            {
                tap = false;
                FallenArrow near = null;
                foreach (var f in FallenArrow.All) if (near == null || Vector2.Distance(f.transform.position, me) < Vector2.Distance(near.transform.position, me)) near = f;
                if (near != null) go = near.transform.position;
            }
            Controls.DevMove = go.HasValue && Vector2.Distance(go.Value, me) > 0.15f ? (go.Value - me).normalized : Vector2.zero;
            if (tap && now > _tapAt + 0.12f || now < _tapAt) { _tapAt = now; Controls.DevAttack = true; }
            else if (now > _tapAt + 0.04f) Controls.DevAttack = false;
        }
    }
}
