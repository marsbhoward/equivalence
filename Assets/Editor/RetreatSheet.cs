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
    /// The step back when armour breaks (mock round back1, COMBAT-DEPTH.md "Enemies answer it"), filmed in a run's
    /// room round the player standing in it, one to the left and one to the right. Play mode, in a run,
    /// frames stepped by hand: <c>Film("/dir", "kind:Chaser")</c>, <c>"dist:1.8"</c> or <c>"fight:1.0"</c> (one elite
    /// Brute with its own mind, the pause after it lands), then <c>Step(n)</c> until State says done.
    /// </summary>
    public static class RetreatSheet
    {
        public static float Width = 8.8f, Height = 2.7f, StandOff = 1.35f, Distance = 1.8f, Lift = 0.15f;
        const float Ppu = 112.5f;
        static readonly List<EnemyController> _row = new();
        static readonly List<GameObject> _extra = new();
        static string _dir;
        static float _t, _length, _pause, _from;
        static int _frame, _shot, _blow;
        static Player.PlayerController _player;
        static bool _fight;
        public static string State { get; private set; } = "idle";
        public static string Log = "";
        /// <summary>The fight clip's blows, in seconds from the armour breaking.</summary>
        public static string Swings = "";
        static float _swung;

        public static string Film(string dir, string clip)
        {
            Clear();
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "r_*.png")) File.Delete(f);
            _dir = dir; Log = ""; Swings = ""; _swung = Time.time;
            _player = Object.FindAnyObjectByType<Player.PlayerController>();
            var bits = clip.Split(':');
            _fight = bits[0] == "fight";
            Distance = 1.8f; _pause = 1f;
            if (bits[0] == "kind")
            {
                var kind = (EnemyKind)System.Enum.Parse(typeof(EnemyKind), bits[1]);
                Put(kind, -1f);
                Put(kind, 1f);
                _length = 2.6f;
            }
            else if (bits[0] == "dist")
            {
                Distance = float.Parse(bits[1], System.Globalization.CultureInfo.InvariantCulture);
                Put(EnemyKind.Chaser, -1f);
                Put(EnemyKind.Dasher, 1f);
                Reach(_player.PendingRange);
                _length = 2.6f;
            }
            else
            {
                _pause = float.Parse(bits[1], System.Globalization.CultureInfo.InvariantCulture);
                Put(EnemyKind.Chaser, 1f);
                _length = 9.5f;
            }
            // The room's dressing out of the shot.
            var centre = (Vector2)_player.transform.position;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (sr.GetComponentInParent<EnemyController>() != null || sr.GetComponentInParent<Player.PlayerController>() != null) continue;
                var b = sr.bounds;
                if (b.size.x < 1.6f && b.size.y < 2f && Mathf.Abs(b.center.x - centre.x) < Width * 0.5f && Mathf.Abs(b.center.y - centre.y) < Height * 0.6f)
                { Log += sr.name + " "; if (sr.name != "reach") sr.enabled = false; }
            }
            _from = Time.time; _frame = -1; _shot = 0; _blow = 0;
            State = "filming";
            return $"{_row.Count} up, reach {_player.PendingRange:F2}, bars {_row[0].GetComponent<EnemyArmor>()?.TotalBars}";
        }

        static void Put(EnemyKind kind, float side)
        {
            var at = (Vector2)_player.transform.position + new Vector2(side * (kind == EnemyKind.Mortar ? StandOff + 0.35f : StandOff), 0f);
            var e = EnemyFactory.Spawn(at, kind, _fight ? 21 : 1, _player.transform, null, elite: true);
            e.enabled = _fight;
            var a = e.GetComponent<EnemyArmor>();
            if (a != null) a.Regrows = true;
            if (_fight) { var hp = e.GetComponent<Health>(); hp.Configure(hp.Max); }
            _row.Add(e);
        }

        /// <summary>The player's own reach, a thin dotted ring on the floor.</summary>
        static void Reach(float r)
        {
            for (int i = 0; i < 72; i++)
            {
                float a = i * 5f * Mathf.Deg2Rad;
                var go = new GameObject("reach");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Spr.Square;
                sr.color = new Color(1f, 0.93f, 0.7f, 0.8f);
                sr.sortingOrder = SortingOrders.GroundFx;
                go.transform.position = (Vector2)_player.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                go.transform.localScale = Vector3.one * (0.036f / sr.sprite.bounds.size.x);
                _extra.Add(go);
            }
        }

        public static string Step(int frames)
        {
            EditorApplication.isPaused = true;
            Time.captureFramerate = 60;
            for (int i = 0; i < frames && State == "filming"; i++)
            {
                Tick();
                EditorApplication.Step();
            }
            return $"{State} t={Time.time - _from:F2} shots {_shot}";
        }

        static void Tick()
        {
            if (!Application.isPlaying || Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            _t = Time.time - _from;
            // The first bars go before the film starts; the last one in it.
            if (_blow == 0 && _t >= 0.04f) { _blow = 1; Hit(true); }
            if (_blow == 1 && _t >= 1.1f)
            {
                _blow = 2;
                Hit(false);
                foreach (var e in _row) e.StepBack(Distance, _pause);
            }
            if (_fight && _row[0] != null && _row[0].SwungAt > _swung) { _swung = _row[0].SwungAt; Swings += $"{_swung - _from - 1.1f:F2} "; }
            if (_t >= 0.7f && Time.frameCount % 2 == 0) Shoot();
            if (_t >= 0.7f && Time.frameCount % 10 == 0)
                foreach (var e in _row) if (e != null)
                {
                    var sr = e.GetComponentInChildren<TexelVisual>().GetComponent<SpriteRenderer>();
                    Log += $"{_t:F2} {e.Kind} d={Vector2.Distance(e.transform.position, _player.transform.position):F2} {(sr.flipX ? "L" : "R")} bars {e.GetComponent<EnemyArmor>()?.BarsRemaining}; ";
                }
            if (_t < _length + 0.7f) return;
            State = $"done {_shot}";
            Time.captureFramerate = 0;
            Clear();
        }

        static void Hit(bool most)
        {
            foreach (var e in _row)
            {
                var a = e.GetComponent<EnemyArmor>();
                if (a == null) continue;
                float amount = most ? a.Current - a.BarSize : a.Current;
                if (amount > 0f) e.GetComponent<Health>().Take(new DamageInfo(amount, ElementType.Fire, null) { SuppressHitstop = true });
            }
        }

        static void Shoot()
        {
            int w = Mathf.RoundToInt(Width * Ppu) / 2 * 2, h = Mathf.RoundToInt(Height * Ppu) / 2 * 2;
            var go = new GameObject("retreat-sheet-cam");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Height * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var p = _player.transform.position;
            go.transform.position = new Vector3(p.x, p.y + Lift, -10f);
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
            foreach (var g in _extra) if (g != null) Object.Destroy(g);
            _extra.Clear();
        }
    }
}
