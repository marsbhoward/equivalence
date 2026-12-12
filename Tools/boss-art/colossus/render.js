// node render.js [style|all] [stand|kneel|all] -> PNGs in OUT (checking the painter without a browser)
const fs = require("fs"), zlib = require("zlib"), vm = require("vm");
const OUT = process.env.OUT || "/private/tmp/claude-501/s/245527500325/scratchpad/colossus/";
const ctx = { console, Math, Float32Array, Uint16Array, Uint8ClampedArray, Uint8Array, Object, Array };
vm.createContext(ctx);
for (const f of ["colossus.js", "styles.js", "shapes2.js", "designs2.js", "shapes3.js", "designs3.js", "designs4.js"]) vm.runInContext(fs.readFileSync(__dirname + "/" + f, "utf8"), ctx, { filename: f });
vm.runInContext("this.STYLES = STYLES; this.paint = paint; this.toImage = toImage; this.DESIGNS2 = DESIGNS2; this.paint2 = paint2; this.DESIGNS3 = DESIGNS3; this.paint3 = paint3; this.DESIGNS4 = DESIGNS4;", ctx);
function png(w, h, rgba) {
  const raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const crc = b => { let c, t = []; for (let n = 0; n < 256; n++) { c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } let r = 0xffffffff; for (const x of b) r = t[(r ^ x) & 255] ^ (r >>> 8); return (r ^ 0xffffffff) >>> 0; };
  const chunk = (type, data) => { const l = Buffer.alloc(4); l.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
  const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk("IHDR", ih), chunk("IDAT", zlib.deflateSync(raw)), chunk("IEND", Buffer.alloc(0))]);
}
const want = process.argv[2] || "all", moments = (process.argv[3] || "all") === "all" ? ["stand", "kneel"] : [process.argv[3]];
const R2 = process.env.R2 === "1", R3 = process.env.R3 === "1", list = process.env.R4 === "1" ? ctx.DESIGNS4 : R3 ? ctx.DESIGNS3 : R2 ? ctx.DESIGNS2 : ctx.STYLES.map(st => ({ st }));
for (const d of list) {
  const st = d.st;
  if (want !== "all" && st.key !== want) continue;
  for (const m of moments) {
    const t = Date.now(), P = (R3 || process.env.R4 === "1") ? ctx.paint3(d, m) : R2 ? ctx.paint2(d, m) : ctx.paint(st, m), img = ctx.toImage(P, [19, 20, 24]);
    fs.writeFileSync(OUT + st.key + "_" + m + ".png", png(P.W, P.H, new Uint8Array(img.buffer)));
    console.log(st.key, m, P.W + "x" + P.H, (Date.now() - t) + " ms");
  }
}
