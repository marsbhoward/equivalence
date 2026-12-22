using System.IO;
using UnityEditor;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Enemies;

namespace Convergence.EditorTools
{
    /// <summary>
    /// Cover fire (COMBAT-DEPTH.md "Enemies answer it"), filmed in a run's room: a Brute's armour
    /// breaks and it steps back, the player goes after it, and one ranged enemy shoots for it. Play mode, in a run,
    /// frames stepped by hand: <c>Film("/dir", EnemyKind.Ranged, chase: true)</c>, then
    /// <c>Step(n)</c> until State says done. The player takes hits here (their health is made huge).
    /// </summary>
    public static class CoverSheet
    {
        public static float Width = 6.6f, Height = 4.4f, Length = 3.2f, ChaseAfter = 0.35f;
        public static Vector2 PlayerAt = new(-1.5f, -2.5f), Shooter = new(3.7f, 2.0f), Look = new(1.75f, 0.85f);
        const float Ppu = 112.5f;
        static EnemyController _brute, _shooter;
        static Player.PlayerController _player;
        static Health _hp;
        static string _dir;
        static float _from, _seen;
        static int _frame, _shot, _stage;
        static bool _chase;
        public static string State { get; private set; } = "idle";
        /// <summary>Seconds from the armour breaking: the cover called, and each blow the player took.</summary>
        public static string Log = "";

        public static string Film(string dir, EnemyKind kind, bool chase)
        {
            Clear();
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "r_*.png")) File.Delete(f);
            _dir = dir; _chase = chase; Log = "";
            _player = Object.FindAnyObjectByType<Player.PlayerController>();
            _player.transform.position = PlayerAt;
            _player.GetComponent<Rigidbody2D>().position = PlayerAt;
            _hp = _player.GetComponent<Health>();
            _hp.Immune = false;
            _hp.Configure(1e6f);
            _seen = _hp.Current;
            _brute = EnemyFactory.Spawn(PlayerAt + Vector2.right * 1.35f, EnemyKind.Chaser, 31, _player.transform, null);
            _shooter = EnemyFactory.Spawn(PlayerAt + Shooter, kind, 31, _player.transform, null);
            _brute.enabled = _shooter.enabled = false;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (sr.GetComponentInParent<EnemyController>() != null || sr.GetComponentInParent<Player.PlayerController>() != null) continue;
                var b = sr.bounds; var c = PlayerAt + Look;
                if (b.size.x < 1.6f && b.size.y < 2f && Mathf.Abs(b.center.x - c.x) < Width * 0.6f && Mathf.Abs(b.center.y - c.y) < Height * 0.6f) sr.enabled = false;
            }
            _from = Time.time; _frame = -1; _shot = 0; _stage = 0;
            State = "filming";
            return $"{kind} band {_shooter.Band} tell {_shooter.TelegraphDuration:F2}";
        }

        public static string Step(int frames)
        {
            EditorApplication.isPaused = true;
            Time.captureFramerate = 60;
            for (int i = 0; i < frames && State == "filming"; i++) { Tick(); EditorApplication.Step(); }
            return $"{State} t={Time.time - _from:F2} shots {_shot} | {Log}";
        }

        static void Tick()
        {
            if (!Application.isPlaying || Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            float t = Time.time - _from - 0.7f;   // from the armour breaking
            if (_stage == 0 && t >= -0.06f) _brute.enabled = true;   // it must see its armour before it can see it go
            if (_stage == 0 && t >= 0f)
            {
                _stage = 1;
                var a = _brute.GetComponent<EnemyArmor>();
                a.Regrows = true;
                _brute.GetComponent<Health>().Take(new DamageInfo(a.Current, ElementType.Fire, null) { SuppressHitstop = true });
                _shooter.enabled = true;
            }
            if (_stage >= 1 && _hp.Current < _seen) { Log += $"hit {_seen - _hp.Current:F0} at {t:F2} "; _seen = _hp.Current; }
            float gap = _brute != null ? _brute.transform.position.x - _player.transform.position.x : 0f;
            bool go = _chase && t >= ChaseAfter;
            Controls.DevMove = go && gap > 1.25f ? Vector2.right : Vector2.zero;
            Controls.DevAttack = go && gap <= 1.4f && Mathf.Repeat(t, 0.5f) < 0.06f;
            if (_stage >= 1 && t < 2.2f && _shooter != null && !_shooter.enabled) _shooter.enabled = true;
            if (t >= -0.4f && Time.frameCount % 2 == 0) Shoot();
            if (t < Length) return;
            State = $"done {_shot}";
            Time.captureFramerate = 0;
            Clear();
        }

        static void Shoot()
        {
            int w = Mathf.RoundToInt(Width * Ppu) / 2 * 2, h = Mathf.RoundToInt(Height * Ppu) / 2 * 2;
            var go = new GameObject("cover-sheet-cam");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Height * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            go.transform.position = new Vector3(PlayerAt.x + Look.x, PlayerAt.y + Look.y, -10f);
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
            Controls.DevMove = Vector2.zero;
            Controls.DevAttack = false;
            if (_brute != null) Object.Destroy(_brute.gameObject);
            if (_shooter != null) Object.Destroy(_shooter.gameObject);
            foreach (var p in Object.FindObjectsByType<EnemyProjectile>()) Object.Destroy(p.gameObject);
        }
    }
}
