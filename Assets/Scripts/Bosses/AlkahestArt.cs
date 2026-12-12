using System;
using System.Collections.Generic;
using UnityEngine;
using Convergence.Core;
using T = Convergence.Core.Tuning.Alkahest;

namespace Convergence.Bosses
{
    /// <summary>A painted layer: straight-alpha texels, rows bottom-up, the body's base at (<see cref="BaseX"/>, <see cref="BaseY"/>).</summary>
    public sealed class AlkahestCanvas
    {
        public int W, H, BaseX, BaseY;
        public Color32[] Px = Array.Empty<Color32>();

        public void Size(int w, int h, int bx, int by)
        {
            if (w != W || h != H) { W = w; H = h; Px = new Color32[w * h]; }
            else Array.Clear(Px, 0, Px.Length);
            BaseX = bx; BaseY = by;
        }
    }

    /// <summary>What a body looks like this frame - everything the painter reads.</summary>
    public struct AlkahestPose
    {
        public Alkahest.Shape Shape;
        public float R, Reach, Time, Flash, SpikeGrow;
        public ElementType Show, From;
        /// <summary>THE FLOURISH as a transmutation (the user's pick): From turning into Show, <see cref="TransK"/> 0..1.</summary>
        public bool Trans; public float TransK;
        /// <summary>The matter worked as it attacks (builds through the chase, whole at the lock), 0..1.</summary>
        public float Atk;
        /// <summary>Fallen into the state its opposite forces, in the window, 0..1.</summary>
        public float Open;
        /// <summary>Fed by a wrong-quarter blow, fading 1..0; <see cref="HitX"/> the side it came from (-1 left .. 1 right).</summary>
        public float Feed, HitX;
        /// <summary>How much matter is left as it wears (1 full).</summary>
        public float Thin;
        /// <summary>The death: the matter dissolving (0..1), its colour bleeding into the gel, the white cracks.</summary>
        public float Dis, Bleed, Crack;
        public int Seed;
    }

    /// <summary>
    /// One body on screen, in three layers on sprites pivoted at its base: THE INSIDE (at <see cref="AlkahestPainter.UInside"/>,
    /// repainted a few rows a frame within <see cref="Tuning.Alkahest.PaintBudgetMs"/>, a fresh picture every
    /// <see cref="Tuning.Alkahest.PaintEvery"/> or so), THE SKIN over it (the Drop's gel, painted once per shape, size,
    /// element and spikes and kept in <see cref="Skins"/>), and the white silhouette of a hit's FLASH over both. Squash,
    /// the morph's pop and the wear's shrink are the sprites' scale. Fixed under the player's depth band.
    /// </summary>
    public sealed class AlkahestBodyView : MonoBehaviour
    {
        public SpriteRenderer Inside, Skin, Flash;
        readonly AlkahestPainter.InsideJob _job = new();
        Texture2D _insideTex;
        float _since = 99f;
        SkinKey _key; bool _hasKey;
        Alkahest.Shape _insideShape; bool _insideShown;
        ElementType _lastShow; bool _lastTrans;

        public struct SkinKey : IEquatable<SkinKey>
        {
            public Alkahest.Shape Shape; public int R, Reach; public bool Spikes; public ElementType El;
            public bool Equals(SkinKey o) => Shape == o.Shape && R == o.R && Reach == o.Reach && Spikes == o.Spikes && El == o.El;
            public override int GetHashCode() => ((((int)Shape * 31 + R) * 31 + Reach) * 31 + (Spikes ? 1 : 0)) * 31 + (int)El;
            public static SkinKey Of(Alkahest.Shape s, float r, float reach, bool spikes, ElementType el)
                => new() { Shape = s, R = Mathf.RoundToInt(r * 100f), Reach = s == Alkahest.Shape.Club ? Mathf.RoundToInt(reach * 20f) : 0, Spikes = spikes && s == Alkahest.Shape.Club, El = el };
            public float RF => R / 100f;
            public float ReachF => Shape == Alkahest.Shape.Club ? Reach / 20f : 0f;
        }

        /// <summary>The shapes' geometry and the skins painted so far this fight, shared by the bodies. A skin is painted
        /// a few rows a frame while it waits (<see cref="Warm"/>); one needed before it is ready is finished on the spot.
        /// <see cref="Clear"/> frees them.</summary>
        public static class Skins
        {
            sealed class Entry { public AlkahestPainter.SkinJob Job; public Sprite Skin, Flash; }
            static Dictionary<SkinKey, Entry> _map;
            static Dictionary<(Alkahest.Shape, int, int), AlkahestPainter.Geo> _geo;

            public static AlkahestPainter.Geo GeoOf(SkinKey k)
            {
                _geo ??= new Dictionary<(Alkahest.Shape, int, int), AlkahestPainter.Geo>();
                var gk = (k.Shape, k.R, k.Reach);
                if (!_geo.TryGetValue(gk, out var g)) { g = new AlkahestPainter.Geo(new AlkahestPainter.Form(k.Shape, k.RF, k.ReachF)); _geo[gk] = g; }
                return g;
            }

            public static bool Ready(SkinKey k) => _map != null && _map.TryGetValue(k, out var e) && e.Skin != null;

            static Entry Find(SkinKey k)
            {
                _map ??= new Dictionary<SkinKey, Entry>();
                if (!_map.TryGetValue(k, out var e)) { e = new Entry(); _map[k] = e; }
                return e;
            }

            /// <summary>Work on <paramref name="k"/> for up to <paramref name="budgetMs"/>; true once it is ready.</summary>
            public static bool Warm(SkinKey k, float budgetMs)
            {
                var e = Find(k);
                if (e.Skin != null) return true;
                e.Job ??= new AlkahestPainter.SkinJob(GeoOf(k), k.El, k.Spikes);
                if (!e.Job.Step(budgetMs)) return false;
                e.Skin = Make(e.Job.Cv); e.Flash = Make(e.Job.Flash); e.Job = null;
                return true;
            }

            public static (Sprite skin, Sprite flash) Get(SkinKey k)
            {
                while (!Warm(k, 1000f)) { }
                var e = _map[k];
                return (e.Skin, e.Flash);
            }

            static Sprite Make(AlkahestCanvas cv)
            {
                var tex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                tex.SetPixels32(cv.Px);
                tex.Apply(false, true);
                return Sprite.Create(tex, new Rect(0, 0, cv.W, cv.H), new Vector2((cv.BaseX + 0.5f) / cv.W, cv.BaseY / (float)cv.H), AlkahestPainter.U, 0, SpriteMeshType.FullRect);
            }

            public static void Clear()
            {
                if (_map != null)
                {
                    foreach (var v in _map.Values)
                    {
                        if (v.Skin != null) { Destroy(v.Skin.texture); Destroy(v.Skin); }
                        if (v.Flash != null) { Destroy(v.Flash.texture); Destroy(v.Flash); }
                    }
                    _map.Clear();
                }
                _geo?.Clear();
            }
        }

        public static AlkahestBodyView Make(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<AlkahestBodyView>();
            v.Inside = Layer(go.transform, "inside", SortingOrders.DepthBase - 4);
            v.Skin = Layer(go.transform, "skin", SortingOrders.DepthBase - 3);
            v.Flash = Layer(go.transform, "flash", SortingOrders.DepthBase - 2);
            return v;
        }

        static SpriteRenderer Layer(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        /// <summary>Show the pose at <paramref name="at"/> (its base, lifted by <paramref name="z"/>); <paramref name="force"/>
        /// starts a fresh inside whatever the clock says.</summary>
        public void Show(in AlkahestPose pose, Vector2 at, float z, Vector2 scale, bool force = false)
        {
            _since += Time.deltaTime;
            var key = SkinKey.Of(pose.Shape, pose.R, pose.Reach, pose.SpikeGrow > 0f, pose.Show);
            bool reshaped = !_hasKey || key.Shape != _key.Shape || key.R != _key.R || key.Reach != _key.Reach;
            if (!_hasKey || !key.Equals(_key))
            {
                var got = Skins.Get(key);
                Skin.sprite = got.skin; Flash.sprite = got.flash;
                _key = key; _hasKey = true;
            }
            // the inside: a fresh picture on its clock, at once when the shape, element or flourish changed
            bool changed = reshaped || pose.Show != _lastShow || pose.Trans != _lastTrans;
            if (changed || force || (!_job.Busy && _since >= T.PaintEvery))
            {
                var g = Skins.GeoOf(key);
                while (!g.Ready) g.Step(1000f);
                _job.Begin(pose, g); _since = 0f; _lastShow = pose.Show; _lastTrans = pose.Trans;
                if (reshaped) _insideShown = false;
            }
            if (_job.Busy && _job.Step(changed ? T.PaintBudgetMs * 3f : T.PaintBudgetMs)) Upload();

            transform.SetPositionAndRotation(new Vector3(at.x, at.y + z, 0f), Quaternion.identity);
            transform.localScale = new Vector3(scale.x, scale.y, 1f);
            Skin.enabled = true;
            Inside.enabled = _insideShown && _insideShape == pose.Shape;
            Flash.enabled = pose.Flash > 0.01f;
            Flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(pose.Flash));
        }

        public void Hide() { if (Skin != null) { Skin.enabled = false; Inside.enabled = false; Flash.enabled = false; } }

        void Upload()
        {
            var cv = _job.Cv;
            if (_insideTex == null || _insideTex.width != cv.W || _insideTex.height != cv.H)
            {
                if (Inside.sprite != null) Destroy(Inside.sprite);
                if (_insideTex != null) Destroy(_insideTex);
                _insideTex = new Texture2D(cv.W, cv.H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                Inside.sprite = Sprite.Create(_insideTex, new Rect(0, 0, cv.W, cv.H), new Vector2((cv.BaseX + 0.5f) / cv.W, cv.BaseY / (float)cv.H), AlkahestPainter.UInside, 0, SpriteMeshType.FullRect);
            }
            _insideTex.SetPixels32(cv.Px);
            _insideTex.Apply();
            _insideShown = true; _insideShape = _key.Shape;
        }

        void OnDestroy()
        {
            if (Inside != null && Inside.sprite != null) Destroy(Inside.sprite);
            if (_insideTex != null) Destroy(_insideTex);
        }
    }
}
