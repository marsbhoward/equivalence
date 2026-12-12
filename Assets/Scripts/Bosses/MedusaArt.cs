using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Bosses
{
    /// <summary>
    /// What Medusa looks like at one moment - everything the drawing reads, set by her fight each
    /// frame. Plain fields, so a domain reload keeps them.
    /// </summary>
    [System.Serializable]
    public struct MedusaLook
    {
        public float Clock;
        /// <summary>0 level .. 1 fully tipped: the scales are the gaze's CLOCK (the user's call).</summary>
        public float Tilt;
        /// <summary>0 at rest .. 1 her free hand gripping the blindfold (held through the tell).</summary>
        public float HandUp;
        /// <summary>0 over her eyes .. 1 torn down round her neck (the look).</summary>
        public float FoldDown;
        public float EyeLit;
        /// <summary>0..1 how far the black tears have run since the blindfold came off.</summary>
        public float Tears;
        /// <summary>0 hidden under the brow serpents .. 1 the red third eye open (the enrage).</summary>
        public float ThirdOpen;
        /// <summary>The gem at her girdle: 0 dark, 1 gold, 2 gold and bright (the beat while open).</summary>
        public int Gem;
        /// <summary>0 held high .. 1 lying on the floor beside her (open to be hit).</summary>
        public float DropScales;
        /// <summary>0..1 the coil heaving outward (her tail behind a push or pull).</summary>
        public float Loosen;
        public float Bow, Limp;
        public int Sink;
        public bool Shut;
        /// <summary>0..1 her crown rearing and hissing (it wakes her statues; it spits venom).</summary>
        public float Hiss;
    }

    /// <summary>Medusa's colours and measures, shared with her floor (old body texels: the top of her head at 0, the coil's
    /// middle - her root - at <see cref="Base"/>, its foot at <see cref="Height"/>).</summary>
    public static class MedusaCanvas
    {
        public const int Height = MedusaPainter.Height, Base = MedusaPainter.Base;
        static Color32 C(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public static readonly Color32[] Stone = { C(0xd4d0c8), C(0xaaa59c), C(0x807b72), C(0x59554e), C(0x3a3733) };
        public static readonly Color32[] Red = { C(0xffe9e4), C(0xff9a8a), C(0xff4a3a), C(0xc02020), C(0x701010), C(0x380808) };
    }

    /// <summary>The living Medusa (the Oracle, slender: the user's redesign signed off 2026-12-07): her fight sets
    /// <see cref="Look"/>; a <see cref="MedusaRig"/> draws it.</summary>
    public class MedusaFigure : MonoBehaviour
    {
        public MedusaLook Look;
        [SerializeField] MedusaRig _rig;
        public MedusaRig Rig => _rig;

        public void Build(Transform player) => _rig = MedusaRig.Build(transform, this, player);
    }

    /// <summary>
    /// Her death (the user's pick, "her own stone"): stone climbs her from the tail to the crown, then she breaks into
    /// blocks that fall into a heap - left lying until the floor ends. Her figure as it stood, flattened into one frame;
    /// its own object under <see cref="GameBootstrap.FloorRoot"/> (the boss is destroyed the frame it dies).
    /// </summary>
    public class MedusaDeath : MonoBehaviour
    {
        const int W = MedusaPainter.W, H = MedusaPainter.H, S = MedusaPainter.S;
        [SerializeField] SpriteRenderer _sr;
        [SerializeField] Texture2D _tex;
        [SerializeField] float _age;
        [SerializeField] bool _broke, _done;
        Color[] _c; float[] _a; Color32[] _px;   // lost on a domain reload: the heap then stays as it last was

        public static void At(Vector2 at, MedusaFigure figure)
        {
            var go = new GameObject("medusa.death");
            if (GameBootstrap.FloorRoot != null) go.transform.SetParent(GameBootstrap.FloorRoot, false);
            go.transform.position = at;
            var d = go.AddComponent<MedusaDeath>();
            d._c = new Color[W * H]; d._a = new float[W * H]; d._px = new Color32[W * H];
            if (figure != null && figure.Rig != null) figure.Rig.Flatten(d._c, d._a);
            d._tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "medusa.death" };
            var fig = new GameObject("figure"); fig.transform.SetParent(go.transform, false);
            d._sr = fig.AddComponent<SpriteRenderer>();
            d._sr.sprite = Sprite.Create(d._tex, new Rect(0, 0, W, H), new Vector2(MedusaPainter.CX / (float)W, (H - (MedusaPainter.TOP + MedusaPainter.Base * S)) / (float)H), Tuning.MedusaLook.Ppu, 0, SpriteMeshType.FullRect);
            d.Paint();
            DepthSorted.Attach(go, 0f, false, d._sr);
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Petrify, at);
        }

        static float Hash(int a, int b, int c) => WreathePainter.Hash(a, b, c);

        void Update()
        {
            if (_done || _c == null) return;
            _age += Time.deltaTime;
            Paint();
        }

        void Paint()
        {
            const float climb = Tuning.MedusaLook.DeathClimb, hold = Tuning.MedusaLook.DeathHold, brk = Tuning.MedusaLook.DeathBreak;
            float line = MedusaPainter.Height + 6 - Mathf.Clamp01(_age / climb) * (MedusaPainter.Height + 20);
            float shatter = Mathf.Clamp01((_age - climb - hold) / brk);
            if (shatter > 0f && !_broke)
            {
                _broke = true;
                Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Rubble, transform.position);
                TexelFx.Dust(transform.position, TexelFx.RubbleOf(true), 1.6f);
            }
            System.Array.Clear(_px, 0, _px.Length);
            void Over(int x, int y, Color c, float a)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
                int j = (H - 1 - y) * W + x;   // rows bottom up
                var o = (Color)_px[j]; float oa = o.a, na = oa + a * (1f - oa);
                var mix = oa <= 0f ? c : Color.LerpUnclamped(o, c, a / na); mix.a = na; _px[j] = mix;
            }
            var stone = MedusaCanvas.Stone;
            if (shatter <= 0f)   // her shadow, until she breaks
                for (float y = -3f; y <= 3f; y += 0.25f) for (float x = -19f; x <= 19f; x += 0.25f)
                        if (x * x / 324f + y * y / 6.25f <= 1f) Over(Mathf.RoundToInt(WreathePainter.PX(x) - 0.5f), Mathf.RoundToInt(WreathePainter.PY(MedusaPainter.Height + y) - 0.5f), new Color(0.05f, 0.04f, 0.055f), 0.45f);
            for (int i = 0; i < _a.Length; i++)
            {
                float a = _a[i]; if (a <= 0f) continue;
                int x = i % W, y = i / W;
                float lx = (x + 0.5f - MedusaPainter.CX) / S, ly = (y + 0.5f - MedusaPainter.TOP) / S;
                var c = _c[i];
                if (ly >= line) { float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; c = stone[Mathf.Clamp(Mathf.FloorToInt((1f - l) * 5f), 0, 4)]; }
                if (shatter > 0f)
                {   // in blocks of 4 x 5 old texels: each starts falling on its own beat and lands in a heap
                    int bx = Mathf.FloorToInt((lx + 40f) / 4f), by = Mathf.FloorToInt((ly + 20f) / 5f);
                    float g = shatter - 0.1f - Hash(bx, by, 7) * 0.5f;
                    if (g > 0f)
                    {
                        // the whole block falls, keeping its shape, until its foot rests on the heap (higher at her middle)
                        float bxMid = bx * 4f - 40f + 2f, foot = (by + 1) * 5f - 20f;
                        float heap = MedusaPainter.Height + 1 - Hash(bx, by, 3) * 2.5f - Mathf.Max(0f, 9f - Mathf.Abs(bxMid) * 0.45f) - Hash(bx, by, 5) * 3f;
                        float fy = ly + Mathf.Min(Mathf.Max(0f, heap - foot), g * g * 700f);
                        x += Mathf.RoundToInt((Hash(bx, by, 8) - 0.5f) * Mathf.Min(g, 0.3f) * 40f) * S;
                        y += Mathf.RoundToInt((fy - ly) * S);
                        Over(x, y + S, new Color(0.05f, 0.04f, 0.055f), 0.5f);
                    }
                }
                Over(x, y, c, a);
            }
            _tex.SetPixels32(_px); _tex.Apply(false);
            if (shatter >= 1f) { _done = true; _c = null; _a = null; _px = null; }
        }

        void OnDestroy() { if (_tex != null) Destroy(_tex); }
    }
}
