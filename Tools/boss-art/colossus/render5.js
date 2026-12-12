// node render5.js [vein|all] [stage|all|stand] -> PNGs in OUT
const fs = require("fs"), vm = require("vm");
const OUT = process.env.OUT || "/private/tmp/claude-501/s/245527500325/scratchpad/colossus/";
const ctx = { console, Math, Float32Array, Uint16Array, Uint8ClampedArray, Uint8Array, Object, Array };
vm.createContext(ctx);
for (const f of ["colossus.js", "styles.js", "shapes2.js", "designs2.js", "shapes3.js", "designs3.js", "designs4.js", "designs5.js"]) vm.runInContext(fs.readFileSync(__dirname + "/" + f, "utf8"), ctx, { filename: f });
vm.runInContext("this.VEINS = VEINS; this.paint5Foot = paint5Foot; this.paint5Stand = paint5Stand; this.toImage = toImage;", ctx);
const png = require("./png.js");
const want = process.argv[2] || "all", which = process.argv[3] || "all";
for (const v of Object.values(ctx.VEINS)) {
  if (want !== "all" && v.key !== want) continue;
  const jobs = which === "stand" ? ["stand"] : which === "all" ? [0, 1, 2, 3, 4] : [+which];
  for (const j of jobs) { const t = Date.now(), P = j === "stand" ? ctx.paint5Stand(v) : ctx.paint5Foot(v, j), img = ctx.toImage(P, [19, 20, 24]);
    fs.writeFileSync(OUT + "r5_" + v.key + "_" + j + ".png", png(P.W, P.H, new Uint8Array(img.buffer))); console.log(v.key, j, P.W + "x" + P.H, Date.now() - t, "ms"); }
}
