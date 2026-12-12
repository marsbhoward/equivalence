// node render1.js [design|all] [moment|all] -> PNGs in OUT
const fs = require("fs");
const OUT = process.env.OUT || "/private/tmp/claude-501/s/245527500325/scratchpad/alk/r1/";
fs.mkdirSync(OUT, { recursive: true });
const src = ["alkahest.js", "designs1.js"].map(f => fs.readFileSync(__dirname + "/" + f, "utf8")).join("\n");
const api = new Function(src + "\nreturn { DESIGNS1, MOMENTS1, paint1, toImage };")();
const png = require("./png.js"), wd = process.argv[2] || "all", wm = process.argv[3] || "all";
for (const d of Object.keys(api.DESIGNS1)) { if (wd !== "all" && d !== wd) continue;
  for (const [m] of api.MOMENTS1) { if (wm !== "all" && m !== wm) continue;
    const t = Date.now(), P = api.paint1(d, m), img = api.toImage(P);
    fs.writeFileSync(OUT + d + "_" + m + ".png", png(P.W, P.H, new Uint8Array(img.buffer))); console.log(d, m, P.W + "x" + P.H, Date.now() - t, "ms"); } }
