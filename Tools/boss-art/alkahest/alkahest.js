// ---------- the Alkahest's look at the player's density (G 112.5 texels a unit), a volume-shaded gel ----------
// Screen units: x across, y up from the floor (the body's base at 0). A picture is two layers: the FLOOR (opaque:
// tiles, the contact shadow, the caustic the gel focuses) and the BODY (straight alpha: the gel, what is inside it,
// the spikes). Light from the upper left, a cool rim on the far edges, continuous ramps (no flat bands).
const G = 112.5;
const hex = h => [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16)];
const ELS = {
  Fire: { c: hex("ef7a45"), d: hex("6e2612") }, Water: { c: hex("5aa3e8"), d: hex("163a64") },
  Earth: { c: hex("9fb04a"), d: hex("343a18") }, Air: { c: hex("d9eef5"), d: hex("46606c") },
};
const MILK = [236, 232, 244], WHITE = [255, 255, 255], COOL = [196, 222, 255];
const clamp = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v;
const sstep = (a, b, v) => { const t = clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); };
const mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
const mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k];
const norm3 = (x, y, z) => { const l = Math.hypot(x, y, z) || 1; return [x / l, y / l, z / l]; };
const LIGHT = norm3(-0.45, 0.6, 0.66), HALF = norm3(LIGHT[0], LIGHT[1], LIGHT[2] + 1);
const HALF2 = norm3(0.5 + 0.55, -0.35, 1.3);   // the floor's bounce, low right

// ---------- noise ----------
function hash(x, y, s) { let h = (Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263) + Math.imul(s | 0, 1442695041)) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); h ^= h >>> 16; return (h >>> 0) / 4294967296; }
function vn(x, y, s) { const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
  const a = hash(xi, yi, s), b = hash(xi + 1, yi, s), c = hash(xi, yi + 1, s), d = hash(xi + 1, yi + 1, s); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
const fbm = (x, y, s) => vn(x, y, s) * 0.55 + vn(x * 2.1, y * 2.1, s + 7) * 0.3 + vn(x * 4.3, y * 4.3, s + 13) * 0.15;
function cellsId(x, y, s) { const xi = Math.floor(x), yi = Math.floor(y); let f1 = 9, f2 = 9, id = [0, 0];
  for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) { const px = xi + i + 0.2 + 0.6 * hash(xi + i, yi + j, s), py = yi + j + 0.2 + 0.6 * hash(xi + i, yi + j, s + 1), d = Math.hypot(x - px, y - py); if (d < f1) { f2 = f1; f1 = d; id = [xi + i, yi + j]; } else if (d < f2) f2 = d; }
  return [f1, f2, id]; }
// cell noise: distance to the nearest and second-nearest jittered point (caustic nets, rock grain)
function cells(x, y, s) { const xi = Math.floor(x), yi = Math.floor(y); let f1 = 9, f2 = 9;
  for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) { const px = xi + i + hash(xi + i, yi + j, s), py = yi + j + hash(xi + i, yi + j, s + 1), d = Math.hypot(x - px, y - py); if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d; }
  return [f1, f2]; }

// ---------- pictures ----------
function Pic(x0, x1, y0, y1) {
  const W = Math.round((x1 - x0) * G / 2) * 2, H = Math.round((y1 - y0) * G);
  return { x0, y1, W, H, fl: new Float32Array(W * H * 3), c: new Float32Array(W * H * 3), a: new Float32Array(W * H) };
}
const PX = (P, i) => P.x0 + (i + 0.5) / G, PY = (P, j) => P.y1 - (j + 0.5) / G;
function put(P, k, col, a) {   // straight-alpha "over" on the body layer
  if (a <= 0) return; a = Math.min(1, a); const b = P.a[k], o = a + b * (1 - a);
  for (let q = 0; q < 3; q++) P.c[k * 3 + q] = (col[q] * a + P.c[k * 3 + q] * b * (1 - a)) / o;
  P.a[k] = o;
}
// the floor: dark slate tiles, faintly lit from the upper left
function floor(P, tint) {
  for (let j = 0; j < P.H; j++) for (let i = 0; i < P.W; i++) {
    const x = PX(P, i), y = PY(P, j), tx = x / 0.75, ty = y / 0.5, k = (j * P.W + i) * 3;
    const fx = tx - Math.floor(tx), fy = ty - Math.floor(ty), grout = Math.min(fx, 1 - fx) * 0.75 < 0.012 || Math.min(fy, 1 - fy) * 0.5 < 0.012;
    const n = fbm(x * 3, y * 3, 5) - 0.5, cell = hash(Math.floor(tx), Math.floor(ty), 9) - 0.5;
    let c = mix([30, 32, 40], [40, 42, 52], 0.5 + n * 0.8 + cell * 0.5);
    if (grout) c = [18, 19, 24];
    if (tint) c = mix(c, tint, 0.08);
    P.fl[k] = c[0]; P.fl[k + 1] = c[1]; P.fl[k + 2] = c[2];
  }
}
// a soft ellipse on the floor: k < 0 darkens (the shadow), k > 0 adds light in col (the caustic)
function floorEll(P, cx, cy, rx, ry, k, col, ring) {
  for (let j = 0; j < P.H; j++) { const y = PY(P, j); if (Math.abs(y - cy) > ry * 1.2) continue;
    for (let i = 0; i < P.W; i++) { const x = PX(P, i), q = Math.hypot((x - cx) / rx, (y - cy) / ry); if (q > 1.2) continue;
      let w = ring ? Math.max(0, 1 - Math.abs(q - 0.82) / 0.18) : sstep(1.15, 0.2, q); const n = (j * P.W + i) * 3;
      if (k < 0) for (let q2 = 0; q2 < 3; q2++) P.fl[n + q2] *= 1 + k * w;
      else { if (ring) w *= 0.6 + 0.4 * vn(Math.atan2(y - cy, x - cx) * 3, 0, 3); for (let q2 = 0; q2 < 3; q2++) P.fl[n + q2] += col[q2] * k * w; } } }
}
function toImage(P) {
  const d = new Uint8ClampedArray(P.W * P.H * 4);
  for (let k = 0; k < P.W * P.H; k++) { const a = P.a[k];
    for (let q = 0; q < 3; q++) d[k * 4 + q] = P.fl[k * 3 + q] + (P.c[k * 3 + q] - P.fl[k * 3 + q]) * a;
    d[k * 4 + 3] = 255; }
  return d;
}

// ---------- shapes: an implicit f (negative inside, about units), then a distance and a volume normal ----------
const ell = (x, y, a, b) => (Math.hypot(x / a, y / b) - 1) * Math.min(a, b);
function smin(a, b, k) { const h = clamp(0.5 + 0.5 * (b - a) / k); return b + (a - b) * h - k * h * (1 - h); }
// sd and its outward gradient by differences (one texel)
function sdg(f, x, y) { const e = 1 / G, v = f(x, y), gx = (f(x + e, y) - f(x - e, y)) / (2 * e), gy = (f(x, y + e) - f(x, y - e)) / (2 * e), l = Math.hypot(gx, gy) || 1; return [v / l, gx / l, gy / l]; }
// a round body's normal from where the texel sits in its outline (X, Y in -1..1): an ellipsoid, no ridges
function radialN(X, Y, cyl) { const q = X * X + Y * Y, nz = Math.sqrt(Math.max(0, 1 - Math.min(1, q))); return norm3(X * 0.95, Y * (cyl ? 0.6 : 0.95), nz + 0.04); }
// the volume: height rises inward over `round` units; cyl adds the horizontal curve of a drum of half-width hw
function volumeN(d, gx, gy, round, x, hw, cyl) {
  const t = clamp(d / round), s = Math.min(6, (1 - t) / Math.sqrt(Math.max(1e-4, 1 - (1 - t) * (1 - t))));
  const cx = cyl ? cyl * clamp(x / hw, -0.97, 0.97) : 0;
  return norm3(gx * s + cx, gy * s, 1);
}

// ---------- the gel ----------
// One texel of skin over whatever is inside: returns [rgb, a]. g = { el, d (inward units), n, milk, clear }.
function gel(g, inside) {
  const el = ELS[g.el], n = g.n, nz = n[2], fres = Math.pow(1 - nz, 2.2), dT = g.d * G;
  const lam = Math.max(0, n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]);
  const tint = mix(MILK, el.c, 0.3);
  // the body of the gel: a faint tint everywhere, the milk thickening toward the rim
  let col = mix(mul(tint, 0.5 + 0.55 * lam), el.d, 0.25 * (1 - lam)), a = (g.clear ?? 0.1) + (g.milk ?? 0.6) * fres;
  if (g.bleed) { col = mix(col, mix(el.c, WHITE, 0.15), 0.6 * g.bleed); a += 0.3 * g.bleed * (1 - fres); }
  if (dT < 4.5) { a = Math.max(a, 0.62 - 0.08 * dT); col = mix(col, tint, 0.4); }   // the thin milky rim
  // what is inside shows through the clear middle
  let out = col, oa = a;
  if (inside && inside[1] > 0) { const ia = inside[1] * (1 - 0.65 * fres), o = a + ia * (1 - a); out = mix(inside[0], col, a / o); oa = o; }
  // the inner light: light through the gel focuses low on the far side, in its element
  const foc = clamp(n[0] * 0.55 - n[1] * 0.8) * fres; out = mix(out, mix(el.c, WHITE, 0.35), 0.45 * foc); oa = Math.max(oa, 0.35 * foc + oa * (1 - foc));
  // the cool rim on the far edges
  const back = clamp(-(n[0] * LIGHT[0] + n[1] * LIGHT[1]) * 1.6);
  if (dT > 1.2 && dT < 4.2) { out = mix(out, COOL, 0.55 * back); oa = Math.max(oa, 0.7 * back); }
  // gloss: a hard highlight, a soft sheen, the floor's bounce low right
  const h1 = Math.max(0, n[0] * HALF[0] + n[1] * HALF[1] + n[2] * HALF[2]), h2 = Math.max(0, n[0] * HALF2[0] + n[1] * HALF2[1] + n[2] * HALF2[2]);
  const sp = Math.pow(h1, 700) * 1.4 + Math.pow(h1, 60) * 0.22 + Math.pow(h1, 8) * 0.08, sp2 = Math.pow(h2, 55) * 0.4;
  out = mix(out, WHITE, clamp(sp)); oa = Math.max(oa, clamp(sp));
  out = mix(out, mix(el.c, WHITE, 0.5), clamp(sp2)); oa = Math.max(oa, clamp(sp2) * 0.8);
  // the outline
  if (dT < 1.25) { out = mix(el.d, [10, 10, 16], 0.35); oa = 1; }
  return [out, oa];
}

// beads of moisture on the skin: small lit domes
function beads(P, f, box, count, seed, el) {
  for (let k = 0; k < count; k++) {
    const x = box[0] + (box[1] - box[0]) * hash(k, 1, seed), y = box[2] + (box[3] - box[2]) * hash(k, 2, seed), r = (1.6 + 2.2 * hash(k, 3, seed)) / G;
    if (sdg(f, x, y)[0] > -0.08) continue;
    dome(P, x, y, r, mix(MILK, ELS[el].c, 0.2), 0.55);
  }
}
// a little lit sphere (beads, bubbles, vesicles): col is its body, a its opacity
function dome(P, cx, cy, r, col, a, rimOnly) {
  const i0 = Math.floor((cx - r - P.x0) * G), i1 = Math.ceil((cx + r - P.x0) * G), j0 = Math.floor((P.y1 - cy - r) * G), j1 = Math.ceil((P.y1 - cy + r) * G);
  for (let j = Math.max(0, j0); j <= Math.min(P.H - 1, j1); j++) for (let i = Math.max(0, i0); i <= Math.min(P.W - 1, i1); i++) {
    const dx = (PX(P, i) - cx) / r, dy = (PY(P, j) - cy) / r, q = dx * dx + dy * dy; if (q > 1) continue;
    const nz = Math.sqrt(1 - q), n = [dx, dy, nz], lam = Math.max(0, n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]);
    const h = Math.pow(Math.max(0, n[0] * HALF[0] + n[1] * HALF[1] + n[2] * HALF[2]), 30), edge = Math.pow(1 - nz, 2);
    let c = mix(mul(col, 0.55 + 0.6 * lam), WHITE, clamp(h * 1.2)), al = rimOnly ? clamp(edge * 1.4 + h) * a : clamp(a * (0.45 + 0.55 * edge) + h);
    if (q > 0.78 && r * G > 2.5) { c = mix(c, mul(col, 0.4), 0.5); al = Math.max(al, a * 0.8); }
    put(P, j * P.W + i, c, al);
  }
}

// ---------- the insides at density, each with depth: ctx = { x, y, u, v, d, t, s, wR, hR, ox, oy } ----------
const ROCK = [[52, 44, 32], [92, 80, 58], [138, 122, 90], [184, 168, 128]];
const ramp = (stops, t) => { t = clamp(t) * (stops.length - 1); const i = Math.min(stops.length - 2, Math.floor(t)); return mix(stops[i], stops[i + 1], t - i); };
const FIRE = [[40, 8, 6], [120, 26, 14], [214, 70, 28], [250, 140, 52], [255, 206, 110], [255, 246, 210]];

function insideWater(c) {
  const { u, v, s, wR, hR } = c, lvl = c.level ?? 0.5, x = c.x - c.ox, y = c.y - c.oy, atk = c.atk || 0, t = c.t * (1 - atk);
  // attacking it FREEZES: ice grows in from the walls, a ragged frost front ahead of it
  const fr = atk >= 1 ? 9 : atk * 1.7 + (vn(c.x * 7, c.y * 7, 12) - 0.5) * 0.25 * atk - c.d, ice = atk > 0 && fr > 0;
  // the surface is the dome's cross-section at that height, seen from above: an ellipse
  const yL = lvl * hR, wL = wR * Math.sqrt(Math.max(0, 1 - (c.sphere ? (2 * lvl - 1) ** 2 : lvl * lvl))) * 0.97, kz = 0.3;
  const across = clamp(x / wL, -1, 1), half = kz * wL * Math.sqrt(Math.max(0, 1 - across * across));
  const wave = (1 - atk) * 0.03 * Math.sin(x * 5 + t * 2.4) + 0.012 * Math.sin(x * 13 - t * 4);
  const front = yL - half + wave, back = yL + half + wave * 0.5;
  if (y > back) return null;
  if (y > front + 1.6 / G) {   // the surface seen from above: lit, rippling, a glint
    const q = (y - front) / Math.max(1e-3, back - front);
    if (ice) { const g = fbm(x * 9, y * 18, 31), cr = cellsId(x * 1.1 + 3, y * 2.2, s + 9); let col = mix([200, 232, 246], [244, 252, 255], 0.3 + 0.5 * q + 0.3 * (g - 0.5));
      if (cr[1] - cr[0] < 0.03 && hash(cr[2][0], cr[2][1], 61) < 0.55) col = mix(col, [150, 196, 226], 0.6); return [col, 0.9]; }
    if (atk > 0 && fr > -0.05) return [[236, 250, 255], 0.9];   // the frost front on the surface
    const rip = Math.sin(x * 9 + y * 22 - t * 3) * 0.5 + 0.5;
    let col = mix([120, 196, 246], [206, 236, 255], 0.35 + 0.4 * q + 0.2 * rip);
    const gl = Math.exp(-Math.pow((x + wL * 0.35) / (wL * 0.18), 2) - Math.pow((q - 0.6) / 0.25, 2));
    col = mix(col, WHITE, 0.6 * gl * (0.6 + 0.4 * rip));
    return [col, 0.78];
  }
  if (y > front - 1.2 / G) return [[224, 246, 255], 0.95];   // the waterline's lit edge
  const depth = clamp((front - y) / Math.max(0.2, front + 0.3));
  if (ice) {   // clear ice: pale, deep blue in its depth, sharp white fractures, frost thick at the wall
    let col = mix([176, 224, 244], [86, 150, 206], Math.pow(depth, 0.9));
    const [f1, f2, id] = cellsId(x * 1.1 + 3, y * 1.1, s + 9); if (f2 - f1 < 0.025 && hash(id[0], id[1], 61) < 0.55) col = mix(col, WHITE, 0.8);
    else if (f2 - f1 < 0.06 && hash(id[0], id[1], 61) < 0.55) col = mix(col, [214, 240, 252], 0.3);
    col = mix(col, [236, 248, 255], clamp(0.6 - c.d * 3) * (0.6 + 0.4 * fbm(x * 12, y * 12, 3)));
    const facet = Math.sin(x * 3 + y * 5) > 0.6 ? 0.12 : 0; col = mix(col, WHITE, facet);
    return [col, 0.9];
  }
  if (atk > 0 && fr > -0.06) return [mix([214, 240, 252], WHITE, 0.4), 0.85 + 0.1 * vn(c.x * 20, c.y * 20, 2)];
  let col = mix([84, 168, 236], [18, 52, 128], Math.pow(depth, 0.8));
  col = mix(col, [10, 30, 80], 0.45 * Math.pow(Math.abs(u), 3));   // darker at the walls, deeper water
  const [f1, f2] = cells(x * 2.6 + Math.sin(y * 5 + t) * 0.18 + vn(x * 6, y * 6, 4) * 0.25, y * 2.6 - t * 0.4 + Math.sin(x * 4) * 0.1, s);
  const net = sstep(0.06, 0.0, f2 - f1) * (1 - depth * 0.8) * (0.5 + 0.5 * vn(x * 3, y * 3 - t, 8));
  col = mix(col, [190, 236, 255], 0.38 * net);
  const shaft = Math.max(0, Math.sin(x * 4 + 1.3) * Math.sin(x * 1.7 - t * 0.3)) * (1 - depth);
  col = mix(col, [160, 214, 250], 0.25 * shaft);
  return [col, 0.8];
}
function waterBubbles(P, c, count) {
  const { wR, hR, t, s } = c, lvl = c.level ?? 0.5;
  for (let k = 0; k < count; k++) {
    const t = c.t * (1 - (c.atk || 0)), r = (2.5 + 5 * hash(k, 4, s)) / G, ph = (t * (0.12 + 0.08 * hash(k, 2, s)) + hash(k, 3, s)) % 1;
    const y = c.oy + ph * (lvl * hR - 0.25) - 0.15, x = c.ox + (hash(k, 1, s) - 0.5) * 1.3 * wR * Math.sqrt(Math.max(0, 1 - Math.pow(ph * lvl, 2))) + Math.sin(t * 3 + k) * 0.04;
    if (c.atk && Math.hypot(x - c.ox, y - c.oy) < 0.1 + c.atk * 9) { dome(P, x, y, r, [236, 248, 255], 0.85, true); continue; }   // caught in the ice
    dome(P, x, y, r, [196, 232, 255], 0.75, true);
  }
}
function insideFire(c) {
  const { x, y, u, v, t, s, hR } = c, atk = c.atk || 0;
  const f = fbm(u * 4.5 + 3, v * 2.2 - t * 2.4, s % 97), tongue = Math.sin(u * 9 + Math.sin(v * 4 - t * 5) * 1.5 + t * 1.3) * (0.18 + 0.14 * atk);
  const h = (1 - v * (1.75 - 0.5 * atk)) + (f - 0.5) * (1.15 + 0.5 * atk) + tongue * clamp(v * 3) - Math.abs(u) * 0.35;
  if (h > 0.12) { const col = ramp(FIRE, (h - 0.12) / (0.78 + 0.25 * atk)); return [col, clamp(0.55 + h * 0.6)]; }
  // smoke above, lit warm from below and cool on top
  const sv = 0.38 + 0.12 * atk;
  if (v > sv) { const sm = fbm(u * 2 + t * 0.25, v * 2.8 - t * 0.5, 41), k = clamp((sm - 0.42 + 0.3 * atk) * 3) * clamp((v - sv) * 3);
    if (k > 0) { const lit = clamp(1 - (v - sv) * 1.6) * (0.6 + 0.4 * (1 - sm)), base = mix([70, 66, 72], [24, 20, 22], atk);
      return [mix(base, mix([176, 108, 72], [210, 90, 40], atk), lit * (0.7 - 0.2 * atk)), (0.62 + 0.3 * atk) * k]; } }
  // the fire's glow in the gel near it
  const g = clamp(h + 0.25) * 0.35; return g > 0 ? [[255, 150, 70], g] : null;
}
function fireSparks(P, c, count) {
  const { wR, hR, t, s } = c;
  for (let k = 0; k < count; k++) { const ph = (t * (0.3 + 0.2 * hash(k, 5, s)) + hash(k, 6, s)) % 1;
    const x = c.ox + (hash(k, 7, s) - 0.5) * wR * 1.1 + Math.sin(t * 4 + k) * 0.06, y = c.oy + 0.2 + ph * hR * 0.85;
    const r = (1.4 + 1.6 * hash(k, 8, s)) / G * (1 - ph * 0.5) * (1 + 0.5 * (c.atk || 0)); dome(P, x, y, r * 2.4, [255, 150, 60], 0.18); dome(P, x, y, r, [255, 232, 170], 1); }
}
function insideEarth(c) {
  const { x, y, u, v, t, s, hR, wR } = c;
  // rocks turning in silt, faceted and lit
  for (const R of c.rocks) {
    const dx = x - R.x, dy = y - R.y; if (Math.abs(dx) > R.r * 1.3 || Math.abs(dy) > R.r * 1.3) continue;
    const rx = dx * R.c + dy * R.s, ry = -dx * R.s + dy * R.c, th = Math.atan2(ry, rx), n6 = R.v.length;
    // a cut stone: a polygon of n6 corners, a flat crown set toward the light, a facet down to each edge
    const fi = Math.floor(((th + Math.PI) / (2 * Math.PI)) * n6) % n6, A = R.v[fi], B = R.v[(fi + 1) % n6];
    const ex = B[0] - A[0], ey = B[1] - A[1], cross = ex * ry - ey * rx - (ex * A[1] - ey * A[0]);
    const elen = Math.hypot(ex, ey), inward = cross / elen;   // distance in from the edge
    if (inward < 0) continue;
    if (inward * G < 1.3) return [[30, 25, 18], 1];
    const crown = inward > R.r * 0.3;
    let n;
    if (crown) n = norm3(-0.15, 0.2, 1);
    else { const ox = ey / elen, oy = -ex / elen; const wx = ox * R.c - oy * R.s, wy = ox * R.s + oy * R.c; n = norm3(wx * 0.85, wy * 0.85, 0.55); }
    const lam = Math.max(0, n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]), grain = fbm(rx * 40, ry * 40, R.k) - 0.5;
    let col = ramp(ROCK, lam * 1.05 - 0.2 + grain * 0.25);
    if (Math.abs(inward - R.r * 0.3) * G < 0.8) col = mix(col, lam > 0.5 ? ROCK[3] : ROCK[0], 0.45);
    if (R.vein && Math.abs(rx * 0.6 + ry * 0.8 - R.r * 0.1) < 1.4 / G) col = mix(col, [228, 222, 196], 0.7);
    return [col, 1];
  }
  // attacking, the rocks draw together and a wall of fitted stone closes across it, stone by stone
  if (c.atk) { const lx = x - c.ox, ly = y - c.oy, top = (0.68 + 0.05 * Math.sin(lx * 4)) * hR, wl = wR * Math.sqrt(Math.max(0, 1 - (ly / hR) ** 2)) * 0.95;
    if (ly < top && Math.abs(lx) < wl) {
      const ch = 0.27, row = Math.floor(ly / ch), bw = 0.42 + 0.1 * hash(row, 0, 55), off = hash(row, 1, 55) * bw, col = Math.floor((lx + off + (vn(row, ly * 3, 56) - 0.5) * 0.05) / bw);
      const id = [col, row], on = hash(col, row, 52) < c.atk * 1.2 - 0.2 * (ly / top);
      if (on) { const ex = lx + off - col * bw, ey = ly - row * ch, ed = Math.min(ex, bw - ex, ey, ch - ey); if (ed * G < 1.6) return [[28, 23, 17], 1];
        // a dressed block: lit on its upper and left bevels, shaded on the lower and right
        const bev = 6 / G, litE = ey > ch - bev || ex < bev, dkE = ey < bev || ex > bw - bev, e = Math.max(0, ed);
        const lam = (litE && !dkE ? 0.85 : dkE && !litE ? 0.25 : 0.55) + (hash(col, row, 54) - 0.5) * 0.15;
        return [ramp(ROCK, lam * 0.85 - 0.05 + (fbm(x * 40, y * 40, id[0]) - 0.5) * 0.22), 1]; } } }
  // the heap settled at the bottom, then the silt haze, denser low
  const heap = (c.heapK ?? 1) * (0.13 * hR * (1 - u * u) + (fbm(x * 5, 0, s) - 0.5) * 0.12);
  if (y - c.oy < heap) { const g = fbm(x * 22, y * 22, 23), lit = clamp(0.4 + (y - c.oy - heap + 0.1) * 4); return [ramp(ROCK, lit * 0.8 + (g - 0.5) * 0.6), 0.95]; }
  if (hash(Math.floor((x * G) / 2), Math.floor((y * G + t * 6) / 2), 29) < 0.012) return [[164, 146, 108], 0.8];
  const haze = fbm(u * 2.5 + t * 0.1, v * 3, 17) * clamp(1.1 - v);
  return [mix([140, 120, 86], [96, 84, 60], v), 0.1 + 0.3 * haze];
}
function earthRocks(c) {
  const { wR, hR, s } = c, out = [], a = c.atk || 0, pull = a * a * (3 - 2 * a), t = c.t * (1 - a);
  for (let k = 0; k < 7; k++) { const rot = t * (hash(k, 14, s) - 0.5) * 1.2 + k;
    const lane = [3, 0, 5, 1, 6, 2, 4][k];
    out.push({ k, x: c.ox + ((lane + 0.5) / 7 - 0.5 + (hash(k, 11, s) - 0.5) * 0.08) * 1.35 * wR, y: c.oy + (0.24 + 0.52 * ((k * 0.618) % 1)) * hR + 0.05 * Math.sin(t * 0.9 + k * 2),
      r: (0.1 + 0.08 * hash(k, 13, s)) * Math.min(wR * 2, hR), c: Math.cos(rot), s: Math.sin(rot), vein: k % 3 === 1 });
    const R = out[out.length - 1];
    if (pull > 0) { const tx = c.ox + ((lane + 0.5) / 7 - 0.5) * 1.05 * wR, ty = c.oy + (0.18 + 0.16 * (k % 3)) * hR; R.x += (tx - R.x) * pull; R.y += (ty - R.y) * pull; R.r *= 1 + 0.35 * pull;
      const rr = Math.atan2(R.s, R.c) * (1 - pull); R.c = Math.cos(rr); R.s = Math.sin(rr); }
    const nv = 5 + (k % 3); R.v = []; for (let q = 0; q < nv; q++) { const a = (q / nv) * 2 * Math.PI - Math.PI + 0.3 * (hash(k, q, 31) - 0.5), rr = R.r * (0.78 + 0.3 * hash(k, q, 32)); R.v.push([Math.cos(a) * rr, Math.sin(a) * rr]); } }
  return out;
}
function insideAir(c) {
  const { x, y, u, v, t, s } = c, atk = c.atk || 0;
  for (const L of c.leaves) {
    const dx = x - L.x, dy = y - L.y; if (dx * dx + dy * dy > L.r * L.r * 1.2) continue;
    const rx = dx * L.c + dy * L.s, ry = -dx * L.s + dy * L.c, q = rx * rx / (L.r * L.r) + ry * ry / (L.r * L.r * 0.16);
    if (q > 1) continue;
    const curl = Math.sin(rx / L.r * 2.4 + L.k) * 0.5, lam = clamp(0.55 + curl * 0.6 + (ry > 0 ? 0.15 : -0.1));
    let col = mul(L.k % 3 === 2 ? [204, 156, 72] : [118, 176, 78], 0.55 + 0.6 * lam);
    if (Math.abs(ry) * G < 0.8) col = mul(col, 0.62);   // the midrib
    else if (Math.abs(Math.abs(ry) - Math.abs(rx) * 0.4 - (rx % (L.r * 0.4))) * G < 0.6) col = mul(col, 0.82);
    if (q > 0.82) col = mul(col, 0.55);
    return [col, 1];
  }
  // the vortex: streaks round a turning centre, drawn into it
  const cx = c.ox, cy = c.oy + 0.48 * c.hR, dx = (x - cx) / c.wR, dy = (y - cy) / (c.hR * 0.62), r = Math.hypot(dx, dy), th = Math.atan2(dy, dx);
  const sp = th + Math.log(r + 0.08) * 1.6 + t * 1.4, band = Math.sin(sp * 3) * 0.5 + 0.5, along = Math.sin(th * 2 - t * 2 + r * 4) * 0.5 + 0.5;
  const streak = sstep(0.9, 0.99, band) * along * clamp(1.1 - r) * clamp(r * 4) * (1 - atk) * (c.gustK ?? 1);
  if (atk > 0) {   // the dust it carried, settling: a skin of it on the bottom, motes falling as short streaks
    const ly = y - c.oy, bed = atk * atk * 0.07 + (fbm(x * 6, 0, 9) - 0.5) * 0.03 * atk;
    if (ly < bed) return [mix([150, 134, 104], [196, 180, 146], clamp(0.4 + (ly - bed) * 20 + fbm(x * 30, y * 30, 4) * 0.4)), 0.9];
    if (atk < 1 && hash(Math.floor(x * G / 2), Math.floor((y + atk * 0.6) * G / (2 + 8 * atk)), 78) < 0.01) return [[214, 198, 166], 0.75];
  }
  if (streak > 0.05) return [mix([226, 240, 250], WHITE, streak), 0.25 + 0.6 * streak];
  if (atk < 0.5 && (c.gustK ?? 1) > 0.5 && hash(Math.floor((x * G - t * 50) / 2), Math.floor((y * G + Math.sin(x * 4 + t) * 6) / 2), 77) < 0.01 * (1 - atk * 2)) return [[210, 194, 160], 0.85];
  return [[226, 238, 246], (0.06 + 0.1 * clamp(1 - r)) * (1 - 0.7 * atk)];
}
function airLeaves(c) {
  const { wR, hR, t, s } = c, out = [];
  for (let k = 0; k < 7; k++) { const lane = k % 4, ph = (t * 0.22 * (1 + 0.4 * hash(k, 8, s)) + hash(k, 9, s)) % 1, lu = ph * 2 - 1, ang = t * (2 + k) + k;
    const a = c.atk || 0, fall = a * a * (3 - 2 * a), yy = (0.25 + lane * 0.16 + 0.06 * Math.sin(lu * 3 + t * 1.5 + lane)) * hR, rest = (0.07 * a + 0.02) * hR, ang2 = ang * (1 - fall) + (hash(k, 15, s) - 0.5) * 0.4 * fall;
    out.push({ k, x: c.ox + lu * wR * 0.8 * (1 - 0.15 * fall), y: c.oy + yy + (rest - yy) * fall, r: (15 + 6 * hash(k, 10, s)) / G, c: Math.cos(ang2), s: Math.sin(ang2) }); }
  return out;
}
const INSIDE = { Water: insideWater, Fire: insideFire, Earth: insideEarth, Air: insideAir };
