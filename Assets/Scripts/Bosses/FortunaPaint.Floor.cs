using System.Linq;
using UnityEngine;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ round 18-19: the pieces broken off lie where they
        // fell, whole (no tatter on them), spread in depth over the shadow - the far ones first. The mock's floorPieces().

        static readonly string[] FloorOrder = { "plR", "plL", "armR", "armL", "legR", "legL", "gorget", "bar", "cord", "knee", "collar", "scrap", "mail", "corset" };
        static readonly Vector2[] FloorAt =
        {
            new(-12.5f, -1.2f), new(13.5f, -1.0f), new(-21f, 1.8f), new(22f, 2.0f), new(-9.5f, 4.6f), new(10.5f, 4.4f),
            new(-2.6f, 6.6f), new(3.6f, 6.8f), new(-3.4f, 7.0f), new(7.6f, 2.4f), new(5.2f, 6.4f), new(3.4f, 3.4f), new(0.4f, 3.8f), new(0.4f, 5.2f),
        };

        static void FloorPieces(Design D, Pose P)
        {
            float t0 = Tat; Tat = 0f;   // what fell is whole plate
            float w = !D.NoCape ? 3f : 0f;   // bigger spread with the cape behind her
            bool metal = D.Metal;
            Color RingT(Info info, float x0) => Mathf.Abs((((info.Lx - x0) * 1.1f + 99f) % 1.6f) - 0.8f) < 0.1f ? D.Plate.At(0.95f) : PlateTone(D, info, 0.04f);
            var order = Enumerable.Range(0, FloorOrder.Length).Where(i => P.Floor.Contains(FloorOrder[i])).OrderBy(i => FloorAt[i].y).ToList();   // stable, as the mock's sort
            foreach (int idx in order)
            {
                string k = FloorOrder[idx]; int id = 200 + idx * 8;
                float x0 = FloorAt[idx].x, y0 = FloorAt[idx].y;
                if (k == "plR" || k == "plL" || k == "armR" || k == "armL" || k == "legR" || k == "legL") x0 += x0 < 0f ? -w : w;
                if (k == "plR" || k == "plL")
                {   // the pauldron on its back: three lames, the rim toward us
                    int s = k == "plR" ? -1 : 1;
                    for (int q = 2; q >= 0; q--)
                    {
                        float cx = x0 + s * q * 0.7f, cy = y0 - q * 0.5f, rx = 4.0f - q * 0.5f, ry = 2.1f - q * 0.2f; int qq = q;
                        Mass(Back, id + q, cx - rx - 1f, cy - ry - 2f, cx + rx + 1f, cy + ry + 1f, (x, y) => { float u = (x - cx) / rx, v = (y - cy) / ry, dd = u * u + v * v; return dd > 1f ? -1f : 2.2f * Mathf.Sqrt(1f - dd) + 1f + qq * 0.6f; },
                            info => { float v = (info.Ly - cy) / ry; return v > 0.6f ? (D.GoldTrim ? GoldTone(D, info, 0.1f) : D.Plate.At(0.95f)) : PlateTone(D, info, 0.02f); }, 1.6f);
                    }
                    if (!D.NoSpikes && !D.Accurate) Tube(Back, new[] { V3(x0 - s * 1f, y0 - 1.2f, 0.6f), V3(x0 - s * 3.2f, y0 - 2.6f, 0.08f) }, (info, q) => PlateTone(D, info, -0.05f));
                }
                else if (k == "armR" || k == "armL")
                {   // the cannon and vambrace lying end to end, the elbow cop between
                    int s = k == "armR" ? -1 : 1;
                    Tube(Back, new[] { V3(x0 - s * 4.2f, y0 - 0.9f, 1.6f), V3(x0 - s * 0.6f, y0 - 0.3f, 1.35f) }, (info, q) => RingT(info, x0));
                    Tube(Back, new[] { V3(x0 + s * 0.4f, y0 + 0.1f, 1.3f), V3(x0 + s * 4.0f, y0 + 0.6f, 1.1f) }, (info, q) => RingT(info, x0));
                    if (metal) Tube(Back, new[] { V3(x0 + s * 2.6f, y0 + 0.4f, 1.3f), V3(x0 + s * 4.0f, y0 + 0.6f, 1.5f) }, (info, q) => TrimTone(D, info));
                    FillEll(Back, x0, y0 - 0.15f, 1.1f, 1.0f, (u, v) => D.Plate.At(Cl01(0.35f + (u + v) * 0.3f)));
                }
                else if (k == "legR" || k == "legL")
                {   // the greave on its side, the knee cop rolled against it
                    int s = k == "legR" ? -1 : 1;
                    Tube(Back, new[] { V3(x0 - s * 3.2f, y0 - 0.6f, 1.8f), V3(x0 + s * 3.4f, y0 - 0.2f, 1.3f) }, (info, q) => metal && Mathf.Abs(info.Ly - y0 + 0.4f) > 1.25f ? TrimTone(D, info, 0.1f) : RingT(info, x0));
                    float kx = x0 - s * 5.4f, ky = y0 - 0.8f;
                    Mass(Back, id + 5, kx - 3f, ky - 3f, kx + 3f, ky + 2f, (x, y) => { float dd = Hyp((x - kx) / 2.4f, (y - ky) / 1.4f); return dd > 1f ? -1f : 1.8f * Mathf.Sqrt(1f - dd * dd) + 0.8f; },
                        info => metal && Hyp((info.Lx - kx) / 2.4f, (info.Ly - ky) / 1.4f) > 0.8f ? TrimTone(D, info) : PlateTone(D, info, -0.02f), 1.6f);
                }
                else if (k == "corset")
                {   // the Drape's corset, fallen open, its laces loose
                    float YT(float x) => y0 - 2.4f + 0.05f * x * x;
                    float YB(float x) => y0 + 2.2f - 1.2f * Mathf.Max(0f, 1f - Mathf.Abs(x - x0) / 2.4f);
                    Mass(Back, id, x0 - 7f, y0 - 3f, x0 + 7f, y0 + 3f, (x, y) => { float u = (x - x0) / 6f; if (Mathf.Abs(u) > 1f || y < YT(x - x0) || y > YB(x)) return -1f; return 2.2f * Mathf.Sqrt(1f - u * u) + 0.6f + 0.2f * Mathf.Abs(Mathf.Sin((x - x0) * 1.3f)); },
                        info => { float e = Mathf.Min(info.Ly - YT(info.Lx - x0), YB(info.Lx) - info.Ly); return e < 0.3f ? D.CorsetL.At(0.9f) : LeatherTone(D, info); }, 2f);
                    for (int q = 0; q < 4; q++) { float lx = x0 - 0.6f + q * 0.5f; Line(Back, Pts(lx, y0 - 1.8f + q * 0.5f, lx + 1.1f, y0 - 0.2f + q * 0.6f), 1f, () => D.Lace.At(0.7f)); }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float rx = x0 + s * 4.4f, ry = y0 + 0.2f;
                        for (int q = 0; q < 7; q++) { float a = q / 7f * Mathf.PI * 2f; FillEll(Back, rx + Mathf.Cos(a) * 0.62f, ry + Mathf.Sin(a) * 0.58f, 0.45f, 0.42f, (u, v) => D.Rosette.At(Cl01(0.3f + (u + v) * 0.3f))); }
                    }
                }
                else if (k == "mail")   // the chainmail in a heap, its gold hem in the folds
                    Mass(Back, id, x0 - 8f, y0 - 4f, x0 + 8f, y0 + 3f, (x, y) => { float u = (x - x0) / 6.6f, v = (y - y0) / 2.2f, dd = u * u + v * v + (Vn(x * 0.6f, y * 1.1f, 21) - 0.5f) * 0.3f; return dd > 1f ? -1f : 2.4f * Mathf.Sqrt(1f - dd) + 0.6f + 0.6f * Mathf.Sin(x * 1.3f + y * 0.8f); },
                        info => Mathf.Abs(Mathf.Sin(info.Lx * 0.8f + info.Ly * 1.9f)) > 0.94f ? MailTone(D, info, 0f, D.Gold, true) : MailTone(D, info, 0.04f, D.Mail, true), 1.6f);
                else if (k == "gorget")
                    Mass(Back, id, x0 - 3f, y0 - 2f, x0 + 3f, y0 + 2f, (x, y) => { float dd = Hyp((x - x0) / 2.4f, (y - y0) / 1.0f); return dd > 1f || dd < 0.5f ? -1f : 1.4f; }, info => PlateTone(D, info, 0.04f), 1.6f);
                else if (k == "bar")
                    Mass(Back, id, x0 - 4f, y0 - 1.5f, x0 + 4f, y0 + 1f, (x, y) => Mathf.Abs(y - y0) < 0.6f && Mathf.Abs(x - x0) < 3.4f ? 1.2f + 0.4f * Mathf.Cos((y - y0) * 2.6f) : -1f, info => PlateTone(D, info, 0f), 1.6f);
                else if (k == "knee")
                    Mass(Back, id, x0 - 3f, y0 - 2f, x0 + 3f, y0 + 1f, (x, y) => { float dd = Hyp((x - x0) / 2.2f, (y - y0) / 1.2f); return dd > 1f ? -1f : 1.6f * Mathf.Sqrt(1f - dd * dd) + 0.6f; }, info => PlateTone(D, info, 0.02f), 1.6f);
                else if (k == "collar")
                {
                    var beads = new[] { D.Gold, Lapis, Turq, Carn };
                    for (int j = 0; j < 18; j++) { float bx = x0 + Mathf.Cos(j * 2.1f) * 2.6f * (0.4f + Hash(j, 3, 9)), by = y0 + Mathf.Sin(j * 2.1f) * 0.8f; var r = beads[j % 4]; FillEll(Back, bx, by, 0.42f, 0.34f, (u, v) => r.At(Cl01(0.3f + (u + v) * 0.3f))); }
                }
                else if (k == "cord")
                    Stroke(Back, Pts(x0 - 3f, y0, x0 - 1.4f, y0 + 0.5f, x0 + 0.4f, y0 - 0.2f, x0 + 2.2f, y0 + 0.4f, x0 + 3.2f, y0), 1.4f, (u, sx, sy) => D.CordC.At(Cl01(0.15f + (sx + sy) * 0.25f + (Fl(u * 14f) % 2) * 0.2f)));
                else if (k == "scrap")
                    for (int q = 0; q < 4; q++)
                    {
                        float bx = x0 + (q - 1.5f) * 2.4f * (q % 2 != 0 ? 1f : -1f), by = y0 + (q % 2) * 0.5f, rx = 1.2f + Hash(q, 1, 5) * 0.6f;
                        Mass(Back, id + q, bx - 2f, by - 1.2f, bx + 2f, by + 1.2f, (x, y) => { float dd = Hyp((x - bx) / rx, (y - by) / 0.5f) + (Hash(Fl(x * 3f), Fl(y * 3f), 8) - 0.5f) * 0.4f; return dd > 1f ? -1f : 0.8f; },
                            info => D.IsMail ? MailTone(D, info, 0.05f, D.Mail, true) : LinenTone(D, info, 0.05f), 1.4f);
                    }
            }
            Tat = t0;
        }
    }
}
