using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Bosses
{
    /// <summary>
    /// What Viriditas looks like at one moment - everything the drawing reads, set by its fight each
    /// frame. Plain fields, so a domain reload keeps them.
    /// </summary>
    [System.Serializable]
    public struct ViriditasLook
    {
        public bool Walk;
        /// <summary>0 standing .. 1 curled into its seed (the roll).</summary>
        public float Curl;
        /// <summary>The seed's spin, radians.</summary>
        public float Roll;
        /// <summary>0..1 reared up for the stomp; it slams back down to 0.</summary>
        public float Rear;
        /// <summary>0..1 its shell split open down the seam, the body glowing gold (vulnerable).</summary>
        public float Split;
        /// <summary>Flowers open in its seams (two a sapling it rolled into).</summary>
        public int Flowers;
        /// <summary>0..1 the carapace of beetles crawling round it (the ward).</summary>
        public float Ward;
        /// <summary>0..1 the great lotus open over it (the Bloom, the regrowth).</summary>
        public float Bloom;
        /// <summary>Enraged: a small lotus stays open on its back.</summary>
        public bool Flowered;
        public bool Dazed;
        /// <summary>0..1 its legs clamped round the player (the grab).</summary>
        public float Grab;
        /// <summary>Its death: 0..1 the husk darkening, 0..1 the sapling growing out of it.</summary>
        public float Husk, Sprout;
    }

    /// <summary>
    /// A texel picture drawn into a depth-sorted scratch grid, then outlined and laid down - shared
    /// by the beetle and the grove. Offsets from the centre texel, y UP.
    /// </summary>
    public abstract class GroveCanvas : TexelPicture
    {
        static Color32 C(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public static readonly Color32[] Husk = { C(0xf0b88a), C(0xc98a5a), C(0x9a5f3a), C(0x6a3d26), C(0x40241a) };
        public static readonly Color32[] Horn = { C(0x9a8ad8), C(0x6a5ab0), C(0x463a80), C(0x2a2250), C(0x181430) };
        public static readonly Color32[] Plate = { C(0xb8f0e0), C(0x7fd0bc), C(0x4a9a8c), C(0x2c6058) };
        public static readonly Color32[] Pollen = { C(0xfffbe0), C(0xfff0a0), C(0xf2d050), C(0xc49a20), C(0x7a5c10) };
        public static readonly Color32[] Lotus = { C(0xfff6fa), C(0xffd6e6), C(0xf6a6c8), C(0xd8709e), C(0x9a3c6c) };
        public static readonly Color32[] Pod = { C(0xfff0b0), C(0xf2c45a), C(0xb8862a), C(0x6e4e14) };
        public static readonly Color32[] Moss = { C(0xc8e07a), C(0x8fbf4f), C(0x5e9440), C(0x3d6a33), C(0x244424) };
        public static readonly Color32[] Bark = { C(0xd9b27a), C(0xb0844e), C(0x83603a), C(0x5a4029), C(0x3a2a1c) };
        public static readonly Color32[] Leaf = { C(0xc8e07a), C(0x8fbf4f), C(0xf6a6c8), C(0x5e9440), C(0xfff0a0) };
        public static readonly Color32[] Sap = { C(0xffe9a8), C(0xf2b640), C(0xc07a18), C(0x7a4a0e) };
        /// <summary>Six-step ramps for TexelFx.Rubble (it reads six: lit top .. its shadow).</summary>
        public static readonly Color32[] BarkChips = { C(0xd9b27a), C(0xb0844e), C(0x83603a), C(0x5a4029), C(0x3a2a1c), C(0x1e150e) };
        public static readonly Color32[] SproutChips = { C(0xc8e07a), C(0x8fbf4f), C(0x5e9440), C(0x3d6a33), C(0x244424), C(0x12220f) };
        protected static readonly Color32 K = C(0x0d0b0e);

        Color32[] _col; float[] _z; bool[] _has;

        /// <summary>
        /// The density: 1 draws at body density (37.5 px/unit, as every boss has), 2 at weapon density (75) - the
        /// same figure redrawn on the finer grid (the user's call for boss figures, 2026-11-02). Coordinates stay in
        /// BODY texels; <see cref="P"/> places them. Inside a primitive (<see cref="FineDraw"/>) a point is one fine
        /// texel, so curves are drawn crisp; anywhere else it fills its whole body texel, so a hand-placed accent
        /// keeps its size. The outline is one body texel thick at any density.
        /// </summary>
        [SerializeField] protected int Fine = 1;
        protected bool FineDraw;
        /// <summary>The step a hand-written loop takes to fill every fine texel.</summary>
        protected float Step => 1f / Mathf.Max(1, Fine);
        /// <summary>A fill whose colour function takes whole texels: the fill pins the fine point it is at, and
        /// the figure's per-texel pass (Q) draws there instead of at the rounded texel it was handed.</summary>
        protected bool Pinned;
        protected Vector2 Pin;

        /// <summary>A polygon filled on the fine grid; <paramref name="fn"/> is handed whole texels (as it always was).</summary>
        protected void FillFine(Vector2[] pts, System.Action<int, int> fn)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var p in pts) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            bool was = FineDraw; FineDraw = true;
            for (float y = Mathf.Floor(y0); y <= Mathf.Ceil(y1); y += Step)
                for (float x = Mathf.Floor(x0); x <= Mathf.Ceil(x1); x += Step)
                {
                    bool ins = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                        if (((pts[i].y > y) != (pts[j].y > y)) && (x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)) ins = !ins;
                    if (!ins) continue;
                    Pin = new Vector2(x, y); Pinned = true;
                    fn(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
                    Pinned = false;
                }
            FineDraw = was;
        }
        public void UseFine(int fine) => Fine = Mathf.Max(1, fine);

        protected static float Hash(int a, int b = 0, int c = 0) => FireArt.Hash(a, b, c);
        protected static Color32 Ix(Color32[] r, float v) => r[Mathf.Clamp(Mathf.RoundToInt(v), 0, r.Length - 1)];

        protected void Begin()
        {
            int n = W * H;
            if (_col == null || _col.Length != n) { _col = new Color32[n]; _z = new float[n]; _has = new bool[n]; }
            System.Array.Clear(_has, 0, n);
        }

        protected bool Has(int x, int y)
        {
            int px = Cx + x * Fine, py = Cy + y * Fine;
            return px >= 0 && py >= 0 && px < W && py < H && _has[py * W + px];
        }

        protected void P(float fx, float fy, Color32 c, float z = 0f)
        {
            if (c.a == 0) return;   // a colour function's "not here" (the shell's other half)
            if (Fine == 1) { Set(Cx + Mathf.RoundToInt(fx), Cy + Mathf.RoundToInt(fy), c, z); return; }
            if (FineDraw) { Set(Cx + Mathf.FloorToInt((fx + 0.5f) * Fine), Cy + Mathf.FloorToInt((fy + 0.5f) * Fine), c, z); return; }
            int bx = Cx + Mathf.RoundToInt(fx) * Fine, by = Cy + Mathf.RoundToInt(fy) * Fine;
            for (int j = 0; j < Fine; j++) for (int k = 0; k < Fine; k++) Set(bx + k, by + j, c, z);
        }

        void Set(int px, int py, Color32 c, float z)
        {
            if (px < 0 || py < 0 || px >= W || py >= H) return;
            int i = py * W + px;
            if (_has[i] && _z[i] > z) return;
            _col[i] = c; _z[i] = z; _has[i] = true;
        }

        /// <summary>An overlay at a body texel (shadows, rings): its whole cell at any density.</summary>
        protected void OverB(int x, int y, Color32 c, float a = 1f)
        {
            for (int j = 0; j < Fine; j++) for (int k = 0; k < Fine; k++) Over(x * Fine + k, y * Fine + j, c, a);
        }

        /// <summary>An ellipse, coloured per texel by <paramref name="col"/> (texel x, y, and the
        /// normalised nx, ny - y up).</summary>
        /// <summary>The exact point a <see cref="Blob"/>'s colour callback is asked for (its ints are rounded
        /// to body texels; at the fine grid this is the fine texel's own place).</summary>
        protected float BX, BY;

        protected void Blob(float cx, float cy, float rx, float ry, System.Func<int, int, float, float, Color32> col, float z = 0f)
        {
            int ex = Mathf.CeilToInt(rx), ey = Mathf.CeilToInt(ry);
            bool was = FineDraw; FineDraw = true;
            for (float dy = -ey; dy <= ey; dy += Step)
                for (float dx = -ex; dx <= ex; dx += Step)
                {
                    float nx = dx / rx, ny = dy / ry;
                    if (nx * nx + ny * ny > 1.02f) continue;
                    float x = Mathf.Round(cx) + dx, y = Mathf.Round(cy) + dy;
                    BX = x; BY = y;
                    P(x, y, col(Mathf.RoundToInt(x), Mathf.RoundToInt(y), nx, ny), z);
                }
            FineDraw = was;
        }

        /// <summary>Lit from the top left.</summary>
        protected static System.Func<int, int, float, float, Color32> Shade(Color32[] r, float lo = 0f)
            => (x, y, nx, ny) => Ix(r, lo + (1f + nx * 0.8f - ny * 0.9f) * (r.Length - 1) / 2.6f);

        protected void Limb(Vector2 a, Vector2 b, float w, Color32[] r, float z)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f * Fine);
            bool was = FineDraw; FineDraw = true;
            for (int i = 0; i <= n; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)Mathf.Max(1, n));
                for (float dx = -w; dx <= w; dx += 0.5f * Step)
                    for (float dy = -w; dy <= w; dy += 0.5f * Step)
                        if (dx * dx + dy * dy <= w * w) P(p.x + dx, p.y + dy, r[dx > 0.3f ? 3 : dx < -0.3f ? 1 : 2], z);
            }
            FineDraw = was;
        }

        /// <summary>A small open flower: a pollen eye in a cross of petals.</summary>
        protected void Flower(float x, float y, Color32[] r, float z)
        {
            P(x, y, Pollen[1], z + 0.01f);
            P(x + 1, y, r[1], z); P(x - 1, y, r[1], z); P(x, y + 1, r[0], z); P(x, y - 1, r[2], z);
            P(x + 1, y + 1, r[2], z); P(x - 1, y - 1, r[3], z); P(x + 1, y - 1, r[3], z); P(x - 1, y + 1, r[2], z);
        }

        /// <summary>
        /// A LOTUS (the user's call): two rows of pointed petals rising in a cup - white at the base,
        /// pink to the tips - round a gold seed pod pitted with seeds. <paramref name="k"/> 0 shut ..
        /// 1 fully open; the petals lean out as it opens. (x, y) is the foot of the cup.
        /// </summary>
        protected void LotusAt(float x, float y, float size, float k, float t, float z)
        {
            if (k <= 0.02f) return;
            float open = Mathf.Lerp(0.15f, 1f, k);
            // the back row, then the front: each petal a pointed leaf along an angle from upright
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? 7 : 6;
                float len = size * (row == 0 ? 1f : 0.78f), wid = size * (row == 0 ? 0.24f : 0.22f);
                for (int i = 0; i < n; i++)
                {
                    float u = (i + (row == 0 ? 0f : 0.5f)) / (n - 1) - 0.5f;          // -0.5 .. 0.5 across
                    float ang = u * Mathf.PI * 1.15f * open + Mathf.Sin(t * 1.3f + i) * 0.03f;
                    var dir = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang));
                    var side = new Vector2(dir.y, -dir.x);
                    float zz = z + (row == 1 ? 0.2f : 0f) + (1f - Mathf.Abs(u)) * 0.05f;
                    int steps = Mathf.CeilToInt(len * 1.5f * Fine);
                    FineDraw = true;
                    for (int s = 0; s <= steps; s++)
                    {
                        float v = s / (float)steps;
                        float w = wid * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(0.999f, 0.08f + v * 0.92f)), 0.8f) * (1f - v * 0.35f);
                        var c0 = new Vector2(x, y) + dir * (v * len) + Vector2.up * (row == 1 ? -1f : 0f);
                        for (float q = -w; q <= w; q += 0.5f * Step)
                        {
                            bool rim = Mathf.Abs(q) > w - 0.8f;
                            var col = rim ? Lotus[4] : Ix(Lotus, v * 3.2f + (q > 0 ? 0.6f : 0f));
                            if (Mathf.Abs(q) < 0.4f && v > 0.15f && v < 0.85f) col = Lotus[Mathf.Min(4, Mathf.RoundToInt(v * 2f) + 1)];
                            P(c0.x + side.x * q, c0.y + side.y * q, col, zz);
                        }
                    }
                    FineDraw = false;
                }
            }
            // the seed pod: a flat-topped gold cup with dark seed holes
            float pr = Mathf.Max(1.5f, size * 0.22f);
            Blob(x, y + size * 0.42f, pr, pr * 0.6f, (px, py, nx, ny) =>
                (Mathf.Abs(nx) < 0.75f && ny > -0.2f && ((px + py) & 1) == 0 && Hash(px, py, 7) > 0.45f) ? Pod[3] : Ix(Pod, 0.6f + nx * 0.8f - ny * 0.9f), z + 0.3f);
        }

        /// <summary>Outline every texel with the ink line, then lay the picture down.</summary>
        protected void Flush()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!_has[i]) continue;
                    for (int dy = -Fine; dy <= Fine; dy++)
                        for (int dx = -Fine; dx <= Fine; dx++)
                        {
                            if ((dx == 0 && dy == 0) || Mathf.Abs(dx) + Mathf.Abs(dy) > Fine) continue;   // a diamond: one body texel
                            int ox = x + dx, oy = y + dy;
                            if (ox < 0 || oy < 0 || ox >= W || oy >= H || _has[oy * W + ox]) continue;
                            Over(ox - Cx, oy - Cy, K, 0.9f);
                        }
                }
            for (int i = 0; i < _has.Length; i++)
                if (_has[i]) Put(i % W - Cx, i / W - Cy, Finish(i % W - Cx, i / W - Cy, _col[i]));
        }

        /// <summary>A last look at each solid texel as it goes out (canvas texels from the centre): once a
        /// texel, however many shapes were drawn over it.</summary>
        protected virtual Color32 Finish(int x, int y, Color32 c) => c;
    }

    /// <summary>
    /// One spot of the grove: nothing, a SAPLING (a stem and two leaves, swaying), or a TREE (a
    /// trunk and a round mossy crown with a few blossoms) - grown up from the sapling over
    /// Tuning.Viriditas.GrowSeconds when the stomp reaches it.
    /// </summary>
    public class GroveSprout : GroveCanvas
    {
        [SerializeField] Grove.State _state;
        [SerializeField] float _since;
        [SerializeField] int _seed;

        public static GroveSprout On(Transform spot, int seed)
        {
            var p = Attach<GroveSprout>(spot, "sprout", Vector2.zero, 20, 4, 44, 0);
            p._seed = seed;
            DepthSorted.Attach(spot.gameObject, 0f, false, p.GetComponent<SpriteRenderer>());
            return p;
        }

        public void Show(Grove.State s, bool instant)
        {
            _state = s;
            _since = instant ? -99f : Age;
        }

        protected override bool Draw()
        {
            if (_state == Grove.State.Empty) return false;
            Begin();
            float t = Age + _seed * 0.7f;
            float grow = Mathf.Clamp01((Age - _since) / Tuning.Viriditas.GrowSeconds);
            if (_state == Grove.State.Sapling)
            {
                float k = Mathf.Clamp01((Age - _since) / 0.3f);
                int h = Mathf.RoundToInt(2 + 6 * k);
                int sway = Mathf.Sin(t * 1.7f) > 0.6f ? 1 : 0;
                for (int y = 0; y <= h; y++) P(y > h - 2 ? sway : 0, y, Moss[y > h - 2 ? 1 : 2]);
                if (k > 0.5f)
                {
                    P(sway - 1, h, Moss[1]); P(sway - 2, h + 1, Moss[0]); P(sway + 1, h - 1, Moss[1]); P(sway + 2, h, Moss[0]);
                }
            }
            else
            {
                // a tree, shooting up out of the sapling (the stomp's picture)
                float k = Mathf.SmoothStep(0f, 1f, grow);
                int th = Mathf.RoundToInt(6 + k * 16), tw = k < 0.3f ? 0 : k < 0.7f ? 1 : 2;
                for (int y = 0; y <= th; y++)
                    for (int x = -tw; x <= tw; x++) P(x, y, Ix(Bark, 1f + (x + tw) / (2f * tw + 0.01f) * 2.4f));
                if (k > 0.6f) { P(-tw - 1, 0, Bark[3]); P(tw + 1, 0, Bark[3]); P(-tw - 2, 0, Bark[4]); }
                float rx = 3 + k * 11, ry = 3 + k * 8, cy = th + ry - 2;
                float sway = Mathf.Sin(t * 0.9f) * k * 0.6f;
                Blob(sway, cy, rx, ry, (x, y, nx, ny) =>
                {
                    if (Hash(x, y, 13 + _seed) > 0.95f) return Hash(x, y, 14) > 0.5f ? Lotus[1] : Pollen[1];
                    float v = 0.4f + (1f + nx * 0.8f - ny * 0.9f) * 1.6f + (Hash(x >> 1, y >> 1, _seed) > 0.75f ? 1f : 0f);
                    return Ix(Moss, v);
                }, 1f);
            }
            Flush();
            return true;
        }
    }


    /// <summary>The living Viriditas (the Conker; the Grove-Old from band 3: the user's redesign signed off 2026-12-07):
    /// its fight sets <see cref="Look"/>; a <see cref="ViriditasRig"/> draws it.</summary>
    public class ViriditasFigure : MonoBehaviour
    {
        public ViriditasLook Look;
        [SerializeField] ViriditasRig _rig;
        public ViriditasRig Rig => _rig;

        public void Build(Transform player, bool grove) => _rig = ViriditasRig.Build(transform, this, player, grove);
    }

    /// <summary>
    /// Its death (the user's pick, "a seed again"): it curls into its seed (its own rig, from how it stood), the husk
    /// darkens, and a sapling grows out of it and opens a small lotus - cached frames (<see cref="ViriditasPainter"/>).
    /// Its own object under <see cref="GameBootstrap.FloorRoot"/>, lying there until the floor ends (the boss is
    /// destroyed the frame it dies).
    /// </summary>
    public class ViriditasDeath : MonoBehaviour
    {
        [SerializeField] ViriditasFigure _figure;
        [SerializeField] SpriteRenderer _frame, _shadow;
        [SerializeField] bool _grove;
        [SerializeField] float _age, _curl;

        public static void At(Vector2 at, ViriditasLook last, bool grove)
        {
            var go = new GameObject("viriditas.death");
            if (GameBootstrap.FloorRoot != null) go.transform.SetParent(GameBootstrap.FloorRoot, false);
            go.transform.position = at;
            var d = go.AddComponent<ViriditasDeath>();
            d._grove = grove; d._curl = last.Curl >= 0.5f ? 1f : 0f;
            if (d._curl < 0.5f)
            {
                last.Ward = 0f; last.Dazed = false; last.Bloom = 0f; last.Grab = 0f; last.Walk = false; last.Split = 0f; last.Rear = 0f; last.Curl = 0f;
                var fgo = new GameObject("figure"); fgo.transform.SetParent(go.transform, false);
                d._figure = fgo.AddComponent<ViriditasFigure>();
                d._figure.Look = last;
                d._figure.Build(null, grove);
            }
            SpriteRenderer Make(string name, int order) { var p = new GameObject(name); p.transform.SetParent(go.transform, false); var r = p.AddComponent<SpriteRenderer>(); r.sortingOrder = order; return r; }
            d._shadow = Make("shadow", 0);
            d._frame = Make("frame", 1);
            DepthSorted.Attach(go, 0f, true, d._shadow, d._frame);
            d.Step();
        }

        void Update()
        {
            _age += Time.deltaTime;
            Step();
        }

        void Step()
        {
            // it curls as it stood (the upper body sinking), and at half way it is the seed
            float curl = Mathf.Max(_curl, Mathf.Clamp01(_age / Tuning.ViriditasLook.DeathCurl) * 0.5f);
            if (curl < 0.5f && _figure != null)
            {
                _figure.Look.Curl = curl;
                _frame.enabled = _shadow.enabled = false;
                return;
            }
            if (_figure != null) { Destroy(_figure.gameObject); _figure = null; }
            var set = ViriditasPainter.Pieces(_grove);
            float span = ViriditasPainter.DeathAge(Tuning.ViriditasLook.DeathFrames) - Tuning.ViriditasLook.HuskAt;
            int f = Mathf.Clamp(Mathf.FloorToInt((_age - Tuning.ViriditasLook.HuskAt) / span * Tuning.ViriditasLook.DeathFrames), 0, Tuning.ViriditasLook.DeathFrames);
            _frame.sprite = set.DeathAt(f); _shadow.sprite = set.SeedShadow;
            _frame.enabled = _shadow.enabled = true;
            if (f >= Tuning.ViriditasLook.DeathFrames) enabled = false;   // the sapling grown: it lies there
        }
    }
}
