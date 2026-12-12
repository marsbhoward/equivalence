// node test11.js out.png "design:view:k=v,k=v;..."   views front|back|right|left
const fs = require('fs'), zlib = require('zlib');
eval(fs.readFileSync(__dirname + '/engine.inc', 'utf8') + fs.readFileSync(__dirname + '/fortuna.js', 'utf8') + fs.readFileSync(__dirname + '/mail.js', 'utf8') + fs.readFileSync(__dirname + '/drape.js', 'utf8') + fs.readFileSync(__dirname + '/views.js', 'utf8') + fs.readFileSync(__dirname + '/side.js', 'utf8') + fs.readFileSync(__dirname + '/mailviews.js', 'utf8') + fs.readFileSync(__dirname + '/drapeviews.js', 'utf8') + fs.readFileSync(__dirname + '/bust.js', 'utf8') + fs.readFileSync(__dirname + '/walk.js', 'utf8') + ';globalThis.fv=figureView;globalThis.W=W;globalThis.H=H;');
const cs = process.argv[3].split(';').map(x => x.split(':'));
const parse = m => Object.fromEntries((m || '').split(',').filter(Boolean).map(p => { const [k2, v] = p.split('='); return [k2, v.includes('+') ? v.split('+') : isNaN(+v) ? v : +v]; }));
const OW = W * cs.length, out = new Uint8ClampedArray(OW * H * 4).fill(11);
cs.forEach(([k, v, m], c) => { const B = fv(k, parse(m), v); for (let i = 0; i < W * H; i++) { const a = B.a[i]; if (!a) continue; const x = i % W, y = i / W | 0, q = (y * OW + c * W + x) * 4; for (let j = 0; j < 3; j++) out[q + j] += (B.c[i * 3 + j] - out[q + j]) * a; } });
const raw = Buffer.alloc((OW * 4 + 1) * H); for (let y = 0; y < H; y++) { for (let x = 0; x < OW; x++) { const s = (y * OW + x) * 4, d = y * (OW * 4 + 1) + 1 + x * 4; raw[d] = out[s]; raw[d + 1] = out[s + 1]; raw[d + 2] = out[s + 2]; raw[d + 3] = 255; } }
const crc = b => { let c, t = []; for (let n = 0; n < 256; n++) { c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0 } c = 0xffffffff; for (const x of b) c = t[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0 };
const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]) };
const ih = Buffer.alloc(13); ih.writeUInt32BE(OW, 0); ih.writeUInt32BE(H, 4); ih[8] = 8; ih[9] = 6;
fs.writeFileSync(process.argv[2], Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
