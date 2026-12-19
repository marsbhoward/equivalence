using UnityEngine;
using Convergence.Art;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Hazards
{
    public enum ColumnSize { Small, Medium, Large }

    /// <summary>
    /// A room-layout pillar. Physically solid (blocks movement, the same way the arena's own
    /// walls do - just a Collider2D with no Rigidbody2D, so 2D physics treats it as static) and
    /// blocks line of sight for EVERYONE, player included - breaking a cracked one is as much
    /// about unblocking your own shot as it is about stopping a Turret's beam.
    ///
    /// Deliberately never registered with EnemyRegistry. That is the entire reason "only melee and
    /// unfocused attacks can break a cracked column, ranged auto-target can't touch one, and discs
    /// don't ricochet to one" falls out for free elsewhere in the combat code - see the Hazards
    /// plan notes. This class only has to get its OWN Health/Collider right.
    /// </summary>
    public class Column : MonoBehaviour
    {
        public ColumnSize Size { get; private set; }
        public bool Cracked { get; private set; }

        public static float RadiusFor(ColumnSize size) => size switch
        {
            ColumnSize.Small => Tuning.Hazards.ColumnRadiusSmall,
            ColumnSize.Medium => Tuning.Hazards.ColumnRadiusMedium,
            _ => Tuning.Hazards.ColumnRadiusLarge,
        };

        static float HpFor(ColumnSize size) => size switch
        {
            ColumnSize.Small => Tuning.Hazards.ColumnHpSmall,
            ColumnSize.Medium => Tuning.Hazards.ColumnHpMedium,
            _ => Tuning.Hazards.ColumnHpLarge,
        };

        public float Radius => RadiusFor(Size);

        /// <summary><paramref name="hp"/> overrides a cracked column's size-based health - Medusa's
        /// ring (Tuning.Medusa.PillarHp) is cover she breaks, and should not crumble to a stray swing.
        /// <paramref name="tall"/> stands it whole whatever the look roll (an edge piece, EdgePieces).</summary>
        public static Column Spawn(Vector2 pos, ColumnSize size, bool cracked, Transform parent, float hp = 0f, bool tall = false)
        {
            var go = new GameObject(cracked ? $"column.{size}.cracked" : $"column.{size}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var column = go.AddComponent<Column>();
            column.Size = size;
            column.Cracked = cracked;

            float diameter = RadiusFor(size) * 2f;
            var art = size switch
            {
                ColumnSize.Small => GameArt.I.ColumnSmall,
                ColumnSize.Medium => GameArt.I.ColumnMedium,
                _ => GameArt.I.ColumnLarge,
            };
            bool authored = art != null && art.HasArt;
            if (authored)
            {
                Color tint = cracked ? CrackedBase : PermanentBase;
                ArtBinder.AttachVisual(go, art, Spr.Circle, tint, diameter, 5);
            }
            else
            {
                column.BuildStanding(pos, size, cracked, tall);
            }

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = diameter * 0.5f;
            // No Rigidbody2D, same as MakeWall's own boundary colliders - 2D physics treats a
            // bare collider as static, which is exactly what a pillar that never moves needs.

            if (cracked)
            {
                var health = go.AddComponent<Health>();
                health.Configure(hp > 0f ? hp : HpFor(size));
                health.Immovable = true;
                health.Died += column.OnBroken;
                health.Damaged += info => { if (!info.Tick && column != null) Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Chip, column.transform.position); };
                column._health = health;
            }
            // Non-cracked: no Health at all, so nothing anywhere can ever apply damage to it -
            // this is what makes "a field between two non-cracked columns can't be destroyed"
            // free rather than a separate rule ForceField has to enforce itself.

            // Fixed=true: a column never moves. The ground shadow is not depth sorted - it stays
            // on the decal layer, under every body that walks past.
            var renderers = authored ? go.GetComponentsInChildren<SpriteRenderer>(true) : new[] { column._art };
            DepthSorted.Attach(go, 0f, true, renderers);

            return column;
        }

        Health _health;
        bool _broken;

        /// <summary>True from the frame it breaks - Destroy is deferred, so a reference can
        /// outlive the pillar by a frame.</summary>
        public bool Broken => _broken;

        void OnBroken(Health h) => Break();

        /// <summary>A whole floor torn down goes this way rather than through Break.</summary>
        void OnDestroy() => Enemies.NavField.MarkDirty();

        /// <summary>Shatter it now, whatever its health - Medusa's own break, and the end of every
        /// other. Works on a column with no Health too, so a boss's verdict needs no damage path.</summary>
        public void Break()
        {
            if (_broken) return;
            _broken = true;
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Rubble, transform.position);
            // Enemies route round it until told otherwise - the nav grid ignores a Broken column
            // from this frame, before Destroy has actually removed the collider.
            Enemies.NavField.MarkDirty();
            // Chunks fly, land and roll, in the place's own material (the user's pick, group 4).
            float r = RadiusFor(Size);
            Combat.TexelFx.Rubble(transform.position, Combat.TexelFx.RubbleOf(Cracked), _height,
                                  Mathf.Clamp(Mathf.RoundToInt(r * 22f), 6, 14), Mathf.Clamp(r * 2.2f, 0.6f, 1.4f));
            Destroy(gameObject);
        }

        // ---- the standing picture (ColumnArt) ----

        /// <summary>
        /// The floor's look seed (FloorPlanner.SceneSeed, set in GameBootstrap.DressArena): each
        /// column's style and damage are hashed from it and the column's position, so a restart
        /// meets the same columns and drawing one takes nothing from UnityEngine.Random - the
        /// rolls that lay out the rest of the room are untouched by how a column looks.
        /// </summary>
        public static int LookSeed;

        static readonly Color PermanentBase = new(0.42f, 0.44f, 0.52f);
        static readonly Color CrackedBase = new(0.66f, 0.52f, 0.4f);
        static readonly Color GlassTint = new(0.78f, 0.93f, 1f);

        [SerializeField] SpriteRenderer _art;
        [SerializeField] ColumnStyle _style;
        [SerializeField] float _height, _shaftHalf;
        float _alpha = 1f;
        [SerializeField] float _glass;
        bool _glassShown;

        /// <summary>The drawn column (null for authored art) - for pictures laid over it.</summary>
        public SpriteRenderer Art => _art;

        /// <summary>0 stone .. 1 GLASS: pale and clear, the player seen through it - Medusa's third
        /// eye seeing through stone (group 5). A picture only; the ring decides what it shadows.</summary>
        public void SetGlass(float k) => _glass = Mathf.Clamp01(k);

        [SerializeField] SpriteRenderer _glassWash, _glassRim;

        /// <summary>Glass reads as glass: the column's silhouette washed pale over the stone, and a
        /// bright rim round it - a tint alone sank into the dark floor.</summary>
        void GlassOver()
        {
            if (_glass <= 0f)
            {
                if (_glassWash != null) _glassWash.enabled = false;
                if (_glassRim != null) _glassRim.enabled = false;
                return;
            }
            if (_glassWash == null) _glassWash = GlassLayer("glass.wash");
            if (_glassRim == null) _glassRim = GlassLayer("glass.rim");
            _glassWash.sprite = PixelSprite.Silhouette(_art.sprite);
            _glassRim.sprite = PixelSprite.Rim(_art.sprite, 1, false);
            _glassWash.color = new Color(GlassTint.r, GlassTint.g, GlassTint.b, 0.35f * _glass);
            _glassRim.color = new Color(0.9f, 0.98f, 1f, _glass);
            _glassWash.sortingOrder = _art.sortingOrder + 1;
            _glassRim.sortingOrder = _art.sortingOrder + 1;
            _glassWash.enabled = _glassRim.enabled = true;
        }

        SpriteRenderer GlassLayer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_art.transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        /// <summary>Shudder the drawn column by whole texels of its own art (a warning); 0 still.</summary>
        public void Shake(int texels)
        {
            if (_art != null) _art.transform.localPosition = new Vector3(texels / ColumnArt.Ppu, 0f, 0f);
        }

        public ColumnStyle Style => _style;

        /// <summary>How tall the column is DRAWN, in world units (0 for authored art, which says
        /// nothing about its height) - a force field's curtain stands no taller than its anchors.</summary>
        public float DrawnHeight => _height;

        void BuildStanding(Vector2 pos, ColumnSize size, bool cracked, bool tall = false)
        {
            int px = Mathf.RoundToInt(pos.x * 100f), py = Mathf.RoundToInt(pos.y * 100f);
            uint h = Hash(LookSeed, px, py, (int)size);
            // A second hash for the Hades rolls (look, fire, ring), so the style and damage rolls
            // above are exactly what they were.
            uint h2 = Hash(LookSeed ^ 0x2545F491, px, py, (int)size + 11);
            _style = tall || (h & 0xffff) / 65536f < Tuning.Hazards.ColumnTallChance ? ColumnStyle.Tall : ColumnStyle.Broken;
            _height = ColumnArt.HeightOf(_style, size, cracked);
            _shaftHalf = ColumnArt.ShaftHalfWidth(_style, RadiusFor(size));
            bool forest = Convergence.Art.Biomes.Biome.Is(Convergence.Art.Biomes.BiomeKind.Forest);
            var look = (h2 & 0xffff) / 65536f < Tuning.Hazards.ColumnElysiumChance ? ColumnLook.Elysium : ColumnLook.Restyle;
            bool natural = ColumnArt.IsNatural;   // the caves' and peaks' natural pillars: no bowl, no paving
            bool fire = !forest && !natural && _style == ColumnStyle.Tall && ((h2 >> 16) & 0xff) / 256f < Tuning.Hazards.ColumnFireChance;
            // The Large column stands in the room's inlay instead (FloorRegions).
            bool ring = !forest && !natural && size != ColumnSize.Large && ((h2 >> 24) & 0xff) / 256f < Tuning.Hazards.ColumnRingChance;

            // "visual" FIRST: Health flashes body sprites under a child of that name and tints the
            // first renderer it finds - which must be the column, not its shadow.
            var visual = new GameObject("visual");
            visual.transform.SetParent(transform, false);
            _art = visual.AddComponent<SpriteRenderer>();
            _art.sprite = ColumnArt.For(_style, size, cracked, (int)(h >> 16), look, fire);
            _art.sortingOrder = 5;

            // The contact shadow, as under a wall block: what sets it ON the ground.
            float r = RadiusFor(size);
            var shadow = new GameObject("shadow");
            shadow.transform.SetParent(transform, false);
            shadow.transform.localScale = new Vector3(r * 2.16f, r * 2.24f * ColumnArt.Squash, 1f);
            var ss = shadow.AddComponent<SpriteRenderer>();
            ss.sprite = Spr.Circle;
            ss.color = new Color(0f, 0f, 0f, 0.32f);
            ss.sortingOrder = SortingOrders.GroundDecal;

            // A ring of paving round the foot, at the floor's density, under the shadow.
            if (ring)
            {
                var rg = new GameObject("ring");
                rg.transform.SetParent(transform, false);
                var rs = rg.AddComponent<SpriteRenderer>();
                rs.sprite = ColumnArt.Ring(size, (int)(h2 >> 8));
                rs.sortingOrder = SortingOrders.FloorDetail;
                rs.color = Convergence.Art.Biomes.Biome.GroundTint;   // paving, as dark as the ground (round dress1)
            }

            // Fire in the bowl: its own frames over the column, and a light round its foot.
            if (fire)
            {
                var fl = new GameObject("flame");
                fl.transform.SetParent(visual.transform, false);
                fl.transform.localPosition = new Vector3(0f, ColumnArt.FlameBase(size, cracked), 0f);
                _flame = fl.AddComponent<SpriteRenderer>();
                _flameSize = size;
                _flamePhase = (h2 >> 4) % ColumnArt.FlameFrames;
                _flame.sprite = ColumnArt.Flame(size)[0];
                Convergence.Art.Lighting.Glow.Attach(gameObject, Tuning.Hazards.ColumnFireLight, Tuning.Hazards.ColumnFireColor,
                                         Tuning.Hazards.ColumnFireIntensity, Tuning.Hazards.ColumnFireFlicker).Soft = true;
            }
        }

        [SerializeField] SpriteRenderer _flame;
        [SerializeField] ColumnSize _flameSize;
        [SerializeField] uint _flamePhase;

        /// <summary>The bowl's flame follows the column: its frame by the clock, one order over the
        /// column, faded with it.</summary>
        void FlameFollow()
        {
            if (_flame == null) return;
            var frames = ColumnArt.Flame(_flameSize);
            int f = (int)((Mathf.FloorToInt(Time.time * Tuning.Hazards.ColumnFlameFps) + _flamePhase) % frames.Length);
            _flame.sprite = frames[f];
            _flame.sortingOrder = _art.sortingOrder + 1;
            var c = _flame.color;
            if (c.a != _alpha) { c.a = _alpha; _flame.color = c; }
        }

        static uint Hash(int a, int b, int c, int d)
        {
            unchecked
            {
                uint x = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u ^ (uint)c * 0xC2B2AE3Du ^ (uint)d * 0x27D4EB2Fu;
                x ^= x >> 15; x *= 0x2C1B3C6Du; x ^= x >> 12; x *= 0x297A2D39u; x ^= x >> 15;
                return x;
            }
        }

        // ---- seeing the player through it ----
        //
        // A column now stands up off the floor, so it covers whatever is behind it. While the
        // player's body is behind the drawn shaft it goes see-through (Tuning.Hazards.ColumnBehind*),
        // the usual answer in a 3/4 view; an enemy behind it, by its feet, fades it a little less.

        static Player.PlayerController _player;
        static DepthSorted _playerDepth;
        static float _lookAgainAt;
        static int _bodyFrame = -1;
        static Bounds _body;
        static bool _hasBody;

        static bool PlayerBody(out Bounds body, out float sortY)
        {
            body = default; sortY = 0f;
            if (_player == null && Time.unscaledTime >= _lookAgainAt)
            {
                _lookAgainAt = Time.unscaledTime + 1f;
                _player = FindAnyObjectByType<Player.PlayerController>();
                _playerDepth = _player != null ? _player.GetComponent<DepthSorted>() : null;
            }
            if (_player == null) return false;

            if (_bodyFrame != Time.frameCount)
            {
                // Once a frame for every column: the union of the body's drawn sprites.
                _bodyFrame = Time.frameCount;
                _hasBody = false;
                foreach (var sr in _player.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (!sr.enabled || sr.sprite == null) continue;
                    if (_hasBody) _body.Encapsulate(sr.bounds); else { _body = sr.bounds; _hasBody = true; }
                }
            }
            body = _body;
            var t = _player.transform.position;
            sortY = t.y + (_playerDepth != null ? _playerDepth.FootOffset - _playerDepth.Bias : 0f);
            return _hasBody;
        }

        /// <summary>An enemy's feet above this column's foot, within its shaft (and a body's half
        /// width) and under its top: the column stands over it.</summary>
        bool EnemyBehind()
        {
            float x = transform.position.x, y = transform.position.y, top = _art.bounds.max.y, half = _shaftHalf + 0.3f;
            foreach (var e in Enemies.EnemyRegistry.All)
            {
                if (e == null) continue;
                var p = e.transform.position;
                if (p.y > y && p.y < top && p.x > x - half && p.x < x + half) return true;
            }
            return false;
        }

        void LateUpdate()
        {
            if (_art == null) return;
            bool behind = false;
            if (PlayerBody(out var body, out float sortY) && sortY > transform.position.y)
            {
                float x = transform.position.x, top = _art.bounds.max.y;
                behind = body.max.x > x - _shaftHalf && body.min.x < x + _shaftHalf && body.min.y < top
                         && body.max.y > transform.position.y;
            }
            float target = behind ? Tuning.Hazards.ColumnBehindAlpha : EnemyBehind() ? Tuning.Hazards.ColumnEnemyBehindAlpha : 1f;
            if (_glass > 0f) target = Mathf.Min(target, Mathf.Lerp(1f, Tuning.Medusa.GlassAlpha, _glass));
            _alpha = Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime / Tuning.Hazards.ColumnFadeSeconds);
            // Written whenever it differs: a hit flash lerps the colour back to opaque.
            var c = _art.color;
            GlassOver();
            bool tint = _glass > 0f || _glassShown;
            if (tint) { var g = Color.Lerp(Color.white, GlassTint, _glass); c.r = g.r; c.g = g.g; c.b = g.b; _glassShown = _glass > 0f; }
            if (c.a != _alpha || tint) { c.a = _alpha; _art.color = c; }
            FlameFollow();
        }
    }
}
