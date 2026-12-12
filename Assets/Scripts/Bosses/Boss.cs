using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Bosses
{
    /// <summary>Which boss a boss floor holds. Picked by Rifts.FloorPlanner.BossFor.</summary>
    /// <summary>Every boss. APPEND-ONLY: a boss's dev key is its place here counted from 1
    /// (GameBootstrap.DevBosses / DevFightBoss), so inserting one would renumber the rest.</summary>
    public enum BossKind { Wreathe, Medusa, Viriditas, Mercurius, Icarus, Fortuna, Colossus, Alkahest, Manticore, Darwin }

    /// <summary>
    /// What every boss shares, pulled out of the Cantor (now the Wreathe) when the second one arrived. A boss is a
    /// fight driven from ONE coroutine (see the Wreathe's header on why), so what is shared is the
    /// frame around it rather than any of its moves:
    ///
    ///     the body        a kinematic, uninterpolated Rigidbody2D and a Health scaled by
    ///                     FloorDifficulty.BossHp, immovable and IMMUNE until a window opens
    ///     the window      OpenWindow / WindowSpent / CloseWindow - Tuning.Boss.WindowCap of max
    ///                     health per window and no more, so no build skips the cadence
    ///     the lifecycle   a token every coroutine checks, and Cease, which GameBootstrap calls
    ///                     BEFORE Destroy (deferred) and again at teardown
    ///
    /// GameBootstrap holds the floor on <c>_boss != null</c> and reads only what is declared here,
    /// so a new boss is a subclass and a case in <see cref="Spawn"/>, nothing else.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public abstract class Boss : MonoBehaviour
    {
        public Health Health { get; protected set; }
        public bool Enraged { get; protected set; }

        /// <summary>For the HUD bar: "THE WREATHE", "MEDUSA".</summary>
        public abstract string DisplayName { get; }

        /// <summary>While true the arena camera holds on the room's centre, zoomed out to the
        /// whole room (Tuning.Boss.HoldViewHalfHeight) - a boss's moment that must be watched.</summary>
        public virtual bool HoldsCamera => false;

        /// <summary>False hides the HUD bar - the Colossus asleep, passing for a ruin.</summary>
        public virtual bool ShowsBar => true;

        /// <summary>For the HUD bar: where the fight is, in a word.</summary>
        public abstract string PhaseLabel { get; }

        /// <summary>Parts with their own bars under the boss bar (Darwin's spear, shield and helmet); 0 for none.</summary>
        public virtual int Parts => 0;
        public virtual string PartName(int i) => "";
        /// <summary>How much of part <paramref name="i"/> is left, 0..1 (0 = broken).</summary>
        public virtual float PartFillAt(int i) => 0f;

        /// <summary>For the HUD bar: true dims it and names <see cref="PhaseLabel"/>, false lights it
        /// gold and reads OPEN. Immunity for a boss that has windows; a boss that can always be hit
        /// (Viriditas) reads shut except while it is truly open to be punished.</summary>
        public virtual bool ReadsShut => Health != null && Health.Immune;

        protected Transform Target;
        protected Collider2D BodyCollider;
        protected int Floor = 1;

        /// <summary>The band it fights at - RunFormat.BossBand, rolled once from the floor and its seed
        /// at spawn (a plain int, so a domain reload keeps it). Bosses read this, never the enemy band.</summary>
        [SerializeField] protected int Band;

        /// <summary>Bumped by Cease; every coroutine compares the value it started with and quits
        /// once it changes. A plain int, so a domain reload leaves it intact.</summary>
        protected int Token;

        /// <summary>The seed the next spawned boss draws its fight from (FloorPlanner.BossSeed) - set by
        /// GameBootstrap just before <see cref="Spawn"/>, so a restart meets the same fight.</summary>
        public static int NextSeed;

        /// <summary>The band the next spawned boss fights at (RunFormat.BossBand, from the run's seed) - set
        /// with <see cref="NextSeed"/>. Below 0: the floor's enemy band.</summary>
        public static int NextBand = -1;

        public static Boss Spawn(BossKind kind, Vector2 at, Transform target, Transform parent, int floor)
            => kind switch
            {
                BossKind.Medusa => Medusa.Spawn(at, target, parent, floor),
                BossKind.Viriditas => Viriditas.Spawn(at, target, parent, floor),
                BossKind.Mercurius => Mercurius.Spawn(at, target, parent, floor),
                BossKind.Icarus => Icarus.Spawn(at, target, parent, floor),
                BossKind.Fortuna => Fortuna.Spawn(at, target, parent, floor),
                BossKind.Colossus => Colossus.Spawn(at, target, parent, floor),
                BossKind.Alkahest => Alkahest.Spawn(at, target, parent, floor),
                BossKind.Manticore => Manticore.Spawn(at, target, parent, floor),
                BossKind.Darwin => Darwin.Spawn(at, target, parent, floor),
                _ => Wreathe.Spawn(at, target, parent, floor),
            };

        /// <summary>
        /// The body every boss stands on. Kinematic, and DELIBERATELY NOT INTERPOLATED: a boss
        /// that teleports would slide visibly across the room under interpolation, inventing a
        /// path it never took (see Wreathe.Spawn). A boss that walks can switch it on itself.
        /// </summary>
        protected static T CreateBody<T>(string name, Vector2 at, Transform target, Transform parent,
                                          int floor, float colliderRadius, float baseHp) where T : Boss
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.None;

            var b = go.AddComponent<T>();
            b.Target = target;
            b.Floor = Mathf.Max(1, floor);
            b.Band = NextBand >= 0 ? NextBand : RunFormat.EnemyBand(b.Floor);
            // TWISTED (an exchange cost): a mini-boss - never an avatar - arrives a band stronger.
            if (!RunFormat.IsAvatarFloor(b.Floor) && Exchange.LedgerWorld.BossBandAdd > 0)
                b.Band = Mathf.Min(Tuning.Overhaul.TopBand, b.Band + Exchange.LedgerWorld.BossBandAdd);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = colliderRadius;
            col.enabled = false;            // shut until a window opens
            b.BodyCollider = col;

            // [RequireComponent] already added one with the body - adding another left GetComponent
            // (every hit's lookup) on a spare 100-HP Health the fight never reads.
            var hp = go.GetComponent<Health>();
            if (hp == null) hp = go.AddComponent<Health>();
            hp.Configure(baseHp * Enemies.FloorDifficulty.BossHp(b.Floor));
            hp.Immovable = true;          // nothing displaces a boss, not even a Heavy finisher
            hp.Immune = true;             // untouchable until the first window
            DamageNumbers.Attach(hp);
            Hitstop.Attach(hp);
            Convergence.Audio.CombatSounds.AttachEnemy(hp);
            hp.Died += h => Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.BossDeath, h != null ? (Vector2?)h.transform.position : null);
            CameraKick.Attach(hp);
            FinisherHits.Attach(hp);
            b.Health = hp;
            return b;
        }

        /// <summary>Stops the fight cleanly. Called on death and on teardown - a coroutine that
        /// outlives its run is a documented failure mode in this project, not a hypothetical.
        /// Overrides clear whatever the boss put in the room, then call this.</summary>
        public virtual void Cease()
        {
            Token++;
            StopAllCoroutines();
        }

        protected virtual void OnDestroy() => Cease();

        /// <summary>How it dies, drawn - called as it dies, before it is destroyed (a boss draws its
        /// own death in its own material; one that does not leaves the soul wisp every body does).</summary>
        public virtual void DeathPicture()
            => Combat.TexelFx.Wisp(transform.position, Combat.TexelFx.Bone);

        protected void CheckEnrage(float at)
        {
            if (Enraged || Health == null) return;
            if (Health.Current > Health.Max * at) return;
            Enraged = true;
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Enrage, transform.position);
        }

        // ------------------------------------------------------------------ the window

        /// <summary>
        /// Open the damage window. THE WINDOW CAP: this window may take Tuning.Boss.WindowCap of
        /// max health and no more, so no build skips the cadence. Zero once the remaining health
        /// fits inside one window - the last window is allowed to kill.
        /// </summary>
        protected void OpenWindow()
        {
            float floor = Health.Current - Health.Max * Tuning.Boss.WindowCap;
            Health.Floor = floor > 0f ? floor : 0f;
            Health.Immune = false;
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Vulnerable, transform.position);
            if (BodyCollider != null) BodyCollider.enabled = true;
        }

        /// <summary>The cap is reached: the window should CLOSE rather than stand open to be hit
        /// for nothing. A strong player's reward is leaving the danger sooner, not a skipped fight.</summary>
        protected bool WindowSpent => Health.Floor > 0f && Health.Current <= Health.Floor;

        /// <summary>
        /// Shut again. Immunity AND the collider, together: a boss that looks open and is not, or
        /// is open and looks shut, is the fight lying about the only question the player is
        /// asking - a swing while shut passes through empty space instead of connecting for nothing.
        /// </summary>
        protected void CloseWindow()
        {
            if (Health != null && !Health.IsDead) Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Seal, transform.position);
            Health.Immune = true;
            Health.Floor = 0f;
            if (BodyCollider != null) BodyCollider.enabled = false;
        }

        // ------------------------------------------------------------------ pieces

        protected void TeleportTo(Vector2 to)
        {
            var at = Arena.Clamp(to, 0.8f);
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Blink, at);
            transform.position = at;

            // Rigidbody2D: the transform write does not reach the physics world until the next
            // step, so a swing resolved in the same frame would test where the boss USED to be.
            Physics2D.SyncTransforms();
        }

        protected static SpriteRenderer Quad(Transform parent, string name, float size, Color c,
                                             int order, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = c;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
