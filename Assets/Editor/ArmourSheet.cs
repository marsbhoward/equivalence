using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Enemies;

namespace Convergence.EditorTools
{
    /// <summary>
    /// The armour ring coming back (mock round ring1, COMBAT-DEPTH.md "Enemies answer it"), filmed in a run's own
    /// room with a camera of its own: a row of still enemies, hit on a script, at a fixed 60 a second, one PNG every
    /// other frame. Play mode, in a run: <c>ArmourSheet.Film("/dir", "looks")</c>, then poll <c>ArmourSheet.State</c>.
    /// Clips: looks (the three refills, one full wait), stopped (a blow part way), places (bars closing up against
    /// bars that keep their place).
    /// </summary>
    public static class ArmourSheet
    {
        public static Vector2 Centre = Vector2.zero;
        const float CellH = 2.6f, Ppu = 112.5f;
        static float CellW = 2.4f;
        static readonly List<EnemyController> _row = new();
        static readonly List<(float at, float bars)> _blows = new();
        static string _dir;
        static float _from, _length;
        static int _frame, _shot, _blow;
        public static string State { get; private set; } = "idle";

        public static string Film(string dir, string clip)
        {
            Clear();
            Directory.CreateDirectory(dir);
            _dir = dir;
            _blows.Clear();
            var player = Object.FindAnyObjectByType<Player.PlayerController>();
            bool places = clip == "places";
            int n = places ? 2 : 3;
            CellW = places ? 2.4f : 2.9f;
            for (int i = 0; i < n; i++)
            {
                var at = Centre + new Vector2((i - (n - 1) * 0.5f) * CellW, 0f);
                // Two bars on an early elite; a third by floor 21's growth.
                var e = EnemyFactory.Spawn(at, places ? EnemyKind.Ranged : EnemyKind.Chaser, places ? 21 : 1, player.transform, null, elite: true);
                e.enabled = false;
                e.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
                var hp = e.GetComponent<Health>();
                hp.Configure(hp.Max * 1f);
                e.GetComponent<EnemyArmor>().Regrows = true;
                var ring = e.GetComponent<ArmorRing>();
                ring.Look = places ? ArmorRing.RefillLook.Meet : (ArmorRing.RefillLook)i;
                ring.KeepsPlaces = places && i == 1;
                _row.Add(e);
            }
            if (clip == "looks") { _blows.Add((0.8f, 1f)); _blows.Add((1.4f, 1f)); _length = 9.6f; }
            else if (clip == "stopped") { _blows.Add((0.3f, 1f)); _blows.Add((0.7f, 1f)); _blows.Add((5.6f, 0.2f)); _length = 7.0f; }
            else { _blows.Add((0.9f, 1f)); _blows.Add((1.9f, 1f)); _length = 10.2f; }
            _from = Time.time; _frame = -1; _shot = 0; _blow = 0;
            Time.captureFramerate = 60;
            State = "filming";
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            return $"{n} up, armour {_row[0].GetComponent<EnemyArmor>().TotalBars} bars";
        }

        /// <summary>The film run on by hand, for a locked screen (the Editor draws no frames there): the Editor paused,
        /// up to <paramref name="frames"/> frames stepped. Call until State says done.</summary>
        public static string Step(int frames)
        {
            EditorApplication.isPaused = true;
            Time.captureFramerate = 60;
            for (int i = 0; i < frames; i++)
            {
                if (State == "filming") Tick();
                EditorApplication.Step();
            }
            return $"{State} t={Time.time:F2} frame {Time.frameCount}";
        }

        static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            if (Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            float t = Time.time - _from;
            while (_blow < _blows.Count && _blows[_blow].at <= t)
            {
                float bars = _blows[_blow++].bars;
                foreach (var e in _row)
                {
                    if (e == null) continue;
                    var a = e.GetComponent<EnemyArmor>();
                    e.GetComponent<Health>().Take(new DamageInfo(a.BarSize * bars, ElementType.Fire, null) { SuppressHitstop = true });
                }
            }
            if (Time.frameCount % 2 == 0) Shoot();
            if (t < _length) return;
            EditorApplication.update -= Tick;
            Time.captureFramerate = 0;
            State = $"done {_shot}";
            Clear();
        }

        static void Shoot()
        {
            int n = _row.Count, w = Mathf.RoundToInt(n * CellW * Ppu) / 2 * 2, h = Mathf.RoundToInt(CellH * Ppu) / 2 * 2;
            var go = new GameObject("armour-sheet-cam");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CellH * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            go.transform.position = new Vector3(Centre.x, Centre.y + 0.1f, -10f);
            var rt = RenderTexture.GetTemporary(w, h, 16, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(_dir, $"r_{_shot++:D3}.png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(tex);
        }

        static void Clear()
        {
            foreach (var e in _row) if (e != null) Object.Destroy(e.gameObject);
            _row.Clear();
        }
    }
}
