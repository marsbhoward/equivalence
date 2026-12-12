// ---------- round 3: three silhouettes, all in round 1's Hewn granite (the user's pick), moss as drawn ----------
// The fight fixes only where the feet and fists are and how big; everything else is free.
// A · THE GIANT: a body - thick tapering calves, ankle bones, broad feet with toes; kneeling, round thighs and knees,
//   a barrel chest and belly, the head BOWED low in front of the hips, heavy arms, a real fist and a real hand.
// B · THE KNIGHT: armour carved in stone - tapered greaves with a ridge, sabatons of overlapping lames to a point; kneeling,
//   winged knee cops, tassets over the thighs, a ridged breastplate, a bowed great helm with a visor slit, flared gauntlets.
// C · THE CRAG: no body at all - boulders stacked into legs (one bigger than the other), slab feet with stone claws;
//   kneeling, a mountain of a torso with jagged peaks, a boulder head with a cave for a mouth, arms of linked boulders.

const FLESH = { ...HEWN, key: "giant", name: "A · The Giant", round: true, chip: 0.03 };
const ARMOUR = { ...HEWN, key: "knight", name: "B · The Knight", chip: 0.02,
  shade(info) {
    const p = info.part;
    if (p.slit) { const e = p.slit(info.x, info.s); if (e) { if (p.slitLit) { info.glow = TEAL; info.glowK = 0.55; return e > 0.6 ? TEALHI : TEAL; } info.val += 0.4; } }
    return HEWN.shade.call(this, info);
  } };
const CRAG = { ...HEWN, key: "crag", name: "C · The Crag", moss: 1.15, chip: 0.08 };
const UP = { upMoss: true };

// ---- A · the Giant ----
function giantStanding(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, big = -side, seed = side > 0 ? 3 : 2;
    solid(P, [cx - 1.9, cx + 1.9, 3.7, P.s1 + 1], (x, s) => sminAll(0.35,
      sdCaps(x, s, cx + 0.12 * side, 8.6, 1.42, cx - 0.05 * side, 6.05, 1.62), sdCaps(x, s, cx - 0.05 * side, 6.05, 1.62, cx + 0.04 * side, 4.25, 0.95),
      sdEll(x, s, cx - 0.93, 4.22, 0.3, 0.34), sdEll(x, s, cx + 0.93, 4.32, 0.27, 0.3)), st, { ...UP, seed: seed + 10, moss: 0.6 }, 0.45, cyl(cx, 1.75, 0.75));
    const sig = { x: cx + big * 0.1, s: 3.62, r: 0.28, lit: open };
    solid(P, [cx - 2, cx + 2, 2.6, 4.6], (x, s) => sminAll(0.5, sdEll(x, s, cx, 3.2, 1.8, 0.55), sdEll(x, s, cx + big * 0.12, 3.75, 1.2, 0.62)), st,
      { ...UP, seed, sigil: sig, carve: sigilCarve(sig), lit: open, litTop: 4.0 }, 0.9);
    for (let k = 0; k < 5; k++) {   // the toes, the big one toward the middle
      const j = big > 0 ? 4 - k : k, tx = cx + (j - 2) * 0.6 + (j === 0 ? -0.06 : 0) * big, r = j === 0 ? 0.38 : 0.3 - j * 0.015, ts = 2.88 + j * 0.03;
      solid(P, [tx - r, tx + r, ts - 0.32, ts + 0.32], (x, s) => sdEll(x, s, tx, ts, r, 0.31), st, { seed: 30 + k, moss: 0, carve: (x, s) => sdEll(x, s, tx, ts - 0.08, r * 0.55, 0.12) < 0 ? 0.012 : 0 }, 0.22);
    }
    if (open) P.halo(cx, 3.4, 1.8, TEAL, 0.22);
  }
}
function giantKneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X;
    solid(P, [cx - 2.2, cx + 2.2, 1.0, 6.8], (x, s) => sdCaps(x, s, cx * 0.82, 6.0, 1.85, cx, 2.2, 1.45), st, { ...UP, seed: 20 + side, moss: 0.4 }, 0.5, cyl(cx * 0.9, 2.0, 0.8));
    solid(P, [cx - 1.6, cx + 1.6, 0.6, 2.5], (x, s) => sdEll(x, s, cx, 1.5, 1.5, 0.85), st, { ...UP, seed: 22 + side, moss: 0.5 }, 0.85);
  }
  solid(P, [-6, 6, 4.3, P.s1 + 1], (x, s) => sminAll(0.9, sdEll(x, s, 0, 8.1, 5.5, 2.7), sdEll(x, s, 0, 5.85, 4.35, 1.45)), st, { ...UP, seed: 41, moss: 0.4 }, 2.2,
    (x, s) => 0.1 * Math.exp(-((Math.abs(x) - 2.2) ** 2) / 2 - ((s - 7.3) ** 2) / 0.6) - 0.06 * Math.exp(-(x * x) / 0.05 - ((s - 7) ** 2) / 1.5));   // the chest, its middle line
  const T = []; for (let i = 0; i <= 24; i++) { const x = -4.4 + i * 8.8 / 24; T.push([x, 5.05 - 0.22 * Math.cos(x / 4.4 * Math.PI / 2), 0.2]); }
  tube(P, T, st, { seed: 61, moss: 0.5 });   // the belt, a band of stone
  // the head bowed low, the crown toward us, the eyes under the brow
  const face = { top: 4.95, bot: 2.85 };
  const F = { brow: 0.09, sock: 0.1, nose: 0.1, mouth: 0.04, round: true, cheeks: 0.04 };
  solid(P, [-1.9, 1.9, 2.3, 5.3], (x, s) => sminAll(0.3, sdEll(x, s, 0, 3.75, 1.75, 1.4), sdEll(x, s, 0, 4.7, 1.35, 0.5)), st, { ...UP, seed: 51, calm: 0.35, moss: 0.25, eyes, face, carve: (x, s) => faceCarve(F, x, s, 0, face.top, face.bot) }, 1.15);
  const C = []; for (let i = 0; i <= 14; i++) { const a = Math.PI * (0.15 + 0.7 * i / 14); C.push([Math.cos(a) * 1.5, 4.3 + Math.sin(a) * 0.65, 0.09]); }
  tube(P, C, BRONZE, { seed: 52 });   // a circlet
  for (const [fx, fy] of [FIST_L, FIST_R]) solid(P, [fx - 1.5, fx + 1.5, fy + 1.0, P.s1 + 1], (x, s) => sdCaps(x, s, fx * 0.92, 8.4, 1.35, fx, fy + 1.55, 1.0), st, { ...UP, seed: 71, moss: 0.35 }, 0.45, cyl(fx, 1.4, 0.6));
  // a fist: the knuckles' mass, four curled fingers in front, the thumb across
  { const [fx, fy] = FIST_L;
    solid(P, [fx - 1.6, fx + 1.6, fy - 0.6, fy + 1.3], (x, s) => sdEll(x, s, fx, fy + 0.35, 1.5, 0.85), st, { ...UP, seed: 81, moss: 0.45 }, 0.85);
    for (let k = 0; k < 4; k++) { const tx = fx - 1.05 + k * 0.62; solid(P, [tx - 0.36, tx + 0.36, fy - 0.95, fy + 0.25], (x, s) => sdEll(x, s, tx, fy - 0.35, 0.33, 0.55), st, { seed: 83 + k, moss: 0 }, 0.3); }
    solid(P, [fx - 0.2, fx + 1.8, fy - 0.9, fy + 0.2], (x, s) => sdCaps(x, s, fx + 1.45, fy + 0.0, 0.34, fx + 0.35, fy - 0.55, 0.27), st, { seed: 88, moss: 0 }, 0.3); }
  // an open hand palm up, the fingers toward us, the thumb out; the mark in the palm
  { const [fx, fy] = FIST_R;
    solid(P, [fx - 1.6, fx + 1.6, fy - 0.3, fy + 1.4], (x, s) => sdEll(x, s, fx, fy + 0.55, 1.45, 0.78), st, { seed: 91, moss: 0.3, markAny: true, mark: { x: fx, s: fy + 0.6 } }, 0.35,
      (x, s) => -0.08 * Math.exp(-((x - fx) ** 2 + (s - fy - 0.6) ** 2) / 0.35));
    const lens = [1.05, 1.25, 1.2, 0.95];
    for (let k = 0; k < 4; k++) { const tx = fx - 1.0 + k * 0.66, len = lens[k]; solid(P, [tx - 0.35, tx + 0.35, fy - 0.2 - len - 0.3, fy + 0.2], (x, s) => sdCaps(x, s, tx, fy - 0.05, 0.29, tx + (k - 1.5) * 0.08, fy - 0.1 - len, 0.22), st, { seed: 92 + k, moss: 0.1 }, 0.25); }
    solid(P, [fx + 0.8, fx + 2.4, fy - 0.8, fy + 0.6], (x, s) => sdCaps(x, s, fx + 1.2, fy + 0.25, 0.33, fx + 2.05, fy - 0.45, 0.25), st, { seed: 97, moss: 0.1 }, 0.25); }
}

// ---- B · the Knight ----
const cyl = (cx, hw, k = 0.45) => (x) => k * (1 - ((x - cx) / hw) ** 2);
function knightStanding(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, seed = side > 0 ? 3 : 2;
    const greave = [[cx - 1.45, 8.2], [cx + 1.45, 8.2], [cx + 1.06, 4.55], [cx + 1.32, 4.12], [cx - 1.32, 4.12], [cx - 1.06, 4.55]];
    solid(P, [cx - 1.5, cx + 1.5, 4.0, P.s1 + 1], (x, s) => sdPoly(x, s, greave), st, { ...UP, seed: seed + 10, moss: 0.3,
      carve: (x, s) => ridge(Math.abs(x - cx), 0.07, 0.06) + ridge(Math.abs(s - 4.6), 0.04, 0.035) }, 0.15, cyl(cx, 1.6));
    for (let k = 0; k < 4; k++) {   // the sabaton: lames stepping down to the pointed toe
      const top = 4.28 - k * 0.36, w = 1.55 - k * 0.1, bot = top - 0.46;
      const poly = k < 3 ? [[cx - w, top], [cx + w, top], [cx + w, bot + 0.06], [cx, bot - 0.06], [cx - w, bot + 0.06]] : [[cx - w, top], [cx + w, top], [cx + w * 0.75, 2.95], [cx, 2.5], [cx - w * 0.75, 2.95]];
      const sig = k === 3 ? { x: cx, s: 3.2, r: 0.26, lit: open } : null;
      solid(P, [cx - w - 0.1, cx + w + 0.1, 2.4, top + 0.1], (x, s) => sdPoly(x, s, poly), st, { ...UP, seed: 20 + k, moss: k === 0 ? 0.6 : 0.2, sigil: sig, carve: sig ? sigilCarve(sig) : null, lit: open && k === 3, litTop: 3.6 }, 0.14, cyl(cx, w + 0.2, 0.3));
      for (const rx of [-1, 1]) dome(P, cx + rx * (w - 0.18), top - 0.2, 0.07, 0.07, BRONZE, { seed: 40 + k });
    }
    if (open) P.halo(cx, 3.3, 1.7, TEAL, 0.22);
  }
}
function knightKneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X;
    solid(P, [cx - 1.6, cx + 1.6, 2.0, 5.4], (x, s) => sdPoly(x, s, [[cx - 1.5, 5.3], [cx + 1.5, 5.3], [cx + 1.25, 2.15], [cx - 1.25, 2.15]]), st, { ...UP, seed: 20 + side }, 0.15, cyl(cx, 1.5));
    block(P, { x0: cx - 1.3, x1: cx + 1.3, sb: 0.8, st: 1.6, d: 0.6, r: 0.15 }, st, { seed: 23, moss: 0.6 });   // the shin's front, on the floor
    for (const w of [-1, 1]) solid(P, [cx - 1.8, cx + 1.8, 1.0, 2.1], (x, s) => sdPoly(x, s, [[cx + w * 0.75, 1.95], [cx + w * 1.7, 1.55], [cx + w * 0.8, 1.1]]), st, { seed: 25, moss: 0.2 }, 0.1, cyl(cx + w * 1.2, 0.6, 0.1));
    solid(P, [cx - 1.1, cx + 1.1, 0.6, 2.7], (x, s) => sdPoly(x, s, [[cx, 2.6], [cx + 1.0, 1.6], [cx, 0.7], [cx - 1.0, 1.6]]), st, { ...UP, seed: 26, moss: 0.3, carve: (x) => ridge(Math.abs(x - cx), 0.05, 0.05) }, 0.12, cyl(cx, 1.0, 0.2));
    for (let k = 0; k < 3; k++) {   // the tassets: lames hanging from the waist
      const top = 4.9 - k * 0.48, w = 1.65 - k * 0.06;
      solid(P, [cx - w, cx + w, top - 0.62, top + 0.05], (x, s) => sdPoly(x, s, [[cx - w, top], [cx + w, top], [cx + w * 0.95, top - 0.6], [cx - w * 0.95, top - 0.6]]), st, { ...UP, seed: 30 + k, moss: 0.25 }, 0.1, cyl(cx, w + 0.3, 0.16));
    }
  }
  const bp = [[-5.4, 7.8], [5.4, 7.8], [4.7, 5.95], [3.7, 5.3], [-3.7, 5.3], [-4.7, 5.95]];
  solid(P, [-5.5, 5.5, 5.1, P.s1 + 1], (x, s) => sdPoly(x, s, bp), st, { ...UP, seed: 41, moss: 0.3, carve: (x, s) => ridge(Math.abs(x), 0.08, 0.07) + ridge(Math.abs(s - (5.5 + Math.abs(x) * 0.12)), 0.04, 0.04) }, 0.2, (x) => 0.3 * (1 - (x / 5.4) ** 2));
  for (let k = 0; k < 2; k++) { const top = 5.4 - k * 0.3; solid(P, [-4.2, 4.2, top - 0.4, top + 0.05], (x, s) => sdPoly(x, s, [[-3.9 + k * 0.2, top], [3.9 - k * 0.2, top], [3.8 - k * 0.2, top - 0.34], [0, top - 0.42], [-3.8 + k * 0.2, top - 0.34]]), st, { ...UP, seed: 45 + k, moss: 0.3 }, 0.1, (x) => 0.2 * (1 - (x / 4) ** 2)); }
  // the great helm, bowed: a visor slit the eyes light, breaths below it, a crest ridge
  const helm = [[-1.5, 5.0], [1.5, 5.0], [1.6, 3.45], [0.95, 2.8], [-0.95, 2.8], [-1.6, 3.45]];
  const slit = (x, s) => Math.abs(s - 3.95) < 0.07 && Math.abs(x) < 1.15 && Math.abs(x) > 0.08 ? (eyes > 0 && Math.abs(Math.abs(x) - 0.55) < 0.28 ? 1 : 0.3) : 0;
  solid(P, [-1.7, 1.7, 2.7, 5.1], (x, s) => sdPoly(x, s, helm), st, { ...UP, seed: 51, calm: 0.4, moss: 0.25, slit: (x, s) => slit(x, s), slitLit: eyes > 0,
    carve: (x, s) => ridge(Math.abs(x), 0.06, 0.07) * (s > 4.05 ? 1 : 0.5) - (Math.abs(s - 3.95) < 0.07 && Math.abs(x) < 1.15 ? 0.06 : 0) - ((s > 3.25 && s < 3.7 && Math.abs(x) > 0.3 && Math.abs(x) < 1.0 && Math.abs(((Math.abs(x) - 0.3) / 0.14) % 1 - 0.5) < 0.18 && Math.abs((s - 3.47) / 0.18) < 1) ? 0.04 : 0) },
    0.15, (x) => 0.32 * (1 - (x / 1.6) ** 2));
  for (const [fx, fy] of [FIST_L, FIST_R]) {
    solid(P, [fx - 1.3, fx + 1.3, fy + 1.8, P.s1 + 1], (x, s) => sdPoly(x, s, [[fx - 1.15, 7.6], [fx + 1.15, 7.6], [fx + 0.95, fy + 1.9], [fx - 0.95, fy + 1.9]]), st, { ...UP, seed: 71, moss: 0.25, carve: (x) => ridge(Math.abs(x - fx), 0.05, 0.05) }, 0.15, cyl(fx, 1.2));
    solid(P, [fx - 1.6, fx + 1.6, fy + 1.2, fy + 2.3], (x, s) => sdPoly(x, s, [[fx - 1.0, fy + 2.25], [fx + 1.0, fy + 2.25], [fx + 1.5, fy + 1.3], [fx - 1.5, fy + 1.3]]), st, { ...UP, seed: 72, moss: 0.3 }, 0.1, cyl(fx, 1.6, 0.2));   // the flared cuff
  }
  { const [fx, fy] = FIST_L;   // the gauntlet's fist: plated knuckles, finger lames
    solid(P, [fx - 1.55, fx + 1.55, fy - 0.95, fy + 1.4], (x, s) => sdPoly(x, s, [[fx - 1.45, fy + 1.3], [fx + 1.45, fy + 1.3], [fx + 1.5, fy - 0.6], [fx + 1.2, fy - 0.92], [fx - 1.2, fy - 0.92], [fx - 1.5, fy - 0.6]]), st, { ...UP, seed: 81, moss: 0.3,
      carve: (x, s) => ridge(Math.abs(s - (fy + 0.25)), 0.05, 0.06) + (s < fy + 0.2 ? Math.abs(Math.sin((s - fy) * Math.PI / 0.36)) * 0.03 : 0) }, 0.14, cyl(fx, 1.6, 0.25)); }
  palmOpen(P, st, FIST_R[0], FIST_R[1], 1);
}

// ---- C · the Crag ----
const lumpy = (k = 0.14) => (x, s) => (fbm(x * 1.6, s * 1.6, 5) - 0.5) * k;
function boulder(P, cx, cs, rx, rs, st, part, seed) {
  const sd = (x, s) => sdEll(x, s, cx, cs, rx, rs) + (vn(x * 2.2 + seed, s * 2.2, 99) - 0.5) * 0.28 * Math.min(rx, rs);
  return solid(P, [cx - rx * 1.2, cx + rx * 1.2, cs - rs * 1.2, cs + rs * 1.2], sd, st, { ...UP, seed, ...part }, Math.min(rx, rs) * 1.1, lumpy());
}
function cragStanding(P, st, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, g = side < 0 ? 1.1 : 0.95, seed = side > 0 ? 30 : 20;
    const stack = [[-0.1, 4.45, 1.35, 0.72], [0.15, 5.35, 1.5, 0.82], [-0.25, 6.4, 1.62, 0.95], [0.2, 7.6, 1.55, 1.0]];
    for (let i = stack.length - 1; i >= 0; i--) { const [dx, s, rx, rs] = stack[i]; boulder(P, cx + dx * side * g, s, rx * g, rs * g, st, { moss: 0.8 }, seed + i); }
    const sig = { x: cx, s: 3.25, r: 0.3, lit: open };
    boulder(P, cx, 3.35, 2.0 * g, 0.8, st, { sigil: sig, carve: sigilCarve(sig), lit: open, litTop: 4 }, seed + 9);
    for (let k = 0; k < 3; k++) { const x = cx + (k - 1) * 1.0 * g; solid(P, [x - 0.4, x + 0.4, 2.3, 3.2], (xx, s) => sdPoly(xx, s, [[x - 0.3, 3.05], [x + 0.3, 3.05], [x + 0.08 + (k - 1) * 0.12, 2.45]]), st, { seed: seed + 12 + k, moss: 0 }, 0.12); }
    if (open) P.halo(cx, 3.4, 1.9, TEAL, 0.22);
  }
}
function cragKneeling(P, st, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, g = side < 0 ? 1.1 : 0.95, seed = side > 0 ? 30 : 20;
    boulder(P, cx + side * 0.1, 3.9, 1.5 * g, 0.9, st, { moss: 0.7 }, seed + 1);
    boulder(P, cx - side * 0.15, 2.75, 1.45 * g, 0.75, st, { moss: 0.7 }, seed + 2);
    boulder(P, cx, 1.5, 1.65 * g, 0.88, st, { moss: 0.8 }, seed + 3);
  }
  // the torso: a mountain, its peaks jagged
  const pts = [[-5.7, 4.9]]; for (let i = 0; i <= 16; i++) { const x = -5.7 + i * 11.4 / 16; pts.push([x, 7.4 + Math.abs(Math.sin(i * 1.7)) * 0.9 + hash(i, 3, 7) * 0.4 - (i === 0 || i === 16 ? 1.6 : 0)]); } pts.push([5.7, 4.9]);
  solid(P, [-5.9, 5.9, 4.7, P.s1 + 1], (x, s) => sdPoly(x, s, pts) + (vn(x * 1.8, s * 1.8, 98) - 0.5) * 0.2, st, { ...UP, seed: 41, moss: 0.6 }, 0.9, lumpy(0.22));
  for (let k = 0; k < 9; k++) { const x = -5.2 + k * 1.3; boulder(P, x, 5.0 + Math.sin(k * 1.3) * 0.08, 0.62, 0.38, st, { moss: 0.9 }, 60 + k); }   // the belt of stones
  // the head: a boulder bowed, its mouth a cave, its eyes deep
  const face = { top: 4.9, bot: 2.85 };
  const F = { brow: 0.12, sock: 0.16, nose: 0.08, mouth: 0, round: true };
  boulder(P, 0, 3.9, 1.55, 1.15, st, { calm: 0.5, moss: 0.4, eyes, face, carve: (x, s) => faceCarve(F, x, s, 0, face.top, face.bot) - 0.12 * clamp(1 - Math.hypot(x / 0.55, (s - 3.15) / 0.22), 0, 1) }, 51);
  for (const [fx, fy] of [FIST_L, FIST_R]) for (let i = 0; i < 5; i++) { const t = i / 4, s = 7.4 + (fy + 1.5 - 7.4) * t; boulder(P, fx * (0.96 + 0.04 * t) + (i % 2 ? 0.15 : -0.15), s, 1.2 - t * 0.15, 0.85 - t * 0.1, st, { moss: 0.6 }, 71 + i); }
  { const [fx, fy] = FIST_L; [[0, 0.5, 1.2, 0.7], [-0.85, -0.25, 0.62, 0.55], [0, -0.45, 0.65, 0.55], [0.85, -0.3, 0.6, 0.55], [1.25, 0.35, 0.45, 0.5]].forEach(([dx, ds, rx, rs], i) => boulder(P, fx + dx, fy + ds, rx, rs, st, { moss: i ? 0.2 : 0.6 }, 80 + i)); }
  { const [fx, fy] = FIST_R; boulder(P, fx, fy + 0.6, 1.55, 0.75, st, { moss: 0.3, markAny: true, mark: { x: fx, s: fy + 0.6 } }, 90);
    for (let k = 0; k < 4; k++) boulder(P, fx - 1.0 + k * 0.66, fy - 0.55 - (k === 1 || k === 2 ? 0.12 : 0), 0.3, 0.5, st, { moss: 0.1 }, 91 + k);
    boulder(P, fx + 1.7, fy + 0.05, 0.42, 0.35, st, { moss: 0.1 }, 96); }
}

const DESIGNS3 = [
  { st: FLESH, stand: giantStanding, kneel: giantKneeling, blurb: "A body, carved: thick calves tapering to the ankle, ankle bones, broad feet with toes. Kneeling, round thighs and knees, a barrel chest and belly with a band of stone round it, the head bowed low in front of the hips (the eyes under the brow, a bronze circlet), heavy round arms, a real fist and a real open hand." },
  { st: ARMOUR, stand: knightStanding, kneel: knightKneeling, blurb: "Armour carved in stone: tapered greaves with a ridge down the front, sabatons of overlapping lames to a pointed toe, bronze rivets. Kneeling, winged knee cops, tassets over the thighs, a ridged breastplate and fauld, a bowed great helm whose visor slit is where the eyes light, flared gauntlet cuffs and a plated fist." },
  { st: CRAG, stand: cragStanding, kneel: cragKneeling, blurb: "No body at all: boulders stacked into legs, one leg bigger than the other, slab feet with stone claws. Kneeling, a mountain of a torso with jagged peaks, a belt of stones, a boulder head bowed with deep eyes and a cave for a mouth, arms of linked boulders, a fist that is a cluster of stones." },
];
function paint3(d, moment) {
  NEXT = 10;
  const P = new Pic(...VIEWS[moment]);
  if (moment === "stand") d.stand(P, d.st); else d.kneel(P, d.st);
  occlude(P); rim(P); finish(P, 2);
  return P;
}
