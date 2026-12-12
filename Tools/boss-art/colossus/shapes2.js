// ---------- round 2: more shapes (tubes, domes, crystals) and materials (bronze, root, crystal, fungus) ----------

// a tube along points [x, s, r]: a root, a strap, a vine; its normal round its own axis
function tubeShape(T) {
  return (x, s) => {
    let best = -1e9, qx = 0, qs = 0, qr = 1, along = 0, vx = 0, vy = 1, acc = 0;
    for (let i = 0; i < T.length - 1; i++) {
      const [ax, ay, ar] = T[i], [bx, by, br] = T[i + 1], dx = bx - ax, dy = by - ay, L2 = dx * dx + dy * dy || 1e-6, m = Math.max(ar, br) + 0.05;
      if (x < Math.min(ax, bx) - m || x > Math.max(ax, bx) + m || s < Math.min(ay, by) - m || s > Math.max(ay, by) + m) { acc += Math.sqrt(L2); continue; }
      const t = clamp(((x - ax) * dx + (s - ay) * dy) / L2, 0, 1), px = ax + dx * t, py = ay + dy * t, r = ar + (br - ar) * t, sc = r * r - ((x - px) ** 2 + (s - py) ** 2);
      if (sc > best) { best = sc; qx = px; qs = py; qr = r; along = acc + t * Math.sqrt(L2); vx = dx; vy = dy; }
      acc += Math.sqrt(L2);
    }
    if (best <= 0) return null;
    const u = (x - qx) / qr, v = (s - qs) / qr, nz = Math.sqrt(Math.max(0.03, 1 - u * u - v * v)), l = Math.hypot(vx, vy) || 1;
    return { face: 0, n: [u * 0.9, v * 0.9, nz], de: qr - Math.hypot(x - qx, s - qs), dl: 9, dr: 9, dt: 9, db: 9, along, across: (u * -vy + v * vx) / l };
  };
}
const tubeBox = T => { let a = 1e9, b = -1e9, c = 1e9, d = -1e9; for (const [x, s, r] of T) { a = Math.min(a, x - r); b = Math.max(b, x + r); c = Math.min(c, s - r); d = Math.max(d, s + r); } return [a, b, c, d]; };
const tube = (P, T, st, part = {}) => piece(P, tubeBox(T), tubeShape(T), st, { noChip: true, ...part });

// a dome (a toe, a kneecap, a mushroom cap, a boss on a band)
function domeShape(cx, cs, rx, rs, k = 0.85) {
  return (x, s) => { const u = (x - cx) / rx, v = (s - cs) / rs, r2 = u * u + v * v; if (r2 > 1) return null; return { face: 0, n: [u * k, v * k, Math.sqrt(1 - r2)], de: (1 - Math.sqrt(r2)) * Math.min(rx, rs), dl: 9, dr: 9, dt: 9, db: 9, u, v }; };
}
const dome = (P, cx, cs, rx, rs, st, part = {}) => piece(P, [cx - rx, cx + rx, cs - rs, cs + rs], domeShape(cx, cs, rx, rs, part.k), st, { noChip: true, ...part });

// a crystal: a long six-sided prism with a pointed end, seen as four flat faces (two sides, two tip faces)
function crystalShape(cx, cs, ang, len, w) {
  const dx = Math.cos(ang), dy = Math.sin(ang), px = -dy, py = dx;
  return (x, s) => {
    const a = (x - cx) * dx + (s - cs) * dy, b = (x - cx) * px + (s - cs) * py; if (a < 0 || a > len) return null;
    const body = len * 0.68, half = a < body ? w * (0.7 + 0.3 * a / body) : w * (len - a) / (len - body); if (Math.abs(b) > half) return null;
    const side = b < 0 ? -1 : 1, tip = a > body;
    let n = [px * side * 0.62, py * side * 0.62, 0.78]; if (tip) { n[0] += dx * 0.55; n[1] += dy * 0.55; }
    return { face: 0, n, de: Math.min(half - Math.abs(b), a, len - a), dl: 9, dr: 9, dt: 9, db: 9, side, tip, a: a / len, b: b / w };
  };
}
const crystal = (P, cx, cs, ang, len, w, st, part = {}) => piece(P, [cx - len - w, cx + len + w, cs - len - w, cs + len + w], crystalShape(cx, cs, ang, len, w), st, { noChip: true, ...part });
// a cluster: n crystals fanned about a direction
function cluster(P, cx, cs, n, size, ang, spread, seed, st, part = {}) {
  for (let i = 0; i < n; i++) {
    const t = n > 1 ? i / (n - 1) - 0.5 : 0, a = ang + t * spread + (hash(i, 1, seed) - 0.5) * 0.25, l = size * (0.55 + hash(i, 2, seed) * 0.6) * (1 - Math.abs(t) * 0.5);
    crystal(P, cx + t * size * 0.5, cs, a, l, l * 0.2, st, part);
  }
}

// ---------- materials ----------
const BRONZE = {
  ramp: ramp("ead39c", "c9a35e", "a07a3e", "775628", "51391a", "2e200f", "1a1209"), patina: ramp("bfe8cf", "7fc4a6", "4f9a80", "2f6a58", "1a4036"),
  chip: 0, relief: 1, moss: 0,
  surf(x, s) { return (vn(x * 7, s * 7, 31) - 0.5) * 0.008; },
  shade(info) {
    const groove = clamp(-info.carveH * 6, 0, 1); let v = 0.9 - info.lam * 1.0 + groove * 0.3;
    let c = this.ramp.at(v);
    const sp = Math.pow(Math.max(0, info.n[0] * -0.35 + info.n[1] * 0.5 + info.n[2] * 0.8), 30); if (sp > 0.08) c = mixc(c, [255, 246, 214], Math.min(0.6, sp));
    const pat = fbm(info.x * 2.5, info.s * 2.5, 33); if (groove > 0.15 || pat > 0.68) c = mixc(c, this.patina.at(0.9 - info.lam * 0.7), clamp(groove * 1.4 + (pat - 0.68) * 3, 0, 0.85));
    if (info.part.sigil) { const g = sigilAt(info.part.sigil, info.x, info.s); if (g) { if (info.part.sigil.lit) { info.glow = TEAL; info.glowK = 0.55; return g > 1 ? TEALHI : TEAL; } c = mixc(c, this.ramp[6], 0.7); } }
    return c;
  },
};
const ROOT = {
  ramp: ramp("d9be92", "b8946a", "8f6c48", "684b31", "45301f", "281b11", "170f09"), mossR: ramp("9cc05a", "73993c", "52762b", "39561f", "253a14", "15230c"),
  chip: 0, relief: 1, moss: 0.6,
  surf(x, s, c) { const h = c.hit; return Math.sin((h.along || 0) * 9 + (h.across || 0) * 2.2) * 0.012 + (vn(x * 9, s * 9, 35) - 0.5) * 0.02; },
  shade(info) {
    const h = info.hit, str = Math.sin((h.along || 0) * 3 + (h.across || 0) * 7 + vn(h.along * 2, 0, 36) * 4);
    let c = this.ramp.at(0.92 - info.lam * 0.95 + (str > 0.6 ? 0.12 : 0) + (fbm(info.x, info.s, 37) - 0.5) * 0.2);
    if (info.part.node !== undefined) { const per = 2.1, q = ((h.along + info.part.node * 0.77) % per + per) % per - per / 2; if (Math.hypot(q / 0.09, (h.across || 0) / 0.6) < 1) { info.glow = TEAL; info.glowK = info.part.lit ? 0.7 : 0.25; return info.part.lit ? TEALHI : mixc(c, TEAL, 0.6); } }
    if (info.n[1] > 0.45 && fbm(info.x * 2, info.s * 2, 38) > 0.58) return this.mossR.at(0.9 - info.lam * 0.8);
    return c;
  },
};
const CRYSTAL = {
  ramp: ramp("f2fffd", "c4fff6", "86f2e4", "45d0c2", "23a29a", "136e70", "0a4048", "06242c"),
  chip: 0, relief: 0, moss: 0,
  surf() { return 0; },
  shade(info) {
    const h = info.hit, lit = info.part.lit ? 1 : 0;
    let v = 0.78 - info.lam * 0.9 - lit * 0.18 + (h.tip ? -0.06 : 0) + (h.side > 0 ? 0.12 : 0);
    let c = this.ramp.at(v);
    if (h.de < 0.025) c = mixc(c, [240, 255, 252], 0.6);   // the bright edges
    if (h.a !== undefined && Math.abs(h.b) < 0.08 && !h.tip) c = mixc(c, this.ramp[1], 0.5);   // the ridge
    info.glow = TEAL; info.glowK = 0.12 + lit * 0.3;
    return c;
  },
};
// a bed of crystal seen through a break in a shell: small facets each turned its own way, lit from within
function crystalBed(info, lit) {
  const { x, s } = info, f = cell(x * 3.5, s * 3.5, 77), tx = (hash(f.i, f.j, 78) - 0.5) * 1.6, ty = (hash(f.i, f.j, 79) - 0.5) * 1.6;
  const n = norm([tx, ty, 1]), lam = n[0] * L[0] + n[1] * L[1] + n[2] * L[2], edge = Math.hypot(x * 3.5 - f.cx, s * 3.5 - f.cy);
  info.glow = TEAL; info.glowK = 0.18 + (lit ? 0.35 : 0);
  let c = CRYSTAL.ramp.at(0.98 - lam * 0.85 - (lit ? 0.15 : 0));
  if (edge > 0.5) c = mixc(c, CRYSTAL.ramp[7], 0.6);
  return c;
}
const FUNGUS = {
  ramp: ramp("f6ead4", "e2c9a0", "bf9c6e", "8e6e48", "5c452c", "33261a"),
  chip: 0, relief: 1, moss: 0,
  surf(x, s) { return (vn(x * 14, s * 14, 41) - 0.5) * 0.01; },
  shade(info) {
    const h = info.hit;
    if (h.v < -0.55) { info.glow = TEAL; info.glowK = info.part.lit ? 0.6 : 0.3; return h.v < -0.8 ? TEALHI : TEAL; }   // the gills under the shelf glow
    return this.ramp.at(0.9 - info.lam * 0.9 + (Math.sin(h.v * 18) > 0.7 ? 0.1 : 0));
  },
};
// a fern frond, drawn flat: a curved stem, leaflets along it
function fern(P, x0, s0, ang, len, seed) {
  const G1 = hex("6f9a3a"), G2 = hex("4a7028"), G3 = hex("2c4818");
  for (let t = 0; t <= 1; t += 0.5 / (len * G)) {
    const a = ang + t * 0.9 * (hash(1, 2, seed) > 0.5 ? 1 : -1), x = x0 + Math.cos(ang) * len * t + Math.cos(a) * 0.1 * t, s = s0 + Math.sin(ang) * len * t + Math.sin(a) * 0.25 * t * t;
    P.put(Math.floor(P.px(x)), Math.floor(P.py(s)), G3, 1, 2);
    if (Math.floor(t * len * G) % 7 === 0) for (const side of [-1, 1]) {
      const la = a + side * 1.25, ll = (1 - t) * 0.28 + 0.05;
      for (let u = 0; u < ll; u += 0.5 / G) { const lx = x + Math.cos(la) * u, ls = s + Math.sin(la) * u - u * u * 0.4; for (let w = -1; w <= 1; w++) P.put(Math.floor(P.px(lx)) + (side < 0 ? 0 : 0), Math.floor(P.py(ls)) + w, w < 0 ? G1 : w > 0 ? G3 : G2, 1, 2); }
    }
  }
}
// a seeded wandering line down a face: a root's path
function rootPath(x0, s0, s1, seed, r0, r1, sway = 0.8) {
  const T = [], n = 10;
  for (let i = 0; i <= n; i++) { const t = i / n; T.push([x0 + Math.sin(t * 3 + hash(seed, 1, 5) * 6) * sway * (0.4 + hash(seed, i, 6) * 0.3), s0 + (s1 - s0) * t, r0 + (r1 - r0) * t]); }
  return T;
}
