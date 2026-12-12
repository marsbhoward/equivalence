using System.Collections.Generic;
using UnityEngine;
using T = Convergence.Core.Tuning.Fortuna;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ layers as sprites. Each layer is painted over the
        // layers beneath it as they stand at rest, so its contact lines, outline and rim are the whole figure's (checked
        // against the mock: the six layers laid together differ from one painting by its own float noise). The layers
        // beneath are painted once per state and kept sparse (the texels they set), so a layer's frame paints only itself.

        sealed class Ctx
        {
            public int[][] I = new int[3][]; public Color[][] C = new Color[3][]; public float[][] A = new float[3][];
            public byte[][] L = new byte[3][], O = new byte[3][];
            public int[] Hole; public int Next;
        }
        static Dictionary<long, Ctx> _ctx;   // non-readonly: re-made after a domain reload
        static Design _ctxFor;

        /// <summary>The planes as they stand, kept by the texels set.</summary>
        static Ctx Save()
        {
            var c = new Ctx { Next = _next };
            var planes = new[] { Back, Body, Front };
            for (int p = 0; p < 3; p++)
            {
                var B = planes[p]; int n = 0;
                for (int i = 0; i < NPX; i++) if (B.A[i] > 0f) n++;
                var I = c.I[p] = new int[n]; var C = c.C[p] = new Color[n]; var A = c.A[p] = new float[n]; var L = c.L[p] = new byte[n]; var O = c.O[p] = new byte[n];
                for (int i = 0, k = 0; i < NPX; i++) if (B.A[i] > 0f) { I[k] = i; C[k] = B.C[i]; A[k] = B.A[i]; L[k] = B.L[i]; O[k] = B.O[i]; k++; }
            }
            var hole = Hole; int h = 0;
            for (int i = 0; i < NPX; i++) if (hole[i]) h++;
            c.Hole = new int[h];
            for (int i = 0, k = 0; i < NPX; i++) if (hole[i]) c.Hole[k++] = i;
            return c;
        }
        static void Restore(Ctx c)
        {
            Back.Clear(); Body.Clear(); Front.Clear(); Comp.Clear(); System.Array.Clear(Hole, 0, NPX);
            var planes = new[] { Back, Body, Front };
            for (int p = 0; p < 3; p++)
            {
                var B = planes[p]; var I = c.I[p];
                for (int k = 0; k < I.Length; k++) { int i = I[k]; B.C[i] = c.C[p][k]; B.A[i] = c.A[p][k]; B.L[i] = c.L[p][k]; B.O[i] = c.O[p][k]; }
            }
            foreach (int i in c.Hole) Hole[i] = true;
            _next = c.Next;
        }

        /// <summary>The pose the layers beneath a layer are painted in: everything that lasts (breakage, tatter, the cape
        /// and the band down) as <paramref name="P"/> has it; the idle at its middle, no tell, the arms at rest.</summary>
        public static Pose RestOf(Pose P)
        {
            var r = P.Copy();
            r.T = 0f; r.Tt = 0f; r.Sway = 0f; r.Mood = Mood.Sway; r.Tell = Tell.None; r.Fake = false;
            r.Slip = 0f; r.Hand = 0f; r.Raise = 0f; r.Claws = 0f; r.Jig = null;
            return r;
        }

        /// <summary>Forget the saved layers beneath (a piece broke, the cape or band fell, the outfit changed).</summary>
        public static void ForgetContexts() { _ctx?.Clear(); }

        /// <summary>One layer of the face-on figure in this pose, lifted out and made a sprite (pivot at her feet; null if
        /// the layer has nothing). <paramref name="lasting"/> names the lasting state, the key its context is kept by.</summary>
        public static Sprite LayerSprite(Design D, Pose P0, Layer k, long lasting, string name)
        {
            _ctx ??= new Dictionary<long, Ctx>();
            if (_ctxFor != D) { _ctx.Clear(); _ctxFor = D; }
            var c = CtxFor(D, P0, k, lasting);
            var P = Stand(P0);
            Begin(P);
            if (c != null) Restore(c);
            Stages(D, P, k, k);
            var lift = LiftOut(Finish(), (byte)(k + 1));
            return ToSprite(lift, name);
        }

        /// <summary>The layers beneath <paramref name="k"/> at rest (null under the first), each built on the one beneath it.</summary>
        static Ctx CtxFor(Design D, Pose P0, Layer k, long lasting)
        {
            if (k <= Layer.Back) return null;
            long key = lasting * 16 + (int)k;
            if (_ctx.TryGetValue(key, out var c)) return c;
            var below = CtxFor(D, P0, k - 1, lasting);
            var R = RestOf(P0);
            Begin(R);
            if (below != null) Restore(below);
            Stages(D, Stand(R), k - 1, k - 1);
            return _ctx[key] = Save();
        }

        /// <summary>A plane cropped to what it holds, its pivot the body's origin (her feet, the middle).</summary>
        /// <summary>One walk frame: the whole figure in a view (face on too), and how far down the bob carries it, in game
        /// units (the picture is drawn with its feet already lifted back by it; the rig moves the sprite).</summary>
        public static Sprite WalkSprite(Design D, Pose P0, View view, string name, out float bobUnits)
        {
            bobUnits = Stand(P0, view).Bob / (T.Ppu / S);
            var p = view == View.Front ? PaintFront(D, P0) : PaintView(D, P0, view);
            return ToSprite(p, name);
        }

        /// <summary>What the rig drops on its own as the enrage strips her (the mock switches them at once).</summary>
        public enum Falling { Band, Cape }
        /// <summary>The band or the cape alone, as worn in <paramref name="P0"/> just before it falls: the rig moves it to the
        /// floor, where its floor picture takes over. Pivot at her feet, like every layer.</summary>
        public static Sprite FallingSprite(Design D, Pose P0, Falling which, string name)
        {
            var P = Stand(P0); P.Fall = 0f; P.CapeDrop = 0f;
            Begin(P); MirX = 1f; Owner = 0;
            if (which == Falling.Band) Band(D, P); else if (!D.NoCape) Cape(D, P);
            return ToSprite(Finish(), name);
        }

        static Sprite ToSprite(Plane p, string name)
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (p.A[y * W + x] > 0f) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return null;
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y0 + y) * W + x0 + x; if (p.A[i] <= 0f) continue;
                    var c = p.C[i]; c.a = p.A[i];
                    px[(h - 1 - y) * w + x] = c;   // rows bottom up
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = "fortuna." + name };
            tex.SetPixels32(px); tex.Apply(false);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2((CX - x0) / (float)w, (y1 + 1 - TOP) / (float)h), T.Ppu, 0, SpriteMeshType.FullRect);
            s.name = "fortuna." + name;
            return s;
        }
    }
}
