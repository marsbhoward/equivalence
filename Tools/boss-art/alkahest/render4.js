const fs = require("fs"), OUT = process.env.OUT || "/private/tmp/claude-501/s/245527500325/scratchpad/alk/r4/"; fs.mkdirSync(OUT, { recursive: true });
const src = ["alkahest.js", "designs1.js", "designs2.js", "designs3.js", "designs4.js"].map(f => fs.readFileSync(__dirname + "/" + f, "utf8")).join("\n");
const api = new Function(src + "\nreturn { paint4, toImage };")();
const png = require("./png.js");
for (const key of process.argv.slice(2)) { const t = Date.now(), P = api.paint4(key), img = api.toImage(P);
  fs.writeFileSync(OUT + key + ".png", png(P.W, P.H, new Uint8Array(img.buffer))); console.log(key, Date.now() - t, "ms"); }
