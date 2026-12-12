const fs = require("fs"), OUT = process.env.OUT || "/private/tmp/claude-501/s/245527500325/scratchpad/alk/r2/"; fs.mkdirSync(OUT, { recursive: true });
const src = ["alkahest.js", "designs1.js", "designs2.js"].map(f => fs.readFileSync(__dirname + "/" + f, "utf8")).join("\n");
const api = new Function(src + "\nreturn { ELS2, STEPS2, paint2, toImage };")();
const png = require("./png.js"), we = process.argv[2] || "all";
for (const el of api.ELS2) { if (we !== "all" && el !== we) continue; for (const [st] of api.STEPS2) { const P = api.paint2(el, st), img = api.toImage(P);
  fs.writeFileSync(OUT + el + "_" + st + ".png", png(P.W, P.H, new Uint8Array(img.buffer))); console.log(el, st); } }
