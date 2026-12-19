var OPT = "__OPT__";
var DIR = "/private/tmp/claude-501/s/875898759214/scratchpad/mock/pil/";
var boot = UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>().transform;
var hz = boot.Find("Hazards");
var meta = new System.Collections.Generic.Dictionary<string, float[]>();
foreach (var f in new[] { "meta.json", "kitmeta.json" })
{
    var txt = System.IO.File.ReadAllText(DIR + f).Trim().TrimStart('{').TrimEnd('}');
    foreach (var part in txt.Split(new[] { "], " }, System.StringSplitOptions.None))
    {
        var kv = part.Split(':'); var key = kv[0].Trim().Trim('"');
        var nums = kv[1].Replace("[", "").Replace("]", "").Split(',');
        meta[key] = new float[] { float.Parse(nums[0]), float.Parse(nums[1]), float.Parse(nums[2]), float.Parse(nums[3]) };
    }
}
System.Func<string, float, UnityEngine.Sprite> Load = (fn, ppu) => {
    var tex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
    UnityEngine.ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(DIR + fn));
    tex.filterMode = UnityEngine.FilterMode.Point; tex.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    var m = meta[fn];
    return UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0, 0, tex.width, tex.height), new UnityEngine.Vector2(m[0] / m[2], m[1] / m[3]), ppu);
};
var log = new System.Text.StringBuilder(OPT + ": ");
var mockRoot = hz.Find("mock");
var old = mockRoot.Find("pillarglow"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var glowRoot = new UnityEngine.GameObject("pillarglow").transform; glowRoot.SetParent(mockRoot, false);
bool brazierTop = OPT == "tartarus" || OPT == "pedestal";
int swapped = 0, v = 0;
foreach (UnityEngine.Transform c in hz)
{
    if (!c.name.StartsWith("column")) continue;
    var sr = c.Find("visual").GetComponent<UnityEngine.SpriteRenderer>();
    var keep = c.Find("orig");
    if (keep == null) { keep = new UnityEngine.GameObject("orig").transform; keep.SetParent(c, false); var ks = keep.gameObject.AddComponent<UnityEngine.SpriteRenderer>(); ks.sprite = sr.sprite; ks.enabled = false; }
    if (OPT == "today") { sr.sprite = keep.GetComponent<UnityEngine.SpriteRenderer>().sprite; continue; }
    var col = c.GetComponent<Convergence.Hazards.Column>();
    string size = c.name.Contains("Large") ? "Large" : c.name.Contains("Medium") ? "Medium" : "Small";
    bool cracked = c.name.Contains("cracked");
    string style = col.Style.ToString();
    string fn = OPT + "_" + style + "_" + size + "_" + (cracked ? "c" : "w") + "_" + (v++ % 2) + ".png";
    sr.sprite = Load(fn, 75f); swapped++;
    if (brazierTop && style == "Tall")
    {
        var go = new UnityEngine.GameObject("glow"); go.transform.SetParent(glowRoot, false); go.transform.position = c.position;
        Convergence.Art.Lighting.Glow.Attach(go, 3.4f, new UnityEngine.Color(1f, 0.62f, 0.3f), 1.0f, 0.15f);
    }
}
// edge pieces become the option's tall pillars
var edges = mockRoot.Find("edges");
if (edges != null)
{
    string eo = OPT == "pedestal" ? "tartarus" : OPT;
    int i = 0;
    foreach (UnityEngine.Transform e in edges)
    {
        var sr = e.GetComponent<UnityEngine.SpriteRenderer>();
        var keep = e.Find("orig");
        if (keep == null) { keep = new UnityEngine.GameObject("orig").transform; keep.SetParent(e, false); var ks = keep.gameObject.AddComponent<UnityEngine.SpriteRenderer>(); ks.sprite = sr.sprite; ks.enabled = false; }
        if (OPT == "today") { sr.sprite = keep.GetComponent<UnityEngine.SpriteRenderer>().sprite; continue; }
        sr.sprite = Load(eo + "_Tall_" + (i % 3 == 2 ? "Small" : "Medium") + "_w_" + (i % 2) + ".png", 75f); sr.flipX = false;
        if (eo == "tartarus") { var go = new UnityEngine.GameObject("glow"); go.transform.SetParent(glowRoot, false); go.transform.position = e.position; Convergence.Art.Lighting.Glow.Attach(go, 3.0f, new UnityEngine.Color(1f, 0.62f, 0.3f), 0.9f, 0.15f); }
        i++;
    }
    log.Append("edges " + i + "; ");
}
log.Append("columns " + swapped + ", glows " + glowRoot.childCount);
return log.ToString();
