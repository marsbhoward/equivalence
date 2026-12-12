using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Bosses
{
    /// <summary>
    /// What Mercurius looks like at one moment - everything the drawing reads, set by its fight each
    /// frame. Plain fields, so a domain reload keeps them. Limbs by <see cref="Mercurius"/>'s numbers
    /// (ClawL, ClawR, Wings, Halo, Armour, Tail).
    /// </summary>
    [System.Serializable]
    public struct MercuriusLook
    {
        /// <summary>One bit per limb that is gone (the stump drips).</summary>
        public int Lost;
        /// <summary>The limb unwinding into the swirl (-1 none), and how far: 0 whole .. 1 all swirl.</summary>
        public int Spinning;
        public float Spin;
        /// <summary>The limb lifted as a phase gathers (-1 none), 0..1.</summary>
        public int Raised;
        public float Raise;
        /// <summary>0..1 slumped in a recovery.</summary>
        public float Sag;
        /// <summary>0 standing .. 1 under the floor's water (the regroup).</summary>
        public float Sink;
        public float Shake;
        public bool Immune;
        /// <summary>The recovery: bronze pieces circling back to <see cref="PieceLimb"/>'s stump,
        /// <see cref="Gather"/> 0 far out .. 1 home.</summary>
        public int PieceLimb, Pieces;
        public float Gather;
        /// <summary>The sequence's shape (0 beads .. 4 bones), hung round its head as a tell.</summary>
        public int Shape;
        /// <summary>Its death: 0..1 the water drained into the floor, 0..1 the hollow bronze toppled.</summary>
        public float Drain, Topple;
    }

    /// <summary>
    /// Mercurius's palettes for what the floor draws (its shots, the tide, the bubbles): the first look's sea-glass water
    /// and orange bronze. The figure itself is painted at the player's density (<see cref="MercuriusPainter"/>).
    /// </summary>
    public static class MercuriusCanvas
    {
        static Color32 C(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public static readonly Color32[] Water = { C(0xf4fffb), C(0xc4f7ea), C(0x8ee3d6), C(0x5cc4c0), C(0x3a94a0), C(0x24607a), C(0x173a52) };
        public static readonly Color32[] Bronze = { C(0xffe0a8), C(0xeaa95c), C(0xc67c38), C(0x94532a), C(0x5f331c), C(0x341b10) };
        public static readonly Color32[] Verd = { C(0xa8e6c8), C(0x5fae90), C(0x33705e) };
    }

    /// <summary>The living Mercurius (the user's redesign signed off 2026-12-09): its fight sets <see cref="Look"/>; a
    /// <see cref="MercuriusRig"/> draws it.</summary>
    public class MercuriusFigure : MonoBehaviour
    {
        public MercuriusLook Look = new() { Spinning = -1, Raised = -1, PieceLimb = -1 };
        [SerializeField] MercuriusRig _rig;
        public MercuriusRig Rig => _rig;
        public void Build(Transform player) => _rig = MercuriusRig.Build(transform, this, player);
    }

    /// <summary>
    /// Its death (the user's pick, "hollow armour"; always the skull alone, its last window having sunk every limb): the
    /// water drains into the floor from the top, the skull riding it down into the puddle, its eyes go out, and it tips
    /// onto its side - its own rig on cached frames (<see cref="MercuriusPainter"/>). Its own object under
    /// <see cref="GameBootstrap.FloorRoot"/>, lying there until the floor ends.
    /// </summary>
    public class MercuriusDeath : MonoBehaviour
    {
        [SerializeField] MercuriusFigure _figure;
        [SerializeField] float _age;

        public static void At(Vector2 at, MercuriusLook last)
        {
            var go = new GameObject("mercurius.death");
            if (GameBootstrap.FloorRoot != null) go.transform.SetParent(GameBootstrap.FloorRoot, false);
            go.transform.position = at;
            var d = go.AddComponent<MercuriusDeath>();
            last.Lost = (1 << Mercurius.LimbCount) - 1;
            last.Spinning = -1; last.Raised = -1; last.Raise = 0f; last.Spin = 0f; last.PieceLimb = -1; last.Pieces = 0;
            last.Sag = 0f; last.Sink = 0f; last.Shake = 0f; last.Immune = false; last.Drain = 0.0001f; last.Topple = 0f;
            var fgo = new GameObject("figure"); fgo.transform.SetParent(go.transform, false);
            d._figure = fgo.AddComponent<MercuriusFigure>();
            d._figure.Look = last;
            d._figure.Build(null);
        }

        void Update()
        {
            if (_figure == null) return;
            _age += Time.deltaTime;
            _figure.Look.Drain = Mathf.Max(0.0001f, Mathf.Clamp01((_age - Tuning.MercuriusLook.DrainAt) / Tuning.MercuriusLook.DrainSeconds));
            _figure.Look.Topple = Mathf.Clamp01((_age - Tuning.MercuriusLook.ToppleAt) / Tuning.MercuriusLook.ToppleSeconds);
            if (_figure.Look.Topple >= 1f) enabled = false;   // tipped over: it lies there
        }
    }
}
