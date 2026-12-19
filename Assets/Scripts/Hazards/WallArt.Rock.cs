using UnityEngine;
using Convergence.Core;
using Convergence.Art.Biomes;

namespace Convergence.Hazards
{
    /// <summary>
    /// ROUGH ROCK walls for the caves and the peaks (the user's pick, round places2 2026-12-19,
    /// mock https://claude.ai/artifact/Xa7kgCCod35UpNxWnQKePo: terraced rock in both). The masonry
    /// blocks recoloured still read as masonry; these are the place's own rock. Same cell, pivot and
    /// density as the stone blocks (75 a cell), drawn in the cell's world position so the rock runs
    /// on from one cell into the next (the thicket's rule), its edge lumpy where it meets open floor.
    /// The top is TERRACED - a rolling height cut into shelves, a shaded step under each higher
    /// shelf, lit lips; the face a cliff of fracture planes. The caves' lowest shelves glint teal; on
    /// the peaks the snow lies on the shelves, the rock shows on the steps, and snow hangs over the
    /// face's lip. A cracked (breakable) cell is lighter - the cracked rule - and fissured.
    /// </summary>
    static partial class WallArt
    {
        static bool RockHere => Biome.Is(BiomeKind.Caves) || Biome.Is(BiomeKind.SnowyPeaks);

        static Color Q(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);

        static readonly Color[] CaveRockK = { Q(22, 20, 28), Q(40, 37, 48), Q(66, 62, 76), Q(98, 94, 108) };
        static readonly Color[] GraniteK = { Q(30, 32, 42), Q(50, 54, 68), Q(82, 88, 106), Q(122, 128, 146) };
        static readonly Color[] SnowK = { Q(150, 164, 196), Q(176, 190, 214), Q(214, 224, 240), Q(244, 248, 255) };
        static readonly Color Glint = Q(98, 228, 212), GlintHi = Q(210, 255, 246), RockInk = Q(12, 11, 16);

        static Color Lift(Color c) => new(Mathf.Min(1f, c.r * 1.25f + 0.075f), Mathf.Min(1f, c.g * 1.24f + 0.068f), Mathf.Min(1f, c.b * 1.2f + 0.06f), 1f);

        /// <summary>The terraced top's level at a world texel.</summary>
        static int Level(float wx, float wy) =>
            Mathf.FloorToInt((VN(wx / 36f, wy / 28f, 21) * 0.8f + VN(wx / 13f, wy / 10f, 22) * 0.2f) / 0.17f);

        static Sprite RockBlock(int open, bool cracked, int variant, int cellX, int cellY)
        {
            int key = open | (cracked ? 16 : 0) | (1 << 5) | ((int)Biome.Current << 8) | (cellX & 63) << 12 | (cellY & 63) << 18 | 1 << 26;
            if (_cache.TryGetValue(key, out var s) && s != null) return s;

            bool peaks = Biome.Is(BiomeKind.SnowyPeaks);
            bool north = (open & 1) != 0, south = (open & 2) != 0, west = (open & 4) != 0, east = (open & 8) != 0;
            int face = south ? Mathf.RoundToInt(N * Tuning.Rooms.FaceFraction) : 0;
            int ox = cellX * N, oy = cellY * N;
            var rock = (Color[])(peaks ? GraniteK : CaveRockK).Clone();
            var snow = (Color[])SnowK.Clone();
            if (cracked) for (int i = 0; i < 4; i++) { rock[i] = Lift(rock[i]); snow[i] = Color.Lerp(snow[i], Q(255, 240, 220), 0.35f); }
            var px = new Color[N * N];
            var solid = new bool[N * N];

            // Lumpy where a side meets open floor - never a cut block.
            float Bulge(int i, int side) => 1.5f + 3f * VN(i / 7f + side * 13.1f, side * 5.3f + cellX * 0.37f + cellY * 0.61f, 77) + 1.5f * H(i / 3, side, 91);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool inside = true;
                if (west && x < Bulge(y + oy, 0)) inside = false;
                if (east && N - 1 - x < Bulge(y + oy, 1)) inside = false;
                if (north && N - 1 - y < Bulge(x + ox, 2)) inside = false;
                solid[y * N + x] = inside;
                if (!inside) { px[y * N + x] = Color.clear; continue; }
                float wx = x + ox, wy = y + oy;
                Color c;
                if (y < face)
                {
                    // The cliff: fracture planes standing side by side, each its own tone, a lit
                    // arris on its left; a ledge or two across; the lip's top rows lighter.
                    float w = 9f + 7f * H(Mathf.FloorToInt(wx / 12f), 3, 5);
                    int plane = Mathf.FloorToInt((wx + VN(wx / 10f, y / 6f, 8) * 6f) / w);
                    float inPlane = Mathf.Repeat(wx + VN(wx / 10f, y / 6f, 8) * 6f, w);
                    int k = H(plane, 1, 9) < 0.45f ? 1 : 2;
                    if (inPlane < 1.5f) k = 3;
                    else if (inPlane > w - 1.2f) k = 0;
                    int ledge = Mathf.FloorToInt(face * (0.4f + 0.2f * H(plane, 2, 9)));
                    if (y == ledge) k = 0; else if (y == ledge + 1) k = Mathf.Min(3, k + 1);
                    if (y >= face - 3) k = Mathf.Min(3, k + 1);
                    c = rock[Mathf.Max(0, k - (y < face * 0.3f ? 1 : 0))];
                    // The peaks: snow hanging over the lip in pillows.
                    if (peaks && y > face - 2f - 5f * VN(wx / 5f, 3f, 40)) c = snow[y > face - 3 ? 2 : 1];
                }
                else
                {
                    // The broken top in TERRACES: a rolling height cut into levels, each level a flat
                    // shelf; where a higher shelf stands behind (north of) a texel its face shows,
                    // shaded; a shelf's front lip and left edge catch the light. On the peaks the
                    // shelves hold the snow and only the faces show rock.
                    int lv = Level(wx, wy);
                    int faceUp = 0;
                    for (int d = 1; d <= 6; d++) if (Level(wx, wy + d) > lv) { faceUp = d; break; }
                    if (faceUp > 0)
                        c = rock[faceUp <= 1 ? 0 : faceUp >= 5 ? 0 : (H(Mathf.FloorToInt(wx / 4f), lv, 7) < 0.6f ? 1 : 0)];
                    else if (Level(wx, wy - 1) < lv || Level(wx - 1, wy) < lv)
                        c = peaks ? snow[3] : rock[3];
                    else if (Level(wx + 1, wy) < lv)
                        c = peaks ? snow[1] : rock[1];
                    else
                    {
                        c = peaks ? snow[(lv & 1) == 0 ? 2 : 3] : rock[(lv & 1) == 0 ? 2 : 1];
                        if (!peaks && lv <= 1 && H(x / 2, y / 2, 5 + cellX * 7 + cellY) < 0.05f) c = H(x, y, 6) < 0.4f ? GlintHi : Glint;
                    }
                }
                px[y * N + x] = c;
            }

            if (cracked)
            {
                var rng = new System.Random(key * 31 + 7);
                for (int k = 0; k < 3; k++)
                {
                    int x = rng.Next(10, N - 10), y = k < 2 ? rng.Next(face + 6, N - 6) : Mathf.Max(1, face - 2);
                    int len = k < 2 ? rng.Next(18, 32) : face;
                    for (int i = 0; i < len; i++)
                    {
                        if (x < 1 || x >= N - 1 || y < 1 || y >= N - 1) break;
                        if (solid[y * N + x]) px[y * N + x] = RockInk;
                        if (solid[y * N + x - 1]) px[y * N + x - 1] = peaks ? snow[3] : GlintHi;
                        x += rng.Next(-1, 2);
                        y += k < 2 ? (rng.Next(2) == 0 ? 1 : -1) : -1;
                    }
                }
            }

            // Ink the lumpy edge two texels deep where it meets open floor; the south face's foot too.
            var outPx = (Color[])px.Clone();
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                if (!solid[y * N + x]) continue;
                bool edge = false;
                for (int dy = -2; dy <= 2 && !edge; dy++)
                for (int dx = -2; dx <= 2 && !edge; dx++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) > 2) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0) { edge = west; continue; }
                    if (nx >= N) { edge = east; continue; }
                    if (ny >= N) { edge = north; continue; }
                    if (ny < 0) { edge = south; continue; }
                    if (!solid[ny * N + nx]) edge = true;
                }
                if (edge) outPx[y * N + x] = RockInk;
                else if (south && y == face && face > 0) outPx[y * N + x] = RockInk;   // where the top meets the face
            }

            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels(outPx);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0f), N);
            s.hideFlags = HideFlags.HideAndDontSave;
            _cache[key] = s;
            return s;
        }
    }
}
