var LEVER = "__LEVER__";
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var boot = UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>().transform;
var inner = Convergence.Core.Arena.Inner;
var biome = Convergence.Art.Biomes.Biome.Current;
bool forest = biome == Convergence.Art.Biomes.BiomeKind.Forest;
var cam = UnityEngine.Camera.main;
var log = new System.Text.StringBuilder(LEVER + " " + biome + " inner " + inner + ": ");
var mockRoot = boot.Find("Hazards/mock");
if (mockRoot == null) { mockRoot = new UnityEngine.GameObject("mock").transform; mockRoot.SetParent(boot.Find("Hazards"), false); }

// Where clusters go: the north wall's foot, the corners, the side and south lips, and round each column.
System.Func<System.Collections.Generic.List<UnityEngine.Vector2>> Anchors = () => {
    var a = new System.Collections.Generic.List<UnityEngine.Vector2>();
    for (float x = -inner.x + 1.2f; x <= inner.x - 1.2f; x += 3.4f) a.Add(new UnityEngine.Vector2(x, inner.y - 0.7f));
    for (float y = -inner.y + 1.6f; y <= inner.y - 1.6f; y += 3.6f) { a.Add(new UnityEngine.Vector2(-inner.x + 0.7f, y)); a.Add(new UnityEngine.Vector2(inner.x - 0.7f, y)); }
    for (float x = -inner.x + 2.0f; x <= inner.x - 2.0f; x += 4.6f) if (UnityEngine.Mathf.Abs(x) > 1.6f) a.Add(new UnityEngine.Vector2(x, -inner.y + 0.6f));
    return a;
};

if (LEVER == "camera")
{
    var z = cam.GetComponent<Convergence.Core.PixelPerfectZoom>(); z.Snap = false; z.TargetSize = 4.8f; cam.orthographicSize = 4.8f;
    log.Append("size 4.8");
}
else if (LEVER == "today")
{
    var z = cam.GetComponent<Convergence.Core.PixelPerfectZoom>(); z.Snap = false; z.TargetSize = 3.6f; cam.orthographicSize = 3.6f;
    var pc0 = UnityEngine.Object.FindAnyObjectByType<Convergence.Player.PlayerController>();
    var ml = pc0 != null ? pc0.transform.Find("mock.light") : null; if (ml != null) UnityEngine.Object.Destroy(ml.gameObject);
    if (pc0 != null)
    {
        var to = new UnityEngine.Vector2(0.4f, 2.4f);
        for (int k = 0; k < 40 && UnityEngine.Physics2D.OverlapCircle(to, 0.4f) is UnityEngine.Collider2D hc && hc.GetComponentInParent<Convergence.Player.PlayerController>() == null; k++) to += new UnityEngine.Vector2(0.5f, 0f);
        pc0.transform.position = to;
        var rb = pc0.GetComponent<UnityEngine.Rigidbody2D>(); if (rb != null) rb.position = to;
        UnityEngine.Physics2D.SyncTransforms();
        cam.transform.position = new UnityEngine.Vector3(to.x, to.y, cam.transform.position.z);
    }
    var seal = boot.Find("UI/HudRoot/seal"); if (seal != null) seal.localScale = UnityEngine.Vector3.one;
    foreach (var tx in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(UnityEngine.FindObjectsSortMode.None))
        if (tx.text != null && tx.text.StartsWith("POSES")) tx.enabled = false;
    log.Append("size 3.6, reset");
}
else if (LEVER == "place")
{
    var pc0 = UnityEngine.Object.FindAnyObjectByType<Convergence.Player.PlayerController>();
    var to = new UnityEngine.Vector2(3.8f, 3.7f);
    pc0.transform.position = to; var rb = pc0.GetComponent<UnityEngine.Rigidbody2D>(); if (rb != null) rb.position = to;
    UnityEngine.Physics2D.SyncTransforms();
    cam.transform.position = new UnityEngine.Vector3(1.2f, 2.3f, cam.transform.position.z);
    log.Append("placed");
}
else if (LEVER == "far")
{
    var z = cam.GetComponent<Convergence.Core.PixelPerfectZoom>(); z.Snap = false; z.TargetSize = 6.0f; cam.orthographicSize = 6.0f;
    log.Append("size 6.0");
}
else if (LEVER == "ground")
{
    // Darker and calmer: the floor drawn a step down in value, so figures separate from it.
    float k = forest ? 0.62f : 0.58f;
    foreach (var n in new[] { "Arena/Scenery/ground", "Arena/Floor" })
    {
        var t = boot.Find(n); if (t == null) continue;
        var sr = t.GetComponent<UnityEngine.SpriteRenderer>(); if (sr == null) continue;
        sr.color = new UnityEngine.Color(k, k * 0.98f, k * 1.04f, 1f); log.Append(n + " x" + k + "; ");
    }
    foreach (var sr in boot.Find("Hazards").GetComponentsInChildren<UnityEngine.SpriteRenderer>(true))
        if (sr.gameObject.name.StartsWith("room") || sr.sortingOrder == -10) { sr.color = new UnityEngine.Color(k, k, k, sr.color.a); }
}
else if (LEVER == "clusters")
{
    var decor = boot.Find("Hazards/decor");
    if (decor != null) decor.gameObject.SetActive(false);
    var D = typeof(Convergence.Art.Biomes.Decor);
    var make = D.GetMethod("Make", BF);
    var kindT = D.GetNestedType("Kind", BF);
    string[] ups = forest ? new[] { "Mushrooms", "Fern", "Fern", "MossRock", "Mushrooms" } : new[] { "Candles", "Candles" };
    string[] flats = forest ? new[] { "Leaves", "Leaves", "Bones", "Leaves" } : new[] { "Bones", "Bones", "Sword", "Banner", "Bones" };
    var oldc = mockRoot.Find("clusters"); if (oldc != null) UnityEngine.Object.DestroyImmediate(oldc.gameObject);
    var root = new UnityEngine.GameObject("clusters").transform; root.SetParent(mockRoot, false);
    var rng = new System.Random(1234);
    var placed = new System.Collections.Generic.List<UnityEngine.Vector2>();
    var anchors = Anchors();
    foreach (UnityEngine.Transform c in boot.Find("Hazards")) if (c.name.StartsWith("column")) anchors.Add((UnityEngine.Vector2)c.position + new UnityEngine.Vector2(0f, -0.15f));
    int made = 0;
    foreach (var an in anchors)
    {
        int n = forest ? 5 + rng.Next(4) : 2 + rng.Next(3);
        for (int i = 0; i < n; i++)
        {
            for (int tries = 0; tries < 14; tries++)
            {
                double ang = rng.NextDouble() * 6.283, r = 0.35 + rng.NextDouble() * 1.05;
                var p = an + new UnityEngine.Vector2((float)(System.Math.Cos(ang) * r * 1.3), (float)(System.Math.Sin(ang) * r * 0.8));
                if (!Convergence.Core.Arena.OnFloor(p, 0.18f)) continue;
                if (Convergence.Hazards.FloorPits.At(p) != null) continue;
                if (UnityEngine.Mathf.Abs(p.x) < inner.x * 0.42f && UnityEngine.Mathf.Abs(p.y) < inner.y * 0.42f && !(an.y < inner.y - 1f && an.y > -inner.y + 1f && UnityEngine.Mathf.Abs(an.x) < inner.x - 1f)) continue;
                if (UnityEngine.Physics2D.OverlapCircle(p, 0.28f) != null) continue;
                bool crowded = false; foreach (var q in placed) if ((q - p).sqrMagnitude < 0.38f * 0.38f) { crowded = true; break; }
                if (crowded) continue;
                placed.Add(p);
                bool up = forest ? (i < 2 || rng.NextDouble() < 0.3) : (i < 1 && rng.NextDouble() < 0.6);
                var arr = up ? ups : flats;
                var kind = System.Enum.Parse(kindT, arr[rng.Next(arr.Length)]);
                make.Invoke(null, new object[] { root, kind, rng.Next(4), p, rng.NextDouble() < 0.5 });
                made++;
                break;
            }
        }
    }
    log.Append("anchors " + anchors.Count + " pieces " + made + " (scattered decor hidden)");
}
else if (LEVER == "edges")
{
    // Height at the edges: column/tree pictures (no colliders) along the north wall's foot and down the sides.
    UnityEngine.SpriteRenderer src = null, src2 = null;
    foreach (UnityEngine.Transform c in boot.Find("Hazards"))
        if (c.name.StartsWith("column.Medium") && src == null) src = c.Find("visual")?.GetComponent<UnityEngine.SpriteRenderer>();
        else if (c.name.StartsWith("column.Small") && !c.name.Contains("cracked") && src2 == null) src2 = c.Find("visual")?.GetComponent<UnityEngine.SpriteRenderer>();
    if (src == null) src = src2;
    if (src == null) { log.Append("no column to copy"); }
    else
    {
        var root = new UnityEngine.GameObject("edges").transform; root.SetParent(mockRoot, false);
        var rng = new System.Random(77); int made = 0;
        var spots = new System.Collections.Generic.List<UnityEngine.Vector2>();
        for (float x = -inner.x + 0.9f; x <= inner.x - 0.9f; x += 2.9f) spots.Add(new UnityEngine.Vector2(x + (float)(rng.NextDouble() - 0.5) * 0.8f, inner.y - 0.25f));
        for (float y = -inner.y + 2.5f; y <= inner.y - 2.0f; y += 4.2f) { spots.Add(new UnityEngine.Vector2(-inner.x + 0.3f, y)); spots.Add(new UnityEngine.Vector2(inner.x - 0.3f, y)); }
        foreach (var p in spots)
        {
            if (UnityEngine.Mathf.Abs(p.x) < 1.6f && p.y > 0f) continue;            // the door
            if (UnityEngine.Physics2D.OverlapCircle(p, 0.35f) is UnityEngine.Collider2D hit && hit.GetComponentInParent<Convergence.Player.PlayerController>() != null) continue;
            var go = new UnityEngine.GameObject("edge.piece"); go.transform.SetParent(root, false); go.transform.position = p;
            var sr = go.AddComponent<UnityEngine.SpriteRenderer>();
            sr.sprite = (src2 != null && rng.NextDouble() < 0.35) ? src2.sprite : src.sprite;
            sr.flipX = rng.NextDouble() < 0.5;
            sr.sortingOrder = src.sortingOrder;
            Convergence.Core.DepthSorted.Attach(go, 0f, true, sr);
            made++;
        }
        log.Append("edge pieces " + made);
    }
}
else if (LEVER == "light")
{
    float d = Convergence.Art.Lighting.LightField.Darkness;
    float nd = UnityEngine.Mathf.Min(0.82f, d + 0.22f);
    Convergence.Art.Lighting.LightField.SetPlace(nd, Convergence.Art.Lighting.LightField.Shade);
    var root = new UnityEngine.GameObject("pools").transform; root.SetParent(mockRoot, false);
    var col = forest ? new UnityEngine.Color(0.42f, 0.95f, 0.78f) : new UnityEngine.Color(1f, 0.68f, 0.38f);
    int made = 0;
    var anchors = Anchors();
    foreach (UnityEngine.Transform c in boot.Find("Hazards")) if (c.name.StartsWith("column") || c.name.StartsWith("spire")) anchors.Add((UnityEngine.Vector2)c.position);
    for (int i = 0; i < anchors.Count; i++)
    {
        if (i % 2 == 1 && i < anchors.Count - 4) continue;                  // every other edge cluster, every column
        var go = new UnityEngine.GameObject("pool"); go.transform.SetParent(root, false); go.transform.position = anchors[i];
        Convergence.Art.Lighting.Glow.Attach(go, forest ? 3.2f : 3.0f, col, forest ? 0.85f : 0.9f, forest ? 0f : 0.12f);
        made++;
    }
    var pc = UnityEngine.Object.FindAnyObjectByType<Convergence.Player.PlayerController>();
    if (pc != null && pc.transform.Find("mock.light") == null)
    {
        var pl = new UnityEngine.GameObject("mock.light"); pl.transform.SetParent(pc.transform, false);
        Convergence.Art.Lighting.Glow.Attach(pl, 2.4f, new UnityEngine.Color(1f, 0.95f, 0.86f), 0.6f, 0f);
    }
    log.Append("darkness " + d + " -> " + nd + ", pools " + made + ", player light");
}
else if (LEVER == "foreground")
{
    var fg = boot.Find("Arena/Scenery/foreground");
    int n = 0;
    if (fg != null)
        foreach (UnityEngine.Transform p in fg)
        {
            var par = p.GetComponent<Convergence.Art.Biomes.Parallax>();
            if (par == null) continue;
            bool south = par.Anchor.y < -inner.y - 1f;
            p.localScale = new UnityEngine.Vector3(2f, 2f, 1f);
            par.Anchor = par.Anchor + new UnityEngine.Vector2(south ? 0f : -UnityEngine.Mathf.Sign(par.Anchor.x) * 0.6f, south ? -0.6f : 0f);
            n++;
        }
    log.Append("foreground pieces x2 and in: " + n);
}
else if (LEVER == "hud")
{
    var hud = boot.Find("UI/HudRoot");
    foreach (var n in new[] { "seal", "wheel", "wheel.knob" })
    {
        var t = hud.Find(n); if (t == null) continue;
        t.localScale = t.localScale * 0.62f; log.Append(n + " x0.62; ");
    }
}
return log.ToString();
