// ---------- round 2: three Colossi from what it does and how it feels (the fight's sizes and places kept) ----------
// A · THE WARDEN: a guardian carved by a lost people - sandalled feet with toes, greaves cut in friezes, bronze fittings;
//   its light runs in the frieze's inlaid channels.
// B · THE OVERGROWTH: a titan asleep so long the forest took it - roots down its legs, shelf fungi that glow, ferns at its
//   feet, a beard of roots; its light is the fungi and the roots' nodes.
// C · THE GEODE: a shell of dark stone round a living crystal core - the shell cracked in plates and broken open in
//   places, crystal breaking out at heels, knees and knuckles; its light is the crystal itself.

// ---- the carving helpers (heights in units over a face) ----
function meanderD(x, s, x0, s0, c) {   // distance (units) to a square-spiral key pattern in cells c wide
  const fu = ((x - x0) / c) % 1, fv = ((s - s0) / c) % 1, u = fu < 0 ? fu + 1 : fu, v = fv < 0 ? fv + 1 : fv;
  const segs = [[0, 0.12, 1, 0.12], [0.12, 0.12, 0.12, 0.88], [0.12, 0.88, 0.88, 0.88], [0.88, 0.88, 0.88, 0.36], [0.88, 0.36, 0.38, 0.36], [0.38, 0.36, 0.38, 0.64], [0.38, 0.64, 0.64, 0.64]];
  let d = 9; for (const [a, b, e, f] of segs) { const dx = e - a, dy = f - b, L2 = dx * dx + dy * dy || 1e-6, t = clamp(((u - a) * dx + (v - b) * dy) / L2, 0, 1); d = Math.min(d, Math.hypot(u - a - dx * t, v - b - dy * t)); }
  return d * c;
}
const ridge = (d, w, hgt) => d < w ? hgt * (1 - (d / w) ** 2) : 0;
function rosette(x, s, cx, cs, R) {
  const dx = x - cx, ds = s - cs, r = Math.hypot(dx, ds), a = Math.atan2(ds, dx); if (r > R + 0.05) return 0;
  let h = ridge(Math.abs(r - R), 0.045, 0.05) + ridge(Math.abs(r - R * 0.62), 0.035, 0.035);
  const pet = R * 0.55 * (0.45 + 0.55 * Math.abs(Math.cos(a * 4))); if (r < pet) h += 0.05 * Math.sqrt(1 - r / pet);
  if (r < R * 0.14) h += 0.06;
  return h;
}

// ---- A · the Warden ----
const WARDEN = {
  key: "warden", name: "A · The Warden",
  stone: ramp("f1ebda", "dcd4bd", "bdb49b", "9a917a", "766f5d", "554f42", "37332b", "211f1a"),
  mossR: ramp("98b85a", "6f923c", "4f722b", "37531f", "243915", "15230c"),
  tint: hex("b9a77e"), moss: 0.55, chip: 0.06, relief: 1, gloss: 0.4,
  surf(x, s, c) { return (fbm(x * 0.9, s * 0.9, (c.part.seed || 1) * 7) - 0.5) * 0.06 + (vn(x * 26, s * 26, 9) - 0.5) * 0.004; },
  shade(info) {
    const p = info.part, { x, s } = info;
    if (p.inlay && info.face === 0) { const d = p.inlay(x, s); if (d < 0.03) { if (p.lit) { info.glow = TEAL; info.glowK = 0.5; return d < 0.012 ? TEALHI : TEAL; } return mixc(this.stone[6], TEAL, 0.12); } }
    if (p.eyeTest && info.face === 0) { const e = p.eyeTest(x, s); if (e) { if (p.glowEyes > 0 && e < 0.7) { info.glow = TEAL; info.glowK = 0.5 * p.glowEyes; return e < 0.35 ? TEALHI : TEAL; } info.val += 0.35; } }
    return shadeStone(this, info, -info.h * 2.5);
  },
};
function wardenStanding(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, big = -side;   // the big toe toward the middle
    block(P, { x0: cx - 1.85, x1: cx + 1.85, sb: 2.55, st: 2.8, d: 1.75, r: 0.1 }, st, { seed: 1, moss: 0.3 });   // the sandal's sole
    block(P, { x0: cx - 1.55, x1: cx + 1.55, sb: 2.78, st: 3.5, d: 1.3, r: 0.45, barrel: 0.7 }, st, { seed: 2, moss: 0.5 });   // the foot
    for (let i = 0; i < 5; i++) {   // the toes, the big one inside
      const k = big > 0 ? 4 - i : i, tx = cx + (k - 2) * 0.58 + (k === 0 ? -0.05 : 0), r = k === 0 ? 0.36 : 0.27 - k * 0.012;
      dome(P, tx + (k === 0 ? 0 : 0), 3.0 - (k === 0 ? 0 : k * 0.02), r, 0.26, st, { seed: 3 + i, moss: 0, carve: (x, s) => ridge(Math.hypot((x - tx) / (r * 0.6), (s - 3.07) / 0.1), 1, -0.012) });
    }
    tube(P, [[cx - 1.55, 3.12, 0.065], [cx - 0.6, 3.42, 0.07], [cx + 0.6, 3.42, 0.07], [cx + 1.55, 3.12, 0.065]], BRONZE, { seed: 9 });   // the strap
    tube(P, [[cx + big * 0.95, 3.2, 0.05], [cx + big * 0.6, 3.75, 0.055], [cx, 3.95, 0.055]], BRONZE, { seed: 10 });
    const x0 = cx - 1.4, x1 = cx + 1.4;
    const inlay = (x, s) => s > 4.95 && s < 5.55 ? meanderD(x, s, x0 + 0.22, 5.0, 0.52) : 9;
    block(P, { x0, x1, sb: 4.2, st: P.s1 + 1, d: 0, r: 0.32, open: true, barrel: 0.6 }, st, { seed: 11 + side, moss: 0.4, lit: open, litTop: 0, inlay,
      carve: (x, s) => ridge(Math.abs(x - (x0 + 0.17)), 0.05, 0.05) + ridge(Math.abs(x - (x1 - 0.17)), 0.05, 0.05) + ridge(Math.abs(s - 4.9), 0.04, 0.045) + ridge(Math.abs(s - 5.6), 0.04, 0.045)
        + (s > 4.95 && s < 5.55 && x > x0 + 0.22 && x < x1 - 0.22 ? -ridge(meanderD(x, s, x0 + 0.22, 5.0, 0.52), 0.035, 0.04) : 0) + rosette(x, s, cx, 6.45, 0.6) });
    // the anklet, its medallion carrying the sigil
    block(P, { x0: cx - 1.5, x1: cx + 1.5, sb: 3.85, st: 4.3, d: 0.2, r: 0.18, barrel: 0.8 }, BRONZE, { seed: 12, carve: (x, s) => ridge(Math.abs(s - 4.07), 0.03, -0.02) });
    const sig = { x: cx, s: 4.08, r: 0.3, lit: open };
    dome(P, cx, 4.08, 0.44, 0.44, BRONZE, { seed: 13, sigil: sig, k: 0.5, carve: (x, s) => sigilAt(sig, x, s) ? -0.03 : 0 });
    if (open) P.halo(cx, 4.1, 1.5, TEAL, 0.2);
  }
}
function wardenFaceCarve(x, s, top, bot) {
  const u = x / 1.35, v = (top - s) / (top - bot); let h = 0;
  for (const sx of [-0.42, 0.42]) {
    const du = (u - sx) / 0.3, dv = (v - 0.37) / 0.075, a = Math.abs(dv) - (1 - du * du);   // almond
    if (Math.abs(du) < 1) { if (a < 0) h -= 0.035; h += ridge(Math.abs(a), 0.25, 0.02); }
    const bv = 0.24 - 0.06 * (1 - ((u - sx) / 0.34) ** 2); if (Math.abs(u - sx) < 0.34) h += ridge(Math.abs(v - bv), 0.025, 0.035);   // the brows, arched
  }
  const nw = 0.05 + (v - 0.3) * 0.35; if (v > 0.3 && v < 0.64 && Math.abs(u) < nw) h += 0.08 * (1 - Math.abs(u) / nw) * (0.4 + (v - 0.3) * 1.8);
  if (v > 0.6 && v < 0.67) for (const sx of [-0.1, 0.1]) h -= ridge(Math.hypot((u - sx) / 0.05, (v - 0.64) / 0.02), 1, 0.03);
  const lw = 0.26 * (1 - ((v - 0.79) / 0.07) ** 2); if (Math.abs(v - 0.79) < 0.07 && Math.abs(u) < lw) h += 0.035 - (Math.abs(v - 0.79) < 0.008 ? 0.05 : 0);
  h += 0.04 * Math.exp(-(u * u) / 0.05 - ((v - 0.93) ** 2) / 0.004);   // the chin
  return h;
}
function wardenKneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X;
    block(P, { x0: cx - 1.5, x1: cx + 1.5, sb: 0.8, st: 1.95, d: 0.75, r: 0.4 }, st, { seed: 21 + side, moss: 0.5 });
    dome(P, cx, 1.5, 0.82, 0.58, st, { seed: 23, moss: 0.4 });   // the kneecap
    block(P, { x0: cx - 1.45, x1: cx + 1.45, sb: 2.15, st: P.s1 + 1, d: 0, r: 0.3, open: true, barrel: 0.6 }, st, { seed: 25 + side, moss: 0.3 });
    // the pleated kilt over the thigh, its hem bordered
    block(P, { x0: cx - 1.65, x1: cx + 1.65, sb: 3.05, st: 4.85, d: 0, r: 0.12, open: true, barrel: 0.5 }, st, { seed: 27, moss: 0.3,
      carve: (x, s) => Math.abs(Math.sin((x - cx) * Math.PI / 0.24)) * 0.03 - (s < 3.25 ? 0.03 : 0) + ridge(Math.abs(s - 3.27), 0.03, 0.04) });
  }
  // the torso, carved in scales
  block(P, { x0: -5.3, x1: 5.3, sb: 5.3, st: P.s1 + 1, d: 0, r: 0.35, open: true }, st, { seed: 31, moss: 0.35,
    carve: (x, s) => { const row = Math.floor((s - 5.3) / 0.34), off = row % 2 ? 0.27 : 0, fu = (((x + off) / 0.54) % 1 + 1) % 1, fv = ((s - 5.3) / 0.34) % 1, d = Math.hypot(fu - 0.5, (fv + 0.1) * 1.4); return d < 0.55 ? 0.035 * (1 - d / 0.55) - ridge(Math.abs(d - 0.53), 0.06, 0.02) : 0; } });
  const face = { top: 4.82, bot: 2.85 };
  // the headdress's lappets either side of the face
  for (const side of [-1, 1]) block(P, { x0: side < 0 ? -2.1 : 1.3, x1: side < 0 ? -1.3 : 2.1, sb: 3.05, st: 4.85, d: 0, r: 0.14, open: true }, st, { seed: 41 + side, moss: 0.2,
    carve: (x, s) => (Math.floor((s - 3.05) / 0.16) % 2 ? 0.025 : 0) + ridge(Math.abs(s - 3.1), 0.04, 0.03) });
  const eyeTest = (x, s) => { const u = x / 1.35, v = (face.top - s) / (face.top - face.bot); for (const sx of [-0.42, 0.42]) { const du = (u - sx) / 0.3, dv = (v - 0.37) / 0.075; if (Math.abs(du) < 1 && Math.abs(dv) < 1 - du * du) return Math.hypot(du, dv * 1.6); } return 0; };
  block(P, { x0: -1.35, x1: 1.35, sb: face.bot, st: face.top + 0.05, d: 0, r: 0.2, open: true, barrel: 0.7 }, st, { seed: 51, calm: 0.4, moss: 0.15, glowEyes: eyes, eyeTest, carve: (x, s) => wardenFaceCarve(x, s, face.top, face.bot) });
  // the belt: a frieze of medallions, a bronze clasp
  block(P, { x0: -6.2, x1: 6.2, sb: 4.8, st: 5.45, d: 0.4, r: 0.22 }, st, { seed: 61, moss: 0.5,
    carve: (x, s) => s > 5.45 ? 0 : (rosette(x, s, Math.round(x / 0.9) * 0.9, 5.12, 0.24) * 0.8 + ridge(Math.abs(s - 4.88), 0.03, 0.03) + ridge(Math.abs(s - 5.37), 0.03, 0.03)) });
  block(P, { x0: -0.75, x1: 0.75, sb: 4.72, st: 5.52, d: 0.45, r: 0.2, barrel: 0.8 }, BRONZE, { seed: 62, carve: (x, s) => rosette(x, s, 0, 5.12, 0.3) });
  // the arms: fluted forearms, bronze cuffs, the hands
  for (const [fx, fy] of [FIST_L, FIST_R]) {
    block(P, { x0: fx - 1.05, x1: fx + 1.05, sb: fy + 1.5, st: P.s1 + 1, d: 0, r: 0.3, open: true, barrel: 0.7 }, st, { seed: 71, moss: 0.3, carve: (x) => Math.abs(Math.sin((x - fx) * Math.PI / 0.35)) * 0.025 });
    block(P, { x0: fx - 1.15, x1: fx + 1.15, sb: fy + 1.45, st: fy + 1.95, d: 0.2, r: 0.18, barrel: 0.8 }, BRONZE, { seed: 72, carve: (x, s) => ridge(Math.abs(s - (fy + 1.7)), 0.03, -0.02) });
  }
  fistClosed(P, st, FIST_L[0], FIST_L[1], 1);
  palmOpen(P, st, FIST_R[0], FIST_R[1], 1);
}

// ---- B · the Overgrowth ----
const MOSSY = { ...HEWN, key: "overgrowth", name: "B · The Overgrowth", moss: 1.25, tint: hex("7f8f68") };
function overgrowthStanding(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, seed = side > 0 ? 3 : 2;
    const foot = { x0: cx - 1.75, x1: cx + 1.75, sb: 2.6, st: 3.7, d: 1.6, r: 0.35, barrel: 0.6 };
    const sig = { x: cx, s: 3.15, r: 0.33, lit: open };
    block(P, foot, st, { seed, sigil: sig, carve: sigilCarve(sig), lit: open, litTop: 3.6 });
    block(P, { x0: cx - 1.4, x1: cx + 1.4, sb: 3.9, st: P.s1 + 1, d: 0, r: 0.3, open: true, barrel: 0.6 }, st, { seed: seed + 10, courses: true, moss: 0.8 });
    // fungus shelves on the leg's sides
    for (let i = 0; i < 3; i++) { const fs = 4.6 + i * 0.75 + hash(i, side, 4) * 0.3, fxx = cx + (i % 2 ? 1 : -1) * 1.25; dome(P, fxx, fs, 0.42 - i * 0.05, 0.16, FUNGUS, { seed: 50 + i, lit: open, k: 0.6 }); }
    // roots: down from out of sight, over the leg and the foot, onto the floor
    for (let k = 0; k < 5; k++) {
      const x0 = cx + (k - 2) * 0.55 + (hash(k, seed, 7) - 0.5) * 0.3, end = 2.35 + hash(k, seed, 8) * 0.3;
      const T = rootPath(x0, P.s1 + 0.4, 3.7, k * 13 + seed, 0.24, 0.12, 0.35);
      const out = cx + (k - 2) * 1.0; T.push([lerp(x0, out, 0.5), 3.05, 0.09], [out, end, 0.07]);
      tube(P, T, ROOT, { seed: 60 + k, node: k * 1.7, lit: open });
    }
    for (let k = 0; k < 3; k++) fern(P, cx + side * 1.6 + (k - 1) * 0.25, 2.6, Math.PI / 2 + side * (0.5 + k * 0.25), 0.9 + k * 0.15, k + seed);
    if (open) P.halo(cx, 3.2, 1.7, TEAL, 0.18);
  }
}
const lerp = (a, b, t) => a + (b - a) * t;
function overgrowthKneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, seed = side > 0 ? 3 : 2;
    block(P, { x0: cx - 1.5, x1: cx + 1.5, sb: 0.8, st: 1.95, d: 0.75, r: 0.42, barrel: 0.6 }, st, { seed: seed + 20 });
    block(P, { x0: cx - 1.45, x1: cx + 1.45, sb: 2.45, st: P.s1 + 1, d: 0, r: 0.3, open: true, barrel: 0.6 }, st, { seed: seed + 30, courses: true, moss: 0.7 });
    for (let k = 0; k < 4; k++) { const x0 = cx + (k - 1.5) * 0.65; const T = rootPath(x0, 4.9, 1.0, k * 7 + seed, 0.2, 0.1, 0.3); T.push([x0 + (k - 1.5) * 0.5, 0.75, 0.06]); tube(P, T, ROOT, { seed: 70 + k, node: k * 2.1 }); }
    dome(P, cx + side * 1.3, 3.6, 0.38, 0.14, FUNGUS, { seed: 55, k: 0.6 });
  }
  block(P, { x0: -5.3, x1: 5.3, sb: 5.3, st: P.s1 + 1, d: 0, r: 0.35, open: true, barrel: 0.5 }, st, { seed: 41, courses: true, moss: 0.7 });
  for (let k = 0; k < 4; k++) { const x0 = -3.9 + k * 2.6 + hash(k, 4, 9) * 0.4; tube(P, rootPath(x0, P.s1 + 0.3, 5.5, k * 5 + 1, 0.2, 0.11, 0.3), ROOT, { seed: 80 + k, node: k }); }
  const face = { top: 4.85, bot: 2.85 };
  const F = { brow: 0.08, sock: 0.12, nose: 0.12, mouth: 0.06, cheeks: 0.03 };
  block(P, { x0: -1.35, x1: 1.35, sb: face.bot, st: face.top + 0.05, d: 0, r: 0.25, open: true, barrel: 0.6 }, st, { seed: 51, calm: 0.35, moss: 0.6, carve: (x, s) => faceCarve(F, x, s, 0, face.top, face.bot), eyes, face });
  // a beard of roots from under the mouth
  for (let k = 0; k < 7; k++) { const x0 = -0.75 + k * 0.25; tube(P, [[x0, 3.15, 0.06], [x0 + Math.sin(k) * 0.08, 2.6, 0.055], [x0 + Math.sin(k * 2) * 0.12, 2.0 - hash(k, 2, 3) * 0.6, 0.035]], ROOT, { seed: 90 + k }); }
  // the belt: three roots braided round the hips over a stone band
  block(P, { x0: -6.2, x1: 6.2, sb: 4.8, st: 5.45, d: 0.4, r: 0.25 }, st, { seed: 61, moss: 1 });
  for (let k = 0; k < 3; k++) { const T = []; for (let i = 0; i <= 40; i++) { const x = -6.3 + i * 12.6 / 40; T.push([x, 5.12 + Math.sin(x * 2.2 + k * 2.09) * 0.2, 0.12]); } tube(P, T, ROOT, { seed: 95 + k, node: k * 3 }); }
  for (const [fx, fy] of [FIST_L, FIST_R]) {
    block(P, { x0: fx - 1.05, x1: fx + 1.05, sb: fy + 1.5, st: P.s1 + 1, d: 0, r: 0.3, open: true, barrel: 0.6 }, st, { seed: 71, courses: true, moss: 0.6 });
    for (let k = 0; k < 2; k++) tube(P, rootPath(fx - 0.5 + k, P.s1 + 0.3, fy + 1.0, k * 3 + 11, 0.11, 0.07, 0.3), ROOT, { seed: 100 + k, node: k });
  }
  fistClosed(P, st, FIST_L[0], FIST_L[1], 1);
  palmOpen(P, st, FIST_R[0], FIST_R[1], 1);
  fern(P, FIST_R[0] - 1.6, FIST_R[1] - 0.2, Math.PI * 0.8, 0.8, 7); fern(P, FIST_L[0] + 1.6, FIST_L[1] - 0.8, Math.PI * 0.2, 0.7, 8);
}

// ---- C · the Geode ----
const SHELL = {
  key: "geode", name: "C · The Geode",
  stone: ramp("a39e98", "84807b", "66625e", "4c4946", "373533", "262423", "171615", "0d0c0c"),
  mossR: ramp("8fb35a", "68893c", "4a672b", "33491f", "223014", "141c0b"),
  tint: hex("5a4d44"), moss: 0.35, chip: 0.12, relief: 1.2, gloss: 0.5,
  inBreak(p, x, s) { if (!p.breaks) return 9; let best = 9; for (const b of p.breaks) { const d = Math.hypot((x - b[0]) / b[2], (s - b[1]) / (b[3] || b[2])) + (vn(x * 6, s * 6, 88) - 0.5) * 0.45; best = Math.min(best, d); } return best; },
  surf(x, s, c) {
    const p = c.part, seed = (p.seed || 1) * 7, f = cell(x * 1.6, s * 1.6, seed), tx = (hash(f.i, f.j, seed + 5) - 0.5) * 0.12, ts = (hash(f.i, f.j, seed + 6) - 0.5) * 0.12;
    let h = (x * 1.6 - f.cx) * tx + (s * 1.6 - f.cy) * ts + (fbm(x * 1.2, s * 1.2, seed) - 0.5) * 0.08;
    const b = this.inBreak(p, x, s); if (b < 1) h -= 0.1; else if (b < 1.18) h += 0.03;   // a lip round each break
    return h;
  },
  shade(info) {
    const p = info.part, { x, s } = info, b = this.inBreak(p, x, s);
    if (b < 1) return crystalBed(info, p.lit);
    // the plates' seams: dark, or lit near a break when the piece is open
    const f = cell(x * 1.6, s * 1.6, (p.seed || 1) * 7 + 50), f2d = Math.hypot(x * 1.6 - f.cx, s * 1.6 - f.cy);
    const e = 1.4 / G, g = cell((x + e) * 1.6, s * 1.6, (p.seed || 1) * 7 + 50), g2 = cell(x * 1.6, (s + e) * 1.6, (p.seed || 1) * 7 + 50);
    if (g.i !== f.i || g.j !== f.j || g2.i !== f.i || g2.j !== f.j) { if (p.lit && b < 2.4) { info.glow = TEAL; info.glowK = 0.45; return TEAL; } return this.stone[7]; }
    if (b < 1.18) { info.val -= 0.12; }
    return shadeStone(this, info, -info.h * 3);
  },
};
function geodeStanding(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, seed = side > 0 ? 3 : 2;
    const sig = { x: cx, s: 3.15, r: 0.33, lit: open };
    cluster(P, cx - side * 1.6, 3.5, 5, 1.45, Math.PI / 2 + side * 0.55, 1.1, seed, CRYSTAL, { lit: open });   // at the heel, behind
    block(P, { x0: cx - 1.75, x1: cx + 1.75, sb: 2.6, st: 3.7, d: 1.6, r: 0.18 }, st, { seed, sigil: sig, carve: sigilCarve(sig), lit: open, breaks: [[cx + side * 1.1, 3.3, 0.35, 0.22]] });
    block(P, { x0: cx - 1.4, x1: cx + 1.4, sb: 3.9, st: P.s1 + 1, d: 0, r: 0.22, open: true }, st, { seed: seed + 10, lit: open, breaks: [[cx - side * 0.55, 5.6, 0.5, 0.75], [cx + side * 0.7, 4.35, 0.32, 0.25], [cx + 0.2, 6.75, 0.35, 0.3]] });
    cluster(P, cx + side * 1.25, 4.2, 3, 0.75, Math.PI / 2 + side * 0.9, 0.7, seed + 5, CRYSTAL, { lit: open });
    if (open) P.halo(cx, 3.6, 2.0, TEAL, 0.24);
  }
}
function geodeKneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, seed = side > 0 ? 3 : 2;
    block(P, { x0: cx - 1.5, x1: cx + 1.5, sb: 0.8, st: 1.95, d: 0.75, r: 0.32 }, st, { seed: seed + 20, breaks: [[cx, 1.4, 0.5, 0.35]] });
    block(P, { x0: cx - 1.45, x1: cx + 1.45, sb: 2.45, st: P.s1 + 1, d: 0, r: 0.24, open: true }, st, { seed: seed + 30, breaks: [[cx + side * 0.5, 3.4, 0.45, 0.5]] });
    cluster(P, cx - side * 0.5, 1.75, 5, 1.3, Math.PI / 2 - side * 0.25, 1.0, seed + 9, CRYSTAL);
  }
  block(P, { x0: -5.3, x1: 5.3, sb: 5.3, st: P.s1 + 1, d: 0, r: 0.3, open: true }, st, { seed: 41, breaks: [[-3.2, 6.2, 0.9, 0.6], [2.6, 5.9, 0.6, 0.45], [0.4, 6.8, 0.5, 0.3]] });
  const face = { top: 4.85, bot: 2.85 };
  const F = { brow: 0.1, sock: 0.13, nose: 0.12, mouth: 0.06 };
  block(P, { x0: -1.35, x1: 1.35, sb: face.bot, st: face.top + 0.05, d: 0, r: 0.12, open: true }, st, { seed: 51, calm: 0.3, carve: (x, s) => faceCarve(F, x, s, 0, face.top, face.bot), eyes, face, breaks: [[0.9, 3.15, 0.28, 0.3]] });
  // crystal eyes: a prism in each socket
  for (const sx of [-0.42, 0.42]) crystal(P, sx * 1.35 - 0.12, face.top - 0.34 * 2 - 0.02, 0.15, 0.32, 0.1, CRYSTAL, { lit: true });
  block(P, { x0: -6.2, x1: 6.2, sb: 4.8, st: 5.45, d: 0.4, r: 0.2 }, st, { seed: 61, breaks: [[-4.4, 5.1, 0.35, 0.22], [3.7, 5.15, 0.3, 0.2]] });
  for (const [fx, fy] of [FIST_L, FIST_R]) block(P, { x0: fx - 1.05, x1: fx + 1.05, sb: fy + 1.5, st: P.s1 + 1, d: 0, r: 0.26, open: true }, st, { seed: 71 + fx, breaks: [[fx + 0.3, fy + 3.2, 0.4, 0.6]] });
  fistClosed(P, st, FIST_L[0], FIST_L[1], 1);
  cluster(P, FIST_L[0] - 0.1, FIST_L[1] + 0.6, 5, 1.15, Math.PI / 2, 1.3, 21, CRYSTAL);   // out of the knuckles
  palmOpen(P, st, FIST_R[0], FIST_R[1], 1);
}

const DESIGNS2 = [
  { st: WARDEN, stand: wardenStanding, kneel: wardenKneeling, blurb: "A guardian carved by a lost people. Sandalled feet with toes and bronze straps, the sigil on a bronze anklet's medallion; greaves cut in friezes (a key pattern, a rosette), a pleated kilt over the thighs, a torso carved in scales, a frieze belt with a bronze clasp; the face a calm mask between the headdress's lappets, almond eyes. Its light runs in the frieze's inlaid channels." },
  { st: MOSSY, stand: overgrowthStanding, kneel: overgrowthKneeling, blurb: "A titan asleep so long the forest took it. Roots pour down its legs and arms onto the floor, shelf fungi grow from its sides, ferns at its feet, three roots braided round its hips, a beard of roots under the face. Its light is the fungi's gills and the glowing nodes along the roots." },
  { st: SHELL, stand: geodeStanding, kneel: geodeKneeling, blurb: "A shell of dark stone round a living crystal core. The shell is cracked in plates and broken open in places; teal crystal shows through every break and bursts out at the heels, knees and knuckles; the eyes are crystal. Its light is the crystal itself, and an open foot's seams run with it. As it wears, more shell would fall away." },
];
function paint2(d, moment) {
  NEXT = 10;
  const P = new Pic(...VIEWS[moment]);
  if (moment === "stand") d.stand(P, d.st); else d.kneel(P, d.st);
  occlude(P); rim(P); finish(P, 2);
  return P;
}
