using UnityEngine;
using Convergence.Art;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Enemies
{
    /// <summary>
    /// THE STEP BACK (COMBAT-DEPTH.md, "Enemies answer it"): an enemy whose armour has just broken gives a
    /// short distance of ground - a reset, not a flight - each kind in its own way (the user's picks, round
    /// back1, 2026-12-22). A beat of reeling, the move, then it is itself again.
    ///
    /// EnemyController decides when (its Retreat partial) and holds its own steering and attacks back while this
    /// owns the body. It poses the body through TexelVisual.Pose, with frames the kind already has - never a
    /// tell's. A hit that flinches it <see cref="Stop"/>s it where it is.
    /// </summary>
    [DefaultExecutionOrder(50)]   // after EnemyController, whose FixedUpdate sets the damping this clears
    public class EnemyRetreat : MonoBehaviour
    {
        /// <summary>One instant of a move: how far along the ground (0..1 of the distance), off to the side and off
        /// the floor (world units), and the frame.</summary>
        struct Pose { public float Along, Side, Lift; public int Frame; }

        EnemyController _enemy;
        TexelVisual _visual;
        Rigidbody2D _rb;
        SpriteRenderer _sr, _shadow;
        Health _health;
        Vector2 _from, _dir;
        float _distance, _t, _reel, _move, _pause, _lift;
        int _beat;

        public bool Active { get; private set; }
        /// <summary>The whole of it, reel to rest.</summary>
        public float Seconds => _reel + _move;

        /// <summary>Where it will stand when it has landed.</summary>
        public Vector2 Landing => _from + _dir * _distance;

        const float Texel = 1f / TexelRig.TexelsPerUnit;

        /// <summary>Step this body back from <paramref name="threat"/>. <paramref name="pause"/>: how long after it
        /// lands before it may start an attack.</summary>
        public static EnemyRetreat Begin(EnemyController enemy, Vector2 threat, float distance, float pause)
        {
            var r = enemy.GetComponent<EnemyRetreat>();
            if (r == null) r = enemy.gameObject.AddComponent<EnemyRetreat>();
            r.Go(enemy, threat, distance, pause);
            return r;
        }

        void Go(EnemyController enemy, Vector2 threat, float distance, float pause)
        {
            _enemy = enemy;
            _visual = GetComponentInChildren<TexelVisual>();
            _rb = GetComponent<Rigidbody2D>();
            _sr = _visual != null ? _visual.GetComponent<SpriteRenderer>() : null;
            _health = GetComponent<Health>();
            _pause = pause;
            _from = _rb.position;
            _dir = Open(_from, (_from - threat).sqrMagnitude > 1e-4f ? (_from - threat).normalized : Vector2.up, distance);
            _distance = distance;
            _t = 0f;
            _beat = 0;
            _seenAt = Time.time;
            (_reel, _move) = Times(enemy.Kind);
            Active = true;
        }

        /// <summary>Away from the threat, or the nearest turn from it that has floor to land on.</summary>
        static Vector2 Open(Vector2 from, Vector2 away, float distance)
        {
            // First a way no wall, column or pit lies across, then any with floor at the end of it.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 7; i++)
                {
                    float deg = (i + 1) / 2 * 28f * (i % 2 == 0 ? 1f : -1f);
                    Vector2 d = Quaternion.Euler(0f, 0f, deg) * away, to = from + d * distance;
                    if (!Arena.OnFloor(to, 0.3f) || !Arena.OnFloor(from + d * distance * 0.5f, 0.3f)) continue;
                    if (pass == 0 && !NavField.ClearLine(from, to)) continue;
                    return d;
                }
            return away;
        }

        static (float reel, float move) Times(EnemyKind kind) => kind switch
        {
            EnemyKind.Chaser => (0.12f, 0.56f),
            EnemyKind.Ranged => (0.12f, 0.40f),
            EnemyKind.Bomb => (0.06f, 0.60f),
            EnemyKind.Dasher => (0.10f, 0.46f),
            EnemyKind.Mortar => (0.14f, 0.56f),
            _ => (0.10f, 0.50f),
        };

        /// <summary>The kinds with a step of their own: the Eye is rooted, and the Watcher, the Lion and the Bell
        /// carry no armour to lose.</summary>
        public static bool Has(EnemyKind kind) => kind is EnemyKind.Chaser or EnemyKind.Ranged or EnemyKind.Bomb
            or EnemyKind.Dasher or EnemyKind.Mortar or EnemyKind.Maelstrom;

        static float Out(float u) => 1f - (1f - u) * (1f - u);
        static float Out3(float u) => 1f - (1f - u) * (1f - u) * (1f - u);
        static float InOut(float u) => u * u * (3f - 2f * u);
        static float Arc(float u) => 4f * u * (1f - u);
        static int Flip(float t, float seconds, int a, int b) => Mathf.FloorToInt(t / seconds) % 2 == 0 ? a : b;

        /// <summary>Where the move is at <paramref name="u"/> (0..1, after the reel; under 0 is the reel).</summary>
        Pose At(float u)
        {
            var p = new Pose { Along = Mathf.Clamp01(u) };
            float t = Mathf.Max(0f, u) * _move;
            switch (_enemy.Kind)
            {
                case EnemyKind.Chaser:
                {
                    // Two heavy steps back, eyes on you: each goes and plants.
                    if (u < 0f) { p.Frame = (int)ChaserFrame.Recover; p.Along = 0f; return p; }
                    float half = u < 0.5f ? u * 2f : u * 2f - 1f;
                    p.Along = (u < 0.5f ? 0f : 0.5f) + 0.5f * InOut(Mathf.Clamp01(half / 0.75f));
                    p.Lift = half < 0.75f ? Texel * 2f * Arc(half / 0.75f) : -Texel;
                    p.Frame = (int)ChaserFrame.Walk3 - Mathf.Min(3, Mathf.FloorToInt(u * 4f));
                    return p;
                }
                case EnemyKind.Ranged:
                {
                    // Presses down on its tail and springs.
                    if (u < 0f) { p.Frame = (int)RangedFrame.Kite1; p.Along = 0f; p.Lift = -Texel; return p; }
                    float k = Mathf.Clamp01(u / 0.8f);
                    p.Along = k;
                    p.Lift = 0.62f * Arc(k);
                    p.Frame = k < 1f ? (int)RangedFrame.Walk1 : (int)RangedFrame.Kite0;
                    return p;
                }
                case EnemyKind.Bomb:
                    // Blown back by its own heat, slowing as it goes.
                    if (u < 0f) { p.Frame = (int)BombFrame.Spent; p.Along = 0f; return p; }
                    p.Along = Out3(u);
                    p.Frame = Flip(t, 0.12f, (int)BombFrame.Banked0, (int)BombFrame.Banked1);
                    p.Lift = 0.10f * Mathf.Sin(u * Mathf.PI);
                    return p;

                case EnemyKind.Dasher:
                {
                    // Two quick springs, never taking its eyes off you.
                    if (u < 0f) { p.Frame = (int)DasherFrame.Reel0; p.Along = 0f; return p; }
                    float half = u < 0.5f ? u * 2f : u * 2f - 1f, k = Mathf.Clamp01(half / 0.82f);
                    p.Along = u < 0.5f ? 0.55f * k : 0.55f + 0.45f * k;
                    p.Lift = (u < 0.5f ? 0.26f : 0.18f) * Arc(k);
                    p.Frame = k < 1f ? (int)DasherFrame.Land : (int)DasherFrame.Braced;
                    return p;
                }
                case EnemyKind.Mortar:
                    // Backs off on its belly, swaying.
                    if (u < 0f) { p.Frame = (int)MortarFrame.Jolt; p.Along = 0f; return p; }
                    p.Along = Out(u);
                    p.Side = 0.09f * Mathf.Sin(u * Mathf.PI * 4f);
                    p.Frame = (int)MortarFrame.Walk3 - Mathf.FloorToInt(t / 0.07f) % 4;
                    return p;

                case EnemyKind.Maelstrom:
                    // A surge, turning as it goes (never a sink: that is how its attack starts).
                    if (u < 0f) { p.Frame = (int)MaelstromFrame.Turn0; p.Along = 0f; return p; }
                    p.Along = Out(u);
                    p.Lift = 0.14f * Mathf.Sin(u * Mathf.PI);
                    p.Frame = (int)MaelstromFrame.Turn7 - Mathf.FloorToInt(t / 0.04f) % 8;
                    return p;
            }
            p.Along = Out(Mathf.Clamp01(u));
            return p;
        }

        Vector2 Spot(in Pose p) => _from + _dir * (_distance * p.Along) + new Vector2(-_dir.y, _dir.x) * p.Side;

        float U(float t) => t < _reel ? -1f : Mathf.Clamp01((t - _reel) / _move);

        void FixedUpdate()
        {
            if (!Active) return;
            // Driven like a lunge: at the declared path, a wall or a lip still stopping it.
            _rb.linearDamping = 0f;
            float next = _t + (Time.time - _seenAt) + Time.fixedDeltaTime;
            // Capped, so a body held up by a wall or another enemy doesn't leap the ground it lost.
            _rb.linearVelocity = Vector2.ClampMagnitude((Spot(At(U(next))) - _rb.position) / Time.fixedDeltaTime, MaxSpeed);
        }

        const float MaxSpeed = 14f, DropSpeed = 6f;
        float _seenAt;

        void Update()
        {
            if (!Active)
            {
                // Stopped off the floor: down it comes, quickly.
                if (_lift != 0f) Raise(Mathf.MoveTowards(_lift, 0f, DropSpeed * Time.deltaTime));
                return;
            }
            if ((_health != null && _health.IsDead) || !_rb.simulated) { Stop(); return; }
            _t += Time.deltaTime;
            _seenAt = Time.time;
            float u = U(_t);
            var p = At(u);
            Beats(u);

            // Facing the threat; going straight up or down it keeps the side it had.
            bool left = Mathf.Abs(_dir.x) < 0.15f ? _visual != null && _visual.FacingLeft : _dir.x > 0f;
            if (_visual != null) _visual.Pose(p.Frame, left);
            Raise(p.Lift);
            if (_t >= Seconds) End();
        }

        void Raise(float lift)
        {
            _lift = lift;
            if (_sr == null) return;
            float y = Mathf.Round(lift / Texel) * Texel;
            _sr.transform.localPosition = new Vector3(0f, y, 0f);
            Shadow(y);
        }

        /// <summary>It is itself again: standing, facing you, its attacks held off for the pause.</summary>
        void End()
        {
            if (!Active) return;
            Stop();
            _rb.linearVelocity = Vector2.zero;
            Raise(0f);
            _enemy.DenyTurns(_pause);
        }

        /// <summary>Caught part way (a hit that flinches it, a root, a fall): the body is its own again where it is, and
        /// whatever stopped it decides what it does next. Its speed is left alone - the hit may have shoved it.</summary>
        public void Stop()
        {
            if (!Active) return;
            Active = false;
            _rb.linearDamping = Tuning.Enemy.BodyDamping;
            if (_visual != null) _visual.Pose(-1, false);
        }

        void OnDisable() { Stop(); if (_lift != 0f) Raise(0f); }

        // ---- the ground's answer ----

        Vector2 Feet => (Vector2)transform.position + new Vector2(0f, (_sr != null && _sr.sprite != null ? _sr.sprite.bounds.min.y : -0.3f) + 2f * Texel);

        void Shadow(float lift)
        {
            if (_shadow == null)
            {
                var go = new GameObject("retreat.shadow");
                go.transform.SetParent(transform, false);
                _shadow = go.AddComponent<SpriteRenderer>();
                _shadow.sortingOrder = SortingOrders.GroundFx;
                float w = _enemy.Kind == EnemyKind.Chaser ? 1.0f : 0.7f;
                SteppedShadow.Apply(_shadow, w, w * 0.34f, TexelRig.TexelsPerUnit);
                _shadow.color = new Color(0f, 0f, 0f, 0.34f);
            }
            _shadow.enabled = lift > Texel * 2.5f;
            _shadow.transform.position = Feet;
        }

        /// <summary>The moments along the way: feet planted, water thrown.</summary>
        void Beats(float u)
        {
            int order = DustPuff.Order;
            switch (_enemy.Kind)
            {
                case EnemyKind.Chaser:
                    if (Due(0, u >= 0.37f) || Due(1, u >= 0.87f)) { TexelFx.Puff(Feet, TexelFx.Grey, 9, 6f, 0.4f, order); TexelFx.Flicks(Feet, TexelFx.Grey, -_dir, order); }
                    break;
                case EnemyKind.Ranged:
                    if (Due(0, u >= 0f) || Due(1, u >= 0.8f)) TexelFx.Puff(Feet, TexelFx.Grey, 7, 5f, 0.35f, order);
                    break;
                case EnemyKind.Bomb:
                    if (Due(0, u >= 0f)) TexelFx.Chips((Vector2)transform.position, TexelFx.Fire, -_dir, 1.0f, 9, 30f, 0.3f);
                    else if (_beat > 0 && Due(_beat, u >= 0.12f * _beat && u < 0.8f)) TexelFx.Puff((Vector2)transform.position - _dir * 0.1f, TexelFx.Grey, 6, 5f, 0.5f, order);
                    break;
                case EnemyKind.Dasher:
                    if (Due(0, u >= 0f) || Due(1, u >= 0.41f) || Due(2, u >= 0.91f)) TexelFx.Flicks(Feet, TexelFx.Grey, -_dir, order);
                    break;
                case EnemyKind.Mortar:
                    if (Due(_beat, u >= 0.25f * (_beat + 1))) TexelFx.Flicks(Feet, TexelFx.Grey, -_dir, order);
                    break;
                case EnemyKind.Maelstrom:
                    if (Due(0, u >= 0f)) TexelFx.Puff(Feet, TexelFx.Rift, 14, 9f, 0.4f, order);
                    else if (_beat > 0 && Due(_beat, u >= 0.16f * _beat && u < 0.85f)) TexelFx.Chips(Feet, TexelFx.Rift, -_dir + Vector2.up * 0.6f, 0.9f, 5, 20f, 0.3f);
                    break;
            }
        }

        bool Due(int n, bool when)
        {
            if (!when || _beat != n) return false;
            _beat++;
            return true;
        }
    }
}
