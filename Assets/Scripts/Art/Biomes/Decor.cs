using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;

namespace Convergence.Art.Biomes
{
    /// <summary>
    /// SET DRESSING: small props scattered over the floor that say where the room is - bones and
    /// candles and a dropped sword in the tower, mushrooms and ferns in the forest, rubble and
    /// feathers on the sky ruin, crystals and bleached skulls on the salt. Purely a picture: no
    /// collider, no rule. FLAT props lie on the ground layer; STANDING ones depth-sort like any
    /// body. Candles carry a small light.
    ///
    /// Placed after the room's hazards (GameBootstrap.BuildFight), from the floor's own seed on a
    /// System.Random, on open floor clear of walls, chasms, pits, columns and the spire; parented
    /// under the hazard root, so a floor's props go with it. Pictures are cached by (kind,
    /// variant), so textures never pile up across floors.
    /// </summary>
    public static partial class Decor
    {
        const float Ppu = FloorArt.PixelsPerUnit;
        const int Variants = 4;
        static readonly Dictionary<int, Sprite> _cache = new();

        enum Kind
        {
            Bones, Candles, Sword, Banner,                 // tower
            Mushrooms, Fern, Leaves, MossRock,             // forest
            Rubble, Drum, Feathers,                        // sky
            Crystals, Skull, SaltCubes,                    // salt
            Cobweb,                                        // tower corners
            Jar, Bowl, Tripod, Altar,                      // the Tower's kit after Hades (round dress2)
            Glowcaps, Log, Menhir, Lantern, DeerSkull,     // the forest's kit (round kits1, Decor.Kits.cs)
            Bust, Capital, Pennant, Nest, Beacon,          // the sky ruin's
            Ribcage, Cairn, CrustedUrn, PrayerPoles, CrystalLamp,   // the salt's
            Geode, Stalagmites, Minecart, OreHeap, RimPool,          // the caves' (round places1, Decor.Places.cs)
            Campfire, Boulder, FirSapling, IceAxe, IceShards,        // the peaks'
        }

        static bool Standing(Kind k) => k is Kind.Candles or Kind.Mushrooms or Kind.Fern or Kind.MossRock
                                           or Kind.Drum or Kind.Crystals or Kind.SaltCubes
                                           or Kind.Jar or Kind.Bowl or Kind.Tripod or Kind.Altar
                                           or Kind.Glowcaps or Kind.Log or Kind.Menhir or Kind.Lantern
                                           or Kind.Bust or Kind.Capital or Kind.Pennant or Kind.Nest or Kind.Beacon
                                           or Kind.Ribcage or Kind.Cairn or Kind.CrustedUrn or Kind.PrayerPoles or Kind.CrystalLamp
                                           or Kind.Geode or Kind.Stalagmites or Kind.Minecart
                                           or Kind.Campfire or Kind.Boulder or Kind.FirSapling or Kind.IceShards;

        /// <summary>The long pieces, kept further from their neighbours so they never overlap.</summary>
        static bool Wide(Kind k) => k is Kind.Log or Kind.Capital or Kind.Nest or Kind.Ribcage or Kind.PrayerPoles or Kind.Minecart;

        static Kind[] Flat(BiomeKind b) => b switch
        {
            BiomeKind.Forest => new[] { Kind.Leaves, Kind.Leaves, Kind.Bones, Kind.DeerSkull },
            BiomeKind.SkyRuin => new[] { Kind.Rubble, Kind.Rubble, Kind.Feathers },
            BiomeKind.SaltFlats => new[] { Kind.Skull, Kind.Bones },
            BiomeKind.Caves => new[] { Kind.OreHeap, Kind.RimPool, Kind.Bones },
            BiomeKind.SnowyPeaks => new[] { Kind.IceAxe, Kind.Bones },
            _ => new[] { Kind.Bones, Kind.Bones, Kind.Sword, Kind.Banner },
        };

        static Kind[] Upright(BiomeKind b) => b switch
        {
            // The other places' kits (the user's picks, round kits1): every piece taken, and on the sky ruin
            // the drums thinned from all that stands to one kind among several.
            BiomeKind.Forest => new[] { Kind.Mushrooms, Kind.Fern, Kind.Fern, Kind.MossRock, Kind.Log, Kind.Menhir },
            BiomeKind.SkyRuin => new[] { Kind.Drum, Kind.Bust, Kind.Capital, Kind.Pennant, Kind.Nest },
            BiomeKind.SaltFlats => new[] { Kind.Crystals, Kind.Crystals, Kind.SaltCubes, Kind.Ribcage, Kind.Cairn, Kind.CrustedUrn, Kind.PrayerPoles },
            // The caves and the peaks (round places1): their own kits; until then they wore the Tower's.
            BiomeKind.Caves => new[] { Kind.Stalagmites, Kind.Stalagmites, Kind.Minecart },
            BiomeKind.SnowyPeaks => new[] { Kind.Boulder, Kind.Boulder, Kind.FirSapling, Kind.FirSapling, Kind.IceShards },
            // The Tower's kit (the user's pick, round dress2): jars and bowls, candles rarer; the altar
            // and the tripod brazier stand only at a group's lit heart (Lit), so a room has a few.
            _ => new[] { Kind.Jar, Kind.Jar, Kind.Jar, Kind.Bowl, Kind.Bowl, Kind.Candles },
        };

        /// <summary>
        /// Dress the floor in CLUSTERS with a clear middle (the user's pick, round dress1,
        /// 2026-12-19). Hades never sprinkles: it gathers props in groups where the room meets
        /// its walls - the foot of the back wall, the corners, the lips, the feet of its pillars -
        /// and leaves the fighting ground open. So: anchors along the north wall's foot, down each
        /// side and along the south lip (each found by walking in from the edge to standing
        /// ground, so a shaped room's lips are met where they are), a share of them taken, each
        /// a tight group of standing and flat pieces; a share of the columns gather a few at their
        /// foot. Nothing lands in the middle of the room unless a column stands there. In every
        /// place a share of the groups is lit (a brazier or an altar in the Tower, glowing caps or
        /// a lantern in the forest, a cold beacon on the sky ruin, a crystal lamp on the salt), which
        /// is where the room's pools of light come from.
        /// <paramref name="avoid"/> and <paramref name="circle"/> are kept clear (the spire, the
        /// transmutation circle), and so is the north door's path.
        /// </summary>
        public static void Dress(Transform parent, int seed, Vector2 half, Vector2? avoid, Vector2? circle = null)
        {
            if (parent == null) return;
            var root = new GameObject("decor").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(seed * 7 + 3);
            var b = Biome.Current;
            var placed = new List<(Vector2 at, float r)>();
            var flats = Flat(b); var ups = Upright(b);
            var lit = Lit(b);
            var inner = Arena.Inner;

            // Anchors at the room's edges, walked in to standing ground.
            var anchors = new List<Vector2>();
            float foot = Arena.NorthWallFoot - Tuning.Decor.NorthIn;
            for (float x = -inner.x + 1.2f; x <= inner.x - 1.2f; x += Tuning.Decor.EdgeStep)
                if (Mathf.Abs(x) > Tuning.Regions.PathWidth * 0.5f + 1f) Walk(anchors, new Vector2(x, foot), Vector2.down);
            for (float y = -inner.y + 1.6f; y <= inner.y - 1.6f; y += Tuning.Decor.EdgeStep * 1.06f)
            {
                Walk(anchors, new Vector2(-inner.x + Tuning.Decor.SideIn, y), Vector2.right);
                Walk(anchors, new Vector2(inner.x - Tuning.Decor.SideIn, y), Vector2.left);
            }
            for (float x = -inner.x + 2f; x <= inner.x - 2f; x += Tuning.Decor.EdgeStep * 1.35f)
                if (Mathf.Abs(x) > 1.6f) Walk(anchors, new Vector2(x, -inner.y + Tuning.Decor.SouthIn), Vector2.up);

            foreach (var an in anchors)
            {
                if (rng.NextDouble() > Tuning.Decor.ClusterShare) continue;
                int n = Tuning.Decor.ClusterMin + rng.Next(Tuning.Decor.ClusterMax - Tuning.Decor.ClusterMin + 1);
                bool light = lit != null && rng.NextDouble() < Tuning.Decor.ClusterLightChance;
                Cluster(root, an, n, light ? lit[rng.Next(lit.Length)] : (Kind?)null, false, ups, flats, rng, avoid, circle, placed);
            }

            // A few at the feet of the columns - the one place a group may stand in the middle.
            if (parent != null)
                foreach (Transform c in parent)
                {
                    if (!c.name.StartsWith("column") || c.name.EndsWith(".edge") || rng.NextDouble() > Tuning.Decor.ColumnClusterChance) continue;
                    int n = Tuning.Decor.ColumnClusterMin + rng.Next(Tuning.Decor.ColumnClusterMax - Tuning.Decor.ColumnClusterMin + 1);
                    Cluster(root, (Vector2)c.position + new Vector2(0f, -0.15f), n, null, true, ups, flats, rng, avoid, circle, placed);
                }

            // Cobwebs in the tower's corners - the room's own corners, where nothing walks.
            if (b == BiomeKind.Tower)
            {
                float inset = Tuning.Decor.CobwebInset;
                foreach (var (sx, sy) in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) })
                {
                    if (rng.NextDouble() > Tuning.Decor.CobwebChance) continue;
                    var at = new Vector2(sx * (half.x - inset), sy * (half.y - inset));
                    if (!Arena.OnFloor(at, 0.05f)) continue;
                    var sr = Make(root, Kind.Cobweb, (sx > 0 ? 1 : 0) | (sy > 0 ? 2 : 0), at, false);
                    if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.75f);
                }
            }
        }

        /// <summary>The lit hearts a group may gather round, per place.</summary>
        static Kind[] Lit(BiomeKind b) => b switch
        {
            BiomeKind.Tower => new[] { Kind.Tripod, Kind.Tripod, Kind.Tripod, Kind.Altar, Kind.Candles },
            BiomeKind.Forest => new[] { Kind.Glowcaps, Kind.Glowcaps, Kind.Lantern },
            BiomeKind.SkyRuin => new[] { Kind.Beacon, Kind.Beacon, Kind.Candles },   // the cold beacon, not the Tower's bronze
            BiomeKind.SaltFlats => new[] { Kind.CrystalLamp },
            BiomeKind.Caves => new[] { Kind.Geode },
            BiomeKind.SnowyPeaks => new[] { Kind.Campfire },
            _ => null,
        };

        /// <summary>From <paramref name="from"/>, step along <paramref name="dir"/> to the first
        /// standing ground (a shaped room's lip may sit well in), and take it as an anchor.</summary>
        static void Walk(List<Vector2> anchors, Vector2 from, Vector2 dir)
        {
            for (int k = 0; k < 10; k++)
            {
                var p = from + dir * (k * 0.5f);
                if (!Arena.OnFloor(p, 0.6f) || Hazards.FloorPits.At(p) != null) continue;
                anchors.Add(p);
                return;
            }
        }

        /// <summary>One group round <paramref name="an"/>: the lit heart first (if any), then a
        /// standing piece, then a mix leaning flat. Spread wider than deep, as the eye reads a floor.</summary>
        static void Cluster(Transform root, Vector2 an, int n, Kind? heart, bool atColumn, Kind[] ups, Kind[] flats,
                            System.Random rng, Vector2? avoid, Vector2? circle, List<(Vector2 at, float r)> placed)
        {
            var inner = Arena.Inner;
            float mx = inner.x * Tuning.Decor.ClearMiddle, my = inner.y * Tuning.Decor.ClearMiddle;
            for (int i = 0; i < n + (heart.HasValue ? 1 : 0); i++)
            {
                Kind kind;
                if (heart.HasValue && i == 0) kind = heart.Value;
                else
                {
                    int j = heart.HasValue ? i - 1 : i;
                    bool up = j < 1 || rng.NextDouble() < Tuning.Decor.StandingShare;
                    var arr = up ? ups : flats;
                    kind = arr[rng.Next(arr.Length)];
                }
                float r = Wide(kind) ? Tuning.Decor.WideGap : Standing(kind) ? Tuning.Decor.StandingGap : Tuning.Decor.FlatGap;
                for (int tries = 0; tries < 16; tries++)
                {
                    Vector2 p;
                    if (heart.HasValue && i == 0 && tries == 0) p = an;
                    else
                    {
                        double ang = rng.NextDouble() * 6.2832, d = Tuning.Decor.ReachMin + rng.NextDouble() * (Tuning.Decor.ReachMax - Tuning.Decor.ReachMin);
                        p = an + new Vector2((float)(System.Math.Cos(ang) * d * 1.3), (float)(System.Math.Sin(ang) * d * 0.8));
                    }
                    if (!Arena.OnFloor(p, 0.18f) || Hazards.FloorPits.At(p) != null) continue;
                    if (!atColumn && Mathf.Abs(p.x) < mx && Mathf.Abs(p.y) < my) continue;   // the clear middle
                    if (avoid.HasValue && (p - avoid.Value).sqrMagnitude < 2.4f * 2.4f) continue;
                    if (circle.HasValue && (p - circle.Value).sqrMagnitude < Tuning.Decor.CircleClear * Tuning.Decor.CircleClear) continue;
                    if (Mathf.Abs(p.x) < Tuning.Regions.PathWidth * 0.5f + 0.3f + (Tuning.Doors.On ? Tuning.Doors.Apart : 0f) && p.y > Arena.NorthWallFoot - Tuning.Regions.PathLength - 0.4f) continue;   // the door's path
                    if (Physics2D.OverlapCircle(p, 0.28f) != null) continue;   // a column, a wall, the player
                    bool crowded = false;
                    foreach (var q in placed) { float g = Mathf.Max(r, q.r); if ((q.at - p).sqrMagnitude < g * g) { crowded = true; break; } }
                    if (crowded) continue;
                    placed.Add((p, r));
                    Make(root, kind, rng.Next(Variants), p, rng.NextDouble() < 0.5);
                    break;
                }
            }
        }

        static SpriteRenderer Make(Transform root, Kind kind, int variant, Vector2 at, bool flip)
        {
            var sprite = SpriteFor(kind, variant);
            if (sprite == null) return null;
            var go = new GameObject($"decor.{kind}");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flip && kind != Kind.Cobweb;
            if (Standing(kind)) DepthSorted.Attach(go, 0f, true, sr);
            else sr.sortingOrder = SortingOrders.GroundDecal;
            if (kind == Kind.Candles || kind == Kind.Altar)
            {
                var g = Lighting.Glow.Attach(go, Tuning.Decor.CandleRadius, Tuning.Decor.CandleColor, Tuning.Decor.CandleIntensity, 0.22f);
                g.Offset = new Vector2(0f, 0.15f); g.Soft = true;
            }
            if (kind == Kind.Tripod)
            {
                var g = Lighting.Glow.Attach(go, Tuning.Decor.TripodRadius, Tuning.Hazards.ColumnFireColor, Tuning.Decor.TripodIntensity, 0.15f);
                g.Offset = new Vector2(0f, 0.5f); g.Soft = true;
            }
            var heart = kind switch
            {
                Kind.Glowcaps => (Tuning.Decor.CapsRadius, Tuning.Decor.CapsColor, Tuning.Decor.CapsIntensity, 0.04f, 0.27f),
                Kind.Lantern => (Tuning.Decor.LanternRadius, Tuning.Decor.CandleColor, Tuning.Decor.LanternIntensity, 0.15f, 0.67f),
                Kind.Beacon => (Tuning.Decor.BeaconRadius, Tuning.Decor.BeaconColor, Tuning.Decor.BeaconIntensity, 0.12f, 0.55f),
                Kind.CrystalLamp => (Tuning.Decor.LampRadius, Tuning.Decor.LampColor, Tuning.Decor.LampIntensity, 0.04f, 0.37f),
                Kind.Geode => (Tuning.Decor.GeodeRadius, Tuning.Decor.GeodeColor, Tuning.Decor.GeodeIntensity, 0.04f, 0.32f),
                Kind.Campfire => (Tuning.Decor.CampfireRadius, Tuning.Decor.CampfireColor, Tuning.Decor.CampfireIntensity, 0.15f, 0.25f),
                _ => (0f, default(Color), 0f, 0f, 0f),
            };
            if (heart.Item1 > 0f)
            {
                var g = Lighting.Glow.Attach(go, heart.Item1, heart.Item2, heart.Item3, heart.Item4);
                g.Offset = new Vector2(0f, heart.Item5); g.Soft = true;
            }
            return sr;
        }

        // ------------------------------------------------------------------ the pictures

        sealed class Canvas
        {
            public readonly int W, H;
            public readonly Color[] Px;
            /// <summary>Set by a kit piece (Decor.Kits.cs): its foot, which the default pivots don't know.</summary>
            public Vector2? Pivot;
            public Canvas(int w, int h) { W = w; H = h; Px = new Color[w * h]; }
            public void Put(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
            public bool Has(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && Px[y * W + x].a > 0f;
            public void Line(float x0, float y0, float x1, float y1, Color c)
            {
                int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1;
                for (int i = 0; i <= n; i++) { float t = i / (float)n; Put(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), c); }
            }
            public void Disc(float cx, float cy, float rx, float ry, Color c)
            {
                for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Put(x, y, c);
                }
            }
            /// <summary>One texel of dark line round everything drawn - the props' outline.</summary>
            public void Outline(Color line)
            {
                var add = new List<int>();
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (Has(x, y)) continue;
                    if (Has(x + 1, y) || Has(x - 1, y) || Has(x, y + 1) || Has(x, y - 1)) add.Add(y * W + x);
                }
                foreach (int i in add) Px[i] = line;
            }
        }

        static readonly Color Ink = new(0.06f, 0.05f, 0.05f);

        /// <summary>Darker, alpha untouched (Color * float would thin it too).</summary>
        static Color Dim(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);

        static Sprite SpriteFor(Kind kind, int variant)
        {
            int key = (int)kind * 16 + variant;
            if (_cache.TryGetValue(key, out var s) && s != null) return s;
            var rng = new System.Random(key * 7919 + 17);
            Canvas c = kind switch
            {
                Kind.Bones => Bones(rng, new Color(0.84f, 0.80f, 0.70f)),
                Kind.Candles => Candles(rng),
                Kind.Sword => Sword(rng),
                Kind.Banner => Banner(rng),
                Kind.Mushrooms => Mushrooms(rng),
                Kind.Fern => Fern(rng),
                Kind.Leaves => Leaves(rng),
                Kind.MossRock => MossRock(rng),
                Kind.Rubble => Rubble(rng),
                Kind.Drum => Drum(rng),
                Kind.Feathers => Feathers(rng),
                Kind.Crystals => Crystals(rng),
                Kind.Skull => Skull(rng),
                Kind.SaltCubes => SaltCubes(rng),
                Kind.Cobweb => Cobweb(variant),
                Kind.Jar => Jar(rng, true),
                Kind.Bowl => Jar(rng, false),
                Kind.Tripod => Tripod(rng),
                Kind.Altar => Altar(rng),
                Kind.Glowcaps => Glowcaps(rng),
                Kind.Log => Log(rng),
                Kind.Menhir => Menhir(rng),
                Kind.Lantern => Lantern(rng),
                Kind.DeerSkull => DeerSkull(rng),
                Kind.Bust => Bust(rng),
                Kind.Capital => Capital(rng),
                Kind.Pennant => Pennant(rng),
                Kind.Nest => Nest(rng),
                Kind.Beacon => Beacon(rng),
                Kind.Ribcage => Ribcage(rng),
                Kind.Cairn => Cairn(rng),
                Kind.CrustedUrn => CrustedUrn(rng),
                Kind.PrayerPoles => PrayerPoles(rng),
                Kind.CrystalLamp => CrystalLamp(rng),
                Kind.Geode => Geode(rng),
                Kind.Stalagmites => Stalagmites(rng),
                Kind.Minecart => Minecart(rng),
                Kind.OreHeap => OreHeap(rng),
                Kind.RimPool => RimPool(rng),
                Kind.Campfire => Campfire(rng),
                Kind.Boulder => Boulder(rng),
                Kind.FirSapling => FirSapling(rng),
                Kind.IceAxe => IceAxe(rng),
                Kind.IceShards => IceShards(rng),
                _ => null,
            };
            if (c == null) return null;
            var tex = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels(c.Px);
            tex.Apply();
            var pivot = c.Pivot.HasValue ? c.Pivot.Value : kind == Kind.Cobweb ? new Vector2((variant & 1) != 0 ? 1f : 0f, (variant & 2) != 0 ? 1f : 0f)
                      : Standing(kind) ? new Vector2(0.5f, 0.12f) : new Vector2(0.5f, 0.5f);
            s = Sprite.Create(tex, new Rect(0, 0, c.W, c.H), pivot, Ppu);
            s.hideFlags = HideFlags.HideAndDontSave;
            return _cache[key] = s;
        }

        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static Canvas Bones(System.Random r, Color bone)
        {
            var c = new Canvas(36, 24);
            var shade = Dim(bone, 0.72f);
            for (int i = 0; i < 2 + r.Next(2); i++)
            {
                float x0 = R(r, 4, 16), y0 = R(r, 4, 18), a = R(r, 0, Mathf.PI), len = R(r, 10, 17);
                float x1 = x0 + Mathf.Cos(a) * len, y1 = y0 + Mathf.Sin(a) * len * 0.5f;
                c.Line(x0, y0, x1, y1, bone); c.Line(x0, y0 - 1, x1, y1 - 1, shade);
                c.Disc(x0, y0, 2f, 1.6f, bone); c.Disc(x1, y1, 2f, 1.6f, bone);
            }
            if (r.NextDouble() < 0.7)
            {
                float sx = R(r, 22, 28), sy = R(r, 9, 13);
                c.Disc(sx, sy, 5f, 4f, bone);
                c.Disc(sx, sy - 3.5f, 3.2f, 2.2f, bone);                       // the jaw
                c.Disc(sx - 2, sy + 0.5f, 1.2f, 1.2f, Ink); c.Disc(sx + 2, sy + 0.5f, 1.2f, 1.2f, Ink);
                c.Put(Mathf.RoundToInt(sx), Mathf.RoundToInt(sy) - 2, Ink);
                c.Line(sx - 2, sy - 4, sx + 2, sy - 4, shade);
            }
            c.Outline(new Color(0.12f, 0.10f, 0.09f, 0.9f));
            return c;
        }

        static Canvas Candles(System.Random r)
        {
            var c = new Canvas(24, 28);
            var wax = new Color(0.90f, 0.85f, 0.70f); var waxS = new Color(0.70f, 0.64f, 0.50f);
            c.Disc(12, 3.5f, 10f, 3.2f, waxS);                           // the drips pooled on the floor
            int n = 2 + r.Next(3);
            for (int i = 0; i < n; i++)
            {
                int x = 3 + i * 5 + r.Next(2), h = 7 + r.Next(10);
                for (int y = 3; y < 3 + h; y++) { c.Put(x, y, wax); c.Put(x + 1, y, wax); c.Put(x + 2, y, y % 4 == 0 ? waxS : Dim(wax, 0.85f)); }
                c.Put(x + 1, 3 + h, new Color(0.2f, 0.15f, 0.1f));   // the wick
                c.Put(x + 1, 4 + h, new Color(1f, 0.92f, 0.5f)); c.Put(x + 1, 5 + h, new Color(1f, 0.72f, 0.25f));
                c.Put(x, 4 + h, new Color(1f, 0.62f, 0.2f)); c.Put(x + 2, 4 + h, new Color(1f, 0.62f, 0.2f));
            }
            c.Outline(Ink);
            return c;
        }

        static Canvas Sword(System.Random r)
        {
            var c = new Canvas(46, 18);
            var steel = new Color(0.68f, 0.70f, 0.74f); var dark = new Color(0.40f, 0.41f, 0.45f); var edge = new Color(0.86f, 0.88f, 0.92f);
            float a = R(r, -0.2f, 0.2f);
            float x0 = 3, y0 = 9, x1 = 34, y1 = 9 + a * 31;
            c.Line(x0, y0 + 1, x1, y1 + 1, edge); c.Line(x0, y0, x1, y1, steel); c.Line(x0 + 1, y0 - 1, x1, y1 - 1, dark);
            c.Line(x1, y1 - 5, x1, y1 + 5, new Color(0.60f, 0.46f, 0.22f)); c.Line(x1 + 1, y1 - 5, x1 + 1, y1 + 5, new Color(0.44f, 0.32f, 0.15f));
            c.Line(x1 + 2, y1, x1 + 8, y1, new Color(0.30f, 0.20f, 0.12f)); c.Line(x1 + 2, y1 + 1, x1 + 8, y1 + 1, new Color(0.22f, 0.14f, 0.08f));
            c.Disc(x1 + 9, y1 + 0.5f, 1.6f, 1.6f, new Color(0.60f, 0.46f, 0.22f));          // the pommel
            c.Outline(Ink);
            return c;
        }

        static Canvas Banner(System.Random r)
        {
            var c = new Canvas(34, 24);
            Color[] cloths = { new(0.50f, 0.13f, 0.12f), new(0.17f, 0.21f, 0.44f), new(0.25f, 0.31f, 0.17f) };
            var cloth = cloths[r.Next(cloths.Length)]; var fold = Dim(cloth, 0.7f);
            for (int y = 3; y < 21; y++)
            for (int x = 3; x < 31; x++)
            {
                if (x > 22 && r.NextDouble() < (x - 22) * 0.12) continue;   // torn, frayed end
                c.Put(x, y, (x + y / 2) % 9 < 2 ? fold : cloth);
            }
            var gold = new Color(0.82f, 0.68f, 0.30f);
            c.Disc(12, 12, 4f, 4f, gold); c.Disc(12, 12, 2.2f, 2.2f, cloth);              // its device
            c.Line(3, 3, 30, 3, gold); c.Line(3, 20, 24, 20, gold);                         // the trim
            c.Line(1, 2, 1, 21, new Color(0.32f, 0.22f, 0.12f)); c.Line(2, 2, 2, 21, new Color(0.24f, 0.16f, 0.09f));
            c.Outline(new Color(0.08f, 0.05f, 0.05f, 0.9f));
            return c;
        }

        static Canvas Mushrooms(System.Random r)
        {
            var c = new Canvas(26, 22);
            bool red = r.NextDouble() < 0.5;
            var cap = red ? new Color(0.74f, 0.16f, 0.12f) : new Color(0.80f, 0.70f, 0.55f);
            var under = red ? new Color(0.50f, 0.10f, 0.08f) : new Color(0.58f, 0.50f, 0.38f);
            var stem = new Color(0.90f, 0.86f, 0.76f);
            for (int i = 0; i < 2 + r.Next(3); i++)
            {
                float x = R(r, 5, 21), h = R(r, 5, 12), w = R(r, 3, 5.5f);
                c.Line(x, 1, x, h, stem); c.Line(x + 1, 1, x + 1, h, Dim(stem, 0.85f));
                c.Disc(x + 0.5f, h + 0.5f, w, w * 0.45f, under);
                c.Disc(x + 0.5f, h + 1.5f, w, w * 0.55f, cap);
                if (red) { c.Put(Mathf.RoundToInt(x - w * 0.4f), Mathf.RoundToInt(h + 2), Color.white); c.Put(Mathf.RoundToInt(x + w * 0.3f), Mathf.RoundToInt(h + 1.5f), Color.white); }
            }
            c.Outline(Ink);
            return c;
        }

        static Canvas Fern(System.Random r)
        {
            var c = new Canvas(34, 24);
            var leaf = new Color(0.22f, 0.40f, 0.17f); var lit = new Color(0.36f, 0.56f, 0.23f);
            for (int f = 0; f < 6; f++)
            {
                float a = Mathf.Lerp(0.3f, 2.85f, f / 5f) + R(r, -0.12f, 0.12f), len = R(r, 12, 17);
                for (int i = 0; i < len; i++)
                {
                    float t = i / len, x = 17 + Mathf.Cos(a) * i, y = 1 + Mathf.Sin(a) * i * 0.85f - t * t * 4f;
                    int xi = Mathf.RoundToInt(x), yi = Mathf.RoundToInt(y);
                    c.Put(xi, yi, leaf);
                    if (i > 1 && i < len - 1) { int w = Mathf.Max(1, (int)((1f - t) * 3f)); for (int k = 1; k <= w; k++) { c.Put(xi, yi + k, lit); c.Put(xi, yi - k, leaf); } }
                }
            }
            c.Outline(new Color(0.03f, 0.06f, 0.03f));
            return c;
        }

        static Canvas Leaves(System.Random r)
        {
            var c = new Canvas(32, 22);
            Color[] cols = { new(0.62f, 0.34f, 0.12f), new(0.74f, 0.52f, 0.17f), new(0.50f, 0.23f, 0.10f), new(0.38f, 0.44f, 0.17f) };
            for (int i = 0; i < 22; i++)
            {
                float x = R(r, 4, 28), y = R(r, 4, 18);
                if ((x - 16) * (x - 16) / 150f + (y - 11) * (y - 11) / 50f > 1f) continue;   // a heap, not a scatter
                var col = cols[r.Next(cols.Length)];
                c.Disc(x, y, 2.4f, 1.5f, col);
                c.Line(x - 2, y, x + 2, y, Dim(col, 0.7f));
            }
            c.Outline(new Color(0.10f, 0.08f, 0.04f, 0.6f));
            return c;
        }

        static Canvas MossRock(System.Random r)
        {
            var c = new Canvas(28, 22);
            var stone = new Color(0.38f, 0.38f, 0.34f); var dark = new Color(0.24f, 0.24f, 0.22f);
            var moss = new Color(0.24f, 0.40f, 0.16f); var mossLit = new Color(0.34f, 0.52f, 0.22f);
            float w = R(r, 9, 12), h = R(r, 6, 8);
            c.Disc(14, 8, w, h, dark);
            c.Disc(13, 9, w - 1.5f, h - 1.5f, stone);
            c.Disc(12, 12, w - 3f, 3.5f, moss); c.Disc(11, 13, w - 5f, 2f, mossLit);
            c.Outline(Ink);
            return c;
        }

        static Canvas Rubble(System.Random r)
        {
            var c = new Canvas(32, 22);
            var pale = new Color(0.74f, 0.71f, 0.64f); var shade = new Color(0.52f, 0.50f, 0.45f);
            for (int i = 0; i < 4 + r.Next(4); i++)
            {
                float x = R(r, 5, 27), y = R(r, 5, 17), s = R(r, 2f, 4.5f);
                c.Disc(x, y, s, s * 0.75f, shade); c.Disc(x - 0.6f, y + 0.6f, s * 0.75f, s * 0.5f, pale);
            }
            c.Outline(new Color(0.2f, 0.19f, 0.17f));
            return c;
        }

        static Canvas Drum(System.Random r)
        {
            // A column drum lying on its side: the round end toward us, fluted side behind.
            var c = new Canvas(40, 26);
            var side = new Color(0.68f, 0.65f, 0.59f); var end = new Color(0.82f, 0.79f, 0.72f);
            for (int x = 10; x < 34; x++) c.Line(x, 4, x, 19, (x % 4 == 0) ? Dim(side, 0.86f) : side);
            c.Line(10, 19, 33, 19, Dim(side, 1.15f));
            c.Disc(10, 11.5f, 6f, 7.5f, end);
            c.Disc(10, 11.5f, 2.8f, 3.6f, Dim(end, 0.9f));
            c.Outline(new Color(0.22f, 0.21f, 0.19f));
            return c;
        }

        static Canvas Feathers(System.Random r)
        {
            var c = new Canvas(28, 18);
            for (int i = 0; i < 2 + r.Next(2); i++)
            {
                float x = R(r, 7, 21), y = R(r, 5, 13), a = R(r, 0, Mathf.PI);
                float dx = Mathf.Cos(a) * 7f, dy = Mathf.Sin(a) * 3.5f;
                c.Line(x - dx, y - dy, x + dx, y + dy, new Color(0.62f, 0.62f, 0.66f));       // the quill
                for (int k = 1; k <= 2; k++)
                {
                    c.Line(x - dx * 0.8f, y - dy * 0.8f + k, x + dx * 0.9f, y + dy * 0.9f + k, new Color(0.96f, 0.96f, 0.98f));
                    c.Line(x - dx * 0.8f, y - dy * 0.8f - k, x + dx * 0.7f, y + dy * 0.7f - k, new Color(0.84f, 0.86f, 0.90f));
                }
            }
            c.Outline(new Color(0.40f, 0.42f, 0.48f, 0.7f));
            return c;
        }

        static Canvas Crystals(System.Random r)
        {
            var c = new Canvas(26, 32);
            var lit = new Color(0.98f, 0.94f, 0.96f); var mid = new Color(0.88f, 0.76f, 0.82f); var dark = new Color(0.66f, 0.52f, 0.60f);
            for (int i = 0; i < 3 + r.Next(3); i++)
            {
                float x = R(r, 7, 19), h = R(r, 10, 27), lean = R(r, -0.25f, 0.25f), wb = R(r, 2.5f, 4f);
                for (int y = 1; y < h; y++)
                {
                    float w = Mathf.Max(0.5f, wb * (1f - y / h) + 0.6f);
                    float cx = x + lean * y;
                    for (int dx = -Mathf.CeilToInt(w); dx <= Mathf.CeilToInt(w); dx++)
                        c.Put(Mathf.RoundToInt(cx) + dx, y, dx < 0 ? lit : dx == 0 ? mid : dark);
                }
            }
            c.Outline(new Color(0.36f, 0.26f, 0.32f));
            return c;
        }

        static Canvas Skull(System.Random r)
        {
            // A bleached beast's skull with its horns, lying on the crust.
            var c = new Canvas(40, 22);
            var bone = new Color(0.94f, 0.92f, 0.86f); var shade = new Color(0.74f, 0.70f, 0.64f);
            c.Disc(20, 11, 7f, 5f, bone);
            c.Disc(20, 6, 3.6f, 3.2f, bone);
            c.Disc(17, 12, 1.6f, 1.6f, Ink); c.Disc(23, 12, 1.6f, 1.6f, Ink);
            c.Put(19, 4, shade); c.Put(21, 4, shade);
            for (int i = 0; i < 12; i++)
            {
                float t = i / 11f, y = 14 + Mathf.Sin(t * 2.6f) * 5f;
                c.Disc(13 - i * 1.0f, y, 1.6f - t, 1.4f - t * 0.8f, shade);
                c.Disc(27 + i * 1.0f, y, 1.6f - t, 1.4f - t * 0.8f, shade);
            }
            c.Outline(new Color(0.42f, 0.36f, 0.36f));
            return c;
        }

        static Canvas SaltCubes(System.Random r)
        {
            var c = new Canvas(26, 22);
            var top = new Color(0.99f, 0.98f, 0.97f); var left = new Color(0.90f, 0.86f, 0.86f); var right = new Color(0.74f, 0.66f, 0.70f);
            for (int i = 0; i < 2 + r.Next(3); i++)
            {
                int x = 3 + r.Next(15), y = 1 + r.Next(6), s = 4 + r.Next(5);
                for (int yy = 0; yy < s; yy++) for (int xx = 0; xx < s; xx++) c.Put(x + xx, y + yy, xx < s / 2 ? left : right);
                for (int yy = 0; yy < 2; yy++) for (int xx = 0; xx < s; xx++) c.Put(x + xx + yy, y + s + yy, top);
            }
            c.Outline(new Color(0.40f, 0.30f, 0.36f));
            return c;
        }

        /// <summary>A cobweb filling a corner: threads from the corner and sagging cross threads.
        /// <paramref name="corner"/> bit 1 = east, bit 2 = north - the web hangs INTO the room.</summary>
        // ---- the Tower's kit (round dress2): terracotta with a black band, bronze, slate and gold ----

        static readonly Color[] Clay = { new(0.23f, 0.12f, 0.09f), new(0.38f, 0.20f, 0.13f), new(0.59f, 0.33f, 0.20f), new(0.77f, 0.47f, 0.28f) };
        static readonly Color[] BronzeK = { new(0.27f, 0.17f, 0.09f), new(0.50f, 0.33f, 0.15f), new(0.73f, 0.50f, 0.22f), new(0.93f, 0.72f, 0.38f) };
        static readonly Color Figure = new(0.12f, 0.08f, 0.07f), FigureLit = new(0.23f, 0.16f, 0.13f), FigureLine = new(0.84f, 0.55f, 0.33f);

        /// <summary>Hard light: lit left, a terminator, shadowed right - the pillars' four-tone rule.</summary>
        static int Tone4(float u)
        {
            float l = -0.85f * u + 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
            return l > 0.66f ? 3 : l > 0.30f ? 2 : l > -0.12f ? 1 : 0;
        }

        /// <summary>A turned pot, row by row: a tall amphora (jar) or a wide krater (bowl), a black band round its belly.</summary>
        static Canvas Jar(System.Random r, bool tall)
        {
            int H = tall ? 30 : 24, W = 26;
            var c = new Canvas(W, H + 6);
            float cx = W / 2f;
            float Prof(float f) => tall
                ? (f < 0.08f ? 5.5f : f < 0.16f ? 4.2f : f < 0.72f ? 4.2f + 6.4f * Mathf.Sin(Mathf.PI * (f - 0.16f) / 0.62f * 0.92f) : f < 0.86f ? 4.6f : 5.6f)
                : (f < 0.12f ? 5f : f < 0.25f ? 4f : 4f + 7f * Mathf.Min(1f, (f - 0.25f) / 0.6f));
            float b0 = tall ? 0.42f : 0.5f, b1 = tall ? 0.58f : 0.75f;
            for (int y = 0; y < H; y++)
            {
                float f = y / (float)H, rad = Prof(f);
                for (int x = Mathf.FloorToInt(cx - rad); x < Mathf.CeilToInt(cx + rad); x++)
                {
                    float u = (x + 0.5f - cx) / rad;
                    if (Mathf.Abs(u) >= 1f) continue;
                    int k = Tone4(u);
                    Color col = Clay[k];
                    if (f >= b0 && f < b1) col = Mathf.Abs(f - (b0 + b1) / 2f) < 0.025f ? (k >= 2 ? FigureLine : Dim(FigureLine, 0.7f)) : k >= 3 ? FigureLit : Figure;
                    c.Put(x, y + 3, col);
                }
            }
            float mr = Prof(0.99f);
            c.Disc(cx - 0.5f, H + 2f, mr, mr * 0.45f, Clay[3]);
            c.Disc(cx - 0.5f, H + 2f, mr - 1.4f, mr * 0.45f - 1f, new Color(0.16f, 0.09f, 0.06f));
            c.Outline(Ink);
            return c;
        }

        /// <summary>A bronze bowl of fire on three legs.</summary>
        static Canvas Tripod(System.Random r)
        {
            var c = new Canvas(28, 46);
            float cx = 14f, top = 30f;
            foreach (var (lx, ly) in new[] { (-7f, 2f), (7f, 2f), (0f, 4f) })
            {
                for (int t = 0; t < 22; t++)
                {
                    int x = Mathf.RoundToInt(cx + lx * (1f - t / 34f)), y = Mathf.RoundToInt(ly + t);
                    c.Put(x, y, lx <= 0f ? BronzeK[3] : BronzeK[2]); c.Put(x + 1, y, BronzeK[1]);
                }
            }
            float br = 7.5f, bh = 5f;
            for (int x = Mathf.FloorToInt(cx - br); x < Mathf.CeilToInt(cx + br); x++)
            {
                float u = (x + 0.5f - cx) / br;
                if (Mathf.Abs(u) >= 1f) continue;
                float depth = bh * (0.35f + 0.65f * Mathf.Sqrt(1f - u * u));
                for (int y = Mathf.FloorToInt(top - depth); y < top; y++) c.Put(x, y, BronzeK[Tone4(u)]);
            }
            c.Disc(cx - 0.5f, top, br, 2.2f, BronzeK[3]);
            c.Disc(cx - 0.5f, top, br - 1.2f, 1.4f, new Color(1f, 0.55f, 0.16f));
            // the fire: three tongues, a white core
            foreach (var (ox, hk) in new[] { (-3.5f, 8f), (3f, 9f), (0f, 13f) })
                for (int y = 0; y < hk; y++)
                {
                    float fy = y / hk, half = 2.6f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((fy + 0.15f) / 1.15f)) * Mathf.Pow(1f - fy, 0.4f);
                    float lean = Mathf.Sin(fy * 2.4f + ox) * 0.8f;
                    for (int x = Mathf.FloorToInt(cx + ox + lean - half); x <= Mathf.CeilToInt(cx + ox + lean + half); x++)
                    {
                        float d = Mathf.Abs(x + 0.5f - cx - ox - lean) / Mathf.Max(0.5f, half);
                        if (d > 1f) continue;
                        c.Put(x, Mathf.RoundToInt(top + 1 + y), d < 0.35f && fy < 0.45f ? new Color(1f, 0.97f, 0.84f)
                                  : d < 0.7f && fy < 0.7f ? new Color(1f, 0.8f, 0.31f) : fy < 0.88f ? new Color(0.96f, 0.46f, 0.13f) : new Color(0.69f, 0.2f, 0.09f));
                    }
                }
            c.Outline(Ink);
            return c;
        }

        /// <summary>A slate block, a gold line round it, candles burning on top.</summary>
        static Canvas Altar(System.Random r)
        {
            var c = new Canvas(30, 34);
            Color m = new(0.30f, 0.27f, 0.35f), sh = new(0.18f, 0.16f, 0.23f), top = new(0.41f, 0.38f, 0.43f), topL = new(0.53f, 0.50f, 0.54f);
            var gold = new Color(0.87f, 0.69f, 0.34f);
            for (int x = 2; x < 28; x++)
            {
                for (int y = 2; y < 14; y++) c.Put(x, y, x > 21 ? sh : y == 10 && x < 26 ? gold : m);
                for (int y = 14; y < 22; y++) c.Put(x, y, y < 16 ? topL : top);
            }
            c.Outline(Ink);
            var wax = new Color(0.90f, 0.85f, 0.70f); var waxS = new Color(0.70f, 0.64f, 0.50f);
            for (int i = 0; i < 3 + r.Next(2); i++)
            {
                int x = 5 + i * 6 + r.Next(2), y0 = 16 + r.Next(4), h = 4 + r.Next(6);
                for (int y = y0; y < y0 + h; y++) { c.Put(x, y, wax); c.Put(x + 1, y, waxS); }
                c.Put(x, y0 + h, new Color(1f, 0.86f, 0.47f)); c.Put(x, y0 + h + 1, new Color(1f, 0.67f, 0.24f));
                c.Put(x - 1, y0, Ink); c.Put(x + 2, y0, Ink);
            }
            return c;
        }

        static Canvas Cobweb(int corner)
        {
            const int S = 46;
            var c = new Canvas(S, S);
            var silk = new Color(0.86f, 0.86f, 0.90f, 0.55f);
            bool east = (corner & 1) != 0, north = (corner & 2) != 0;
            int ox = east ? S - 1 : 0, oy = north ? S - 1 : 0, sx = east ? -1 : 1, sy = north ? -1 : 1;
            for (int k = 0; k < 5; k++)
            {
                float a = k / 4f * Mathf.PI * 0.5f;
                c.Line(ox, oy, ox + sx * Mathf.Cos(a) * (S - 2), oy + sy * Mathf.Sin(a) * (S - 2), silk);
            }
            for (int ring = 6; ring < S; ring += 6)
            for (int i = 0; i <= 12; i++)
            {
                float a = i / 12f * Mathf.PI * 0.5f, d = ring - Mathf.Sin(i / 12f * Mathf.PI) * 1.5f;
                c.Put(Mathf.RoundToInt(ox + sx * Mathf.Cos(a) * d), Mathf.RoundToInt(oy + sy * Mathf.Sin(a) * d), silk);
            }
            return c;
        }
    }
}
