// ---------- round 6: the settled look (the Knight, more crystal, the Geode's dark stone, the seam vein) in its other
// moments: asleep as ruins, the wear in four tiers, the clench (mended, split), the swat's arm, the death and its ruins.
// One painting state, set before each picture: how dull the crystal is (asleep, dead), how much moss, the wear.
const S6 = { dull: 0, moss: 1, wear: 0 };
const grey = (c, k) => { const l = (c[0] + c[1] + c[2]) / 3; return mixc(c, [l * 0.52, l * 0.6, l * 0.62], k); };
const dim = info => { info.glowK *= 1 - S6.dull; if (info.glowK < 0.01) info.glow = null; };   // (a glowK of 0 reads as 1 in piece())
function bed6(info, lit) { const c = crystalBed(info, lit && S6.dull < 0.5); if (!S6.dull) return c; dim(info); return grey(c, S6.dull); }
// cracks: straight jagged fractures from impact points [x, s, rays, seed, len]
function cracks6(impacts) {
  const lines = [];
  const ray = (x, s, a, n, len, seed, depth) => { const pts = [[x, s]]; for (let i = 0; i < n; i++) { a += (hash(i, depth, seed) - 0.5) * 0.7; const l = len * (0.6 + hash(i, depth + 9, seed) * 0.7); x += Math.cos(a) * l; s += Math.sin(a) * l * 0.85; pts.push([x, s]);
      if (depth < 1 && hash(i, 5, seed) > 0.55) ray(x, s, a + (hash(i, 6, seed) > 0.5 ? 0.9 : -0.9), 2, len * 0.6, seed + i * 13, depth + 1); }
    let b = [1e9, -1e9, 1e9, -1e9]; for (const [px, ps] of pts) b = [Math.min(b[0], px), Math.max(b[1], px), Math.min(b[2], ps), Math.max(b[3], ps)]; lines.push({ pts, b }); };
  for (const [ix, is, n, sd, len] of impacts) for (let r = 0; r < n; r++) ray(ix, is, r / n * Math.PI * 2 + hash(r, 0, sd) * 0.8, 4, len || 0.3, sd + r * 31, 0);
  return (x, s) => { let d = 9; for (const L of lines) { if (x < L.b[0] - 0.05 || x > L.b[1] + 0.05 || s < L.b[2] - 0.05 || s > L.b[3] + 0.05) continue; d = Math.min(d, lineD(x, s, L.pts)); } return d; };
}
const KG6 = { ...HEWN, stone: SHELL.stone, tint: SHELL.tint, key: "kg6", chip: 0.02,
  surf(x, s, c) { let h = HEWN.surf.call(this, x, s, c); const b = SHELL.inBreak(c.part, x, s); if (b < 1) h -= 0.1; else if (b < 1.2) h += 0.035; return h; },
  shade(info) {
    const p = info.part, b = SHELL.inBreak(p, info.x, info.s);
    if (b < 1) return bed6(info, p.lit);
    if (b < 1.2) { info.val -= 0.14; if (p.lit && !S6.dull) { info.glow = TEAL; info.glowK = 0.2; } }
    if (p.slit) { const e = p.slit(info.x, info.s); if (e) { if (p.slitLit) { info.glow = TEAL; info.glowK = 0.6; return e > 0.6 ? TEALHI : TEAL; } info.val += 0.4; } }
    if (p.cracks && info.face === 0) { const d = p.cracks(info.x, info.s) * G; if (d < 1.7) { if (p.leak && !S6.dull && d < 0.8) { info.glow = TEAL; info.glowK = 0.3 * p.leak; return mixc(SHELL.stone[7], TEAL, p.leak); } return SHELL.stone[7]; } if (d < 3) info.val += 0.07; }
    if (p.scars && info.face === 0) { const d = p.scars(info.x, info.s) * G; if (d < 1.6) return d < 0.7 ? SHELL.stone[1] : SHELL.stone[3]; if (d < 2.6) info.val += 0.12; }   // the mend's raised pale seams
    if (p.fresh) info.val -= 0.28;
    if (p.over && info.face === 0) {   // asleep: moss grown over the fronts in cushions, not only on the ledges
      const m = fbm(info.x * 1.4, info.s * 1.4, 27) * 1.25 - 1.0 + p.over * 0.3 + (vn(info.x * 9, info.s * 9, 22) - 0.5) * 0.14;
      if (m > 0.08) { const fine = vn(info.x * 24, info.s * 24, 24); return this.mossR.at(0.98 - info.lam * 0.8 + (fine - 0.5) * 0.25 + (m < 0.15 ? 0.22 : 0) - clamp(m - 0.15, 0, 0.3) * 0.5); }
    }
    return HEWN.shade.call(this, info);
  } };
const CRYS6 = { ...CRYSTAL, shade(info) { const c = CRYSTAL.shade.call(this, info); if (!S6.dull) return c; dim(info); return grey(c, S6.dull); } };
const VINE = { ...ROOT, ramp: ramp("a9c46a", "7f9c45", "5c7a30", "405a21", "2a3d15", "18250c"), moss: 0,
  shade(info) { return this.ramp.at(0.9 - info.lam * 0.85 + (fbm(info.x * 3, info.s * 3, 39) - 0.5) * 0.25); } };
const wearB = (tier, lists) => { let out = []; for (let t = 0; t <= Math.min(tier, lists.length - 1); t++) out = out.concat(lists[t]); return out; };
const wearCracks = (tier, impacts) => tier < 1 ? null : cracks6(impacts.slice(0, [0, 1, 3, 5][tier]).map(i => [...i.slice(0, 2), 3 + (tier > 2 ? 1 : 0), i[2], 0.2 + tier * 0.04]));

// ---- standing, asleep: both feet closed, the crystal gone dull, heavy moss, vines, ferns, rubble, a toppled block ----
function knight6Asleep(P) {
  const st = KG6;
  const rough = { ...KG6, chip: 0.14 };
  solid(P, [-1.7, 1.7, 2.3, 3.6], (x, s) => sdPoly(x, s, [[-1.5, 3.45], [1.2, 3.5], [1.55, 3.1], [1.4, 2.45], [-1.35, 2.4], [-1.6, 2.9]]) + (vn(x * 2.5, s * 2.5, 395) - 0.5) * 0.1, rough, { ...UP, seed: 81, moss: 1.0, over: 1.2, breaks: [[0.7, 2.9, 0.28, 0.2]], carve: (x, s) => groove(Math.abs(s - 2.95), 0.03, 0.04) }, 0.2, lumpy(0.1));   // a fallen block between the feet
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, seed = side > 0 ? 3 : 2;
    const greave = [[cx - 1.45, 8.2], [cx + 1.45, 8.2], [cx + 1.06, 4.55], [cx + 1.32, 4.12], [cx - 1.32, 4.12], [cx - 1.06, 4.55]];
    solid(P, [cx - 1.5, cx + 1.5, 4.0, P.s1 + 1], (x, s) => sdPoly(x, s, greave), st, { ...UP, seed: seed + 10, moss: 2.6, over: 1, breaks: [[cx - side * 0.5, 6.0, 0.48, 0.62], [cx + side * 0.55, 7.05, 0.36, 0.32], [cx + side * 0.2, 5.0, 0.28, 0.22]],
      carve: (x, s) => ridge(Math.abs(x - cx), 0.07, 0.06) + ridge(Math.abs(s - 4.6), 0.04, 0.035) }, 0.15, cyl(cx, 1.6));
    for (let k = 0; k < 4; k++) {
      const { top, w } = SABATON(k);
      solid(P, [cx - w - 0.1, cx + w + 0.1, 2.4, top + 0.1], (x, s) => sdPoly(x, s, lamePoly(cx, k)), st, { ...UP, seed: 20 + k, moss: k === 0 ? 3 : 2.4, over: 1.1, breaks: k === 1 ? [[cx + side * 0.95, 3.72, 0.32, 0.16]] : null }, 0.14, cyl(cx, w + 0.2, 0.3));
      for (const rx of [-1, 1]) dome(P, cx + rx * (w - 0.18), top - 0.2, 0.07, 0.07, BRONZE, { seed: 40 + k });
    }
    for (const w of [-1, 1]) cluster(P, cx + w * 1.25, 4.15, 5, 1.35, Math.PI / 2 + w * 0.75, 0.8, seed + w, CRYS6);
    cluster(P, cx - side * 0.5, 6.4, 4, 1.1, Math.PI / 2 - side * 0.4, 0.7, seed + 7, CRYS6);
    for (let k = 0; k < 2; k++) {   // vines hanging down the greave from out of sight, swaying, onto the sabaton
      const x0 = cx + (k ? 0.7 : -0.55) * side, end = 3.3 + hash(k, seed, 9) * 0.9, ph = hash(k, seed, 5) * 6, T = [];
      for (let i = 0; i <= 24; i++) { const t = i / 24, sv = P.s1 + 0.3 + (end - P.s1 - 0.3) * t; T.push([x0 + Math.sin(t * 2.4 + ph) * 0.3 + Math.sin(t * 6.3 + ph * 2) * 0.07, sv, 0.045 - t * 0.015]); }
      tube(P, T, VINE, { seed: 70 + k });
      for (let j = 2; j < T.length; j += 1) if (hash(j, k, seed + 77) > 0.45) {   // leaves on short stalks, drooping
        const sd2 = hash(j, k, seed + 78) > 0.5 ? 1 : -1, a = -Math.PI / 2 + sd2 * (0.7 + hash(j, k, seed + 79) * 0.6), r = 0.12, lx = T[j][0] + Math.cos(a) * r * 0.6, ls = T[j][1] + Math.sin(a) * r * 0.6, c = Math.cos(a), sn = Math.sin(a);
        solid(P, [lx - 0.2, lx + 0.2, ls - 0.2, ls + 0.2], (x, s) => { const u = ((x - lx) * c + (s - ls) * sn) / 0.13, v = (-(x - lx) * sn + (s - ls) * c) / 0.065; return (Math.abs(v) - (1 - u * u)) * 0.06; }, VINE, { noChip: true, seed: 75 + j }, 0.03, null);
      }
    }
    for (let k = 0; k < 4; k++) fern(P, cx + side * (1.4 + k * 0.15) - side * (k % 2) * 2.9, 2.55, Math.PI / 2 + (k % 2 ? -side : side) * (0.55 + k * 0.15), 0.8 + k * 0.12, k + seed);
    for (let i = 0; i < 4; i++) { const a = hash(i, 1, 380 + side) * 2 - 1; boulder(P, cx + a * 2.1, 2.15 + hash(i, 3, 380 + side) * 0.35, 0.25 + hash(i, 4, 380 + side) * 0.2, 0.2, rough, { moss: 1.6 }, 390 + i + side * 10); }
  }
}

// ---- kneeling, with the wear, the eyes, and what each hand is doing ----
function gauntletArm(P, st, fx, fy, o) {
  const L = o.wear;
  solid(P, [fx - 1.3, fx + 1.3, fy + 1.8, P.s1 + 1], (x, s) => sdPoly(x, s, [[fx - 1.15, 7.6], [fx + 1.15, 7.6], [fx + 0.95, fy + 1.9], [fx - 0.95, fy + 1.9]]), st, { ...UP, seed: 71, moss: 0.25,
    breaks: o.sealed ? null : wearB(L, [[[fx + 0.35, 6.0, 0.42, 0.6], [fx - 0.4, fy + 3.0, 0.3, 0.35]], [[fx - 0.5, 6.8, 0.3, 0.25]], [[fx + 0.2, fy + 2.4, 0.35, 0.25]], [[fx - 0.3, 5.0, 0.4, 0.45]]].concat(o.split ? [[[fx, 5.4, 0.25, 1.5]]] : [])),
    cracks: wearCracks(L, [[fx + 0.5, 6.6, 801], [fx - 0.4, 5.6, 802], [fx + 0.2, 4.6, 803], [fx - 0.6, 7.2, 804], [fx, 3.8, 805], [fx + 0.6, 5.0, 806], [fx - 0.2, 6.2, 807], [fx + 0.4, 7.0, 808]]), leak: L >= 2 ? 0.5 : 0,
    scars: o.sealed ? cracks6([[fx + 0.35, 6.0, 5, 811, 0.3], [fx - 0.4, fy + 3.0, 4, 812, 0.25]]) : null, carve: (x) => ridge(Math.abs(x - fx), 0.05, 0.05) }, 0.15, cyl(fx, 1.2));
  solid(P, [fx - 1.6, fx + 1.6, fy + 1.2, fy + 2.3], (x, s) => sdPoly(x, s, [[fx - 1.0, fy + 2.25], [fx + 1.0, fy + 2.25], [fx + 1.5, fy + 1.3], [fx - 1.5, fy + 1.3]]), st, { ...UP, seed: 72, moss: 0.3, breaks: o.split ? [[fx + 0.6, fy + 1.75, 0.45, 0.3]] : null }, 0.1, cyl(fx, 1.6, 0.2));
}
function fist6(P, st, fx, fy, o, kind) {
  const split = kind === "split", mended = kind === "mended";
  gauntletArm(P, st, fx, fy, { ...o, split, sealed: mended });
  solid(P, [fx - 1.55, fx + 1.55, fy - 0.95, fy + 1.4], (x, s) => sdPoly(x, s, [[fx - 1.45, fy + 1.3], [fx + 1.45, fy + 1.3], [fx + 1.5, fy - 0.6], [fx + 1.2, fy - 0.92], [fx - 1.2, fy - 0.92], [fx - 1.5, fy - 0.6]]), st, { ...UP, seed: 81, moss: 0.3, lit: split,
    breaks: split ? [[fx - 0.1, fy + 0.2, 0.3, 1.1], [fx + 0.8, fy - 0.3, 0.35, 0.3]] : null, scars: mended ? cracks6([[fx - 0.2, fy + 0.3, 6, 821, 0.32]]) : null,
    carve: (x, s) => ridge(Math.abs(s - (fy + 0.25)), 0.05, 0.06) + (s < fy + 0.2 ? Math.abs(Math.sin((s - fy) * Math.PI / 0.36)) * 0.03 : 0) }, 0.14, cyl(fx, 1.6, 0.25));
  if (mended) {   // new plate sealed over the knuckles: a heavy pale guard, riveted, no crystal showing
    solid(P, [fx - 1.6, fx + 1.6, fy - 0.85, fy + 0.15], (x, s) => sdPoly(x, s, [[fx - 1.5, fy + 0.1], [fx + 1.5, fy + 0.1], [fx + 1.55, fy - 0.45], [fx + 1.25, fy - 0.8], [fx - 1.25, fy - 0.8], [fx - 1.55, fy - 0.45]]), st, { ...UP, seed: 83, moss: 0, fresh: true }, 0.12, cyl(fx, 1.6, 0.3));
    for (let k = 0; k < 4; k++) dome(P, fx - 1.1 + k * 0.73, fy - 0.3, 0.08, 0.08, BRONZE, { seed: 84 + k });
  } else cluster(P, fx - 0.1, fy + 1.0, split ? 8 : 6, (split ? 2.3 : 1.6) * (1 + o.wear * 0.08), Math.PI / 2, split ? 1.9 : 1.4, 21, CRYS6, { lit: split });   // out of the knuckles
  if (split) { cluster(P, fx + 0.1, fy + 4.6, 4, 1.3, Math.PI / 2 + 0.4, 1.0, 27, CRYS6, { lit: true }); cluster(P, fx + 0.9, fy + 1.6, 3, 0.9, 0.2, 0.7, 28, CRYS6, { lit: true }); P.halo(fx, fy + 1.0, 2.4, TEAL, 0.22); }
}
function palm6(P, st, fx, fy, o, mark) {
  gauntletArm(P, st, fx, fy, o);
  const palm = { x0: fx - 1.45, x1: fx + 1.45, sb: fy - 0.25, st: fy + 0.3, d: 1.5, r: 0.38, barrel: 0.7 };
  block(P, palm, st, { seed: 91, colW: 0.5, mark: mark === "lime" ? { x: fx, s: fy + 0.95 } : null, moss: 0.4, breaks: [[fx, fy + 0.95, 0.36, 0.36]], lit: mark === "lime" });
  const lens = [1.2, 1.4, 1.35, 1.1];
  for (let i = 0; i < 4; i++) {
    const cx = fx - 1.05 + i * 0.7, len = lens[fx > 0 ? i : 3 - i];
    block(P, { x0: cx - 0.29, x1: cx + 0.29, sb: palm.sb - len, st: palm.sb - len + 0.36, d: len, r: 0.16 }, st, { seed: 92 + i, moss: 0.25,
      carve: (x, s) => groove(Math.abs(s - (palm.sb - len * 0.45)), 0.04, 0.05) + groove(Math.abs(s - (palm.sb - len * 0.8)), 0.04, 0.05) });
  }
  block(P, { x0: fx > 0 ? palm.x1 : palm.x0 - 0.64, x1: fx > 0 ? palm.x1 + 0.64 : palm.x0, sb: fy - 0.75, st: fy - 0.42, d: 0.9, r: 0.16 }, st, { seed: 97, moss: 0.25 });
}
const HELM = [[-1.5, 5.0], [1.5, 5.0], [1.6, 3.45], [0.95, 2.8], [-0.95, 2.8], [-1.6, 3.45]];
const HELM_BREAKS = (dx, ds, w) => wearB(w, [[[dx + 1.0, ds + 3.3, 0.3, 0.26], [dx - 0.85, ds + 4.5, 0.32, 0.22]], [], [[dx + 0.4, ds + 4.6, 0.25, 0.2]], [[dx - 1.1, ds + 3.4, 0.28, 0.3]]]);
function helm6(P, st, dx, ds, eyes, o, extra = {}) {
  const slit = (x, s) => { x -= dx; s -= ds; return Math.abs(s - 3.95) < 0.07 && Math.abs(x) < 1.15 && Math.abs(x) > 0.08 ? (eyes > 0 && Math.abs(Math.abs(x) - 0.55) < 0.28 ? 1 : 0.3) : 0; };
  const poly = HELM.map(([x, s]) => [x + dx, s + ds]);
  solid(P, [dx - 1.7, dx + 1.7, ds + 2.7, ds + 5.1], (x, s) => sdPoly(x, s, poly), st, { ...UP, seed: 51, calm: 0.4, moss: 0.25, breaks: null, slit, slitLit: eyes > 0,
    cracks: wearCracks(o.wear, [[dx + 0.9, ds + 4.6, 901], [dx - 1.1, ds + 3.0, 904]]), leak: 0, ...extra,   // the face: two blows at most, its cracks dark, no crystal
    carve: (x, s) => { x -= dx; s -= ds; return ridge(Math.abs(x), 0.06, 0.07) * (s > 4.05 ? 1 : 0.5) - (Math.abs(s - 3.95) < 0.07 && Math.abs(x) < 1.15 ? 0.06 : 0) - ((s > 3.25 && s < 3.7 && Math.abs(x) > 0.3 && Math.abs(x) < 1.0 && Math.abs(((Math.abs(x) - 0.3) / 0.14) % 1 - 0.5) < 0.18 && Math.abs((s - 3.47) / 0.18) < 1) ? 0.04 : 0); } },
    0.15, (x) => 0.32 * (1 - ((x - dx) / 1.6) ** 2));
}
function knight6Kneeling(P, o) {
  const st = KG6, W = o.wear;
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X;
    solid(P, [cx - 1.6, cx + 1.6, 2.0, 5.4], (x, s) => sdPoly(x, s, [[cx - 1.5, 5.3], [cx + 1.5, 5.3], [cx + 1.25, 2.15], [cx - 1.25, 2.15]]), st, { ...UP, seed: 20 + side,
      breaks: wearB(W, [[[cx - side * 0.4, 2.75, 0.42, 0.3]], [[cx + side * 0.5, 3.9, 0.3, 0.25]], [[cx - side * 0.2, 4.6, 0.4, 0.3]], [[cx + side * 0.7, 2.6, 0.35, 0.28]]]),
      cracks: wearCracks(W, [[cx, 3.4, 701 + side], [cx - 0.7, 4.4, 703 + side], [cx + 0.6, 2.8, 705 + side], [cx - 0.3, 2.5, 707 + side], [cx + 0.8, 4.8, 709 + side], [cx - 0.9, 3.0, 711 + side], [cx + 0.2, 4.1, 713 + side], [cx - 0.5, 5.0, 715 + side]]), leak: W >= 2 ? 0.5 : 0 }, 0.15, cyl(cx, 1.5));
    block(P, { x0: cx - 1.3, x1: cx + 1.3, sb: 0.8, st: 1.6, d: 0.6, r: 0.15 }, st, { seed: 23, moss: 0.6 });
    for (const w of [-1, 1]) solid(P, [cx - 1.8, cx + 1.8, 1.0, 2.1], (x, s) => sdPoly(x, s, [[cx + w * 0.75, 1.95], [cx + w * 1.7, 1.55], [cx + w * 0.8, 1.1]]), st, { seed: 25, moss: 0.2 }, 0.1, cyl(cx + w * 1.2, 0.6, 0.1));
    solid(P, [cx - 1.1, cx + 1.1, 0.6, 2.7], (x, s) => sdPoly(x, s, [[cx, 2.6], [cx + 1.0, 1.6], [cx, 0.7], [cx - 1.0, 1.6]]), st, { ...UP, seed: 26, moss: 0.3, breaks: W >= 3 ? [[cx + side * 0.3, 1.5, 0.3, 0.3]] : null, carve: (x) => ridge(Math.abs(x - cx), 0.05, 0.05) }, 0.12, cyl(cx, 1.0, 0.2));
    for (let k = 0; k < 3; k++) {
      const top = 4.9 - k * 0.48, w = 1.65 - k * 0.06;
      solid(P, [cx - w, cx + w, top - 0.62, top + 0.05], (x, s) => sdPoly(x, s, [[cx - w, top], [cx + w, top], [cx + w * 0.95, top - 0.6], [cx - w * 0.95, top - 0.6]]), st, { ...UP, seed: 30 + k, moss: 0.25,
        breaks: W >= 2 && k === 1 ? [[cx - side * 0.8, top - 0.3, 0.35, 0.22]] : W >= 3 && k === 2 ? [[cx + side * 0.5, top - 0.3, 0.4, 0.22]] : null }, 0.1, cyl(cx, w + 0.3, 0.16));
    }
  }
  const bp = [[-5.4, 7.8], [5.4, 7.8], [4.7, 5.95], [3.7, 5.3], [-3.7, 5.3], [-4.7, 5.95]];
  solid(P, [-5.5, 5.5, 5.1, P.s1 + 1], (x, s) => sdPoly(x, s, bp), st, { ...UP, seed: 41, moss: 0.3,
    breaks: wearB(W, [[[-2.7, 6.6, 0.85, 0.55], [3.0, 6.25, 0.6, 0.42], [1.2, 7.4, 0.5, 0.3]], [[-0.5, 7.1, 0.4, 0.3]], [[4.0, 7.2, 0.5, 0.35], [-4.3, 6.3, 0.4, 0.4]], [[0.9, 5.9, 0.6, 0.35], [-1.6, 7.5, 0.5, 0.25], [2.4, 7.3, 0.4, 0.3]]]),
    cracks: wearCracks(W, [[-1.2, 6.9, 601], [2.0, 6.8, 602], [-3.8, 6.9, 603], [0.4, 6.2, 604], [3.9, 6.3, 605], [-2.2, 5.8, 606], [1.4, 5.7, 607], [-0.6, 7.5, 608]]), leak: W >= 2 ? 0.5 : 0,
    carve: (x, s) => ridge(Math.abs(x), 0.08, 0.07) + ridge(Math.abs(s - (5.5 + Math.abs(x) * 0.12)), 0.04, 0.04) }, 0.2, (x) => 0.3 * (1 - (x / 5.4) ** 2));
  for (let k = 0; k < 2; k++) { const top = 5.4 - k * 0.3; solid(P, [-4.2, 4.2, top - 0.4, top + 0.05], (x, s) => sdPoly(x, s, [[-3.9 + k * 0.2, top], [3.9 - k * 0.2, top], [3.8 - k * 0.2, top - 0.34], [0, top - 0.42], [-3.8 + k * 0.2, top - 0.34]]), st, { ...UP, seed: 45 + k, moss: 0.3 }, 0.1, (x) => 0.2 * (1 - (x / 4) ** 2)); }
  const gs = 1 + W * 0.12;
  for (const side of [-1, 1]) {
    cluster(P, side * FOOT_X + side * 0.15, 2.3, 6 + W, 1.7 * gs, Math.PI / 2 + side * 0.3, 1.2, 30 + side, CRYS6);
    cluster(P, side * 4.7, 7.0, 4 + W, 1.5 * gs, Math.PI / 2 + side * 0.5, 0.9, 44 + side, CRYS6);
    if (W >= 2) cluster(P, side * 2.3, 5.25, 2 + W, 0.9 * gs, Math.PI / 2 - side * 0.3, 0.8, 48 + side, CRYS6);   // out of the fauld's edge
  }
  helm6(P, st, 0, 0, o.eyes, o);
  const kinds = o.hands;
  [[FIST_L, kinds[0]], [FIST_R, kinds[1]]].forEach(([[fx, fy], k]) => { if (k === "lime" || k === "empty") palm6(P, st, fx, fy, o, k); else fist6(P, st, fx, fy, o, k); });
}

// ---- the swat's arm: the vambrace down to an open gauntlet, fingers out from the body, the palm facing the swing ----
function knight6Swat(P) {
  const st = KG6, o = { wear: 1 }, dir = 1;
  solid(P, [-1.3, 1.3, 3.3, P.s1 + 1], (x, s) => sdPoly(x, s, [[-1.15, P.s1 + 1], [1.15, P.s1 + 1], [0.95, 3.4], [-0.95, 3.4]]), st, { ...UP, seed: 71, moss: 0.25, breaks: [[0.35, 6.0, 0.42, 0.6], [-0.4, 4.4, 0.3, 0.35]],
    cracks: wearCracks(1, [[0.5, 6.6, 801], [-0.4, 5.6, 802], [0.2, 4.6, 803], [-0.6, 7.2, 804]]), carve: (x) => ridge(Math.abs(x), 0.05, 0.05) }, 0.15, cyl(0, 1.2));
  solid(P, [-1.6, 1.6, 2.7, 3.8], (x, s) => sdPoly(x, s, [[-1.0, 3.75], [1.0, 3.75], [1.5, 2.8], [-1.5, 2.8]]), st, { ...UP, seed: 72, moss: 0.3 }, 0.1, cyl(0, 1.6, 0.2));
  // the back of the hand, turned so 0.7 of it shows: lit on the leading side (the palm), the knuckle line below
  const pw = 1.0, top = 2.85, bot = 1.45;
  solid(P, [-pw - 0.1, pw + 0.1, bot - 0.1, top + 0.1], (x, s) => sdPoly(x, s, [[-pw, top], [pw, top], [pw * 1.05, bot + 0.2], [pw * 0.8, bot], [-pw * 0.8, bot], [-pw * 1.02, bot + 0.2]]), st, { ...UP, seed: 98, moss: 0.15, breaks: [[0.1, 2.2, 0.3, 0.25]],
    carve: (x, s) => ridge(Math.abs(s - (bot + 0.12)), 0.05, 0.05) }, 0.14, (x) => 0.3 * (1 - (x / pw) ** 2) + (dir * x > 0 ? 0.08 * dir * x : 0));
  const lens = [1.0, 1.25, 1.18, 0.88];
  for (let k = 0; k < 4; k++) {   // four fingers reaching out from the body (south), side by side, two knuckles each
    const fx = -0.72 + k * 0.48, len = lens[dir > 0 ? 3 - k : k], f0 = bot + 0.05;
    for (let j = 0; j < 3; j++) {
      const a = f0 - len * j / 3, b = f0 - len * (j + 1) / 3 + 0.03, w = 0.2 - j * 0.02;
      solid(P, [fx - w - 0.05, fx + w + 0.05, b - 0.05, a + 0.05], (x, s) => sdPoly(x, s, j < 2 ? [[fx - w, a], [fx + w, a], [fx + w * 0.95, b], [fx - w * 0.95, b]] : [[fx - w, a], [fx + w, a], [fx + w * 0.7, b + 0.06], [fx, b - 0.04], [fx - w * 0.7, b + 0.06]]), st, { ...UP, seed: 99 + k * 3 + j, moss: 0.1 }, 0.07, cyl(fx, w + 0.1, 0.15));
    }
  }
  solid(P, [pw - 0.2, pw + 1.0, 1.8, 2.7], (x, s) => sdPoly(x, s, [[pw - 0.1, 2.6], [pw + 0.55, 2.45], [pw + 0.85, 2.15], [pw + 0.6, 1.9], [pw - 0.1, 2.0]]), st, { ...UP, seed: 110, moss: 0.1 }, 0.12, null);   // the thumb, up on the leading side
  cluster(P, -0.2, 2.9, 6, 1.5, Math.PI / 2 + 0.2, 1.4, 22, CRYS6);   // out of the wrist's gap
  cluster(P, 0.1, 1.45, 4, 0.8, -Math.PI / 2 - 0.3, 1.2, 23, CRYS6);   // between the knuckles
}

// ---- the death's ruins: heaps where the knees and fists were, the helm propped among them looking out, all dark ----
function knight6Ruins(P) {
  const st = KG6;
  const heap = (cx, cs, wU, n, seed) => {
    const items = [];
    for (let k = 0; k < n; k++) { const r = Math.sqrt(hash(k, 1, seed)), a = hash(k, 2, seed) * Math.PI * 2; items.push([cx + Math.cos(a) * r * wU * 0.5, cs + Math.sin(a) * r * wU * 0.2, 0.3 + hash(k, 3, seed) * 0.5 * (1.2 - r), (1 - r) * 1.3, k]); }
    items.sort((p, q) => q[1] - p[1]);
    for (const [x, s, w, up, k] of items) {
      if (k % 3 === 0) { const t = (hash(k, 5, seed) - 0.5) * 1.2, c = Math.cos(t), sn = Math.sin(t), hw = w * 1.4, hh = w * 0.45, sc = s + up;   // a slab of plate
        const pts = [[-hw, -hh], [hw, -hh * 0.8], [hw * 0.85, hh], [-hw * 0.9, hh * 0.9]].map(([a, b]) => [x + a * c - b * sn, sc + a * sn + b * c]);
        solid(P, [x - hw - 0.3, x + hw + 0.3, sc - hw - 0.3, sc + hw + 0.3], (px, ps) => sdPoly(px, ps, pts), st, { ...UP, seed: seed + k, moss: 0.4, breaks: hash(k, 6, seed) > 0.5 ? [[x, sc, w * 0.5, hh * 0.8]] : null }, 0.08, null); }
      else boulder(P, x, s + up, w, w * 0.55, { ...st, chip: 0.12 }, { moss: 0.3, breaks: hash(k, 6, seed) > 0.6 ? [[x, s + up, w * 0.5, w * 0.4]] : null }, seed + k);
      if (hash(k, 7, seed) > 0.7) cluster(P, x, s + up + w * 0.5, 3, 0.6, Math.PI / 2 + (hash(k, 8, seed) - 0.5) * 1.6, 0.9, seed + k, CRYS6);   // dead crystal standing out of the heap
    }
  };
  heap(-4.2, 1.6, 4.4, 26, 610); heap(4.2, 1.6, 4.4, 26, 611);
  heap(FIST_L[0], FIST_L[1] + 0.1, 3.4, 18, 612); heap(FIST_R[0], FIST_R[1] + 0.1, 3.4, 18, 613);
  heap(-1.4, 0.9, 1.6, 6, 614); heap(1.6, 0.8, 1.4, 5, 615);
  helm6(P, st, 0.1, -2.0, 0, { wear: 2 }, { moss: 0.1, leak: 0, breaks: HELM_BREAKS(0.1, -2.0, 2) });   // the helm, propped among them, its slit dark
  heap(0.1, 0.55, 3.0, 12, 616);   // stones banked against it
  for (let i = 0; i < 8; i++) { const x = (hash(i, 1, 620) - 0.5) * 16, s = -2.6 + hash(i, 2, 620) * 2.2; crystal(P, x, s, hash(i, 3, 620) * Math.PI, 0.3 + hash(i, 4, 620) * 0.3, 0.07, CRYS6); }   // shards across the floor
}

// the pictures
function paint6(which) {
  NEXT = 10;
  const set = (dull, moss, wear) => { S6.dull = dull; KG6.moss = HEWN.moss * moss; S6.wear = wear; };
  let P;
  if (which === "asleep") { set(0.75, 1.0, 0); P = new Pic(...VIEWS.stand); knight6Asleep(P); }
  else if (which.startsWith("wear")) { const w = +which.slice(4); set(0, 1 - w * 0.25, w); P = new Pic(...VIEWS.kneel); knight6Kneeling(P, { wear: w, eyes: 1, hands: ["closed", "lime"] }); }
  else if (which === "clench") { set(0, 0.75, 1); P = new Pic(-9.9, 9.5, -3.9, 7.0); knight6Kneeling(P, { wear: 1, eyes: 1, hands: ["mended", "split"] }); }
  else if (which === "swat") { set(0, 0.75, 1); P = new Pic(-2.4, 2.6, -0.1, 8.0); knight6Swat(P); }
  else if (which === "dying") { set(1, 0.5, 3); P = new Pic(...VIEWS.kneel); knight6Kneeling(P, { wear: 3, eyes: 0, hands: ["empty", "empty"] }); }
  else if (which === "ruins") { set(1, 0.6, 3); P = new Pic(...VIEWS.kneel); knight6Ruins(P); }
  occlude(P); rim(P); finish(P, 2);
  return P;
}
const MOMENTS6 = [
  ["asleep", "Asleep", "Standing as ruins: both feet closed, the crystal gone dull grey, heavy moss on every ledge, vines hanging down the greaves from out of sight, ferns at the feet, mossy rubble, the toppled block between the feet. No bar until it wakes."],
  ["wear0", "Wear · full health", "Kneeling as round 4 drew it: more crystal, dark stone, the eyes lit, a closed fist and the open palm's circle."],
  ["wear1", "Wear · three quarters", "Cracks spread from the blows across the breastplate, helm, thighs and arms; more plate broken away; the crystal a little bigger; the moss thinning."],
  ["wear2", "Wear · half", "Past half the teal leaks along the cracks (the face's stay dark); more breaks; crystal pushing out of the fauld's edge."],
  ["wear3", "Wear · a quarter", "Plate broken away all over, the crystal at its biggest, little moss left."],
  ["clench", "The clench", "The left fist MENDED (it healed more: power): new pale plate sealed over the knuckles, a riveted guard, raised pale seams where it was broken, no crystal showing. The right SPLIT (it was hurt more: speed): the gauntlet split open down the back, crystal bursting out of the knuckles, the cuff and the arm, lit."],
  ["swat", "The swat's arm", "The arm as the game swings it: the vambrace down to an open gauntlet, the fingers out from the body, the palm facing the way it swats, the thumb up on the leading side; crystal from the wrist and between the knuckles."],
  ["dying", "The death", "On its knees, palms up and empty, the helm's slit dark, every crystal drained to grey."],
  ["ruins", "The ruins", "It crumbles: heaps of plate and stone where the knees and fists were, dead crystal standing out of them, shards across the floor, the helm propped among the stones looking out, its slit dark. They stay."],
];
