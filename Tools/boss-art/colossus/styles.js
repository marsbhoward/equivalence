// ---------- the three looks: one body (the fight's sizes), three stones ----------

// a cell of a jittered grid: the nearest point's index and offset (for facets)
function cell(x, y, seed) {
  const xi = Math.floor(x), yi = Math.floor(y); let best = 9, bi = 0, bj = 0, bx = 0, by = 0;
  for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) {
    const cx = xi + i + hash(xi + i, yi + j, seed) * 0.9, cy = yi + j + hash(xi + i, yi + j, seed + 1) * 0.9, d = (x - cx) ** 2 + (y - cy) ** 2;
    if (d < best) { best = d; bi = xi + i; bj = yi + j; bx = cx; by = cy; }
  }
  return { i: bi, j: bj, cx: bx, cy: by };
}
// joints across a piece: courses at seeded heights from its bottom (units), each a little wavy
function courseD(x, s, base, seed, lo = 0.75, hi = 1.35) {
  let y = base, best = 9;
  for (let k = 0; k < 14; k++) { y += lo + hash(k, 3, seed) * (hi - lo); const w = y + (vn(x * 0.9, k, seed + 2) - 0.5) * 0.12 + (x * (hash(k, 4, seed) - 0.5) * 0.04); best = Math.min(best, Math.abs(s - w)); if (y > s + 2) break; }
  return best;
}
const groove = (d, w, depth) => d < w ? -depth * (1 - (d / w) ** 2) : 0;

// ---------- A · HEWN: grey granite split from the quarry, chisel facets, the courses of its blocks, heavy moss ----------
const HEWN = {
  key: "hewn", name: "A · Hewn",
  stone: ramp("e4e4d8", "c8c9ba", "a6a898", "85887a", "676b60", "4b5048", "31352f", "1e211d"),
  mossR: ramp("98b85a", "6f923c", "4f722b", "37531f", "243915", "15230c"),
  tint: hex("8d9578"), moss: 1.0, chip: 0.16, relief: 1, gloss: 0.6,
  surf(x, s, c) {
    const p = c.part, seed = (p.seed || 1) * 7;
    // the quarry's split face: broad swells, spalls knocked out of it (flat-floored dents), chisel strokes across
    let h = (fbm(x * 0.7, s * 0.7, seed) - 0.5) * 0.22;
    const st = fbm(x * 0.9, s * 0.9, seed + 4); if (st > 0.5) h += Math.sin((x * 0.8 + s) * 48 + vn(x * 3, s * 3, seed) * 5) * 0.0035 * (st - 0.5) * 4;
    if (p.courses && c.face === 0) { const jd = courseD(x, s, p.b.sb, seed, 1.3, 2.3); if (c.jd === undefined) c.jd = jd; h += groove(jd, 0.045, 0.07); }
    if (p.notches && c.face === 0) { const q = (x - p.b.x0) / 0.62, t = q % 1; h += (Math.floor(q) % 2 ? 0.05 : 0) * sm(Math.min(t, 1 - t) / 0.08); }
    return h + (vn(x * 30, s * 30, 9) - 0.5) * 0.004;
  },
  shade(info) { return shadeStone(this, info, -info.h * 3.5); },
};

// ---------- B · WEATHERED: warm sandstone worn round by wind, its strata standing out in ledges, lichen and moss ----------
const WEATHERED = {
  key: "weathered", name: "B · Weathered",
  stone: ramp("f4e4c4", "e2c99c", "c9a772", "a8834f", "84633a", "614629", "40301c", "261b10"),
  mossR: ramp("b9cf6a", "8eaa48", "668432", "465f22", "2e4116", "1b280d"),
  tint: hex("c98a5a"), moss: 0.5, chip: 0.08, relief: 1.1, gloss: 0.3, round: true,
  surf(x, s, c) {
    const p = c.part, seed = (p.seed || 1) * 7;
    // strata: bands, each eroded back at its joints so it stands as a rounded ledge
    const bh = 0.34, w = s + (fbm(x * 0.45, s * 0.2, seed) - 0.5) * 0.5, band = Math.floor(w / bh), t = w / bh - band;
    const hard = 0.45 + hash(band, 7, seed) * 0.55;
    let h = Math.pow(Math.sin(Math.PI * t), 0.5) * 0.028 * hard;
    h += (fbm(x * 1.1, s * 1.1, seed + 3) - 0.5) * 0.12;            // wind-worn hollows
    h -= Math.max(0, vn(x * 5, s * 5, seed + 4) - 0.78) * 0.15;      // pits
    if (p.notches && c.face === 0) { const q = ((x - p.b.x0) / 0.7) % 1; h += groove(Math.min(q, 1 - q) * 0.7, 0.11, 0.06); }
    return h;
  },
  shade(info) {
    let c = shadeStone(this, info, -info.h * 2.2);
    // lichen: rust-orange and pale green rosettes on the lit faces
    const { x, s } = info, l = fbm(x * 2.2, s * 2.2, 41), l2 = fbm(x * 2.2 + 9, s * 2.2, 42);
    if (info.lam > 0.3 && l > 0.68) c = mixc(c, hex("c9813e"), clamp((l - 0.68) * 6, 0, 0.5));
    else if (info.lam > 0.3 && l2 > 0.7) c = mixc(c, hex("b9c08a"), clamp((l2 - 0.7) * 6, 0, 0.45));
    return c;
  },
};

// ---------- C · BASALT: dark columnar basalt - the legs bundles of six-sided columns, cross-cracked, bright moss ----------
const BASALT = {
  key: "basalt", name: "C · Basalt",
  stone: ramp("c4c7ce", "9b9fab", "777b88", "5a5e6a", "424551", "2f313b", "1f2028", "121318"),
  mossR: ramp("b4e05a", "86c03d", "5c962a", "3e6e1e", "284a13", "16290b"),
  tint: hex("4a4f62"), moss: 1.1, chip: 0.1, relief: 1.2, gloss: 0.9,
  surf(x, s, c) {
    const p = c.part, seed = (p.seed || 1) * 7, b = p.b, wc = p.colW || 0.62;
    if (c.face === 1) {   // a top: the column ends, six-sided cells
      const f = cell(x / wc * 1.6, s / wc * 1.6, seed + 11); return -0.02 * Math.hypot(x / wc * 1.6 - f.cx, s / wc * 1.6 - f.cy);
    }
    const u = (x - b.x0) / wc, ci = Math.floor(u), t = u - ci;
    // each column shows three facets: the middle flat, the sides turning away
    let h = t < 0.28 ? -(0.28 - t) * 0.3 * wc : t > 0.72 ? -(t - 0.72) * 0.3 * wc : 0;
    h += groove(Math.min(t, 1 - t) * wc, 0.045, 0.08);
    // cross-cracks: each column broken into drums at its own heights, each drum tipped a little
    let y = b.sb - hash(ci, 1, seed) * 0.9, seg = 0;
    while (y < s) { const nx = y + 0.55 + hash(ci, seg + 2, seed) * 0.9; if (nx > s) break; y = nx; seg++; }
    h += (s - y) * (hash(ci, seg + 40, seed) - 0.5) * 0.06;
    h += groove(s - y, 0.05, 0.07) + groove(y + 0.55 + hash(ci, seg + 2, seed) * 0.9 - s, 0.03, 0.04);
    return h + (vn(x * 22, s * 22, seed) - 0.5) * 0.006;
  },
  shade(info) { return shadeStone(this, info, -info.h * 3.2); },
};

// the shading every style shares: stone, grooves, cracks (dark, or lit where the piece is open), the sigil and the moss
function shadeStone(st, info, grooveK) {
  const p = info.part, { x, s } = info;
  info.groove = clamp(grooveK, 0, 0.55) + clamp(-info.carveH * 1.6, 0, 0.25);
  let c = stoneTone(st, info);
  // the cracks: a few dark ones everywhere; lit teal from the foot up while it is open
  const mask = fbm(x * 0.45 + 7, s * 0.45, 61);
  if (mask > 0.64 || (p.lit && s < p.litTop)) {
    const d = crackD(x, s * 0.3, 62 + (p.seed || 0), 1.3);
    if (p.lit && s < p.litTop && mask > 0.5) { const l = litLine(info, d, 1.3); if (l) return l; }
    else if (d < 1.0 && mask > 0.64) c = mixc(c, st.stone[st.stone.length - 1], 0.85);
  }
  if (p.sigil && info.face === 0) { const g = sigilAt(p.sigil, x, s); if (g) { if (p.sigil.lit) { info.glow = TEAL; info.glowK = 0.5; return g > 1 ? TEALHI : TEAL; } c = mixc(c, st.stone[st.stone.length - 1], 0.7); } }
  if (p.eyes && info.face === 0) { const e = inSocket(x, s, 0, p.face.top, p.face.bot, st.round); if (e) { const r = Math.hypot(e.du * 1.3, e.dv * 0.8); if (p.eyes > 0 && r < 0.55) { info.glow = TEAL; info.glowK = 0.5 * p.eyes; return r < 0.28 ? TEALHI : TEAL; } info.val += 0.2 + (1 - Math.hypot(e.du, e.dv)) * 0.12; c = stoneTone(st, info); return c; } }
  if (p.mark && (info.face === 1 || p.markAny)) { const d = Math.abs(Math.hypot(x - p.mark.x, s - p.mark.s) - 0.42); if (d < 0.07) { info.glow = LIME; info.glowK = 0.45; return d < 0.03 ? [244, 255, 200] : LIME; } if (d < 0.11) return LIMED; }
  return mossOn(st, info, c);
}
// the sigil cut into a foot: a ring, a triangle in it, a square in that (as the fight's)
function sigilAt(g, x, s) {
  const dx = x - g.x, ds = s - g.s, r = g.r, w = 0.022;
  if (Math.abs(dx) > r + w || Math.abs(ds) > r + w) return 0;
  { const d = Math.abs(Math.hypot(dx, ds) - r); if (d < w) return d < w * 0.4 ? 2 : 1; }
  for (let i = 0; i < 3; i++) {
    const a0 = Math.PI / 2 + i * 2.094, a1 = a0 + 2.094, ax = Math.cos(a0) * r, ay = Math.sin(a0) * r, bx = Math.cos(a1) * r, by = Math.sin(a1) * r;
    const vx = bx - ax, vy = by - ay, t = clamp(((dx - ax) * vx + (ds - ay) * vy) / (vx * vx + vy * vy), 0, 1);
    if (Math.hypot(dx - ax - vx * t, ds - ay - vy * t) < w) return 1;
  }
  const q = r * 0.36; if (Math.abs(Math.max(Math.abs(dx), Math.abs(ds + r * 0.1)) - q) < w) return 1;
  return 0;
}
const sigilCarve = g => (x, s) => sigilAt(g, x, s) ? -0.05 : 0;

const STYLES = [HEWN, WEATHERED, BASALT];

// ---------- the body, as the fight places it ----------
const FOOT_X = 4.2, FOOT_Y = 3.4, FIST_L = [-7.7, -0.4], FIST_R = [7.1, -1.8];
const R = (st, r) => st.round ? r * 1.8 : st.key === "basalt" ? r * 0.5 : r;

// standing: both legs down from out of sight onto their feet; the right foot OPEN (just stamped: cracks and sigil lit)
function standing(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, seed = side > 0 ? 3 : 2;
    const foot = { x0: cx - 1.75, x1: cx + 1.75, sb: FOOT_Y - 0.8, st: FOOT_Y + 0.3, d: 1.6, r: R(st, 0.2) };
    const sig = { x: cx, s: FOOT_Y - 0.25, r: 0.33, lit: open };
    block(P, foot, st, { seed, sigil: sig, carve: sigilCarve(sig), lit: open, litTop: FOOT_Y + 1.6, colW: 0.7 });
    const leg = { x0: cx - 1.4, x1: cx + 1.4, sb: FOOT_Y + 0.5, st: P.s1 + 1, d: 0, r: R(st, 0.22), open: true };
    block(P, leg, st, { seed: seed + 10, courses: true, lit: open, litTop: FOOT_Y + 1.15, moss: 0.6, colW: 0.7 });
    if (open) P.halo(cx, FOOT_Y - 0.5, 1.9, TEAL, 0.22);
  }
}

// kneeling (the fist phase): knees down, the hips, belt and carved face come down over them, the fists slammed down -
// the left closed, the right open on the yellow-green circle; the eyes bright
function kneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, seed = side > 0 ? 3 : 2;
    block(P, { x0: cx - 1.5, x1: cx + 1.5, sb: 0.8, st: 1.95, d: 0.75, r: R(st, 0.32) }, st, { seed: seed + 20, colW: 0.75 });
    block(P, { x0: cx - 1.45, x1: cx + 1.45, sb: 2.45, st: P.s1 + 1, d: 0, r: R(st, 0.24), open: true }, st, { seed: seed + 30, courses: true, moss: 0.5, colW: 0.72 });
  }
  block(P, { x0: -5.3, x1: 5.3, sb: 5.3, st: P.s1 + 1, d: 0, r: R(st, 0.3), open: true }, st, { seed: 41, courses: true, moss: 0.45, colW: 0.66 });
  const face = { top: 4.85, bot: 2.85 };
  const F = st.round ? { brow: 0.06, sock: 0.08, nose: 0.09, mouth: 0.05, round: true, cheeks: 0.04 } : { brow: 0.06, sock: 0.1, nose: 0.11, mouth: 0.06 };
  block(P, { x0: -1.35, x1: 1.35, sb: face.bot, st: face.top + 0.05, d: 0, r: R(st, 0.12), open: true }, st, { seed: 51, calm: 0.3, carve: (x, s) => faceCarve(F, x, s, 0, face.top, face.bot), eyes, face, moss: 0.35, colW: 0.45 });
  block(P, { x0: -6.2, x1: 6.2, sb: 4.8, st: 5.45, d: 0.4, r: R(st, 0.22) }, st, { seed: 61, notches: true, colW: 0.5 });
  // the arms: rigid, down from the shoulders out of sight
  for (const [fx, fy] of [FIST_L, FIST_R]) block(P, { x0: fx - 1.05, x1: fx + 1.05, sb: fy + 1.5, st: P.s1 + 1, d: 0, r: R(st, 0.26), open: true }, st, { seed: 71 + fx, courses: true, moss: 0.4, colW: 0.68 });
  fistClosed(P, st, FIST_L[0], FIST_L[1], 1);
  palmOpen(P, st, FIST_R[0], FIST_R[1], 1);
}

// a closed fist slammed down: four fingers curled across its front, the knuckles along the top, the thumb toward the body
function fistClosed(P, st, fx, fy, thumbSide) {
  const back = { x0: fx - 1.45, x1: fx + 1.45, sb: fy - 0.3, st: fy + 0.55, d: 1.2, r: R(st, 0.4) };
  block(P, back, st, { seed: 81, colW: 0.72, moss: 0.45 });
  const f0 = thumbSide > 0 ? fx - 1.45 : fx - 0.95, fw = 0.6;
  for (let i = 0; i < 4; i++) {
    const x0 = f0 + i * fw, drop = [0.05, 0, 0.04, 0.12][thumbSide > 0 ? i : 3 - i];
    block(P, { x0, x1: x0 + fw - 0.02, sb: fy - 0.92 + drop, st: fy + 0.62 - drop * 0.4, d: 0.36, r: R(st, 0.26), barrel: 0.9 }, st, { seed: 83 + i, colW: fw, moss: 0.3,
      carve: (x, s) => groove(Math.abs(s - (fy - 0.25)), 0.05, 0.05) });
  }
  const tx = thumbSide > 0 ? fx + 0.95 : fx - 0.95;
  block(P, { x0: tx - 0.48, x1: tx + 0.48, sb: fy - 0.85, st: fy - 0.2, d: 0.55, r: R(st, 0.28), barrel: 0.8 }, st, { seed: 82, colW: 0.48, moss: 0.3 });
}

// an open hand palm up on the floor, the fingers toward us, the thumb out; the mark in the palm
function palmOpen(P, st, fx, fy, thumbSide, mark = true) {
  const palm = { x0: fx - 1.45, x1: fx + 1.45, sb: fy - 0.25, st: fy + 0.3, d: 1.5, r: R(st, 0.38), barrel: 0.7 };
  block(P, palm, st, { seed: 91, colW: 0.5, mark: mark ? { x: fx, s: fy + 0.95 } : null, moss: 0.4, carve: (x, s) => s > palm.st ? -0.06 * Math.exp(-((x - fx) ** 2 + (s - fy - 0.95) ** 2) / 0.3) : 0 });
  const lens = [1.2, 1.4, 1.35, 1.1];
  for (let i = 0; i < 4; i++) {
    const cx = fx - 1.05 + i * 0.7, len = lens[thumbSide > 0 ? i : 3 - i];
    block(P, { x0: cx - 0.29, x1: cx + 0.29, sb: palm.sb - len, st: palm.sb - len + 0.36, d: len, r: R(st, 0.16) }, st, { seed: 92 + i, colW: 0.58, moss: 0.25,
      carve: (x, s) => groove(Math.abs(s - (palm.sb - len * 0.45)), 0.04, 0.05) + groove(Math.abs(s - (palm.sb - len * 0.8)), 0.04, 0.05) });
  }
  const tx = thumbSide > 0 ? palm.x1 + 0.2 : palm.x0 - 0.2;
  block(P, { x0: tx - 0.32, x1: tx + 0.32, sb: fy - 0.75, st: fy - 0.42, d: 0.9, r: R(st, 0.16) }, st, { seed: 97, colW: 0.64, moss: 0.25 });
}

// the windows each moment is shown in (screen units)
const VIEWS = { stand: [-6.8, 6.8, 1.9, 7.0], kneel: [-10, 9.6, -3.9, 7.0] };
function paint(st, moment) {
  NEXT = 10;
  const P = new Pic(...VIEWS[moment]);
  if (moment === "stand") standing(P, st); else kneeling(P, st);
  occlude(P); rim(P); finish(P, 2);
  return P;
}
