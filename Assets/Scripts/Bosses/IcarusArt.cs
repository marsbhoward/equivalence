using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Bosses
{
    /// <summary>
    /// What Icarus looks like at one moment - everything the drawing reads, set by his fight each
    /// frame. Plain fields, so a domain reload keeps them.
    /// </summary>
    [System.Serializable]
    public struct IcarusLook
    {
        /// <summary>+1 facing right (east), -1 left. The face-on picture is mirrored, as the player's is.</summary>
        public int Dir;
        /// <summary>The blade's angle in his own frame: 0 straight ahead, negative up, positive down.</summary>
        public float Aim;
        /// <summary>0..1 lifted into a high two-handed guard, the hilt by his head (it raises the wing's arm).</summary>
        public float Raise;
        /// <summary>The fan: 0 none .. 1 a full two-handed sweep up across his body, the wing fanned.</summary>
        public float Fan;
        /// <summary>World units above the floor (the rise and the dive).</summary>
        public float Lift;
        public float Lean, Crouch, Stride, Shake;
        /// <summary>0..1 the wing glinting white (the fan's tell).</summary>
        public float Glint;
        /// <summary>0..1 the wing glowing red (the enrage).</summary>
        public float Heat;
        /// <summary>The star has risen off the guard (the well is open).</summary>
        public bool StarGone;
        /// <summary>Stars circling over the helm (the parried lunge's stun).</summary>
        public bool Dazed;
        /// <summary>The blow's smear: from and to (his frame), and how strong.</summary>
        public float SmearFrom, SmearTo, Smear;
        /// <summary>His death: 0..1 the blade's light thrown out every way, 0..1 he melts away.</summary>
        public float Rays, Melt;
    }


    /// <summary>
    /// What Icarus's canvas still draws itself, over his figure: the blow's smear and the stun's stars (and, for the death,
    /// the rays, the pool and the sphere). The figure is <see cref="IcarusRig"/>'s - THE REDESIGN (2026-12-06), painted in
    /// pieces at the player's density by <see cref="IcarusPainter"/> - which reads the look from <see cref="Current"/>.
    /// The canvas's own space is the old rig's (y down, <see cref="KT"/> body texels a rig unit), so the smear's arc and
    /// the stars sit where they always did.
    /// </summary>
    public abstract class IcarusCanvas : GroveCanvas
    {
        public const float Ppu37 = 37.5f;
        /// <summary>Texels a rig unit: the player is 0.7733 units (29 texels at 37.5), he is twice that to the helm.</summary>
        const float KT = 58f / 49.1f;

        static Color32 C(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public static readonly Color32[] Plate = { C(0x8a8a92), C(0x5c5c66), C(0x3c3c46), C(0x28282f), C(0x19191f), C(0x0e0e12) };
        public static readonly Color32[] Navy = { C(0x4a6488), C(0x2e4466), C(0x1c2c48), C(0x0e1a30) };
        public static readonly Color32[] Metal = { C(0xffffff), C(0xe2e6ec), C(0xb4bcc8), C(0x7c8694), C(0x4a525e) };
        public static readonly Color32[] Star = { C(0xfff0d0), C(0xffb466), C(0xf08a30), C(0xb04a10) };
        public static readonly Color32[] Steel = { C(0xffffff), C(0xe4eaf2), C(0xa8b4c4), C(0x6a7688) };
        public static readonly Color32[] Leather = { C(0xb06a3a), C(0x8a4e2a), C(0xd8d4cc) };
        public static readonly Color32[] Ember = { C(0xfff2b0), C(0xffb040), C(0xff6020), C(0xa02810) };
        public static readonly Color32[] Sky = { C(0xc9d6ee), C(0xa8badc), C(0x7d93bf) };
        public static readonly Color32 Black = C(0x050307), White = C(0xffffff);
        static readonly Color32 SunGlint = C(0xffe39a);

        /// <summary>The look the rig draws this frame.</summary>
        public abstract IcarusLook Current { get; }
        /// <summary>False while something else stands in for the figure (the melt).</summary>
        public virtual bool FigureShown => true;
        /// <summary>The rig sorts this canvas just over the figure.</summary>
        public void SetOverlayOrder(int order) { if (Sr != null) Sr.sortingOrder = order; }

        IcarusLook _o;

        // ---- the rig's space -> texels (y up), mirrored by the facing, lifted ----
        Vector2 T(float x, float y) => new(x * KT * _o.Dir + _o.Shake, (-y + _o.Lift * Ppu37 / KT) * KT);

        protected static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>The smear and the stun's stars for <paramref name="o"/>; false if there are none.</summary>
        protected bool Overlays(IcarusLook o, float t)
        {
            if (o.Smear <= 0f && !o.Dazed) return false;
            _o = o; if (_o.Dir == 0) _o.Dir = 1;
            float fan = o.Fan, fanW = fan > 0f ? Mathf.Clamp01(fan * 4f) * Mathf.Clamp01((1f - fan) * 4f + 0.001f) : 0f;
            float upS = Mathf.Max(Mathf.Clamp01(o.Raise), fanW * Mathf.Clamp01(fan * 1.6f));
            var S = new Vector2(o.Lean, -36.5f + o.Crouch * 1.1f);
            var hc = new Vector2(S.x + 0.3f, S.y - 5.8f);
            var piv = new Vector2(Mathf.Lerp(S.x + 1.5f, S.x + 0.5f, upS), Mathf.Lerp(S.y + 3.5f, S.y - 6.5f, upS));
            float rr = Mathf.Lerp(7.8f, 3.5f, upS);
            if (o.Smear > 0f) SmearArc(piv, rr + 52f, o.SmearFrom, o.SmearTo, o.Smear);
            if (o.Dazed)
                for (int i = 0; i < 3; i++)
                {
                    float a = t * 5f + i * Mathf.PI * 2f / 3f;
                    var p = T(hc.x + Mathf.Cos(a) * 6f, hc.y - 10f + Mathf.Sin(a) * 1.6f);
                    OverB(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), SunGlint); OverB(Mathf.RoundToInt(p.x) + 1, Mathf.RoundToInt(p.y), White);
                }
            return true;
        }

        /// <summary>The blow's swept path, hard-edged in the star's light (the player's SwingSmear rule).</summary>
        void SmearArc(Vector2 piv, float r, float a0, float a1, float al)
        {
            int n = Mathf.CeilToInt(Mathf.Abs(a1 - a0) * r * KT * 1.5f) + 2;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, a = Mathf.Lerp(a0, a1, u), f = al * (0.35f + 0.65f * u);
                for (int k = 0; k < 4; k++)
                {
                    var p = T(piv.x + Mathf.Cos(a) * (r - k * 0.9f), piv.y + Mathf.Sin(a) * (r - k * 0.9f));
                    OverB(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Star[k], f * (k < 2 ? 1f : 0.7f));
                }
            }
        }
    }

    public class IcarusFigure : IcarusCanvas
    {
        public IcarusLook Look = new() { Dir = 1, Aim = 0.75f };
        [SerializeField] IcarusRig _rig;

        public override IcarusLook Current => Look;

        /// <summary>Where the star sits at the guard, in the world (the well rises from it).</summary>
        public Vector2 StarWorld => _rig != null ? _rig.StarWorld : (Vector2)transform.position + Vector2.up * 0.6f;

        /// <summary>His figure: the rig on <paramref name="boss"/>, drawn from this look.</summary>
        public void Rig(Transform boss, Transform player) => _rig = IcarusRig.Build(boss, this, player);

        protected override bool Draw() => Overlays(Look, Age);
    }

    /// <summary>
    /// His death (the user's words): the sword's light stretches out every way as its centre burns
    /// white-hot; he forcefully PLANTS the sword point-down; he and the sword MELT AWAY - and only the
    /// star sphere from the middle of the blade is left, BLACKENED, on the floor. Its own object, lying
    /// there until the floor ends. The plant is the rig; the held pose is painted whole, a step a frame,
    /// and that picture melts.
    /// </summary>
    public class IcarusDeath : IcarusCanvas
    {
        [SerializeField] IcarusLook _last;
        [SerializeField] IcarusRig _rig;
        [SerializeField] SpriteRenderer _melt;
        [SerializeField] int _step;
        IcarusLook _now;
        System.Collections.Generic.List<System.Action> _steps;
        Color32[] _snap, _out;
        int _sw, _sh;
        Vector2Int _feet;
        Texture2D _tex;

        public override IcarusLook Current => _now;
        /// <summary>From the plant on, the planted pose's picture stands in for the rig (cut at the floor: the blade sinks in).</summary>
        public override bool FigureShown => Age < Planted || _snap == null;
        const float Planted = 0.75f;

        public static void At(Vector2 at, IcarusLook last, Transform player)
        {
            var go = new GameObject("icarus.death");
            if (GameBootstrap.FloorRoot != null) go.transform.SetParent(GameBootstrap.FloorRoot, false);
            go.transform.position = at;
            var p = Attach<IcarusDeath>(go.transform, "figure", Vector2.zero, 90 * Tuning.Boss.FigureFine, 16 * Tuning.Boss.FigureFine, 150 * Tuning.Boss.FigureFine, 0, TexelFx.Body * Tuning.Boss.FigureFine);
            p.UseFine(Tuning.Boss.FigureFine);
            last.Lift = 0f; last.Fan = 0f; last.Glint = 0f; last.Smear = 0f; last.Dazed = false; last.StarGone = false; last.Shake = 0f; last.Heat = 0f;
            if (last.Dir == 0) last.Dir = 1;
            p._last = last; p._now = p.Pose(0f);
            var m = new GameObject("melt");
            m.transform.SetParent(go.transform, false);
            p._melt = m.AddComponent<SpriteRenderer>(); p._melt.enabled = false;
            p._rig = IcarusRig.Build(go.transform, p, player);
            Convergence.Art.Lighting.Glow.Flash(at + Vector2.up * 0.8f, 6f, new Color(1f, 0.72f, 0.4f), 3.2f, 1f);
        }

        IcarusLook Pose(float t)
        {
            var o = _last;
            float lift = Mathf.Clamp01(t / 0.35f), drive = Smooth(Mathf.Clamp01((t - 0.5f) / 0.25f));
            o.Aim = Mathf.Lerp(Mathf.Lerp(o.Aim, -1.4f, lift), 1.57f, drive);
            o.Raise = 0.6f * lift * (1f - drive);
            o.Crouch = drive * 5f;
            o.Rays = Smooth(Mathf.Clamp01((t - 0.9f) / 2.3f));
            o.Melt = Smooth(Mathf.Clamp01((t - Tuning.Icarus.DeathHold) / 2.8f));
            return o;
        }

        protected override bool Draw()
        {
            float t = Age;
            var o = _now = Pose(t);
            float fade = Smooth(Mathf.Clamp01((t - 5f) / 1f));
            Melt(o, t);

            // in this canvas's fine texels: the star where the rig holds it, the sphere its painted size
            float fine = TexelFx.Body * Fine;
            var star = _rig != null ? ((Vector2)_rig.StarWorld - (Vector2)transform.parent.position) * fine : Vector2.up * 1.2f * fine;
            float sr = 0.11f * Tuning.Icarus.RigTexels / Tuning.Icarus.Ppu * fine + 0.8f;

            // the plant: the floor cracks under the point with a ring of dust
            if (t > 0.72f && t < 1.3f)
            {
                float u = (t - 0.72f) / 0.58f;
                Ring(star.x, 0f, 4f + u * 30f, 5.5f + u * 30f, (x, y, d, a) => Over(x, Mathf.RoundToInt(y * 0.4f), White, 0.55f * (1f - u)));
            }
            // the rays: the blade's light thrown out every way, growing, then gone
            if (o.Rays > 0f && fade < 1f)
                for (int i = 0; i < 24; i++)
                {
                    float a = i / 24f * Mathf.PI * 2f + Hash(i, 4) * 0.12f, L = o.Rays * (18f + Hash(i, 5) * 60f) * (1f - fade);
                    for (float r = 3f; r < L; r += 0.7f)
                        Over(Mathf.RoundToInt(star.x + Mathf.Cos(a) * r), Mathf.RoundToInt(star.y + Mathf.Sin(a) * r), Star[r < L * 0.3f ? 0 : r < L * 0.7f ? 1 : 2], (1f - r / L) * 0.9f * (1f - fade));
                }
            // the pool of what he was
            float pool = o.Melt * 24f * (1f - fade);
            for (int dx = -Mathf.RoundToInt(pool); dx <= pool; dx++) for (int dy = 0; dy <= 2; dy++) Over(dx, dy, Ember[dy == 0 ? 1 : 2], 0.85f * (1f - fade));

            // the sphere: white-hot while he burns, then it falls to the floor and cools BLACK, a last ember dying on its rim
            if (o.Melt > 0f)
            {
                float fall = Smooth(Mathf.Clamp01((t - 5f) / 0.5f)), cool = Smooth(Mathf.Clamp01((t - 4.4f) / 2f));
                float sy = Mathf.Lerp(star.y, sr, fall * fall);
                float hot = (1f + o.Rays * 5f) * (1f - cool);
                for (int dy = -9; dy <= 9; dy++)
                    for (int dx = -9; dx <= 9; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        int x = Mathf.RoundToInt(star.x) + dx, y = Mathf.RoundToInt(sy) + dy;
                        if (d < sr) Over(x, y, Lerp(Star[0], new Color32(26, 22, 20, 255), cool * (0.6f + 0.4f * (dx - dy > 0 ? 1f : 0.6f))));
                        else if (d < sr + 1f) Over(x, y, GroveCanvas.K, 0.9f);
                        if (d < hot && cool < 1f) Over(x, y, d < hot * 0.5f ? White : Star[0], (1f - cool) * 0.9f);
                    }
                if (cool > 0.6f && t < 7.6f) Over(Mathf.RoundToInt(star.x + sr - 1f), Mathf.RoundToInt(sy + 1f), Ember[2], (0.5f + 0.5f * Mathf.Sin(t * 4f)) * (1f - Mathf.Clamp01((t - 6.4f) / 1.2f)));
            }
            return true;
        }

        /// <summary>The planted pose painted whole (a step a frame from the start), shown from the plant on, and melted
        /// texel by texel: each body texel's block drops and slides by its own hash, running to the star's light and then
        /// to embers.</summary>
        void Melt(IcarusLook o, float t)
        {
            if (_snap == null)
            {
                // the planted pose is known from the start: painted ahead, a step a frame
                if (_steps == null) { _steps = IcarusPainter.Whole(IcarusJoints.From(Pose(Planted)), false); _step = 0; }
                if (_step < _steps.Count) _steps[_step++]();
                if (_step >= _steps.Count) { _snap = IcarusPainter.Read(0f, out _sw, out _sh, out _feet); _steps = null; }
            }
            if (_melt == null) return;
            if (t < Planted || _snap == null) { _melt.enabled = false; return; }
            if (_tex == null || _tex.width != _sw || _tex.height != _sh)
            {
                _tex = new Texture2D(_sw, _sh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                _out = new Color32[_sw * _sh];
                var piv = new Vector2((float)_feet.x / _sw, (float)_feet.y / _sh);
                _melt.sprite = Sprite.Create(_tex, new Rect(0, 0, _sw, _sh), piv, Tuning.Icarus.Ppu, 0, SpriteMeshType.FullRect);
            }
            System.Array.Clear(_out, 0, _out.Length);
            float k = TexelFx.Body / Tuning.Icarus.Ppu;   // a figure texel in body texels
            for (int y = 0; y < _sh; y++)
                for (int x = 0; x < _sw; x++)
                {
                    var c = _snap[y * _sw + x]; if (c.a == 0) continue;
                    float bx = (x - _feet.x) * k, by = (y - _feet.y) * k;
                    float h = Hash(Mathf.RoundToInt(bx), Mathf.RoundToInt(by), 77);
                    float drop = Mathf.Clamp01(o.Melt * 1.7f - h * 0.5f - (60f - by) / 120f * 0.3f);
                    if (drop >= 1f) continue;
                    c = Lerp(c, drop > 0.2f ? Ember[1] : Star[1], Mathf.Min(1f, o.Rays * 0.4f + drop));
                    int nx = Mathf.RoundToInt(x + (h - 0.5f) * drop * 12f / k), ny = Mathf.RoundToInt(_feet.y + Mathf.Max(0f, by - drop * 70f) / k);
                    if (nx < 0 || ny < 0 || nx >= _sw || ny >= _sh) continue;
                    _out[ny * _sw + nx] = c;
                }
            _tex.SetPixels32(_out); _tex.Apply();
            _melt.enabled = true;
            _melt.flipX = _last.Dir < 0;
            _melt.sortingOrder = Sr != null ? Sr.sortingOrder - 1 : 0;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_melt != null && _melt.sprite != null) Destroy(_melt.sprite);
            if (_tex != null) Destroy(_tex);
        }
    }
}
