// ---------- round 5: the foot breaks. Round 4's pick (more crystal, the Geode's dark stone); the sabaton cracks,
// crumbles and falls away onto a bare stone foot with a mineral vein in it, the glyph worked into the vein; then new
// plate grows back over it. Stages: 0 closed, 1 cracked, 2 crumbling, 3 broken off, 4 plating over.
const ST5 = KG_DARK;
const GLY_S = 3.4;   // the glyph's height on the foot
const segD = (x, s, ax, as, bx, bs) => { const dx = bx - ax, ds = bs - as, t = clamp(((x - ax) * dx + (s - as) * ds) / (dx * dx + ds * ds || 1e-6), 0, 1); return Math.hypot(x - ax - dx * t, s - as - ds * t); };
const lineD = (x, s, pts) => { let d = 9; for (let i = 1; i < pts.length; i++) d = Math.min(d, segD(x, s, pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1])); return d; };
// the glyph as distance to its lines: a ring, a triangle in it, a square in that
function glyphD(x, s, gx, gs, r) {
  const dx = x - gx, ds = s - gs; let d = Math.abs(Math.hypot(dx, ds) - r);
  for (let i = 0; i < 3; i++) { const a0 = Math.PI / 2 + i * 2.094, a1 = a0 + 2.094; d = Math.min(d, segD(dx, ds, Math.cos(a0) * r, Math.sin(a0) * r, Math.cos(a1) * r, Math.sin(a1) * r)); }
  const q = r * 0.36; return Math.min(d, Math.abs(Math.max(Math.abs(dx), Math.abs(ds + r * 0.1)) - q));
}
// the three veins. Each answers 0 (stone), 1 (mineral), 2 (its quartz rim), 3 (glyph, lit), 4 (glyph, the stone left standing)
const VEINS = {
  seam: { key: "seam", name: "A · The seam", blurb: "One band of mineral runs down the foot from the ankle to the toe, wandering; where it crosses the instep it swells into a round boss of crystal with the glyph lit in it.",
    at(cx, x, s) {
      const w = (vn(x * 3, s * 3, 501) - 0.5) * 0.16, X = x + w;
      const band = lineD(X, s, [[cx - 0.8, 4.5], [cx - 0.4, 3.95], [cx, GLY_S], [cx + 0.35, 2.95], [cx + 0.55, 2.55]]), bw = 0.11 + vn(s * 4, 0, 502) * 0.07;
      const twig = Math.min(lineD(X, s, [[cx + 0.3, 3.55], [cx + 0.85, 3.75], [cx + 1.2, 3.65]]), lineD(X, s, [[cx - 0.3, 3.2], [cx - 0.8, 3.0], [cx - 1.15, 3.05]]));
      const med = Math.hypot(x - cx, s - GLY_S) - 0.44 - (vn(x * 6, s * 6, 503) - 0.5) * 0.06;
      if (med < 0) { if (glyphD(x, s, cx, GLY_S, 0.3) < 0.028) return 3; return med > -0.035 ? 2 : 1; }
      const e = Math.min(band - bw, twig - 0.035); if (e < 0) return e > -0.025 ? 2 : 1;
      return 0;
    } },
  traced: { key: "traced", name: "B · The traced glyph", blurb: "The vein IS the glyph: thin lines of mineral draw the ring, the triangle and the square across the instep, and run on from the triangle's corners, up into the ankle and down to the toe's edges.",
    at(cx, x, s) {
      const w = (vn(x * 4, s * 4, 511) - 0.5) * 0.05, X = x + w, r = 0.52;
      const g = glyphD(X, s, cx, GLY_S, r);
      const run = Math.min(lineD(X, s, [[cx, GLY_S + r], [cx - 0.15, 3.95], [cx + 0.05, 4.5]]), lineD(X, s, [[cx - r * 0.866, GLY_S - r * 0.5], [cx - 0.95, 2.95], [cx - 1.3, 2.9]]), lineD(X, s, [[cx + r * 0.866, GLY_S - r * 0.5], [cx + 0.9, 2.85], [cx + 1.2, 2.7]]));
      const d = Math.min(g, run), lw = g < run ? 0.055 : 0.04 + vn(s * 5, x * 2, 512) * 0.025;
      if (d < lw) return d < lw * 0.4 ? 3 : d > lw * 0.75 ? 2 : 1;
      return 0;
    } },
  node: { key: "node", name: "C · The heart-stone", blurb: "Fine veins run down the foot into a cracked-open node of crystal on the instep; the glyph is the stone left standing in it, dark lines across the light.",
    at(cx, x, s) {
      const w = (vn(x * 3, s * 3, 521) - 0.5) * 0.1, X = x + w;
      const node = Math.hypot((x - cx) / 0.62, (s - GLY_S) / 0.52) - 1 + (vn(x * 7, s * 7, 523) - 0.5) * 0.12;
      if (node < 0) { if (glyphD(x, s, cx, GLY_S, 0.36) < 0.032) return 4; return node > -0.07 ? 2 : 1; }
      let d = 9; for (let i = 0; i < 6; i++) { const a = Math.PI / 2 + (i - 2.5) * 0.95 + (hash(i, 1, 524) - 0.5) * 0.4, l = 0.9 + hash(i, 2, 524) * 0.6; d = Math.min(d, lineD(X, s, [[cx + Math.cos(a) * 0.55, GLY_S + Math.sin(a) * 0.45], [cx + Math.cos(a + 0.2) * l, GLY_S + Math.sin(a + 0.2) * l * 0.85], [cx + Math.cos(a - 0.1) * (l + 0.5), GLY_S + Math.sin(a - 0.1) * (l + 0.5) * 0.85]])); }
      if (d < 0.03) return d > 0.02 ? 2 : 1;
      return 0;
    } },
};
// the bare foot under the plate: darker, rougher, no moss, the vein in it
const CORE = { ...ST5, key: "core", moss: 0, chip: 0.06,
  surf(x, s, c) {   // broken rock: tilted facets where the plate came away
    const v = c.part.vein ? c.part.vein(x, s) : 0, f = cell(x * 2.4, s * 2.4, 551), tx = (hash(f.i, f.j, 552) - 0.5) * 0.16, ts = (hash(f.i, f.j, 553) - 0.5) * 0.16;
    return (x * 2.4 - f.cx) * tx + (s * 2.4 - f.cy) * ts + (fbm(x * 1.5, s * 1.5, 554) - 0.5) * 0.1 + (vn(x * 20, s * 20, 555) - 0.5) * 0.01 + (v === 1 || v === 3 ? 0.025 : v === 2 ? 0.012 : 0); },
  shade(info) {
    const p = info.part, v = p.vein ? p.vein(info.x, info.s) : 0;
    if (v === 3) { info.glow = TEAL; info.glowK = p.lit ? 0.4 : 0.2; return p.lit ? TEALHI : mixc(TEALHI, TEAL, 0.5); }
    if (v === 2) { info.glow = TEAL; info.glowK = 0.2; return mixc([236, 248, 244], CRYSTAL.ramp[3], 0.3 - info.lam * 0.2); }
    if (v === 1) { const c = crystalBed(info, p.lit); info.glowK *= 0.45; return c; }
    if (v === 4) { info.val += 0.22; }
    info.val += 0.04;
    return ST5.shade.call(this, info);
  } };
// the cracks: straight jagged fractures branching out from where the blows landed (one net across all the lames)
function crackNet(cx, side) {
  const lines = [];
  const ray = (x, s, a, n, len, seed, depth) => { const pts = [[x, s]]; for (let i = 0; i < n; i++) { a += (hash(i, depth, seed) - 0.5) * 0.7; const l = len * (0.6 + hash(i, depth + 9, seed) * 0.7); x += Math.cos(a) * l; s += Math.sin(a) * l * 0.85; pts.push([x, s]);
      if (depth < 1 && hash(i, 5, seed) > 0.55) ray(x, s, a + (hash(i, 6, seed) > 0.5 ? 0.9 : -0.9), 2, len * 0.6, seed + i * 13, depth + 1); } lines.push(pts); };
  for (const [ix, is, n, sd] of [[0.35, 3.3, 6, 601], [-0.75, 3.95, 4, 602]]) for (let r = 0; r < n; r++) ray(cx + ix * side, is, r / n * Math.PI * 2 + hash(r, 0, sd) * 0.8, 4, 0.28, sd + r * 31, 0);
  return (x, s) => { let d = 9; for (const L of lines) d = Math.min(d, lineD(x, s, L)); return d; };
}
// a plate that has lost some of itself (cut > 0 removes), or is growing back (lit lip); cracks across it
const PLATE = { ...ST5, key: "plate",
  shade(info) {
    const p = info.part;
    if (p.cut) { const e = -p.cut(info.x, info.s); if (e < 0.05) { if (p.lipLit) { info.glow = TEAL; info.glowK = 0.5; return e < 0.022 ? TEALHI : TEAL; } info.val += 0.3 * (1 - e / 0.05); } }
    if (p.cracks && info.face === 0) { const d = p.cracks(info.x, info.s) * G; if (d < 1.3) { if (p.lit && d < 0.6) { info.glow = TEAL; info.glowK = 0.35; return TEAL; } return SHELL.stone[7]; } if (d < 3) info.val += 0.08; }
    return ST5.shade.call(this, info);
  } };
// new plate: paler and clean, no moss, no chips
const FRESH = { ...PLATE, key: "fresh", moss: 0, chip: 0.01, shade(info) { info.val -= 0.1; return PLATE.shade.call(this, info); } };
const SABATON = k => { const top = 4.28 - k * 0.36, w = 1.55 - k * 0.1, bot = top - 0.46; return { top, w, bot }; };
const lamePoly = (cx, k) => { const { top, w, bot } = SABATON(k); return k < 3 ? [[cx - w, top], [cx + w, top], [cx + w, bot + 0.06], [cx, bot - 0.06], [cx - w, bot + 0.06]] : [[cx - w, top], [cx + w, top], [cx + w * 0.75, 2.95], [cx, 2.5], [cx - w * 0.75, 2.95]]; };
// what each stage takes off a lame (positive = gone)
function lameCut(stage, cx, k) {
  const { w } = SABATON(k);
  if (stage === 2) return (x, s) => { const v = fbm(x * 2.6, s * 2.6, 300 + k * 7) * 0.5 + clamp((3.8 - s) / 0.9, 0, 1) * 0.45 + clamp((x - cx) * Math.sign(cx) / w, 0, 1) * 0.35; return (v - 0.6) * 0.8; };
  if (stage === 3) return k === 0 ? (x, s) => (4.0 + (vn(x * 5, 0, 310) - 0.5) * 0.3 + Math.abs(x - cx) * 0.06) - s : null;
  if (stage === 4) return k < 2 ? null : (x, s) => (k === 2 ? 0.55 : 1.0) + (vn(x * 4, s * 4, 320 + k) - 0.5) * 0.25 + clamp(s - 3.0, -1, 0) * 0.1 - Math.abs(x - cx);
  return null;
}
// one leg: the bare foot under it, the greave, the sabaton's lames at the stage, the ankle's crystal, the plate's fall
function leg5(P, side, stage, vein, open) {
  const cx = side * FOOT_X, seed = side > 0 ? 3 : 2;
  if (stage >= 2) {   // the foot under the plate
    const core = [[cx - 1.25, 4.35], [cx + 1.25, 4.35], [cx + 1.38, 3.45], [cx + 1.15, 2.9], [cx + 0.45, 2.55], [cx - 0.45, 2.55], [cx - 1.15, 2.9], [cx - 1.38, 3.45]];
    solid(P, [cx - 1.5, cx + 1.5, 2.4, 4.45], (x, s) => sdPoly(x, s, core) + (vn(x * 3.2, s * 3.2, 330 + side) - 0.5) * 0.12, CORE, { ...UP, seed: seed + 60, moss: 0, lit: open, vein: (x, s) => vein.at(cx, x, s),
      carve: (x, s) => s < 2.95 ? groove(Math.abs(Math.abs(x - cx) - 0.4), 0.035, 0.05) * clamp((2.95 - s) / 0.15, 0, 1) : 0 }, 0.4, (x, s) => cyl(cx, 1.5, 0.4)(x) + clamp((s - 2.6) / 1.7, 0, 1) * 0.3);
  }
  const greave = [[cx - 1.45, 8.2], [cx + 1.45, 8.2], [cx + 1.06, 4.55], [cx + 1.32, 4.12], [cx - 1.32, 4.12], [cx - 1.06, 4.55]];
  solid(P, [cx - 1.5, cx + 1.5, 4.0, P.s1 + 1], (x, s) => sdPoly(x, s, greave), ST5, { ...UP, seed: seed + 10, moss: 0.3, lit: open, breaks: [[cx - side * 0.5, 6.0, 0.48, 0.62], [cx + side * 0.55, 7.05, 0.36, 0.32], [cx + side * 0.2, 5.0, 0.28, 0.22]],
    carve: (x, s) => ridge(Math.abs(x - cx), 0.07, 0.06) + ridge(Math.abs(s - 4.6), 0.04, 0.035) }, 0.15, cyl(cx, 1.6));
  const fresh = stage === 4;
  for (let k = 0; k < 4; k++) {
    const { top, w } = SABATON(k), cut = lameCut(stage, cx, k);
    if (stage === 3 && k > 0) continue;
    const poly = lamePoly(cx, k), sd = cut ? (x, s) => Math.max(sdPoly(x, s, poly), cut(x, s)) : (x, s) => sdPoly(x, s, poly);
    solid(P, [cx - w - 0.1, cx + w + 0.1, 2.4, top + 0.1], sd, fresh && k >= 1 ? FRESH : PLATE, { ...UP, seed: 20 + k, moss: fresh && k >= 1 ? 0 : k === 0 ? 0.6 : 0.2, cut, lipLit: fresh, lit: open,
      cracks: stage === 1 || stage === 2 ? crackNet(cx, side) : null, breaks: k === 1 && !fresh ? [[cx + side * 0.95, 3.72, 0.32, 0.16]] : null }, 0.14, cyl(cx, w + 0.2, 0.3));
    if (!(stage === 2 && k >= 2) && stage !== 3 && !(fresh && k >= 2)) for (const rx of [-1, 1]) dome(P, cx + rx * (w - 0.18), top - 0.2, 0.07, 0.07, BRONZE, { seed: 40 + k });
  }
  for (const w of [-1, 1]) cluster(P, cx + w * 1.25, 4.15, 5, 1.35, Math.PI / 2 + w * 0.75, 0.8, seed + w, CRYSTAL, { lit: open });
  cluster(P, cx - side * 0.5, 6.4, 4, 1.1, Math.PI / 2 - side * 0.4, 0.7, seed + 7, CRYSTAL, { lit: open });
  if (stage >= 2) {   // the plate's fall, in front: slabs of lame and grit
    const slabs = stage === 2 ? [[1.55, 2.3, 0.4, 0.2, 0.3]] : [[1.7, 2.25, 0.6, 0.22, -0.25], [-1.6, 2.2, 0.48, 0.2, 0.4], [0.5, 2.05, 0.38, 0.16, 0.1]];
    for (const [dx, ds, hw, hh, tilt] of slabs) { const x0 = cx + dx * side, c = Math.cos(tilt), sn = Math.sin(tilt), pts = [[-hw, -hh], [hw, -hh * 0.7], [hw * 0.8, hh], [-hw * 0.9, hh * 0.8]].map(([a, b]) => [x0 + a * c - b * sn, ds + a * sn + b * c]);
      solid(P, [x0 - hw - 0.2, x0 + hw + 0.2, ds - hw - 0.2, ds + hw + 0.2], (x, s) => sdPoly(x, s, pts), PLATE, { ...UP, seed: 350 + dx * 10, moss: 0.2 }, 0.08, null); }
    for (let i = 0; i < (stage === 2 ? 3 : 6); i++) { const a = hash(i, 1, 360) * 2 - 1, d = 1.0 + hash(i, 2, 360) * 1.1; { const gx = cx + a * d * side, gs = 2.1 + hash(i, 3, 360) * 0.4, r = 0.07 + hash(i, 4, 360) * 0.08, t = hash(i, 5, 360) * 3; const pts = [0, 1, 2, 3, 4].map(q => [gx + Math.cos(t + q * 1.26) * r * (0.7 + hash(q, i, 361) * 0.5), gs + Math.sin(t + q * 1.26) * r * 0.7]); solid(P, [gx - 0.2, gx + 0.2, gs - 0.2, gs + 0.2], (x, s) => sdPoly(x, s, pts), ST5, { ...UP, moss: 0, seed: 370 + i }, 0.05, null); } }
  }
  if (open) P.halo(cx, 3.5, 2.0, TEAL, stage === 3 ? 0.2 : 0.14);
}
const STAGES = [["Closed", "Whole plate, as round 4: the glyph is no longer cut in the plate, it lives in the vein under it."], ["Cracked", "Cracks across the lames, lit teal while the foot is open after a stamp."], ["Crumbling", "Pieces of the lames fall away onto the bare foot; the vein shows through the gaps; the first slab and grit on the floor."], ["Broken off", "The sabaton is gone but for a stub under the greave: a bare stone foot with the vein and its glyph, lit. Slabs of the plate lie round it."], ["Plating over", "New plate, pale and clean, grows down from the ankle and in from the sides, its growing edge lit; the glyph closes last."]];
// a picture of the right foot at a stage (open: lit, as just stamped), or the whole standing pair with the right foot broken off
function paint5Foot(vein, stage) { NEXT = 10; const P = new Pic(FOOT_X - 2.5, FOOT_X + 2.5, 1.9, 6.2); leg5(P, 1, stage, vein, stage !== 0); occlude(P); rim(P); finish(P, 2); return P; }
function paint5Stand(vein) { NEXT = 10; const P = new Pic(...VIEWS.stand); leg5(P, -1, 0, vein, false); leg5(P, 1, 3, vein, true); occlude(P); rim(P); finish(P, 2); return P; }
