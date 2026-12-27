using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;

namespace Convergence.EditorTools
{
    // The clips of MOCK round reshape1: <reshape>1 is level I; 2a, 2b, 2c are the steps a Refine may roll at level II.
    // Distances are units from the figure's start; the posts stand where each string will meet them.
    public static partial class MotionSheet
    {
        static readonly Color Pale = new(0.86f, 0.92f, 1f);

        static IEnumerator<float> Clips(string clip)
        {
            string kind = clip.Substring(0, clip.Length - (clip.EndsWith("1") ? 1 : 2)), step = clip.Substring(kind.Length);
            return kind switch
            {
                "thrown" => ThrownClip(step), "charge" => ChargeClip(step), "leap" => LeapClip(step), "whirlwind" => WhirlwindClip(step),
                "whirl" => WhirlClip(step), "needle" => NeedleClip(step), "dancer" => DancerClip(step), _ => null,
            };
        }

        // ---- today's heavies, where a level leaves one alone ----
        static IEnumerator<float> Drive()
        {
            Charge(AttackMotion.HeavyDrive); yield return RHold;
            float s = Go(AttackMotion.HeavyDrive, RHeavy); Move(0.40f, 0.22f); yield return s;
            HitAhead(1.6f, 0.18f, 0.05f); yield return RHeavy - s;
        }
        static IEnumerator<float> Crash()
        {
            ChargeSpin(); yield return RHold;
            float s = Go(AttackMotion.HeavyCrash, RHeavy); Move(0.30f, 0.22f); yield return s;
            HitAhead(1.6f, 0.2f, 0.07f); yield return RHeavy - s;
        }

        // ---- HEAVY: Thrown Blade ----
        static IEnumerator<float> ThrownClip(string step)
        {
            At(step == "1" ? 1.9f : 1.7f); At(3.0f); At(4.3f);
            const float far = 5.2f, fly = 0.42f;
            yield return 0.2f;
            Charge(AttackMotion.Cast); yield return RHold;
            float s = Go(AttackMotion.Cast, 0.8f, smear: false); yield return s;
            Out(far, fly); yield return fly;
            if (step == "1" || step == "2a")
            {
                yield return 0.06f;
                FlyTo(_rpos.x + 0.35f, 0.34f, -0.10f); yield return 0.34f;
                Catch(); yield return 0.16f;
                if (step == "1") { var c = Crash(); while (c.MoveNext()) yield return c.Current; yield break; }
                // the second is thrown too: overhead, out and back again
                Charge(AttackMotion.Throw); yield return RHold;
                s = Go(AttackMotion.Throw, 0.8f, smear: false); yield return s;
                Out(far, fly); yield return fly + 0.06f;
                FlyTo(_rpos.x + 0.35f, 0.34f, -0.10f); yield return 0.34f;
                Catch(); yield return 0.3f; yield break;
            }
            yield return 0.03f; Stick(12f); yield return 0.45f;
            if (step == "2b")
            {
                // the second heavy calls it home through everyone: the empty hand drawn back, then the catch
                Charge(AttackMotion.Cast); yield return RHold;
                _rchargeAt = -1f; _bat.y = 0.08f;
                FlyTo(_rpos.x + 0.35f, 0.30f, -0.22f); yield return 0.30f;
                Catch(); _rstop = 0.05f;
                float k = Go(AttackMotion.CycloneSpin, 0.7f); yield return k;
                Ring(_rpos.x, 0.4f, 1.5f, 0.3f, Pale, false); HitAhead(1.9f, 0.15f); yield return 0.5f;
            }
            else
            {
                // the second heavy takes you to it, and out of the ground with a rising cut
                Charge(AttackMotion.HeavyThrust); yield return RHold;
                _rchargeAt = -1f; _rr.PlayAttack(AttackMotion.HeavyThrust, 0.6f, false);
                float dx = far - 0.35f - _rpos.x; Ghosts(0.22f, 5);
                var pass = Passing(() => _rpos.x, 0.05f);
                Move(dx, 0.22f, 0f, true); Over(0.22f, _ => pass()); yield return 0.23f;
                Catch(); Face(false);
                float k = Go(AttackMotion.HeavyUpheave, 0.9f); yield return k;
                HitSpan(_rpos.x - 1.6f, _rpos.x, -0.35f, 0.07f); yield return 0.6f;
            }
        }

        // ---- HEAVY: Charge ----
        static IEnumerator<float> ChargeClip(string step)
        {
            var a = At(1.6f); var b = At(step == "2a" ? 2.5f : 2.8f); var c = At(step == "2b" ? 3.7f : step == "2a" ? 3.4f : 4.0f);
            yield return 0.2f;
            Charge(AttackMotion.HeavyDrive); yield return RHold;
            float run = 0.36f, dx = step == "2c" ? 3.4f : step == "2a" ? 4.1f : step == "2b" ? 3.3f : 2.9f;
            float s = Go(AttackMotion.HeavyDrive, 1.1f); yield return s * 0.5f;
            Ghosts(run, 7);
            Move(dx, run, 0f, true);
            if (step == "2b")
            {
                // everyone met rides the point to the end of the run
                Over(run, _ => { foreach (var p in new[] { a, b, c }) { if (!p.Carried && p.X0 <= _rpos.x + 0.95f) { p.Carried = true; Hit(p, 0f); } if (p.Carried) p.X0 = Mathf.Max(p.X0, _rpos.x + 0.95f + 0.22f * (p == a ? 0f : p == b ? 1f : 2f)); } });
                yield return run; _rstop = 0.06f; HitAhead(1.9f, 0.05f); yield return 0.42f;
                var crash = Crash(); while (crash.MoveNext()) yield return crash.Current; yield break;
            }
            var pass = Passing(() => _rpos.x + 0.6f, 0.10f, 0.02f); Over(run, _ => pass());
            yield return run;
            if (step == "2c")
            {
                // the run ends in a wide turning cut
                float k = Go(AttackMotion.CycloneSpin, 0.8f); yield return k * 0.7f;
                Ring(_rpos.x, 0.5f, 1.7f, 0.3f, Pale); HitAhead(1.8f, 0.3f, 0.06f, 1.8f); yield return 0.55f;
                var crash = Crash(); while (crash.MoveNext()) yield return crash.Current; yield break;
            }
            yield return 0.40f;
            if (step == "1") { var crash = Crash(); while (crash.MoveNext()) yield return crash.Current; yield break; }
            // the second runs back through them
            Face(false); Charge(AttackMotion.HeavyDrive); yield return RHold;
            s = Go(AttackMotion.HeavyDrive, 1.1f); yield return s * 0.5f;
            Ghosts(run, 7); Move(-dx, run, 0f, true);
            var back = Passing(() => _rpos.x - 0.6f, -0.10f, 0.02f); Over(run, _ => back());
            yield return run + 0.5f;
        }

        // ---- HEAVY: Leap ----
        static IEnumerator<float> LeapOnto(float dx, float peak, float reach, bool quick = false)
        {
            Charge(AttackMotion.HeavyUpheave); yield return RHold;
            float air = quick ? 0.40f : 0.56f, slam = 0.7f;
            float down = _rr.StrikeDrawnSeconds(AttackMotion.SunderSlam, slam);
            Go(AttackMotion.StarLeap, air, smear: false); Leap(dx, air, peak);
            yield return air - down;
            Go(AttackMotion.SunderSlam, slam); yield return down;
            _rstop = 0.07f; HitSpan(_rpos.x - 0.6f, _rpos.x + reach, 0.18f);
            Ring(_rpos.x + 0.7f, 0.2f, 1.0f, 0.28f, Pale); Cracks(_rpos.x + 0.35f, _rpos.x + 1.1f, 0.12f);
            yield return 0.42f;
        }
        static IEnumerator<float> LeapClip(string step)
        {
            At(1.6f); At(3.9f); At(4.7f, -0.35f);
            yield return 0.2f;
            if (step == "2a") { var h = LeapOnto(0.9f, 0.55f, 1.5f, quick: true); while (h.MoveNext()) yield return h.Current; var f = LeapOnto(2.3f, 1.05f, 1.7f); while (f.MoveNext()) yield return f.Current; yield break; }
            var d = Drive(); while (d.MoveNext()) yield return d.Current;
            float start = _rpos.x;
            var l = LeapOnto(2.7f, 1.05f, 1.7f); while (l.MoveNext()) yield return l.Current;
            if (step == "2b")
            {
                // springs off the landing, back to where it began
                Ghosts(0.34f, 5); Go(AttackMotion.AscentRise, 0.55f); HitAhead(1.6f, 0.12f);
                Leap(start - _rpos.x, 0.38f, 0.75f); yield return 0.75f;
            }
            else if (step == "2c")
            {
                // the ground opens on ahead a beat after
                for (int i = 0; i < 4; i++) { float x = _rpos.x + 0.9f + i * 0.45f; Cracks(x, x + 0.5f, 0.1f); Cut(x + 0.2f, -0.15f, 0.55f, 82f, 0.22f, new Color(1f, 0.86f, 0.55f)); HitSpan(x - 0.1f, x + 0.5f, 0.12f); yield return 0.07f; }
                yield return 0.5f;
            }
        }

        // ---- HEAVY: Whirlwind ----
        static IEnumerator<float> Turns(int n, float dx, bool draw = false)
        {
            Charge(AttackMotion.HeavyWhirl); yield return RHold;
            for (int i = 0; i < n; i++)
            {
                Go(AttackMotion.CycloneSpin, 0.42f);
                Move(dx / n, 0.36f, 0f, true);
                if (draw) foreach (var p in _posts) { var q = p; float from = q.X0; Over(0.36f, u => { float to = _rpos.x + (q.X0 >= _rpos.x ? 1.0f : -1.0f); q.X0 = Mathf.MoveTowards(q.X0, to, 2.2f * Step); }); }
                yield return 0.16f;
                Ring(_rpos.x, 1.0f, 1.45f, 0.2f, Pale, false);
                HitAhead(1.6f, draw ? 0f : 0.05f, 0f, 1.5f);
                yield return 0.20f;
            }
        }
        static IEnumerator<float> WhirlwindClip(string step)
        {
            At(1.6f); At(3.0f, 0.3f); At(step == "2b" ? 5.0f : 3.8f, -0.3f); if (step == "2b") At(-1.5f, 0.25f);
            yield return 0.2f;
            if (step == "2a") { var t = Turns(6, 3.2f); while (t.MoveNext()) yield return t.Current; yield return 0.3f; yield break; }
            var d = Drive(); while (d.MoveNext()) yield return d.Current;
            var w = Turns(3, step == "2b" ? 1.0f : 1.8f, step == "2b"); while (w.MoveNext()) yield return w.Current;
            if (step == "2c")
            {
                // the last turn comes up and over
                Go(AttackMotion.HeavySpinRise, 0.42f, smear: false); yield return 0.34f;
                float s = Go(AttackMotion.HeavyCrash, 0.9f); Move(0.35f, 0.2f); yield return s;
                HitAhead(1.7f, 0.35f, 0.08f); Cracks(_rpos.x + 0.5f, _rpos.x + 1.5f, 0.12f); Ring(_rpos.x + 1f, 0.2f, 1.1f, 0.28f, Pale);
            }
            yield return 0.4f;
        }

        // ---- LIGHT: Whirl ----
        static IEnumerator<float> WhirlClip(string step)
        {
            At(1.25f); At(-1.25f, 0.2f); At(step == "2b" ? 3.1f : 2.6f, 0.25f);
            yield return 0.2f;
            for (int i = 0; i < 2; i++)
            {
                if (step == "2a") { Go(AttackMotion.CycloneSpin, 0.55f); yield return 0.24f; Ring(_rpos.x, 0.9f, 1.4f, 0.18f, Pale, false); HitAhead(1.5f, 0.05f, 0f, 1.5f); yield return 0.26f; }
                else { float s = Go(i == 0 ? AttackMotion.CrescentCut : AttackMotion.Rise, RBasic); yield return s; HitAhead(1.5f, 0.05f); yield return RBasic - s; }
            }
            if (step == "2c") { Ghosts(0.4f, 5); Move(2.0f, 0.42f, 0.05f, true); }
            Go(AttackMotion.CycloneSpin, 0.75f); yield return 0.30f;
            Ring(_rpos.x, 0.9f, 1.6f, 0.22f, Pale); HitAhead(1.6f, 0.2f, 0.05f, 1.6f);
            if (step == "2b") { yield return 0.06f; Ring(_rpos.x, 1.3f, 3.4f, 0.42f, Color.white); yield return 0.22f; HitSpan(2.4f, 4f, 0.2f); }
            yield return 0.55f;
        }

        // ---- LIGHT: Needle ----
        static IEnumerator<float> NeedleClip(string step)
        {
            At(1.5f); At(2.4f); At(step == "2c" ? 4.4f : 3.5f);
            yield return 0.2f;
            void Stab(float reach, float y = 0f)
            {
                Cut(_rpos.x + reach * 0.62f, 0.02f + y, reach * 0.9f, 0f, 0.13f); HitAhead(reach, 0.05f);
                if (step == "2c") { Cut(_rpos.x + reach + 1.0f, 0.02f, 1.7f, 0f, 0.20f, Pale, 0.03f); HitSpan(_rpos.x + reach, _rpos.x + reach + 2f, 0.05f); }
            }
            for (int i = 0; i < 2; i++)
            {
                if (step == "2b")
                    for (int j = 0; j < 2; j++) { float s = Go(AttackMotion.Thrust, 0.26f, alt: j == 1, smear: false); Move(0.06f, 0.08f); yield return s; Stab(2.0f, j == 0 ? 0.09f : -0.07f); yield return 0.27f - s; }
                else { float s = Go(i == 0 ? AttackMotion.UndertowThrust : AttackMotion.Thrust, RBasic, smear: false); Move(0.14f, 0.12f); yield return s; Stab(2.2f); yield return RBasic - s; }
            }
            if (step == "2a")
            {
                _rr.SetSwingHop(0f); _rr.HoldSwingStart(AttackMotion.Lunge, false, 0.14f); yield return 0.14f;
                float s = Go(AttackMotion.Lunge, 0.85f, smear: false); Ghosts(0.18f, 4); Move(1.5f, 0.18f); yield return Mathf.Max(0.16f, s);
                Cut(_rpos.x + 1.2f, 0.02f, 2.6f, 0f, 0.18f); HitAhead(2.2f, 0.25f, 0.06f, 0.6f); yield return 0.6f;
            }
            else { float s = Go(AttackMotion.Chop, 0.8f); Move(0.25f, 0.2f); yield return s; HitAhead(1.6f, 0.2f, 0.05f); yield return 0.6f; }
        }

        // ---- LIGHT: Dancer ----
        static IEnumerator<float> DancerClip(string step)
        {
            var a = At(1.5f); if (step != "2c") At(2.1f, 0.35f); else At(2.2f, 0.35f);
            float start = _rpos.x; int side = 1;
            yield return 0.2f;
            IEnumerator<float> Pass(AttackMotion m, float len, bool strong)
            {
                float dx = 1.5f + (strong ? 0.3f : 0f);
                float wait = Mathf.Max(0.02f, Starts(m, len)); Go(m, len); yield return wait;
                Ghosts(0.16f, 4); Move(side * (a.X0 > _rpos.x == side > 0 ? Mathf.Abs(a.X0 - _rpos.x) + 1.25f : dx), 0.17f, 0f, true);
                yield return 0.09f;
                HitSpan(0.9f, 2.7f, 0.05f * side, strong ? 0.05f : 0.02f);
                if (step == "2b") { float sx = side; Cut(1.75f, 0.06f, 2.2f, 10f * sx, 0.12f, Pale, 0.42f); After(0.42f, () => HitSpan(0.9f, 2.7f, 0.04f)); Cut(1.75f, 0.06f, 1.6f, 10f * sx, 0.40f, new Color(0.45f, 0.52f, 0.68f)); }
                yield return 0.12f;
                side = -side; Face(side > 0);
                yield return Mathf.Max(0.02f, len - wait - 0.21f);
            }
            bool all = step == "2a" || step == "2b";
            for (int i = 0; i < 2; i++)
            {
                if (all) { var p = Pass(i == 0 ? AttackMotion.CrescentCut : AttackMotion.CycloneCut, 0.52f, false); while (p.MoveNext()) yield return p.Current; }
                else { float s = Go(i == 0 ? AttackMotion.CrescentCut : AttackMotion.Rise, RBasic); yield return s; HitAhead(1.6f, 0.05f); yield return RBasic - s; }
            }
            var last = Pass(AttackMotion.CrescentCut, 0.7f, true); while (last.MoveNext()) yield return last.Current;
            if (step == "2c")
            {
                // back again the way it came, cutting through once more
                Ghosts(0.18f, 5); Go(AttackMotion.CycloneCut, 0.55f); Move(start - _rpos.x, 0.2f, 0.06f, true); yield return 0.16f;
                HitSpan(0.9f, 2.7f, -0.05f, 0.04f); yield return 0.2f; Face(true); yield return 0.4f;
            }
            else yield return 0.4f;
        }
    }
}
