// ---------- the Colossus redraw, round 1: three looks at the player's density (112.5 texels a unit) ----------
// Screen units: x across the room (0 its middle), s up the screen (s = y + z: a texel up is a step north or a step up).
// Every piece is a lit block (front face and top face, rounded edges) painted in order, back to front; the style gives
// the stone, its surface (joints, facets, strata, columns), the moss and the light in its cracks.
const G = 112.5;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const sm = t => { t = clamp(t, 0, 1); return t * t * (3 - 2 * t); };
// the lattice hash: permutation tables (fast; repeats every 256 cells, far past any piece)
const PERM = new Uint8Array(512), RND = new Float32Array(256);
{ let h = 2463534242; const nx = () => { h ^= h << 13; h >>>= 0; h ^= h >>> 17; h ^= h << 5; h >>>= 0; return h / 4294967296; };
  const p = [...Array(256).keys()]; for (let i = 255; i > 0; i--) { const j = Math.floor(nx() * (i + 1)); [p[i], p[j]] = [p[j], p[i]]; }
  for (let i = 0; i < 512; i++) PERM[i] = p[i & 255]; for (let i = 0; i < 256; i++) RND[i] = nx(); }
const hash = (x, y, s = 0) => RND[PERM[PERM[PERM[(x | 0) & 255] + ((y | 0) & 255)] + ((s | 0) & 255)]];
function vn(x, y, s = 0) { const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf); const a = hash(xi, yi, s), b = hash(xi + 1, yi, s), c = hash(xi, yi + 1, s), d = hash(xi + 1, yi + 1, s); return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v; }
const fbm = (x, y, s = 0) => vn(x, y, s) * 0.55 + vn(x * 2.1, y * 2.1, s + 7) * 0.28 + vn(x * 4.3, y * 4.3, s + 13) * 0.17;
const hex = h => [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16)];
const mixc = (a, b, k) => [a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k];
// light to dark; at(v) in 16 steps (a little banding, as pixel art keeps)
const ramp = (...hs) => { const r = hs.map(hex); r.at = v => { v = Math.round(clamp(v, 0, 0.999) * 16) / 16 * (r.length - 1); const i = Math.min(r.length - 2, Math.floor(v)); return mixc(r[i], r[i + 1], v - i); }; return r; };
const OUT = hex("0e0f0d");
const norm = v => { const m = Math.hypot(v[0], v[1], v[2]) || 1; return [v[0] / m, v[1] / m, v[2] / m]; };
const L = norm([-0.5, 0.62, 0.62]);   // from the upper left, toward us

// ---------- a picture: a window of the room ----------
class Pic {
  constructor(x0, x1, s0, s1) {
    Object.assign(this, { x0, x1, s0, s1 }); this.W = Math.ceil((x1 - x0) * G); this.H = Math.ceil((s1 - s0) * G);
    const n = this.W * this.H; this.c = new Float32Array(n * 3); this.a = new Float32Array(n); this.id = new Uint16Array(n); this.gl = new Float32Array(n * 3);
  }
  px(x) { return (x - this.x0) * G; } py(s) { return (this.s1 - s) * G; }
  wx(i) { return this.x0 + (i + 0.5) / G; } ws(j) { return this.s1 - (j + 0.5) / G; }
  put(i, j, c, a = 1, id = 0) {
    if (i < 0 || j < 0 || i >= this.W || j >= this.H || a <= 0.004) return; const k = j * this.W + i, o = this.a[k];
    if (a >= 1 || o <= 0) { this.c[k * 3] = c[0]; this.c[k * 3 + 1] = c[1]; this.c[k * 3 + 2] = c[2]; this.a[k] = Math.min(1, a); }
    else { const na = o + a * (1 - o), q = a / na; for (let t = 0; t < 3; t++) this.c[k * 3 + t] += (c[t] - this.c[k * 3 + t]) * q; this.a[k] = na; }
    if (id) this.id[k] = id;
  }
  glow(i, j, c, k) { if (i < 0 || j < 0 || i >= this.W || j >= this.H) return; const q = (j * this.W + i) * 3; this.gl[q] += c[0] * k; this.gl[q + 1] += c[1] * k; this.gl[q + 2] += c[2] * k; }
  // a soft spot of light, radius r units
  halo(x, s, r, c, k) { const R = r * G, cx = this.px(x), cy = this.py(s); for (let j = Math.floor(cy - R); j <= cy + R; j++) for (let i = Math.floor(cx - R); i <= cx + R; i++) { const d = Math.hypot(i + 0.5 - cx, j + 0.5 - cy) / R; if (d < 1) this.glow(i, j, c, k * (1 - d) * (1 - d)); } }
}

// ---------- a block: front face [x0,x1] x [sb,st], a top face d deep above it; edges rounded by r ----------
function blockAt(b, x, s) {
  if (x < b.x0 || x > b.x1) return null;
  const dl = x - b.x0, dr = b.x1 - x, r = b.r, k = b.edgeK ?? 1.1;
  let n, face, de;
  if (s >= b.sb && s <= b.st) {
    face = 0; const dt = b.st - s, db = s - b.sb; de = Math.min(dl, dr, db, b.d > 0 ? 9 : dt);
    n = [((x - (b.x0 + b.x1) / 2) / ((b.x1 - b.x0) / 2)) * (b.barrel ?? 0.55), -0.16, 1];
    if (dl < r) n[0] -= (1 - dl / r) * k; if (dr < r) n[0] += (1 - dr / r) * k;
    if (b.d > 0 && dt < r) { const q = 1 - dt / r; n[1] += q * 1.5; n[2] -= q * 0.3; }
    if (db < r * 0.5) n[1] -= (1 - db / (r * 0.5)) * 0.7;
    // the bottom corners, the top corners of a block with no top, cut round
    const cr = r * 0.8;
    if (db < cr && (dl < cr || dr < cr) && Math.hypot(cr - Math.min(dl, dr), cr - db) > cr) return null;
    if (!(b.d > 0) && !b.open && dt < cr && (dl < cr || dr < cr) && Math.hypot(cr - Math.min(dl, dr), cr - dt) > cr) return null;
    return { face, n, dl, dr, dt, db, de };
  }
  if (b.d > 0 && s > b.st && s <= b.st + b.d) {
    face = 1; const df = s - b.st, dk = b.st + b.d - s; de = Math.min(dl, dr, dk);
    n = [((x - (b.x0 + b.x1) / 2) / ((b.x1 - b.x0) / 2)) * (b.barrel ?? 0.32) * 0.6, 1, 0.5];
    if (df < r) { const q = 1 - df / r; n[1] -= q * 0.55; n[2] += q * 0.55; }
    if (dl < r) n[0] -= (1 - dl / r) * k; if (dr < r) n[0] += (1 - dr / r) * k;
    if (dk < r) n[1] += (1 - dk / r) * 0.8;
    const cr = r;
    if (dk < cr && (dl < cr || dr < cr) && Math.hypot(cr - Math.min(dl, dr), cr - dk) > cr) return null;
    return { face, n, dl, dr, dt: df, db: dk, de };
  }
  return null;
}
const blockBox = b => [b.x0, b.x1, b.sb, b.st + (b.d || 0)];

// ---------- painting a piece: shape(x, s) -> hit info or null; the style shades it ----------
let NEXT = 10;
function piece(P, box, shape, st, part, opt = {}) {
  const id = opt.id || NEXT++;
  const i0 = clamp(Math.floor(P.px(box[0])) - 2, 0, P.W - 1), i1 = clamp(Math.ceil(P.px(box[1])) + 2, 0, P.W - 1);
  const j0 = clamp(Math.floor(P.py(box[3])) - 2, 0, P.H - 1), j1 = clamp(Math.ceil(P.py(box[2])) + 2, 0, P.H - 1);
  const e = 0.6 / G, painted = [];
  for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
    const x = P.wx(i), s = P.ws(j), hit = shape(x, s); if (!hit) continue;
    // the silhouette chipped where the style says (near an outer edge)
    if (st.chip && hit.de < st.chip * 1.6 && !part.noChip) { const c = st.chip * (0.35 + fbm(x * 2.6 + id, s * 2.6, 91)); if (hit.de < c * (0.5 + 0.5 * vn(x * 9, s * 9, 92)) && hit.de < st.chip) continue; }
    const info = { x, s, face: hit.face, hit, part, id, n: null, lam: 0, h: 0, carveH: 0, val: 0, groove: 0, glow: null, glowK: 0 };
    // the surface's own relief: its gradient tips the normal
    const calm = part.calm ?? 1, h0 = st.surf(x, s, info) * calm, hx = st.surf(x + e, s, info) * calm - h0, hs = st.surf(x, s + e, info) * calm - h0;
    let ch = 0, cx = 0, cs = 0;
    if (part.carve) { ch = part.carve(x, s); cx = part.carve(x + e, s) - ch; cs = part.carve(x, s + e) - ch; }
    const K = 1 / e * (st.relief || 1);
    const n = norm([hit.n[0] - (hx + cx) * K, hit.n[1] - (hs + cs) * K, hit.n[2]]);
    const lam = n[0] * L[0] + n[1] * L[1] + n[2] * L[2];
    info.n = n; info.lam = lam; info.h = h0; info.carveH = ch; info.val = 0.92 - lam * 0.95 + (hit.face === 0 && part.b ? clamp(0.5 - hit.db, 0, 0.5) * 0.22 : 0);
    const c = st.shade(info); if (!c) continue;
    { const q = (j * P.W + i) * 3; P.gl[q] = P.gl[q + 1] = P.gl[q + 2] = 0; }   // a piece laid over another hides its light
    P.put(i, j, c, 1, id); painted.push(j * P.W + i);
    if (info.glow) P.glow(i, j, info.glow, info.glowK || 1);
  }
  // a contact line where this piece lies over one painted before it
  for (const k of painted) {
    if (P.id[k] !== id) continue; const W = P.W;
    if ([k - 1, k + 1, k - W, k + W].some(q => q >= 0 && q < P.a.length && P.a[q] > 0.5 && P.id[q] && P.id[q] !== id && P.id[q] < id)) for (let t = 0; t < 3; t++) P.c[k * 3 + t] += (OUT[t] - P.c[k * 3 + t]) * 0.6;
  }
  return id;
}
const block = (P, b, st, part = {}) => piece(P, blockBox(b), (x, s) => blockAt(b, x, s), st, { ...part, b });

// ---------- shared shading pieces ----------
// a crack: the distance (texels) to a wandering isoline of noise
function crackD(x, s, seed, f = 1.6) {
  const v = fbm(x * f, s * f * 0.8, seed) - 0.5, e = 0.02;
  const gx = (fbm((x + e) * f, s * f * 0.8, seed) - fbm((x - e) * f, s * f * 0.8, seed)) / (2 * e), gy = (fbm(x * f, (s + e) * f * 0.8, seed) - fbm(x * f, (s - e) * f * 0.8, seed)) / (2 * e);
  return Math.abs(v) / (Math.hypot(gx, gy) + 1e-4) * G;
}
// the stone's light, colour mottling, grooves darkening, the cool rim of the room's light behind
function stoneTone(st, info, k = 0) {
  const { x, s, lam } = info; let v = info.val + k + (fbm(x * 0.9, s * 0.9, 5) - 0.5) * 0.18;
  if (info.groove) v += info.groove;
  let c = st.stone.at(v);
  const tint = fbm(x * 0.35 + 3, s * 0.35, 8); if (st.tint) c = mixc(c, st.tint, clamp((tint - 0.55) * 1.6, 0, 0.35));
  if (lam > 0.86 && st.gloss) c = mixc(c, [255, 255, 245], (lam - 0.86) * st.gloss);
  return c;
}
// moss: where it grows (a mask over 0), raised into cushions - its own light from the mask's slope
function mossMask(st, info, x, s) {
  const { face, hit } = info, amt = st.moss * (info.part.moss ?? 1);
  const clump = fbm(x * 1.5, s * 1.5, 21);
  let m = -1;
  if (face === 1) m = clump * 1.25 - 0.78 + amt * 0.26 + clamp(0.35 - hit.db, 0, 0.35) * 0.7;
  else {
    const fromTop = info.part.b && info.part.b.d > 0 ? hit.dt : 9, drip = vn(x * 5, 0, 23);
    if (fromTop < 0.3 + drip * 0.5 * amt) m = clump * 1.1 - fromTop * (2.2 - drip) + amt * 0.2 - 0.36;
    if (info.part.upMoss && info.n && info.n[1] > 0.35) m = Math.max(m, clump * 1.25 - 1.0 + amt * 0.3 + (info.n[1] - 0.35) * 1.4);   // free shapes: on what faces up
    if (info.part.courses && info.jd !== undefined && info.jd < 0.08) m = Math.max(m, clump * 1.3 - 0.62 + amt * 0.18 - info.jd * 2);
  }
  return m + (vn(x * 9, s * 9, 22) - 0.5) * 0.12;
}
function mossOn(st, info, c) {
  const amt = st.moss * (info.part.moss ?? 1); if (amt <= 0) return c;
  const { x, s } = info, m = mossMask(st, info, x, s); if (m <= 0.08) return c;
  const e = 1.2 / G, mx = mossMask(st, info, x + e, s) - m, ms = mossMask(st, info, x, s + e) - m;
  const k = 5.5, n = norm([info.n[0] - mx / e / G * k * G * 0.02, info.n[1] - ms / e / G * k * G * 0.02, info.n[2]]);
  const lam = n[0] * L[0] + n[1] * L[1] + n[2] * L[2], fine = vn(x * 24, s * 24, 24);
  // the cushion's edge sits in its own shadow; tufts catch the light
  const v = 0.95 - lam * 0.85 + (fine - 0.5) * 0.22 + (m < 0.16 ? 0.2 : 0);
  return st.mossR.at(v);
}
// shade under what hangs over: a texel below a piece that lies in front of it darkens, more the closer
function occlude(P, reach = 0.32, k = 0.42) {
  const W = P.W, H = P.H, N = Math.round(reach * G);
  for (let i = 0; i < W; i++) {
    let ov = 0, ovJ = 0, prev = 0;
    for (let j = 0; j < H; j++) {
      const q = j * W + i; if (P.a[q] < 0.5) { prev = 0; ov = 0; continue; }
      const id = P.id[q];
      if (prev > id) { ov = prev; ovJ = j; }
      if (ov && id < ov && j - ovJ < N) { const f = (1 - (j - ovJ) / N) * k; for (let t = 0; t < 3; t++) P.c[q * 3 + t] *= 1 - f; }
      else if (id >= ov) ov = 0;
      prev = id;
    }
  }
}
// the room's cool light behind it, along the right and lower edges
function rim(P, col = [168, 196, 214]) {
  const W = P.W, H = P.H;
  for (let j = 1; j < H - 1; j++) for (let i = 1; i < W - 1; i++) {
    const k = j * W + i; if (P.a[k] < 0.5) continue;
    if (P.a[k + 1] < 0.5 || P.a[k + W] < 0.5) for (let t = 0; t < 3; t++) P.c[k * 3 + t] += (col[t] - P.c[k * 3 + t]) * 0.28;
  }
}
// the outline round everything, then the light added on top
function finish(P, out = 2) {
  const W = P.W, H = P.H, a = P.a, solid = k => a[k] >= 0.5;
  for (let pass = 0; pass < out; pass++) {
    const add = [];
    for (let j = 1; j < H - 1; j++) for (let i = 1; i < W - 1; i++) { const k = j * W + i; if (solid(k)) continue; if (solid(k - 1) || solid(k + 1) || solid(k - W) || solid(k + W)) add.push(k); }
    for (const k of add) { P.c[k * 3] = OUT[0]; P.c[k * 3 + 1] = OUT[1]; P.c[k * 3 + 2] = OUT[2]; P.a[k] = 1; }
  }
}
function toImage(P, bg) {
  const d = new Uint8ClampedArray(P.W * P.H * 4);
  for (let k = 0; k < P.W * P.H; k++) {
    const a = P.a[k]; let r = bg[0], g = bg[1], b = bg[2];
    if (a > 0) { r += (P.c[k * 3] - r) * a; g += (P.c[k * 3 + 1] - g) * a; b += (P.c[k * 3 + 2] - b) * a; }
    r += P.gl[k * 3]; g += P.gl[k * 3 + 1]; b += P.gl[k * 3 + 2];
    d[k * 4] = r; d[k * 4 + 1] = g; d[k * 4 + 2] = b; d[k * 4 + 3] = 255;
  }
  return d;
}

// ---------- the light ----------
const TEAL = hex("4fd9c8"), TEALHI = hex("d4fff8"), LIME = hex("c4e04a"), LIMED = hex("36400c");
// a lit line: the core white-teal, a teal edge, a glow round it
function litLine(info, d, w = 1.4) {
  if (d < w) { info.glow = TEAL; info.glowK = 0.55; return d < w * 0.45 ? TEALHI : TEAL; }
  if (d < w * 4) { info.glow = TEAL; info.glowK = 0.32 * (1 - d / (w * 4)); }
  return null;
}

// ---------- the carved face (the front plate): height in units over the plate, per style ----------
function faceCarve(F, x, s, cx, top, bot) {
  const u = (x - cx) / 1.35, v = (top - s) / (top - bot);   // u -1..1 across, v 0 top .. 1 bottom
  let h = 0;
  const box = (u0, u1, v0, v1, r) => { const du = Math.max(u0 - u, 0, u - u1), dv = Math.max(v0 - v, 0, v - v1); return Math.hypot(du, dv) <= r ? 1 : 0; };
  const soft = (d, w) => clamp(1 - d / w, 0, 1);
  // the brow: a ridge across, the sockets deep under it, the nose a wedge down the middle, the mouth a slot
  const bw = F.round ? 0.05 : 0.02;
  h += F.brow * soft(Math.abs(v - 0.2) - 0.05, bw * 2 + 0.02) * (Math.abs(u) < 0.86 ? 1 : 0);
  const sock = (sx) => { const du = (u - sx) / 0.27, dv = (v - 0.34) / 0.085; const d = F.round ? Math.hypot(du, dv) : Math.max(Math.abs(du), Math.abs(dv)); return d < 1 ? -F.sock * (F.round ? Math.sqrt(1 - d * d) : 1) : 0; };
  h += sock(-0.42) + sock(0.42);
  const nw = 0.06 + (v - 0.26) * 0.42; if (v > 0.26 && v < 0.62 && Math.abs(u) < nw) h += F.nose * (1 - Math.abs(u) / nw) * (F.round ? 0.8 : 1) * (0.5 + (v - 0.26) * 1.4);
  const mw = F.round ? 0.34 : 0.42; if (Math.abs(v - 0.76) < 0.035 && Math.abs(u) < mw) h -= F.mouth;
  if (F.cheeks) h += F.cheeks * Math.exp(-((Math.abs(u) - 0.5) ** 2) / 0.02 - ((v - 0.55) ** 2) / 0.01);
  return h;
}
const inSocket = (x, s, cx, top, bot, round) => { const u = (x - cx) / 1.35, v = (top - s) / (top - bot); for (const sx of [-0.42, 0.42]) { const du = (u - sx) / 0.27, dv = (v - 0.34) / 0.085; if ((round ? Math.hypot(du, dv) : Math.max(Math.abs(du), Math.abs(dv))) < 1) return { du, dv, sx }; } return null; };
