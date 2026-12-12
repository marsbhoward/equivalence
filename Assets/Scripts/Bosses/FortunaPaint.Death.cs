using UnityEngine;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ her death (rounds 44-45, page44.js): the pictures
        // FortunaDeath lays out - the floor as she leaves it, her figure kneeling in steps, the mask alone (each face up), a card.

        /// <summary>On her knees (round 45's kneelLegs): the thighs keep their length, the shins fold back and splay out
        /// either side of her; the picture is lowered by the shin as it is shown (<see cref="Core.Tuning.Fortuna.DeathDrop"/>).</summary>
        static void KneelLegs(Pose P, float k)
        {
            float e = Sm(k), r = Mathf.Pow(Cl01(k), 0.8f);
            P.Knee = new[] { V(Lerp(-3.6f, -4.6f, e) * Hp, -13f), V(Lerp(2.1f, 4.4f, e) * Hp, Lerp(-13.3f, -13f, e)) };
            P.Foot = new[] { V(Lerp(-3.4f, -11.5f, e) * Hp, Lerp(-1f, -14.1f, r)), V(Lerp(1.8f, 11.2f, e) * Hp, Lerp(-1f, -14f, r)) };
        }

        /// <summary>The floor as she leaves it: her shadow, the pieces where they fell, the cape and band down if they are.</summary>
        public static Sprite DeathFloor(Design D, Pose P0, string name)
        {
            var P = Stand(P0);
            Begin(P);
            Stages(D, P, Layer.Back, Layer.Back);
            Owner = 0;
            if (P.Fall >= 1f) BandFloor(D, P);
            return ToSprite(Finish(), name);
        }

        /// <summary>Her figure without the floor or the mask (the band still on if it never fell), kneeling
        /// <paramref name="kneel"/> of the way. Pivot at her feet.</summary>
        public static Sprite DeathFigure(Design D, Pose P0, float kneel, string name)
        {
            var P0k = P0.Copy(); P0k.Kneel = kneel;
            var P = Stand(P0k);
            Begin(P);
            Stages(D, P, Layer.Tail, Layer.Arms);
            Owner = 0;
            if (P.Fall <= 0f) Band(D, P);
            return ToSprite(Finish(), name);
        }

        /// <summary>The mask alone, its pivot at its middle (the mock's maskAlone crop): the good-luck white on the left, or
        /// the faces swapped.</summary>
        public static Sprite DeathMask(Design D, bool swapped, string name)
        {
            var P = Stand(new Pose());
            if (swapped) { P.Tell = Tell.Mask; P.MaskTurn = 1f; }
            Begin(P); Owner = 0;
            MaskCrown(D, P);
            return Crop(Finish(), PXi(-3.2f), PYi(-63.6f), 26, 24, PX(0f), PY(-60.6f), name);
        }

        /// <summary>One card, face up or its back, pivot at its middle.</summary>
        public static Sprite DeathCard(Design D, bool faceUp, string name)
        {
            Begin(new Pose()); Owner = 0;
            Card(D, 0f, 0f, faceUp, 0f);
            return Crop(Finish(), PXi(-1.4f), PYi(-2f), 12, 16, CX, TOP, name);
        }

        public static float DeathHash(int a, int b, int c) => Hash(a, b, c);

        /// <summary>A fixed box of a plane as a sprite, its pivot at picture point (<paramref name="px"/>, <paramref name="py"/>).</summary>
        static Sprite Crop(Plane p, int x0, int y0, int w, int h, float px, float py, string name)
        {
            var c = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = x0 + x, sy = y0 + y; if (sx < 0 || sy < 0 || sx >= W || sy >= H) continue;
                    int i = sy * W + sx; if (p.A[i] <= 0f) continue;
                    var col = p.C[i]; col.a = p.A[i];
                    c[(h - 1 - y) * w + x] = col;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "fortuna." + name };
            tex.SetPixels32(c); tex.Apply(false);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2((px - x0) / w, (y0 + h - py) / h), Core.Tuning.Fortuna.Ppu, 0, SpriteMeshType.FullRect);
            s.name = "fortuna." + name;
            return s;
        }
    }
}
