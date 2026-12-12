// ---- the mass engine (from the Wreathe and Viriditas redraws): height-field masses lit from the upper left, tubes, strokes ----
// Local coordinates as in WreatheArt.cs: lx right from the centre line, ly DOWN from the hood's peak (0) to the hem (46);
// the hem hovers 5 over the shadow. Every part is a height field (h > 0 inside), lit from the upper left; the ember ring
// behind the hood lights the silhouette's edges from behind.
const S = 4, W = 320, H = 350, CX = 150, TOP = 308, NPX = W * H;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const sm = t => { t = clamp(t, 0, 1); return t * t * (3 - 2 * t); };
function hash(x, y, s = 0) { let h = (x * 374761393 + y * 668265263 + s * 1442695041) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); h ^= h >>> 16; return (h >>> 0) / 4294967296; }
function vn(x, y, s = 0) { const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf); const a = hash(xi, yi, s), b = hash(xi + 1, yi, s), c = hash(xi, yi + 1, s), d = hash(xi + 1, yi + 1, s); return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v; }
const fbm = (x, y, s = 0) => vn(x, y, s) * 0.6 + vn(x * 2.1, y * 2.1, s + 7) * 0.28 + vn(x * 4.3, y * 4.3, s + 13) * 0.12;
const hex = h => [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16)];
const mixc = (a, b, k) => [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k];
// a ramp: key colours light to dark; at(v) is a smooth tone between them in 12 steps (v 0 light .. 1 dark)
const ramp = (...hs) => { const r = hs.map(hex); r.at = v => { v = Math.round(clamp(v, 0, 0.999) * 12) / 12 * (r.length - 1); const i = Math.min(r.length - 2, Math.floor(v)); return mixc(r[i], r[i + 1], v - i); }; return r; };

const EMBER = ["fff4d6", "ffd65a", "ff8a1f", "d8401a", "8a1d10"].map(hex);
const GOLD = ramp("fff6c8", "f6d360", "d89a28", "8a5412", "3a1e08");
const OUT = hex("0d0b0e"), VOID = hex("050408");
// round 5: a vertical WARP below the chest - the torso shortened (the crotch from WC0 up to WARP_C), the legs lengthened to
// match, the head and shoulders untouched (above WK). Painters that must keep their own lengths (arms, tail) switch it off.
const WK = -41, WC0 = -22.4; const WP = { c: -22.4, on: 1 };
const wy = ly => { const c = WP.c; if (!WP.on || ly <= WK) return ly; return ly <= WC0 ? WK + (ly - WK) * (c - WK) / (WC0 - WK) : c + (ly - WC0) * c / WC0; };
const uy = y => { const c = WP.c; if (!WP.on || y <= WK) return y; return y <= c ? WK + (y - WK) * (WC0 - WK) / (c - WK) : WC0 + (y - c) * WC0 / c; };
// round 32: one bust for all three outfits - the Drape's fullness (its area, x1.17) in the Court's proportions (wider
// than tall, set high). null keeps each outfit's own (rounds 1-31). k scales the projection.
let ONEB = null;
const ONEB_ON = { front: { by: -38.6, cx: 2.8, rx: 3.02, rt: 2.56, rb: 2.83 }, k: 1.17, side: { bx: 4.36, by: -37.9, ex: 2.16, ey: 2.51 } };
let MIRX = 1;   // round 26: -1 draws her mirrored on screen (the side and back views); the light stays on the screen's upper left
// round 35: a head-only warp for the profile - {a, w, f}: past a, ramped over w, everything moves on by f (the face forward,
// the chin down); monotonic, so it inverts. null everywhere else.
let HWX = null, HWY = null;
const hw1 = (v, W) => W ? v + W.f * clamp((v - W.a) / W.w, 0, 1) : v;
const hw1i = (v, W) => { if (!W || v <= W.a) return v; const k = 1 + W.f / W.w; return v <= W.a + W.w * k ? W.a + (v - W.a) / k : v - W.f; };
const PX = lx => CX + MIRX * hw1(lx, HWX) * S, PY = ly => TOP + wy(hw1(ly, HWY)) * S, LX = x => hw1i((x + 0.5 - CX) / (MIRX * S), HWX), LY = y => hw1i(uy((y + 0.5 - TOP) / S), HWY);
const L = (() => { const v = [-0.55, 0.65, 0.55], m = Math.hypot(...v); return v.map(x => x / m); })();

// ---------- buffers (straight colour + alpha; a layer id per texel for the contact lines) ----------
class Buf {
  constructor() { this.c = new Float32Array(NPX * 3); this.a = new Float32Array(NPX); this.l = new Uint8Array(NPX); }
  clear() { this.c.fill(0); this.a.fill(0); this.l.fill(0); }
  put(x, y, c, a = 1, l = 0) {
    x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= W || y >= H || a <= 0.004) return;
    const i = y * W + x, o = this.a[i];
    if (a >= 1 || o <= 0) { this.c[i * 3] = c[0]; this.c[i * 3 + 1] = c[1]; this.c[i * 3 + 2] = c[2]; this.a[i] = a >= 1 ? 1 : a; }
    else { const na = o + a * (1 - o), k = a / na; this.c[i * 3] += (c[0] - this.c[i * 3]) * k; this.c[i * 3 + 1] += (c[1] - this.c[i * 3 + 1]) * k; this.c[i * 3 + 2] += (c[2] - this.c[i * 3 + 2]) * k; this.a[i] = na; }
    if (l) this.l[i] = l;
  }
  // a texel in body units, its centre
  at(lx, ly, c, a = 1) { this.put(PX(lx) - 0.5, PY(ly) - 0.5, c, a); }
  over(src, dx = 0, dy = 0) { for (let i = 0; i < NPX; i++) { const a = src.a[i]; if (!a) continue; const x = i % W + dx, y = (i / W | 0) + dy; this.put(x, y, [src.c[i * 3], src.c[i * 3 + 1], src.c[i * 3 + 2]], a); } }
}
const back = new Buf(), mid = new Buf(), body = new Buf(), front = new Buf(), comp = new Buf();

// a soft spot of light (alpha falls off), for glows
function glow(B, lx, ly, r, c, a) { const R = r * S; for (let y = Math.floor(PY(ly) - R); y <= PY(ly) + R; y++) for (let x = Math.floor(PX(lx) - R); x <= PX(lx) + R; x++) { const d = Math.hypot(x + 0.5 - PX(lx), y + 0.5 - PY(ly)) / R; if (d < 1) B.put(x, y, c, a * (1 - d) * (1 - d)); } }
// a stroke in body units, w texels wide, colour/alpha along it
function stroke(B, pts, w, colAt, aAt = () => 1) {
  for (let k = 0; k < pts.length - 1; k++) {
    const [ax, ay] = pts[k], [bx, by] = pts[k + 1], n = Math.max(1, Math.ceil(Math.hypot(bx - ax, by - ay) * S * 1.5));
    for (let j = 0; j < n; j++) {
      const u = (k + j / n) / (pts.length - 1), x = ax + (bx - ax) * j / n, y = ay + (by - ay) * j / n, ww = typeof w === "function" ? w(u) : w, R = Math.max(0.5, ww * S / 2);
      for (let dy = -R; dy <= R; dy += 1) for (let dx = -R; dx <= R; dx += 1) if (dx * dx + dy * dy <= R * R + 0.3) B.put(PX(x) + dx - 0.5, PY(y) + dy - 0.5, colAt(u, dx / R, dy / R), aAt(u));
    }
  }
}

// ---------- a lit mass: the field's height h (body texels, > 0 inside) over a box; shade(info) gives the colour ----------
const pillow = (sd, r, top = 3) => sd >= 0 ? -sd : top * Math.sqrt(clamp(-sd / r, 0, 1));
function mass(B, id, box, field, shade, opt = {}) {
  const x0 = clamp(Math.floor(Math.min(PX(box[0]), PX(box[2]))) - 3, 2, W - 3), x1 = clamp(Math.ceil(Math.max(PX(box[0]), PX(box[2]))) + 3, 2, W - 3), y0 = clamp(Math.floor(PY(box[1])) - 3, 2, H - 3), y1 = clamp(Math.ceil(PY(box[3])) + 3, 2, H - 3);
  const w = x1 - x0 + 5, hh = y1 - y0 + 5, F = new Float32Array(w * hh);
  for (let y = 0; y < hh; y++) for (let x = 0; x < w; x++) F[y * w + x] = field(LX(x0 - 2 + x), LY(y0 - 2 + y));
  const hc = i => Math.max(0, F[i]);
  const painted = [];
  for (let y = 2; y < hh - 2; y++) for (let x = 2; x < w - 2; x++) {
    const i = y * w + x, h = F[i]; if (h <= 0) continue;
    const gx = (hc(i + 2) + hc(i + 1) - hc(i - 1) - hc(i - 2)) / 1.5, gy = (hc(i + 2 * w) + hc(i + w) - hc(i - w) - hc(i - 2 * w)) / 1.5;
    let n = [-gx * (opt.k || 1), gy * (opt.k || 1), 1]; const m = Math.hypot(...n); n = n.map(v => v / m);
    const lam = n[0] * L[0] + n[1] * L[1] + n[2] * L[2];
    const X = x0 - 2 + x, Y = y0 - 2 + y, lx = LX(X), ly = LY(Y);
    const info = { lx, ly, h, n, lam, val: (opt.base ?? 1.12) - lam * 1.1, X, Y };
    const c = shade(info); if (!c) continue;
    B.put(X, Y, c, info.alpha ?? 1, id); painted.push(Y * W + X);
  }
  // a contact line where this part lies over one painted before it
  if (!opt.noContact) for (const i of painted) {
    if (B.l[i] !== id) continue;
    const nb = [i - 1, i + 1, i - W, i + W];
    if (nb.some(j => B.a[j] > 0.5 && B.l[j] && B.l[j] !== id && B.l[j] < id)) { for (let k = 0; k < 3; k++) B.c[i * 3 + k] += (OUT[k] - B.c[i * 3 + k]) * (opt.contact ?? 0.55); }
  }
}
// the ember ring behind the hood catches the silhouette's edges (light from behind)
function backlit(info, c, power = 0.6) {
  const { lx, ly, n } = info, edge = 1 - n[2], dx = lx, dy = -(ly - 2), d = Math.hypot(dx, dy) || 1;
  const facing = clamp((n[0] * dx + n[1] * dy) / d / Math.hypot(n[0], n[1]) || 0, 0, 1);
  const k = edge * facing * clamp(1 - (d - 7) / 12, 0, 1) * power * sm((n[1] + 0.25) / 0.5);
  return k > 0.02 ? mixc(c, k > 0.35 ? EMBER[1] : EMBER[2], Math.min(0.8, k)) : c;
}


function tubeNear(T, lx, ly) {
  let best = -1e9, bs = 0, bv = 0, br = 1, acc = 0;
  for (let i = 0; i < T.length - 1; i++) {
    const [ax, ay, ar] = T[i], [bx, by, rb] = T[i + 1], vx = bx - ax, vy = by - ay, L2 = vx * vx + vy * vy || 1e-6, L = Math.sqrt(L2), m = Math.max(ar, rb) + 1;
    if (lx < Math.min(ax, bx) - m || lx > Math.max(ax, bx) + m || ly < Math.min(ay, by) - m || ly > Math.max(ay, by) + m) { acc += L; continue; }
    const t = clamp(((lx - ax) * vx + (ly - ay) * vy) / L2, 0, 1), qx = ax + vx * t, qy = ay + vy * t, r = ar + (rb - ar) * t, d2 = (lx - qx) ** 2 + (ly - qy) ** 2, sc = r * r - d2;
    if (sc > best) { best = sc; bs = acc + t * L; bv = ((lx - qx) * (-vy) + (ly - qy) * vx) / L / r; br = r; }
    acc += L;
  }
  return { h: best > 0 ? Math.sqrt(best) : -1, s: bs, v: bv, r: br };
}
let NEXT = 10;
function tube(B, T, shade, opt = {}) {
  let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
  for (const [x, y, r] of T) { x0 = Math.min(x0, x - r); x1 = Math.max(x1, x + r); y0 = Math.min(y0, y - r); y1 = Math.max(y1, y + r); }
  mass(B, opt.id || NEXT++, [x0 - 1, y0 - 1, x1 + 1, y1 + 1], (lx, ly) => tubeNear(T, lx, ly).h, info => { const q = tubeNear(T, info.lx, info.ly); return shade(info, q); }, { k: opt.k || 1, contact: opt.contact });
}
