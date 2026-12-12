// node cmp.js cs.raw "design:view:k=v" out.png  -> mock | C# | diff (red = differs), prints counts
const fs = require('fs'), zlib = require('zlib'), D = __dirname + '/../';
eval(['engine.inc','fortuna.js','mail.js','drape.js','views.js','side.js','mailviews.js','drapeviews.js','bust.js','walk.js'].map(f => fs.readFileSync(D + f, 'utf8')).join('') + ';globalThis.fv=figureView;globalThis.W=W;globalThis.H=H;');
const [k, v, m] = process.argv[3].split(':');
const parse = m => Object.fromEntries((m || '').split(',').filter(Boolean).map(p => { const [k2, v] = p.split('='); return [k2, v.includes('+') ? v.split('+') : isNaN(+v) ? v : +v]; }));
const PP = parse(m); if (Array.isArray(PP.jig)) { const j = PP.jig.map(Number); PP.jig = { '-1': [j[0], j[1], j[1] * 0.12], '1': [j[2], j[3], j[3] * 0.12] }; }
const B = fv(k, PP, v), cs = fs.readFileSync(process.argv[2]);
const OW = W * 3, out = Buffer.alloc(OW * H * 3, 11); let diff = 0, onlyM = 0, onlyC = 0, sum = 0; const rows = {};
for (let i = 0; i < W * H; i++) {
  const x = i % W, y = i / W | 0, a = B.a[i], ca = cs[i * 4 + 3] / 255;
  const mc = [0, 1, 2].map(j => Math.round(11 + (B.c[i * 3 + j] - 11) * (a || 0)));
  const cc = [0, 1, 2].map(j => Math.round(11 + (cs[i * 4 + j] - 11) * ca));
  for (let j = 0; j < 3; j++) { out[(y * OW + x) * 3 + j] = mc[j]; out[(y * OW + W + x) * 3 + j] = cc[j]; }
  const d = Math.max(...[0, 1, 2].map(j => Math.abs(mc[j] - cc[j])));
  if ((a > 0.5) !== (ca > 0.5)) { (a > 0.5 ? onlyM++ : onlyC++); if (process.env.ALPHA && (onlyC + onlyM) % 150 == 1) console.log("a", ((x - 150) / 4).toFixed(2), ((y - 308) / 4).toFixed(2), "mock", a.toFixed(2), B.c.slice(i * 3, i * 3 + 3).join("/"), "cs", ca.toFixed(2), [...cs.slice(i * 4, i * 4 + 3)].join("/")); }
  if (d > 6) { diff++; sum += d; const ky = ((y - 308) / 4).toFixed(1); (rows[ky] = rows[ky] || []).push(((x - 150) / 4).toFixed(2) + ':' + mc.join('/') + '>' + cc.join('/')); }
  const g = Math.round((mc[0] + mc[1] + mc[2]) / 9), q = (y * OW + 2 * W + x) * 3;
  out[q] = d > 6 ? 255 : g; out[q + 1] = d > 6 ? Math.max(0, 120 - d) : g; out[q + 2] = d > 6 ? 0 : g;
}
if (process.env.ROWS) for (const [k, v] of Object.entries(rows).sort((a, b) => b[1].length - a[1].length).slice(0, +process.env.ROWS)) console.log(k, v.length, v.slice(0, +(process.env.N || 4)).join(' '));
console.log(`differ ${diff} px (mean ${(sum / Math.max(1, diff)).toFixed(1)}), only mock ${onlyM}, only C# ${onlyC}`);
const raw = Buffer.alloc((OW * 3 + 1) * H); for (let y = 0; y < H; y++) out.copy(raw, y * (OW * 3 + 1) + 1, y * OW * 3, (y + 1) * OW * 3);
const crc = b => { let c, t = []; for (let n = 0; n < 256; n++) { c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0 } c = 0xffffffff; for (const x of b) c = t[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0 };
const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]) };
const ih = Buffer.alloc(13); ih.writeUInt32BE(OW, 0); ih.writeUInt32BE(H, 4); ih[8] = 8; ih[9] = 2;
fs.writeFileSync(process.argv[4], Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
