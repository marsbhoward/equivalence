// node render6.js [moment|all] -> PNGs in OUT (the files joined in one scope, as the page runs them: vm contexts are slow)
const fs = require("fs");
const OUT = process.env.OUT || "/private/tmp/claude-501/s/245527500325/scratchpad/colossus/";
const src = ["colossus.js", "styles.js", "shapes2.js", "designs2.js", "shapes3.js", "designs3.js", "designs4.js", "designs5.js", "designs6.js"].map(f => fs.readFileSync(__dirname + "/" + f, "utf8")).join("\n");
const api = new Function(src + "\nreturn { MOMENTS6, paint6, toImage };")();
const png = require("./png.js"), want = process.argv[2] || "all";
for (const [k] of api.MOMENTS6) { if (want !== "all" && k !== want) continue; const t = Date.now(), P = api.paint6(k), img = api.toImage(P, [19, 20, 24]);
  fs.writeFileSync(OUT + "r6_" + k + ".png", png(P.W, P.H, new Uint8Array(img.buffer))); console.log(k, P.W + "x" + P.H, Date.now() - t, "ms"); }
