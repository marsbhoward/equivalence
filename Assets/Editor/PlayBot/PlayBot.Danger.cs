using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;
using Convergence.Enemies;
using Convergence.Player;

namespace Convergence.EditorTools
{
    /// <summary>
    /// What is coming, and what this player does about it. Shapes drawn on the floor (BlastTell) are stepped out of, or met with the
    /// guard at the last moment; shots are side-stepped. Everything else is judged AS IT LANDS (<see cref="Hook"/>): if a dash could
    /// have been pressed right then, the correct player pressed it, and the human one did some of the time - so a blow taken while
    /// committed or recharging is the build's, on any enemy or boss, with no code of its own.
    /// </summary>
    public static partial class PlayBot
    {
        static System.Random _rng = new(1);
        static float Roll() => (float)_rng.NextDouble();
        static float Gauss() => Mathf.Sqrt(-2f * Mathf.Log(1f - Roll())) * Mathf.Cos(2f * Mathf.PI * Roll());

        class Seen { public float At, First, Rate, Notice, GuardAt; public bool Ignored, Walks; public float Was; }
        static readonly Dictionary<Object, Seen> _seen = new();

        static readonly FieldInfo TRadius = typeof(BlastTell).GetField("_radius", N), THalf = typeof(BlastTell).GetField("_halfAngle", N),
            TDir = typeof(BlastTell).GetField("_dir", N), TCone = typeof(BlastTell).GetField("_cone", N), TArms = typeof(BlastTell).GetField("_arms", N), TSpent = typeof(BlastTell).GetField("_flashUntil", N);

        const float Body = 0.3f;
        static float _dashFor, _graceUntil;
        static Vector2 _dashWay;

        /// <summary>A dash could be pressed this instant and would come out.</summary>
        static bool CanGuard => _p.DefenseReady && !_p.ArtCommitted && !_p.Statue && !_p.Staggered && !_p.Drinking;

        static void Hook()
        {
            if (_hp.BlocksHit == null) _hp.BlocksHit = Judge;
        }

        static bool Judge(DamageInfo info)
        {
            if (info.Tick || info.Price) return false;
            if (Time.time <= _graceUntil) return true;
            if (!CanGuard) { _undodged++; return false; }
            if (Roll() > _now.Who.Dodge * (_p.HeavyCharging ? _now.Who.DodgeCharging : 1f)) return false;
            _dodged++;
            // The dash it was: pressed now, away from the blow, and nothing lands before it is out.
            _graceUntil = Time.time + 0.07f;
            _dashFor = 0.05f;
            Vector2 me = _p.transform.position, from = info.Source != null ? (Vector2)info.Source.transform.position : me - _p.Facing;
            Vector2 away = me - from;
            _dashWay = BestWay(me, away.sqrMagnitude > 0.01f ? new Vector2(-away.y, away.x).normalized * (Roll() < 0.5f ? 1f : -1f) + away.normalized * 0.6f : Vector2.down, 2.5f);
            return true;
        }

        /// <summary>The way out of what is about to land here, or null; <paramref name="guard"/>: press the guard instead.</summary>
        static Vector2? Escape(out bool guard)
        {
            guard = false;
            Vector2 me = _p.transform.position;
            float now = Time.time, speed = 4.2f;
            Vector2? way = null;
            float soonest = 9f;
            foreach (var t in Object.FindObjectsByType<BlastTell>(FindObjectsSortMode.None))
            {
                if ((float)TSpent.GetValue(t) > 0f) continue;
                Vector2 at = t.Anchor + (t.transform.parent != null ? (Vector2)t.transform.parent.position : Vector2.zero);
                float r = (float)TRadius.GetValue(t) / TexelFx.Body;
                var arms = (Vector2[])TArms.GetValue(t);
                bool cone = (bool)TCone.GetValue(t);
                Vector2 off = me - at, dir = ((Vector2)TDir.GetValue(t)).normalized;
                float d = off.magnitude;
                if (!_seen.TryGetValue(t, out var s))
                {
                    var who = _now.Who;
                    _seen[t] = s = new Seen { First = now, Was = t.Progress, At = now, Notice = now + Mathf.Max(0.02f, who.React + who.ReactSd * Gauss()), Ignored = Roll() > who.Sees,
                                              Walks = Roll() < who.Walks, GuardAt = Mathf.Clamp(0.10f + who.GuardSd * Gauss(), 0f, 0.4f) };
                }
                if (now - s.At > 0.1f) { s.Rate = (t.Progress - s.Was) / (now - s.At); s.Was = t.Progress; s.At = now; }
                if (s.Ignored || now < s.Notice) continue;
                float left = s.Rate > 0.01f ? (1f - t.Progress) / s.Rate - (now - s.At) * 0f : 0.5f;
                // Inside it? And how far, which way, to be out of it.
                Vector2 go; float far;
                if (arms != null)
                {
                    go = Vector2.zero; far = -1f;
                    foreach (var a in arms)
                    {
                        var n = a.normalized;
                        float along = Vector2.Dot(off, n), side = off.x * n.y - off.y * n.x;
                        if (along > -0.2f && along < r && Mathf.Abs(side) < 0.55f) { go = new Vector2(n.y, -n.x) * (side >= 0f ? 1f : -1f); far = 0.6f - Mathf.Abs(side); }
                    }
                    if (far < 0f) continue;
                }
                else if (cone)
                {
                    float half = (float)THalf.GetValue(t);
                    float turn = Vector2.SignedAngle(dir, off);
                    if (d > r + 0.05f || Mathf.Abs(turn) > half + 6f) continue;
                    float side = Mathf.Max(0f, half + 8f - Mathf.Abs(turn)) * Mathf.Deg2Rad * Mathf.Max(d, 0.5f), back = r + 0.15f - d;
                    go = back < side ? off.normalized : new Vector2(-off.y, off.x).normalized * (turn >= 0f ? 1f : -1f);
                    far = Mathf.Min(side, back);
                }
                else
                {
                    if (d > r + 0.1f) continue;
                    go = d > 0.05f ? off / d : Vector2.down;
                    far = r + 0.25f - d;
                }
                bool burning = t.Progress >= 0.999f;   // a flame that lasts: walked out of, never waited for
                if (burning) left = 0.05f;
                if (left > soonest) continue;
                soonest = left;
                float need = far / speed;
                // The guard at the last moment takes the blow whole and hands back a counter: the correct player always has it ready to.
                if (CanGuard && !burning && (!s.Walks || need > left))
                {
                    if (left <= s.GuardAt) guard = true;
                    continue;
                }
                if (left <= need + _now.Who.Margin + Mathf.Clamp(Cooldown, 0f, 0.4f)) way = BestWay(me, go, far + 0.3f);
            }
            if (way.HasValue || guard) return way;

            // A dasher's line, from the tell to the end of the rush: off it, or the guard as it arrives.
            foreach (var e in EnemyRegistry.All)
            {
                if (e == null || e.Kind != EnemyKind.Dasher || e.CurrentDasherPhase is EnemyController.DasherPhase.Approach or EnemyController.DasherPhase.Spent or EnemyController.DasherPhase.Evading) continue;
                Vector2 off = me - (Vector2)e.transform.position, dir = e.DasherAim.normalized;
                float along = Vector2.Dot(off, dir), side = off.x * dir.y - off.y * dir.x;
                if (along < 0f || along > 7f || Mathf.Abs(side) > 0.75f) continue;
                var s = See(e, now);
                if (s.Ignored || now < s.Notice) continue;
                if (e.DasherDashing && CanGuard && along / Tuning.Enemy.DasherDashSpeed <= Mathf.Max(0.05f, s.GuardAt)) { guard = true; return null; }
                return BestWay(me, new Vector2(dir.y, -dir.x) * (side >= 0f ? 1f : -1f), 1.2f);
            }
            // Where a shell will come down.
            foreach (var shell in Object.FindObjectsByType<MortarShell>(FindObjectsSortMode.None))
            {
                if (!shell.Hostile) continue;
                Vector2 off = me - Get<Vector2>(shell, "_to");
                if (off.magnitude > ShellOut) continue;
                var s = See(shell, now);
                if (s.Ignored || now < s.Notice) continue;
                return BestWay(me, off.sqrMagnitude > 0.01f ? off : Vector2.down, 1.2f);
            }

            foreach (var shot in EnemyProjectile.Live)
            {
                if (shot == null || !shot.Hostile) continue;
                Vector2 off = me - shot.Position, dir = shot.Direction.normalized;
                float along = Vector2.Dot(off, dir), side = off.x * dir.y - off.y * dir.x;
                if (along < 0f || along > 4.5f || Mathf.Abs(side) > shot.Radius + Body + 0.1f) continue;
                if (!_seen.TryGetValue(shot, out var s))
                    _seen[shot] = s = new Seen { Notice = now + _now.Who.React * 0.6f, Ignored = Roll() > _now.Who.SideSteps };
                if (s.Ignored || now < s.Notice) continue;
                return BestWay(me, new Vector2(dir.y, -dir.x) * (side >= 0f ? 1f : -1f), 1f);
            }
            return null;
        }

        const float ShellOut = 1.35f;

        /// <summary>A danger met again: the notice taken of it stands for a few seconds, then it is a new one.</summary>
        static Seen See(Object o, float now)
        {
            if (_seen.TryGetValue(o, out var s) && now - s.First < 3f) return s;
            var who = _now.Who;
            return _seen[o] = new Seen { First = now, At = now, Notice = now + Mathf.Max(0.02f, who.React + who.ReactSd * Gauss()), Ignored = Roll() > who.Sees,
                                         Walks = Roll() < who.Walks, GuardAt = Mathf.Clamp(0.10f + who.GuardSd * Gauss(), 0f, 0.4f) };
        }

        /// <summary>The open way nearest to the one wanted.</summary>
        static Vector2 BestWay(Vector2 me, Vector2 want, float far)
        {
            want = want.sqrMagnitude > 0.0001f ? want.normalized : Vector2.right;
            float best = float.MinValue; Vector2 go = want;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                var d = new Vector2(want.x * Mathf.Cos(a) - want.y * Mathf.Sin(a), want.x * Mathf.Sin(a) + want.y * Mathf.Cos(a));
                float free = NavField.FreeDistance(me, d, far, out float pit);
                float score = Vector2.Dot(d, want) - (1f - Mathf.Clamp01(free / Mathf.Max(0.1f, far))) * 2.5f - (pit > 0f ? 1.2f : 0f);
                if (score > best) { best = score; go = d; }
            }
            return go;
        }
    }
}
