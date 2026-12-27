using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Player;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.EditorTools
{
    /// <summary>
    /// DEV: A BOT THAT FIGHTS WHOLE FLOORS with the game's own buttons (Controls.Dev*), to compare builds - never to say how hard a
    /// floor is. Two players: CORRECT (every release perfect, every blow dodged that a dash could have dodged) and HUMAN (reacts late,
    /// lets heavies go a little off, misses some dodges, hangs on to one target). PlayBot.Brain picks attacks and where to stand,
    /// PlayBot.Danger reads what is coming.
    ///
    /// In a greatsword run with Combat Depth and Two Doors on (doors on: a clear opens no screen), from eval:
    /// <c>PlayBot.Queue("4 7 b3@10", "None/None Whirl/Cadence", "correct human", "LLLH", 2, "/path/out.jsonl"); return PlayBot.Go();</c>
    /// and read <c>PlayBot.Status</c> until it says done. "b3@10" is boss key 3 on floor 10, "d100@10" a duel (<see cref="Duel"/>). One line of JSON a fight.
    ///
    /// The player never dies: a blow is counted and healed. Time is game time, so freezes are not in it.
    /// </summary>
    public static partial class PlayBot
    {
        const BindingFlags N = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        /// <summary>What one EditorApplication.Step advances, whatever captureFramerate says.</summary>
        const float Dt = 0.02f;

        class Job { public string Where; public LightReshape Light; public HeavyReshape Heavy; public Profile Who; public string Pattern; public int Rep; }

        static List<Job> _jobs = new();
        static int _job;
        static string _out;
        static Job _now;
        static StringBuilder _notes = new();
        /// <summary>Write what the bot does, frame by frame, into <see cref="Trace"/>.</summary>
        public static bool Tracing;
        public static StringBuilder Trace = new();
        /// <summary>Stills into this folder every <see cref="ShotEvery"/> frames; null none.</summary>
        public static string Shots;
        public static int ShotEvery = 6;
        static int _shot, _over, _missed;

        static GameBootstrap _g;
        static PlayerController _p;
        static Health _hp;

        // ---- what a fight is measured by ----
        static float _from, _dealt, _taken, _full, _lastHit, _longest, _idle, _walk, _capped, _swung;
        static int _hits, _dodged, _undodged, _bodies, _arts0, _lights, _heavies, _heaviesHit, _perfect, _early, _late, _frames, _parried;
        static readonly float[] _by = new float[3], _wait = new float[4];
        static readonly Dictionary<string, float> _hurtBy = new();
        static char _last;
        static bool _heavyLanded;

        public static string Queue(string floors, string builds, string players, string patterns, int reps, string file)
        {
            _jobs.Clear();
            _job = _missed = 0;
            _out = file;
            _now = null;
            _notes.Clear();
            // A whole round of everything before the next try, so a queue stopped early is still a fair one.
            for (int r = 0; r < reps; r++)
                foreach (var w in Words(floors))
                    foreach (var who in Words(players))
                        foreach (var b in Words(builds))
                            foreach (var pat in Words(patterns))
                            {
                                var two = b.Split('/');
                                _jobs.Add(new Job
                                {
                                    Where = w, Rep = r, Pattern = pat, Who = who == "human" ? Profile.Human : Profile.Correct,
                                    Light = (LightReshape)System.Enum.Parse(typeof(LightReshape), two[0]),
                                    Heavy = (HeavyReshape)System.Enum.Parse(typeof(HeavyReshape), two[1]),
                                });
                            }
            return $"{_jobs.Count} fights queued";
        }

        static string[] Words(string s) => s.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        static T Get<T>(object o, string f) => (T)o.GetType().GetField(f, N).GetValue(o);
        static void Set(object o, string f, object v) => o.GetType().GetField(f, N).SetValue(o, v);

        static string State => _g == null ? "" : Get<object>(_g, "_state").ToString();
        static bool Busy => Get<bool>(_g, "_transitioning") || Get<bool>(_g, "_spawning");
        static bool FightOn => (bool)typeof(GameBootstrap).GetMethod("FightOn", N).Invoke(_g, null);
        static Bosses.Boss TheBoss => Get<Bosses.Boss>(_g, "_boss");

        /// <summary>Play on for so many real seconds. Returns how far it has got, or "done".</summary>
        public static string Work(float seconds)
        {
            if (!Application.isPlaying) return "not in Play";
            _g = Object.FindAnyObjectByType<GameBootstrap>();
            var until = System.Diagnostics.Stopwatch.StartNew();
            EditorApplication.isPaused = true;
            Time.captureFramerate = 60;
            GameBootstrap.DevImmune = false;
            Health.Landed -= OnLanded;
            Health.Landed += OnLanded;
            int frames = 0;
            try
            {
                while (_job < _jobs.Count && until.Elapsed.TotalSeconds < seconds)
                {
                    if (_now == null && !Begin(_jobs[_job])) { if (++_missed > 5) return "stuck: " + _notes; _job++; continue; }
                    while (_now != null && until.Elapsed.TotalSeconds < seconds) { Frame(); frames++; }
                }
            }
            catch (System.Exception e) { _notes.Append(e); return "broke: " + _notes; }
            finally { if (_now == null) Let(); Health.Landed -= OnLanded; }   // a button held across two slices stays held
            return (_job >= _jobs.Count ? "done " : "") + $"{_job}/{_jobs.Count} fights, {frames} frames in {until.Elapsed.TotalSeconds:0} s {_notes}";
        }

        /// <summary>Work through the queue a slice at a time off the Editor's own clock (a command over 5 s is cut off); read <see cref="Status"/>.</summary>
        public static string Go(float slice = 1.5f)
        {
            _slice = slice;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            return "going";
        }
        public static string Halt() { EditorApplication.update -= Tick; return Status; }
        public static string Status = "";
        static float _slice;
        static bool _inTick;
        static void Tick()
        {
            if (_inTick) return;   // Step can pump the Editor's update from inside one
            _inTick = true;
            try { Status = Work(_slice); }
            finally { _inTick = false; }
            if (Status.StartsWith("done") || Status.StartsWith("stuck") || Status.StartsWith("broke") || Status.StartsWith("not")) EditorApplication.update -= Tick;
        }

        static void Let() { Controls.DevAttack = Controls.DevArt = Controls.DevGuard = false; Controls.DevMove = Vector2.zero; }

        // ------------------------------------------------------------------ a fight begun and ended

        static bool Begin(Job j)
        {
            Let();
            string w = j.Where;
            bool boss = w[0] == 'b', duel = w[0] == 'd';
            int key = boss ? int.Parse(w.Substring(1).Split('@')[0]) : 0;
            int floor = int.Parse(boss || duel ? w.Split('@')[1] : w);
            bool there = false;
            for (int go = 0; go < 5 && !there; go++)
            {
                if (go > 0) Unjam();
                bool went = false;
                var clock = System.Diagnostics.Stopwatch.StartNew();   // fades and arrivals run on real time
                while (!went && clock.Elapsed.TotalSeconds < 8)
                {
                    if (State == "Playing" && !Busy)
                        went = boss ? !_g.DevFightBoss(key, floor).StartsWith("refused") : _g.DevJumpToFloor(floor);
                    EditorApplication.Step();
                }
                R.Light = j.Light; R.Heavy = j.Heavy; R.LightStep = R.HeavyStep = ReshapeStep.None;
                clock.Restart();
                while (went && !there && clock.Elapsed.TotalSeconds < 8)
                {
                    EditorApplication.Step();
                    if (!Busy && !GamePause.IsPaused && (boss ? TheBoss != null : Get<List<Enemies.EnemyController>>(_g, "_alive").Count > 0)) there = true;
                }
            }
            if (!there) { _notes.Append($"nobody came on {w} (state {State}) "); return false; }
            // Drawing is most of a frame's cost: none of it unless stills are wanted.
            if (Shots == null)
            {
                Application.targetFrameRate = -1;
                foreach (var c in Camera.allCameras) c.cullingMask = 0;
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            }
            _p = Object.FindAnyObjectByType<PlayerController>();
            _hp = _p.Health;
            _p.SwordToHand(); _p.ForgetReshapeGround(); _p.CancelHeavyCharge();
            foreach (var c in CutMarks.All.ToList()) Object.DestroyImmediate(c.gameObject);
            typeof(PlayerController).GetProperty("ArtMeter").GetSetMethod(true).Invoke(_p, new object[] { 0f });
            typeof(PlayerController).GetProperty("ComboIndex").GetSetMethod(true).Invoke(_p, new object[] { 0 });
            Set(_p, "_heavyIndex", 0);
            Set(_p, "_defenseCooldown", 0f);
            _duel = duel ? Duel(float.Parse(w.Substring(1).Split('@')[0], CultureInfo.InvariantCulture)) : null;
            _hp.Immune = false;
            _hp.Restore(_hp.Max);
            _from = _lastHit = Time.time;
            _dealt = _taken = _longest = _idle = _walk = _capped = _swung = 0f;
            _hits = _dodged = _undodged = _lights = _heavies = _heaviesHit = _perfect = _early = _late = _frames = _parried = 0;
            _by[0] = _by[1] = _by[2] = 0f;
            System.Array.Clear(_wait, 0, 4);
            _hurtBy.Clear();
            _last = ' ';
            _arts0 = _p.ArtSerial;
            _bodies = Get<List<Enemies.EnemyController>>(_g, "_alive").Count;
            _shot = _over = 0;
            // The same dice for the same place, player and try, whatever the build.
            _rng = new System.Random((w + j.Who.Name + j.Rep).Aggregate(17, (h, c) => unchecked(h * 31 + c)));
            ResetBrain();
            _now = j;
            _missed = 0;
            return true;
        }

        /// <summary>Stepped by hand, the floor's transition now and then stops dead on its first frame: dropped, so the jump can be made again.</summary>
        static void Unjam()
        {
            _g.StopAllCoroutines();
            GamePause.Release(_g);
            Set(_g, "_transitioning", false);
            Set(_g, "_spawning", false);
            foreach (var f in Object.FindObjectsByType<UI.ScreenFade>(FindObjectsSortMode.None)) { f.StopAllCoroutines(); f.Clear(); }
            for (int i = 0; i < 30; i++) EditorApplication.Step();
        }

        static readonly System.Diagnostics.Stopwatch Clock = new();
        public static double ThinkMs, StepMs;
        public static int Frames;
        static Health _duel;

        /// <summary>"d100@10": the floor's wave sent away and one elite Brute left with so many basics of health and no armour - a long
        /// fight with one body and nothing to solve, which a boss's own rules would hide.</summary>
        static Health Duel(float basics)
        {
            var alive = Get<List<Enemies.EnemyController>>(_g, "_alive");
            foreach (var o in alive.ToList()) if (o != null) Object.DestroyImmediate(o.gameObject);
            alive.Clear();
            ((System.Collections.ICollection)Get<object>(_g, "_spawnQueue")).GetType().GetMethod("Clear").Invoke(Get<object>(_g, "_spawnQueue"), null);
            typeof(GameBootstrap).GetMethod("DropRounds", N).Invoke(_g, null);
            Enemies.EnemyRegistry.Prune();
            var at = Arena.NearestFloor((Vector2)_p.transform.position + Vector2.up * 3f, 0.8f);
            var e = Enemies.EnemyFactory.Spawn(at, Enemies.EnemyKind.Chaser, Get<int>(_g, "_floor"), _p.transform, Get<Transform>(_g, "_enemyRoot"), elite: true);
            typeof(GameBootstrap).GetMethod("HookDeath", N).Invoke(_g, new object[] { e });
            alive.Add(e);
            var arm = e.GetComponent<EnemyArmor>();
            if (arm != null) Object.DestroyImmediate(arm);
            var h = e.GetComponent<Health>();
            h.Max = basics * _p.HitUnit;
            typeof(Health).GetProperty("Current").GetSetMethod(true).Invoke(h, new object[] { h.Max });
            return h;
        }

        static void Frame()
        {
            if (_p == null || _hp == null) { _notes.Append($"lost the player in {_now.Where} {_now.Light}/{_now.Heavy} "); End("lost"); return; }
            Clock.Restart();
            if (Time.timeScale > 0f || !Hitstop.IsActive) Think();
            Hook();
            ThinkMs += Clock.Elapsed.TotalMilliseconds; Clock.Restart();
            EditorApplication.Step();
            StepMs += Clock.Elapsed.TotalMilliseconds;
            Frames++;
            _frames++;
            if (Shots != null && _frames % ShotEvery == 0) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Shots, $"f_{_shot++:D4}.png"));
            if (_p == null || _hp == null) return;
            if (_hp.Current < _hp.Max && !_hp.IsDead) _hp.Restore(_hp.Max);
            if (_p.ArtMeter >= Tuning.CombatDepth.MeterCap - 0.01f) _capped += Time.deltaTime;
            if (_p.IsMoving) _walk += Time.deltaTime;
            Count();
            float t = Time.time - _from;
            _over = (_now.Where[0] == 'd' ? _duel != null && !_duel.IsDead : FightOn) ? 0 : _over + 1;
            if (_over > 35) End("clear");
            else if (t > (_now.Where[0] is 'b' or 'd' ? 240f : 120f)) End("timeout");
        }

        static void End(string how)
        {
            var j = _now;
            _now = null;
            _job++;
            Let();
            if (how == "lost") return;
            float t = Mathf.Max(0.1f, Time.time - _from - _over * Dt), unit = Mathf.Max(0.01f, _p.HitUnit);
            string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            var sb = new StringBuilder("{");
            sb.Append($"\"where\":\"{j.Where}\",\"light\":\"{j.Light}\",\"heavy\":\"{j.Heavy}\",\"who\":\"{j.Who.Name}\",\"pattern\":\"{j.Pattern}\",\"rep\":{j.Rep},\"end\":\"{how}\"");
            sb.Append($",\"t\":{F(t)},\"dealt\":{F(_dealt / unit)},\"dps\":{F(_dealt / unit / t)},\"taken\":{F(_taken / _hp.Max)},\"hits\":{_hits},\"dodged\":{_dodged},\"open\":{_undodged}");
            sb.Append($",\"light_d\":{F(_by[0] / unit)},\"heavy_d\":{F(_by[1] / unit)},\"art_d\":{F(_by[2] / unit)},\"lights\":{_lights},\"heavies\":{_heavies},\"heavyhit\":{_heaviesHit},\"perfect\":{_perfect},\"early\":{_early},\"late\":{_late}");
            sb.Append($",\"arts\":{_p.ArtSerial - _arts0},\"capped\":{F(_capped / t)},\"longest\":{F(_longest)},\"wait\":[{F(_wait[0])},{F(_wait[1])},{F(_wait[2])},{F(_wait[3])}],\"walk\":{F(_walk / t)},\"bodies\":{_bodies},\"left\":{F(Left())}");
            sb.Append(",\"hurt\":{").Append(string.Join(",", _hurtBy.Select(k => $"\"{k.Key}\":{F(k.Value / _hp.Max)}"))).Append("}}\n");
            System.IO.File.AppendAllText(_out, sb.ToString());
        }

        /// <summary>How much of the boss is left, or how many bodies stand.</summary>
        static float Left() => TheBoss != null ? TheBoss.Health.Current / Mathf.Max(1f, TheBoss.Health.Max) : Get<List<Enemies.EnemyController>>(_g, "_alive").Count(e => e != null);

        // ------------------------------------------------------------------ counting

        static Player.PlayerController.HeavyVerdict _verdictWas;
        static float _verdictAtWas;

        static void Count()
        {
            if (_p.HeavyVerdictAt != _verdictAtWas)
            {
                _verdictAtWas = _p.HeavyVerdictAt;
                _heavies++;
                _last = 'H';
                _heavyLanded = false;
                if (_p.LastHeavyVerdict == PlayerController.HeavyVerdict.Perfect) _perfect++;
                else if (_p.LastHeavyVerdict == PlayerController.HeavyVerdict.Early) _early++;
                else _late++;
            }
        }

        static void OnLanded(Health hp, DamageInfo info, float amount)
        {
            if (_now == null || _p == null) return;
            if (hp == _hp)
            {
                if (info.Price) return;
                _taken += amount;
                if (!info.Tick)
                {
                    _hits++;
                    if (Tracing) Trace.Append($"  HIT by {NameOf(info.Source)} act '{_act}' guard {_p.DefenseCooldown01:0.00} artc {_p.ArtCommitted} lock {_p.AttackLocked}\n");
                }
                string who = info.Tick ? "tick" : NameOf(info.Source);
                _hurtBy[who] = _hurtBy.TryGetValue(who, out float was) ? was + amount : amount;
                return;
            }
            if (info.Source != _p.gameObject || hp == null) return;
            _dealt += amount;
            _by[info.IsFinisher ? 2 : _last == 'H' || _p.Whirling || _p.SwordOut ? 1 : 0] += amount;
            if (!info.IsFinisher && _last == 'H' && !_heavyLanded) { _heavyLanded = true; _heaviesHit++; }
            if (info.Tick) return;
            _longest = Mathf.Max(_longest, Time.time - _lastHit);
            _lastHit = Time.time;
        }

        static string NameOf(GameObject o)
        {
            if (o == null) return "unknown";
            var e = o.GetComponentInParent<Enemies.EnemyController>();
            return e != null ? e.Kind.ToString() + (e.Elite ? " elite" : "") : new string(o.name.Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '.').ToArray());
        }
    }
}
