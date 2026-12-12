using UnityEngine;
using Convergence.Combat;
using T = Convergence.Core.Tuning.WreatheLook;

namespace Convergence.Bosses
{
    /// <summary>
    /// What the Wreathe looks like at one moment - everything the drawing reads, set by its owner
    /// each frame. Plain fields, so a domain reload keeps them.
    /// </summary>
    [System.Serializable]
    public struct WreatheLook
    {
        public float Clock;
        /// <summary>0 whole .. 1 gone INTO ITS HOOD (the teleport, the user's pick): the body sinks
        /// up into the hood, the hood drops and is gone. Arriving runs it backwards.</summary>
        public float Blink;
        /// <summary>0 whole .. 1 UNRAVELLED (open to be hit): the smoke parts in hanging strands,
        /// the heart bare between them.</summary>
        public float Open;
        public bool HeartBeat;
        /// <summary>0..1 through the prelude's rising rings (the phrase is about to begin); &lt;0 none.</summary>
        public float Prelude;
        /// <summary>The hood turned away - the tell for a phrase answered backwards.</summary>
        public bool TurnedAway;
        /// <summary>The guard: one ring of smoke per note; <see cref="WreatheSource.CutSince"/> says
        /// how long ago each was cut (negative: whole).</summary>
        public int Rings;
        /// <summary>0..1 through its death (unravelling upward); 0 alive.</summary>
        public float Death;
        /// <summary>Enraged: a darker figure lags a beat behind it.</summary>
        public bool Doubled;
    }

    /// <summary>The Wreathe's colours and measures, shared with its floor and its voice (old body texels: the hood's peak
    /// at 0, the hem at <see cref="Height"/>, hovering <see cref="Hover"/> over the shadow).</summary>
    public static class WreatheCanvas
    {
        public const int Height = WreathePainter.Height, Hover = WreathePainter.Hover;
        static Color32 C(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public static readonly Color32[] Smoke = { C(0x77707f), C(0x55505f), C(0x403c48), C(0x302d37), C(0x221f28), C(0x151318) };
        public static readonly Color32[] Ember = { C(0xfff4d6), C(0xffd65a), C(0xff8a1f), C(0xd8401a), C(0x8a1d10) };
        public static readonly Color32[] Cold = { C(0xffffff), C(0xe4e8f2), C(0xb4bace), C(0x7e8498), C(0x4e5266) };
        public static readonly Color32[] Red = { C(0xffe9e4), C(0xff9a8a), C(0xff4a3a), C(0xc02020), C(0x701010), C(0x380808) };
    }

    /// <summary>Whatever holds a look for a <see cref="WreatheRig"/> to draw: the living figure or its death.</summary>
    public abstract class WreatheSource : MonoBehaviour
    {
        [SerializeField] protected float Age;
        public abstract WreatheLook Current { get; }
        /// <summary>How long ago guard ring <paramref name="i"/> was cut; negative while it holds.</summary>
        public virtual float CutSince(int i) => -1f;
        protected virtual void Update() => Age += Time.deltaTime;
    }

    /// <summary>The living Wreathe (the Vestment, the user's redesign signed off 2026-12-07): its owner sets
    /// <see cref="Look"/>; a <see cref="WreatheRig"/> draws it, and enraged a second, darker one a beat behind.</summary>
    public class WreatheFigure : WreatheSource
    {
        public WreatheLook Look;
        [SerializeField] float[] _cutAt = new float[0];

        public override WreatheLook Current { get { var o = Look; o.Clock = Age; return o; } }

        public void Rig(Transform player)
        {
            WreatheRig.Build(transform, this, player, asDouble: true);
            WreatheRig.Build(transform, this, player);
        }

        /// <summary>The guard: <paramref name="count"/> whole rings.</summary>
        public void SetRings(int count) { Look.Rings = count; _cutAt = new float[count]; for (int i = 0; i < count; i++) _cutAt[i] = -1f; }
        public void Cut(int i) { if (_cutAt != null && i >= 0 && i < _cutAt.Length) _cutAt[i] = Age; }
        public override float CutSince(int i) => _cutAt == null || i >= _cutAt.Length || _cutAt[i] < 0f ? -1f : Age - _cutAt[i];
    }

    /// <summary>Its death (the user's pick): the smoke pulls apart in strands rising and thinning,
    /// the empty hood drops last, the light winks out. Its own object - the boss is destroyed the
    /// frame it dies.</summary>
    public class WreatheDeath : WreatheSource
    {
        public static void At(Vector2 at, Transform player)
        {
            var go = new GameObject("wreathe.death");
            go.transform.position = at;
            var d = go.AddComponent<WreatheDeath>();
            WreatheRig.Build(go.transform, d, player);
            Destroy(go, T.DeathSeconds + 0.2f);
        }

        public override WreatheLook Current => new() { Clock = Age, Death = Mathf.Clamp(Age / T.DeathSeconds, 0.001f, 1f), Prelude = -1f };
    }
}
