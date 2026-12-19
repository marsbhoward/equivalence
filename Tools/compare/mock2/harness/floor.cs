var DIR = "/private/tmp/claude-501/s/875898759214/scratchpad/mock/pil/";
var boot = UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>().transform;
var hz = boot.Find("Hazards"); var mockRoot = hz.Find("mock");
if (mockRoot == null) { mockRoot = new UnityEngine.GameObject("mock").transform; mockRoot.SetParent(hz, false); }
var inner = Convergence.Core.Arena.Inner;
var old = mockRoot.Find("floor"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var root = new UnityEngine.GameObject("floor").transform; root.SetParent(mockRoot, false);
var meta = new System.Collections.Generic.Dictionary<string, float[]>();
var txt = System.IO.File.ReadAllText(DIR + "floormeta.json").Trim().TrimStart('{').TrimEnd('}');
foreach (var part in txt.Split(new[] { "], " }, System.StringSplitOptions.None))
{
    var kv = part.Split(':'); var key = kv[0].Trim().Trim('"');
    var nums = kv[1].Replace("[", "").Replace("]", "").Split(',');
    meta[key] = new float[] { float.Parse(nums[0]), float.Parse(nums[1]), float.Parse(nums[2]), float.Parse(nums[3]) };
}
var sp = new System.Collections.Generic.Dictionary<string, UnityEngine.Sprite>();
foreach (var fn in meta.Keys)
{
    var tex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    UnityEngine.ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(DIR + fn));
    tex.filterMode = UnityEngine.FilterMode.Point; tex.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    var m = meta[fn];
    sp[fn] = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0, 0, tex.width, tex.height), new UnityEngine.Vector2(m[0] / m[2], m[1] / m[3]), 37.5f);
}
float tint = __TINT__f;
int made = 0;
System.Action<string, UnityEngine.Vector2, int> Put = (fn, p, order) => {
    var go = new UnityEngine.GameObject(fn); go.transform.SetParent(root, false); go.transform.position = p;
    var sr = go.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = sp[fn]; sr.sortingOrder = order; sr.color = new UnityEngine.Color(tint, tint, tint, 1f); made++;
};
// rings under each column
UnityEngine.Transform large = null;
foreach (UnityEngine.Transform c in hz) if (c.name.StartsWith("column.Large")) large = c;
foreach (UnityEngine.Transform c in hz)
    if (c.name.StartsWith("column") && c != large)
        Put(c.name.Contains("Large") ? "floor_ring_L.png" : c.name.Contains("Medium") ? "floor_ring_M.png" : "floor_ring_S.png", c.position, -9);
// the round inlay: the open spot nearest __MX__, __MY__ with 3 units clear
var want = new UnityEngine.Vector2(__MX__f, __MY__f); UnityEngine.Vector2 best = want; float bd = 1e9f;
for (float x = -inner.x + 3f; x <= inner.x - 3f; x += 0.5f)
for (float y = -inner.y + 1.6f; y <= inner.y - 1.6f; y += 0.5f)
{
    var p = new UnityEngine.Vector2(x, y);
    if (UnityEngine.Physics2D.OverlapBox(p, new UnityEngine.Vector2(6.2f, 3.1f), 0f) != null) continue;
    bool ok = true;
    for (int i = 0; i < 12 && ok; i++) { var q = p + new UnityEngine.Vector2(UnityEngine.Mathf.Cos(i * 0.5236f) * 2.9f, UnityEngine.Mathf.Sin(i * 0.5236f) * 1.45f); if (!Convergence.Core.Arena.OnFloor(q, 0f) || Convergence.Hazards.FloorPits.At(q) != null) ok = false; }
    if (!ok) continue;
    float d = (p - want).sqrMagnitude; if (d < bd) { bd = d; best = p; }
}
if (large != null) { best = large.position; bd = 0f; }
if (bd < 1e8f) Put("floor_medallion.png", best, -9);
// a key border along the north wall's foot
for (float x = -inner.x + 5f; x <= inner.x - 4.9f; x += 10f) Put("floor_border.png", new UnityEngine.Vector2(x, inner.y - 0.2f), -9);
// a slab path from the north door
Put("floor_slabs.png", new UnityEngine.Vector2(0f, inner.y - 2.2f), -9);
// worn patches
var rng = new System.Random(5); int w = 0;
for (int t = 0; t < 200 && w < 5; t++)
{
    var p = new UnityEngine.Vector2((float)(rng.NextDouble() * 2 - 1) * (inner.x - 1.5f), (float)(rng.NextDouble() * 2 - 1) * (inner.y - 1.2f));
    if (!Convergence.Core.Arena.OnFloor(p, 1.2f) || Convergence.Hazards.FloorPits.At(p) != null) continue;
    if ((p - best).magnitude < 3.6f) continue;
    Put(w % 2 == 0 ? "floor_worn_0.png" : "floor_worn_1.png", p, -9); w++;
}
return "floor pieces " + made + ", medallion at " + best;
