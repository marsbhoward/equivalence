var DIR = "/private/tmp/claude-501/s/875898759214/scratchpad/mock/pil/";
var boot = UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>().transform;
var hz = boot.Find("Hazards"); var mockRoot = hz.Find("mock");
var inner = Convergence.Core.Arena.Inner;
var old = mockRoot.Find("kit"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var root = new UnityEngine.GameObject("kit").transform; root.SetParent(mockRoot, false);
var meta = new System.Collections.Generic.Dictionary<string, float[]>();
var txt = System.IO.File.ReadAllText(DIR + "kitmeta.json").Trim().TrimStart('{').TrimEnd('}');
foreach (var part in txt.Split(new[] { "], " }, System.StringSplitOptions.None))
{
    var kv = part.Split(':'); var key = kv[0].Trim().Trim('"');
    var nums = kv[1].Replace("[", "").Replace("]", "").Split(',');
    meta[key] = new float[] { float.Parse(nums[0]), float.Parse(nums[1]), float.Parse(nums[2]), float.Parse(nums[3]) };
}
var sprites = new System.Collections.Generic.Dictionary<string, UnityEngine.Sprite>();
foreach (var fn in meta.Keys)
{
    var tex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    UnityEngine.ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(DIR + fn));
    tex.filterMode = UnityEngine.FilterMode.Point;
    var m = meta[fn];
    sprites[fn] = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0, 0, tex.width, tex.height), new UnityEngine.Vector2(m[0] / m[2], m[1] / m[3]), 37.5f);
}
// anchors as the clusters lever: the north wall foot, the sides, the south lip
var a = new System.Collections.Generic.List<UnityEngine.Vector2>();
for (float x = -inner.x + 1.2f; x <= inner.x - 1.2f; x += 3.4f) a.Add(new UnityEngine.Vector2(x, inner.y - 0.7f));
for (float y = -inner.y + 1.6f; y <= inner.y - 1.6f; y += 3.6f) { a.Add(new UnityEngine.Vector2(-inner.x + 0.7f, y)); a.Add(new UnityEngine.Vector2(inner.x - 0.7f, y)); }
for (float x = -inner.x + 2.0f; x <= inner.x - 2.0f; x += 4.6f) if (UnityEngine.Mathf.Abs(x) > 1.6f) a.Add(new UnityEngine.Vector2(x, -inner.y + 0.6f));
var rng = new System.Random(99); int made = 0;
string[] picks = { "kit_urn_0.png", "kit_urn_1.png", "kit_urn_0.png", "kit_altar.png", "kit_tripod.png" };
for (int i = 0; i < a.Count; i++)
{
    int n = 2 + rng.Next(2);
    for (int k = 0; k < n; k++)
    {
        for (int t = 0; t < 12; t++)
        {
            double ang = rng.NextDouble() * 6.283, r = 0.3 + rng.NextDouble() * 0.9;
            var p = a[i] + new UnityEngine.Vector2((float)(System.Math.Cos(ang) * r * 1.3), (float)(System.Math.Sin(ang) * r * 0.8));
            if (!Convergence.Core.Arena.OnFloor(p, 0.25f)) continue;
            if (Convergence.Hazards.FloorPits.At(p) != null) continue;
            if (UnityEngine.Physics2D.OverlapCircle(p, 0.32f) != null) continue;
            var fn = picks[(i + k * 2) % picks.Length];
            if (fn == "kit_tripod.png" && k > 0) fn = "kit_urn_1.png";
            var go = new UnityEngine.GameObject("kit." + fn); go.transform.SetParent(root, false); go.transform.position = p;
            var sr = go.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = sprites[fn]; sr.flipX = rng.NextDouble() < 0.5; sr.sortingOrder = 5;
            Convergence.Core.DepthSorted.Attach(go, 0f, true, sr);
            if (fn == "kit_tripod.png") Convergence.Art.Lighting.Glow.Attach(go, 2.6f, new UnityEngine.Color(1f, 0.62f, 0.3f), 0.85f, 0.15f);
            made++; break;
        }
    }
}
return "kit pieces " + made;
