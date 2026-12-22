using UnityEngine;

namespace Convergence.Enemies
{
    /// <summary>
    /// The shared half of every bestiary driver (ChaserVisual, RangedVisual, ...): one renderer
    /// shown at scale 1 (the art is at the arena's texel density), frames re-fetched by look and
    /// tier whenever a reload empties the array, a walk paced by distance covered, and facing
    /// toward the target with a dead zone. A kind's driver only decides WHICH frame, each
    /// LateUpdate, from its own EnemyController.
    ///
    /// ActorVisual's travel-direction flip is switched off for these bodies - a creature backing
    /// away or circling a column still looks at you.
    /// </summary>
    public abstract class TexelVisual : MonoBehaviour
    {
        [SerializeField] protected EnemyController _enemy;
        [SerializeField] protected SpriteRenderer _sr;
        [SerializeField] protected EnemyLook _look;
        [SerializeField] protected bool _elite;
        /// <summary>The lesser tier (Tuning.Dross): smaller, fewer parts, one verdigris (DrossLook).</summary>
        [SerializeField] protected bool _dross;
        [SerializeField] protected bool _faceLeft;
        /// <summary>The place it was spawned in - its weathering and accents (CreatureWeathering).</summary>
        [SerializeField] protected Art.Biomes.BiomeKind _biome;
        [SerializeField] float _stride;

        Sprite[] _frames;
        Vector2 _lastPos;
        bool _hasLast;
        int _shown = -1;

        protected static T Attach<T>(GameObject visual, EnemyController enemy, EnemyLook look, bool elite, int first)
            where T : TexelVisual
        {
            var sr = visual.GetComponent<SpriteRenderer>();
            if (sr == null) return null;

            var actor = visual.GetComponent<Art.ActorVisual>();
            if (actor != null) actor.FlipToFacing = false;

            var v = visual.AddComponent<T>();
            v._enemy = enemy;
            v._sr = sr;
            v._look = look;
            v._elite = elite;
            v._dross = enemy != null && enemy.Dross;
            v._biome = Art.Biomes.Biome.Current;
            // The Nigredo's shards on it give light - steady, never a flash, so never a tell.
            int shards = Art.Biomes.Nigredo.Shards;
            if (shards > 0)
            {
                var g = Art.Lighting.Glow.Attach(visual, Core.Tuning.Nigredo.CreatureLightRadius[shards],
                                                 Core.Tuning.Nigredo.CrystalColor, Core.Tuning.Nigredo.CreatureLightIntensity[shards]);
                g.Offset = new Vector2(0f, 0.45f);
                g.Wash = Core.Tuning.Nigredo.CreatureWash;
            }
            sr.color = Color.white;                        // the art bakes its own colour
            visual.transform.localScale = Vector3.one;     // and its own size
            v.Show(first);
            return v;
        }

        /// <summary>Every frame of this look and tier, in the kind's frame order.</summary>
        protected abstract Sprite[] Build(EnemyLook look, bool elite);

        /// <summary>The frames with this place's ACCENTS built into the rig - a kind that has them
        /// overrides this; the weathering is laid over whatever comes back.</summary>
        protected virtual Sprite[] Build(EnemyLook look, bool elite, Art.Biomes.BiomeKind biome) => Build(look, elite);

        /// <summary>The same as a DROSS - drawn smaller with fewer parts; a kind with a lesser form
        /// overrides this (Tuning.Dross.Kinds). DrossLook recolours whatever comes back.</summary>
        protected virtual Sprite[] Build(EnemyLook look, bool elite, Art.Biomes.BiomeKind biome, bool dross)
            => Build(look, elite, biome);

        /// <summary>The kind's tells and glows - never weathered (its Art's <c>Reserved</c>).</summary>
        protected virtual Color[] Reserved => null;

        Sprite[] Frames => _frames != null && _frames.Length > 0 && _frames[0] != null
            ? _frames
            : _frames = Lesser(CreatureWeathering.For(Build(_look, _elite, _biome, _dross), _biome, Reserved));

        Sprite[] Lesser(Sprite[] frames) => _dross ? DrossLook.For(frames, Reserved) : frames;

        /// <summary>
        /// Advances the walk by the distance moved since the last call and returns which of
        /// <paramref name="frames"/> frames it is on, or -1 once it has stopped. Call it every
        /// frame the body walks; <see cref="Rest"/> on frames it does not, so a lunge or a shove
        /// is never counted as steps.
        /// </summary>
        protected int Stride(float unitsPerFrame, int frames)
        {
            Vector2 pos = _enemy.transform.position;
            float moved = _hasLast ? Vector2.Distance(pos, _lastPos) : 0f;
            _lastPos = pos;
            _hasLast = true;
            if (moved < 0.0005f) return -1;
            _stride = (_stride + moved / unitsPerFrame) % frames;
            return Mathf.FloorToInt(_stride);
        }

        protected void Rest() => _hasLast = false;

        /// <summary>Which of three standing poses to show (0, 1, 2, 1 - a breath), each body on its
        /// own phase so a pack never breathes as one.</summary>
        protected int Breath(float secondsPerPose)
        {
            float phase = (Mathf.Abs(GetEntityId().GetHashCode()) % 997) * 0.013f;
            int k = Mathf.FloorToInt(Time.time / secondsPerPose + phase * 4f) & 3;
            return k == 3 ? 1 : k;
        }

        /// <summary>Turns toward the target, with a dead zone so a target straight above or below
        /// does not flip it every frame.</summary>
        protected void Face()
        {
            var target = _enemy.Target;
            if (target == null) return;
            float dx = target.position.x - _enemy.transform.position.x;
            if (Mathf.Abs(dx) > 0.15f) _faceLeft = dx < 0f;
        }

        /// <summary>Holds a facing the controller decided (an aimed shot's side).</summary>
        protected void FaceLeft(bool left) => _faceLeft = left;

        /// <summary>Frame <paramref name="i"/> of this look - a picture that outlives the body (BombFuse).</summary>
        public Sprite Frame(int i) { var f = Frames; return i >= 0 && i < f.Length ? f[i] : null; }

        /// <summary>Which way it is drawn facing.</summary>
        public bool FacingLeft => _faceLeft;

        int _posed = -1;
        bool _posedLeft;

        /// <summary>A frame held over whatever the driver picks (EnemyRetreat), until -1.</summary>
        public void Pose(int frame, bool left) { _posed = frame; _posedLeft = left; }

        protected void Show(int i)
        {
            if (_posed >= 0) { i = _posed; _faceLeft = _posedLeft; }
            var frames = Frames;
            if (i < 0 || i >= frames.Length) return;
            _sr.flipX = _faceLeft;
            if (i == _shown && _sr.sprite == frames[i]) return;
            _shown = i;
            _sr.sprite = frames[i];
        }
    }
}
