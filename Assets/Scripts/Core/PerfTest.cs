using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Convergence.Art.Gear;

namespace Convergence.Core
{
    /// <summary>
    /// THE PERF-TEST BUILD (Convergence > Build for Web (perf test), the EQ_PERFTEST symbol, 2026-11-12): the ordinary
    /// web build with eight directions on, saves kept in the browser (no service: the page is served by
    /// Tools/perf-serve on the LAN, which has none), the pose-cache readout on screen, and a report posted every 10 s
    /// and at each floor change to the page's own host (<c>/devlog</c>), where perf-serve writes it to
    /// Builds/perf-logs. Release builds never carry the symbol, so none of this reaches players.
    /// </summary>
    public static class PerfTest
    {
#if EQ_PERFTEST
        public static readonly bool Build = true;
#else
        public static readonly bool Build = false;
#endif

        /// <summary>The accessory the perf-test character wears (2026-11-13): Penumbra's drift and echoes draw
        /// uncached moving frames, the heaviest case for the pose cache. Held in this build only
        /// (GearOwnership.Held), worn when the accessory slot is empty (GameBootstrap.EnsureStarterGear).</summary>
        public const string Accessory = "penumbra_arm";

        // ---- options on the page's address, for testing deep floors on a phone (2026-12-22):
        //      ?floor=31  every run starts on that floor;  &safe=1  the health bar refills where the player would die;
        //      &hit=3     the player's blows this many times as hard (a fresh character on a deep floor).
        //      &light=4   a light's reshape and  &heavy=5  a heavy's, by their enums' numbers (Tuning.Reshape);
        //      &lstep=1   which of its three Refine steps (1-3) the light's has, and  &hstep=2  the heavy's.
        /// <summary>The floor every run of this page starts on (GameBootstrap.StartRunAsync); 0 = the first.</summary>
        public static int StartFloor;
        public static bool Safe;
        public static float HitMul = 1f;

        /// <summary>The options off <paramref name="url"/>. Only <see cref="Arm"/> calls it, in this build alone.</summary>
        public static void ReadOptions(string url)
        {
            StartFloor = 0; Safe = false; HitMul = 1f;
            int q = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
            if (q < 0) return;
            foreach (var part in url.Substring(q + 1).Split('#')[0].Split('&'))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                if (kv[0] == "floor" && int.TryParse(kv[1], out int f)) StartFloor = Mathf.Max(0, f);
                if (kv[0] == "light" && int.TryParse(kv[1], out int l)) Tuning.Reshape.Light = Tuning.Reshape.DevLight = (LightReshape)Mathf.Clamp(l, 0, (int)LightReshape.CountedArrows);
                if (kv[0] == "heavy" && int.TryParse(kv[1], out int hv)) Tuning.Reshape.Heavy = Tuning.Reshape.DevHeavy = (HeavyReshape)Mathf.Clamp(hv, 0, (int)HeavyReshape.Nerve);
                if (kv[0] == "lstep" && int.TryParse(kv[1], out int ls)) Tuning.Reshape.DevLightStep = Mathf.Clamp(ls, 0, 3);
                if (kv[0] == "hstep" && int.TryParse(kv[1], out int hs)) Tuning.Reshape.DevHeavyStep = Mathf.Clamp(hs, 0, 3);
                if (kv[0] == "safe") Safe = kv[1] == "1";
                if (kv[0] == "hit" && float.TryParse(kv[1], System.Globalization.NumberStyles.Float,
                                                     System.Globalization.CultureInfo.InvariantCulture, out float h))
                    HitMul = Mathf.Clamp(h, 0.1f, 50f);
            }
        }

        /// <summary>The options on a player just found (a run builds a new one).</summary>
        public static void Ready(Player.PlayerController p)
        {
            if (p != null && HitMul != 1f) p.BaseDamage *= HitMul;
        }

        /// <summary>Safe: no blow takes the last point, and a bar brought down to it fills again.</summary>
        public static void KeepAlive(Player.PlayerController p)
        {
            var hp = Safe && p != null ? p.GetComponent<Combat.Health>() : null;
            if (hp == null || hp.IsDead) return;
            hp.Floor = 1f;
            if (hp.Current <= 1f) hp.Restore(hp.Max);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Arm()
        {
            if (!Build) return;
            ReadOptions(Application.absoluteURL);
            PrimitiveCharacterRig.DevEightDir = true;
            Chain.StoreFactory.ForceLocal = true;
            var go = new GameObject("PerfTestReport");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Report>();
        }

        /// <summary>
        /// A LOCK line (2026-11-16, the phone's taps not locking): one per tap the lock path saw, and per stick
        /// touch that lifted without counting as a tap - what was under it and why it did or did not lock.
        /// <paramref name="fields"/> is the line's JSON body without braces. Capped per window, so a
        /// thumb on the stick cannot flood the log. Nothing in a release build.
        /// </summary>
        public static void Lock(string fields)
        {
            if (!Build && LockLogInEditor) { Debug.Log("[Lock] " + fields); return; }
            if (!Build || _report == null || _report.LockLines >= 40) return;
            _report.LockLines++;
            _report.Post("{\"kind\":\"lock\",\"t\":" + Time.realtimeSinceStartup.ToString("0.0") + "," + fields + "}");
        }

        /// <summary>DEV: the lock lines go to the Editor's console instead (set from eval). Static, so Play resets it.</summary>
        public static bool LockLogInEditor;

        /// <summary>Whether lock lines are wanted at all - the call sites skip building them otherwise.</summary>
        public static bool LockLogging => Build || LockLogInEditor;

        public static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

        static Report _report;

        /// <summary>Frame times and the pose cache over each window, posted as one JSON line.</summary>
        sealed class Report : MonoBehaviour
        {
            public int LockLines;
            string _lastHeld;
            const float Window = 10f;
            List<float> _ms;
            Player.PlayerController _player;
            Rigidbody2D _body;
            GameBootstrap _boot;
            float _lookAt;
            float _since;
            int _moving, _lastFloor = -1, _gc0;
            int _reused0, _drawn0, _frames0, _evicted0;
            string _url;
            bool _sentHello;

            void Start()
            {
                _report = this;
                var page = Application.absoluteURL;
                if (!string.IsNullOrEmpty(page)) _url = new System.Uri(page).GetLeftPart(System.UriPartial.Authority) + "/devlog";
                _gc0 = System.GC.CollectionCount(0);
            }

            void Update()
            {
                if (!_sentHello)
                {
                    _sentHello = true;
                    Post("{\"kind\":\"hello\",\"device\":\"" + Esc(SystemInfo.deviceModel) + "\",\"os\":\"" + Esc(SystemInfo.operatingSystem) +
                         "\",\"gpu\":\"" + Esc(SystemInfo.graphicsDeviceName) + "\",\"screen\":\"" + Screen.width + "x" + Screen.height +
                         "\",\"memMB\":" + SystemInfo.systemMemorySize + "}");
                }
                _ms ??= new List<float>();
                _ms.Add(Time.unscaledDeltaTime * 1000f);
                // the player and the bootstrap, looked for at most once a second while missing (a run builds a new player)
                if ((_player == null || _boot == null) && Time.unscaledTime >= _lookAt)
                {
                    _lookAt = Time.unscaledTime + 1f;
                    if (_player == null) { _player = FindAnyObjectByType<Player.PlayerController>(); _body = _player != null ? _player.GetComponent<Rigidbody2D>() : null; Ready(_player); }
                    if (_boot == null) _boot = FindAnyObjectByType<GameBootstrap>();
                }
                KeepAlive(_player);
                if (_body != null && _body.linearVelocity.sqrMagnitude > 0.04f) _moving++;
                _since += Time.unscaledDeltaTime;

                int floor = _boot != null ? _boot.DevFloor : -1;
                bool floorChanged = _lastFloor >= 0 && floor != _lastFloor;
                if (_since >= Window || (floorChanged && _ms.Count > 30)) Send(floorChanged ? "floor-end" : "window", _lastFloor >= 0 ? _lastFloor : floor);
                _lastFloor = floor;
            }

            void Send(string kind, int floor)
            {
                _ms.Sort();
                int n = _ms.Count;
                float sum = 0f; int over33 = 0, over50 = 0;
                foreach (var m in _ms) { sum += m; if (m > 33.4f) over33++; if (m > 50f) over50++; }
                Body8.PoseStats(out int reused, out int drawn, out int frames, out int evicted, out int count, out long gpu, out long cpu);
                int gc = System.GC.CollectionCount(0);
                var sb = new StringBuilder();
                sb.Append("{\"kind\":\"").Append(kind).Append("\",\"t\":").Append(Time.realtimeSinceStartup.ToString("0.0"))
                  .Append(",\"state\":\"").Append(_boot != null ? _boot.DevState : "?").Append("\",\"floor\":").Append(floor)
                  .Append(",\"seconds\":").Append(_since.ToString("0.0")).Append(",\"frames\":").Append(n)
                  .Append(",\"fps\":").Append((n / Mathf.Max(0.01f, _since)).ToString("0.0"))
                  .Append(",\"ms\":{\"mean\":").Append((sum / Mathf.Max(1, n)).ToString("0.0"))
                  .Append(",\"median\":").Append(At(0.5f).ToString("0.0")).Append(",\"p95\":").Append(At(0.95f).ToString("0.0"))
                  .Append(",\"p99\":").Append(At(0.99f).ToString("0.0")).Append(",\"max\":").Append((n > 0 ? _ms[n - 1] : 0f).ToString("0.0"))
                  .Append(",\"over33\":").Append(over33).Append(",\"over50\":").Append(over50).Append('}')
                  .Append(",\"movingShare\":").Append((n > 0 ? (float)_moving / n : 0f).ToString("0.00"))
                  .Append(",\"gcRuns\":").Append(gc - _gc0).Append(",\"heapMB\":").Append((System.GC.GetTotalMemory(false) / 1048576f).ToString("0.0"))
                  .Append(",\"poses\":{\"new\":").Append(drawn - _drawn0).Append(",\"reused\":").Append(reused - _reused0)
                  .Append(",\"dropped\":").Append(evicted - _evicted0).Append(",\"swingFrames\":").Append(frames - _frames0)
                  .Append(",\"cache\":").Append(count).Append(",\"cap\":").Append(Body8.PoseCacheSize)
                  .Append(",\"gpuMB\":").Append((gpu / 1048576f).ToString("0.0")).Append(",\"cpuMB\":").Append((cpu / 1048576f).ToString("0.0"))
                  .Append('}');
                // What the run holds: at each floor's end, and in any report where it changed - by name and stack.
                var mods = Exchange.RunModifiers.Live;
                if (mods != null)
                {
                    var held = new StringBuilder("[");
                    for (int i = 0; i < mods.Held.Count; i++)
                    {
                        var e = mods.Held[i];
                        if (i > 0) held.Append(',');
                        held.Append('"').Append(Esc(e.Name)).Append(' ').Append(mods.StacksOf(e)).Append('"');
                    }
                    string list = held.Append(']').ToString();
                    if (kind == "floor-end" || list != _lastHeld) sb.Append(",\"held\":").Append(list);
                    _lastHeld = list;
                }
                sb.Append('}');
                LockLines = 0;
                _reused0 = reused; _drawn0 = drawn; _frames0 = frames; _evicted0 = evicted; _gc0 = gc;
                _ms.Clear(); _moving = 0; _since = 0f;
                Post(sb.ToString());
            }

            float At(float q) => _ms.Count == 0 ? 0f : _ms[Mathf.Clamp(Mathf.FloorToInt(q * (_ms.Count - 1)), 0, _ms.Count - 1)];

            public void Post(string json)
            {
                Debug.Log("[PerfTest] " + json);
                if (_url == null) return;
                try
                {
                    var req = UnityWebRequest.Post(_url, json, "application/json");
                    req.SendWebRequest().completed += _ => req.Dispose();
                }
                catch (System.Exception e) { Debug.LogWarning("[PerfTest] report not sent: " + e.Message); _url = null; }
            }
        }
    }
}
