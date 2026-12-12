// ---------- round 4: the Knight (round 3's pick) with the Geode's crystal (its detail pick), in Hewn granite ----------
// The armour is a shell round a crystal core: plates broken open onto crystal, crystal bursting from the joints (ankles,
// behind the knee cops, the knuckles), the eyes' light behind the visor slit. L 0: some crystal; L 1: more.
const brk = (L, some, more) => L ? some.concat(more) : some;
function crystalStone(base, key, name) {
  return { ...base, key, name, chip: 0.02,
    surf(x, s, c) { let h = base.surf.call(this, x, s, c); const b = SHELL.inBreak(c.part, x, s); if (b < 1) h -= 0.1; else if (b < 1.2) h += 0.035; return h; },
    shade(info) {
      const p = info.part, b = SHELL.inBreak(p, info.x, info.s);
      if (b < 1) return crystalBed(info, p.lit);
      if (b < 1.2) { info.val -= 0.14; if (p.lit) { info.glow = TEAL; info.glowK = 0.2; } }   // the broken lip, lit from inside
      if (p.slit) { const e = p.slit(info.x, info.s); if (e) { if (p.slitLit) { info.glow = TEAL; info.glowK = 0.6; return e > 0.6 ? TEALHI : TEAL; } info.val += 0.4; } }
      return HEWN.shade.call(this, info);
    } };
}
const KG_GRANITE = crystalStone(HEWN, "kg-some", "Some crystal");
const KG_MORE = crystalStone(HEWN, "kg-more", "More crystal");
const KG_DARK = crystalStone({ ...HEWN, stone: SHELL.stone, tint: SHELL.tint }, "kg-dark", "More crystal, dark stone");
// the open gauntlet: round 1's palm with the crystal showing through under the mark
function palm4(P, st, fx, fy, thumbSide) {
  const palm = { x0: fx - 1.45, x1: fx + 1.45, sb: fy - 0.25, st: fy + 0.3, d: 1.5, r: 0.38, barrel: 0.7 };
  block(P, palm, st, { seed: 91, colW: 0.5, mark: { x: fx, s: fy + 0.95 }, moss: 0.4, breaks: [[fx, fy + 0.95, 0.36, 0.36]] });
  const lens = [1.2, 1.4, 1.35, 1.1];
  for (let i = 0; i < 4; i++) {
    const cx = fx - 1.05 + i * 0.7, len = lens[thumbSide > 0 ? i : 3 - i];
    block(P, { x0: cx - 0.29, x1: cx + 0.29, sb: palm.sb - len, st: palm.sb - len + 0.36, d: len, r: 0.16 }, st, { seed: 92 + i, moss: 0.25,
      carve: (x, s) => groove(Math.abs(s - (palm.sb - len * 0.45)), 0.04, 0.05) + groove(Math.abs(s - (palm.sb - len * 0.8)), 0.04, 0.05) });
  }
  const tx = thumbSide > 0 ? palm.x1 + 0.2 : palm.x0 - 0.2;
  block(P, { x0: tx - 0.32, x1: tx + 0.32, sb: fy - 0.75, st: fy - 0.42, d: 0.9, r: 0.16 }, st, { seed: 97, moss: 0.25 });
}
function knight4Standing(P, st, L, openSide = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X, open = side === openSide, seed = side > 0 ? 3 : 2;
    const greave = [[cx - 1.45, 8.2], [cx + 1.45, 8.2], [cx + 1.06, 4.55], [cx + 1.32, 4.12], [cx - 1.32, 4.12], [cx - 1.06, 4.55]];
    solid(P, [cx - 1.5, cx + 1.5, 4.0, P.s1 + 1], (x, s) => sdPoly(x, s, greave), st, { ...UP, seed: seed + 10, moss: 0.3, lit: open, breaks: brk(L, [[cx - side * 0.5, 6.0, 0.48, 0.62]], [[cx + side * 0.55, 7.05, 0.36, 0.32], [cx + side * 0.2, 5.0, 0.28, 0.22]]),
      carve: (x, s) => ridge(Math.abs(x - cx), 0.07, 0.06) + ridge(Math.abs(s - 4.6), 0.04, 0.035) }, 0.15, cyl(cx, 1.6));
    for (let k = 0; k < 4; k++) {   // the sabaton: lames stepping down to the pointed toe
      const top = 4.28 - k * 0.36, w = 1.55 - k * 0.1, bot = top - 0.46;
      const poly = k < 3 ? [[cx - w, top], [cx + w, top], [cx + w, bot + 0.06], [cx, bot - 0.06], [cx - w, bot + 0.06]] : [[cx - w, top], [cx + w, top], [cx + w * 0.75, 2.95], [cx, 2.5], [cx - w * 0.75, 2.95]];
      const sig = k === 3 ? { x: cx, s: 3.2, r: 0.26, lit: open } : null;
      solid(P, [cx - w - 0.1, cx + w + 0.1, 2.4, top + 0.1], (x, s) => sdPoly(x, s, poly), st, { ...UP, seed: 20 + k, moss: k === 0 ? 0.6 : 0.2, breaks: k === 1 ? brk(L, [], [[cx + side * 0.95, 3.72, 0.32, 0.16]]) : null, sigil: sig, carve: sig ? sigilCarve(sig) : null, lit: open && k === 3, litTop: 3.6 }, 0.14, cyl(cx, w + 0.2, 0.3));
      for (const rx of [-1, 1]) dome(P, cx + rx * (w - 0.18), top - 0.2, 0.07, 0.07, BRONZE, { seed: 40 + k });
    }
    for (const w of [-1, 1]) cluster(P, cx + w * 1.25, 4.15, L ? 5 : 3, L ? 1.35 : 0.9, Math.PI / 2 + w * 0.75, 0.8, seed + w, CRYSTAL, { lit: open });   // out of the ankle's gap
    if (L) cluster(P, cx - side * 0.5, 6.4, 4, 1.1, Math.PI / 2 - side * 0.4, 0.7, seed + 7, CRYSTAL, { lit: open });
    if (open) P.halo(cx, 3.6, 2.0, TEAL, 0.26);
  }
}
function knight4Kneeling(P, st, L, eyes = 1) {
  for (const side of [-1, 1]) {
    const cx = side * FOOT_X;
    solid(P, [cx - 1.6, cx + 1.6, 2.0, 5.4], (x, s) => sdPoly(x, s, [[cx - 1.5, 5.3], [cx + 1.5, 5.3], [cx + 1.25, 2.15], [cx - 1.25, 2.15]]), st, { ...UP, seed: 20 + side, breaks: brk(L, [[cx - side * 0.4, 2.75, 0.42, 0.3]], []) }, 0.15, cyl(cx, 1.5));
    block(P, { x0: cx - 1.3, x1: cx + 1.3, sb: 0.8, st: 1.6, d: 0.6, r: 0.15 }, st, { seed: 23, moss: 0.6 });   // the shin's front, on the floor
    for (const w of [-1, 1]) solid(P, [cx - 1.8, cx + 1.8, 1.0, 2.1], (x, s) => sdPoly(x, s, [[cx + w * 0.75, 1.95], [cx + w * 1.7, 1.55], [cx + w * 0.8, 1.1]]), st, { seed: 25, moss: 0.2 }, 0.1, cyl(cx + w * 1.2, 0.6, 0.1));
    solid(P, [cx - 1.1, cx + 1.1, 0.6, 2.7], (x, s) => sdPoly(x, s, [[cx, 2.6], [cx + 1.0, 1.6], [cx, 0.7], [cx - 1.0, 1.6]]), st, { ...UP, seed: 26, moss: 0.3, carve: (x) => ridge(Math.abs(x - cx), 0.05, 0.05) }, 0.12, cyl(cx, 1.0, 0.2));
    for (let k = 0; k < 3; k++) {   // the tassets: lames hanging from the waist
      const top = 4.9 - k * 0.48, w = 1.65 - k * 0.06;
      solid(P, [cx - w, cx + w, top - 0.62, top + 0.05], (x, s) => sdPoly(x, s, [[cx - w, top], [cx + w, top], [cx + w * 0.95, top - 0.6], [cx - w * 0.95, top - 0.6]]), st, { ...UP, seed: 30 + k, moss: 0.25 }, 0.1, cyl(cx, w + 0.3, 0.16));
    }
  }
    const bp = [[-5.4, 7.8], [5.4, 7.8], [4.7, 5.95], [3.7, 5.3], [-3.7, 5.3], [-4.7, 5.95]];
  solid(P, [-5.5, 5.5, 5.1, P.s1 + 1], (x, s) => sdPoly(x, s, bp), st, { ...UP, seed: 41, moss: 0.3, breaks: brk(L, [[-2.7, 6.6, 0.85, 0.55]], [[3.0, 6.25, 0.6, 0.42], [1.2, 7.4, 0.5, 0.3]]), carve: (x, s) => ridge(Math.abs(x), 0.08, 0.07) + ridge(Math.abs(s - (5.5 + Math.abs(x) * 0.12)), 0.04, 0.04) }, 0.2, (x) => 0.3 * (1 - (x / 5.4) ** 2));
  for (let k = 0; k < 2; k++) { const top = 5.4 - k * 0.3; solid(P, [-4.2, 4.2, top - 0.4, top + 0.05], (x, s) => sdPoly(x, s, [[-3.9 + k * 0.2, top], [3.9 - k * 0.2, top], [3.8 - k * 0.2, top - 0.34], [0, top - 0.42], [-3.8 + k * 0.2, top - 0.34]]), st, { ...UP, seed: 45 + k, moss: 0.3 }, 0.1, (x) => 0.2 * (1 - (x / 4) ** 2)); }
  for (const side of [-1, 1]) {
    cluster(P, side * FOOT_X + side * 0.15, 2.3, L ? 6 : 4, L ? 1.7 : 1.15, Math.PI / 2 + side * 0.3, 1.2, 30 + side, CRYSTAL);   // bursting from behind the knee cops
    if (L) cluster(P, side * 4.7, 7.0, 4, 1.5, Math.PI / 2 + side * 0.5, 0.9, 44 + side, CRYSTAL);   // out of the shoulders
  }
  // the great helm, bowed: a visor slit the eyes light, breaths below it, a crest ridge
  const helm = [[-1.5, 5.0], [1.5, 5.0], [1.6, 3.45], [0.95, 2.8], [-0.95, 2.8], [-1.6, 3.45]];
  const slit = (x, s) => Math.abs(s - 3.95) < 0.07 && Math.abs(x) < 1.15 && Math.abs(x) > 0.08 ? (eyes > 0 && Math.abs(Math.abs(x) - 0.55) < 0.28 ? 1 : 0.3) : 0;
  solid(P, [-1.7, 1.7, 2.7, 5.1], (x, s) => sdPoly(x, s, helm), st, { ...UP, seed: 51, calm: 0.4, moss: 0.25, breaks: brk(L, [[1.0, 3.3, 0.3, 0.26]], [[-0.85, 4.5, 0.32, 0.22]]), slit: (x, s) => slit(x, s), slitLit: eyes > 0,
    carve: (x, s) => ridge(Math.abs(x), 0.06, 0.07) * (s > 4.05 ? 1 : 0.5) - (Math.abs(s - 3.95) < 0.07 && Math.abs(x) < 1.15 ? 0.06 : 0) - ((s > 3.25 && s < 3.7 && Math.abs(x) > 0.3 && Math.abs(x) < 1.0 && Math.abs(((Math.abs(x) - 0.3) / 0.14) % 1 - 0.5) < 0.18 && Math.abs((s - 3.47) / 0.18) < 1) ? 0.04 : 0) },
    0.15, (x) => 0.32 * (1 - (x / 1.6) ** 2));
  for (const [fx, fy] of [FIST_L, FIST_R]) {
    solid(P, [fx - 1.3, fx + 1.3, fy + 1.8, P.s1 + 1], (x, s) => sdPoly(x, s, [[fx - 1.15, 7.6], [fx + 1.15, 7.6], [fx + 0.95, fy + 1.9], [fx - 0.95, fy + 1.9]]), st, { ...UP, seed: 71, moss: 0.25, breaks: brk(L, [[fx + 0.35, 6.0, 0.42, 0.6]], [[fx - 0.4, fy + 3.0, 0.3, 0.35]]), carve: (x) => ridge(Math.abs(x - fx), 0.05, 0.05) }, 0.15, cyl(fx, 1.2));
    solid(P, [fx - 1.6, fx + 1.6, fy + 1.2, fy + 2.3], (x, s) => sdPoly(x, s, [[fx - 1.0, fy + 2.25], [fx + 1.0, fy + 2.25], [fx + 1.5, fy + 1.3], [fx - 1.5, fy + 1.3]]), st, { ...UP, seed: 72, moss: 0.3 }, 0.1, cyl(fx, 1.6, 0.2));   // the flared cuff
  }
  { const [fx, fy] = FIST_L;   // the gauntlet's fist: plated knuckles, finger lames
    solid(P, [fx - 1.55, fx + 1.55, fy - 0.95, fy + 1.4], (x, s) => sdPoly(x, s, [[fx - 1.45, fy + 1.3], [fx + 1.45, fy + 1.3], [fx + 1.5, fy - 0.6], [fx + 1.2, fy - 0.92], [fx - 1.2, fy - 0.92], [fx - 1.5, fy - 0.6]]), st, { ...UP, seed: 81, moss: 0.3,
      carve: (x, s) => ridge(Math.abs(s - (fy + 0.25)), 0.05, 0.06) + (s < fy + 0.2 ? Math.abs(Math.sin((s - fy) * Math.PI / 0.36)) * 0.03 : 0) }, 0.14, cyl(fx, 1.6, 0.25)); }
  cluster(P, FIST_L[0] - 0.1, FIST_L[1] + 1.0, L ? 6 : 4, L ? 1.6 : 1.1, Math.PI / 2, 1.4, 21, CRYSTAL);   // out of the knuckles
  palm4(P, st, FIST_R[0], FIST_R[1], 1);
}


const DESIGNS4 = [
  { st: KG_GRANITE, L: 0, blurb: "The Knight in Hewn granite with some crystal: one break in each greave and the breastplate, a cracked cheek on the helm and a vambrace, crystal from the ankles' gaps, behind the knee cops and out of the knuckles; the crystal shows under the open palm's mark." },
  { st: KG_MORE, L: 1, blurb: "More crystal: more of the plate broken away (the greaves, a sabaton lame, the breastplate, the helm, the arms), bigger clusters at the ankles, the knees and the knuckles, and crystal breaking out of the shoulders above the breastplate." },
  { st: KG_DARK, L: 1, blurb: "More crystal on the Geode's dark stone instead of the granite: the same breaks and clusters, the teal standing out against near-black plate." },
];
DESIGNS4.forEach(d => { d.stand = (P, st) => knight4Standing(P, st, d.L); d.kneel = (P, st) => knight4Kneeling(P, st, d.L); });
