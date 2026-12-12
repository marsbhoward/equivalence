// ---------- round 31: the Drape turned. No cape. The sheer top is one piece from the high collar to the panel's point;
// the black corset laces in front and is plain behind; the panel hangs from the corset's point and trails to her left
// (her cat side), so facing left we see across its breadth and facing right only its edge. ----------

function sideViewDrape(D, P, s) {
  const human = s < 0, sg = Math.sign(MIRX), wide = () => { MIRX = sg * SIDEW; }, plain = () => { MIRX = sg; };
  HOLEAT = [];
  const tailSide = () => { plain(); const bw = WP.on; const pts = tailPts({ ...P, tailX: (tailbone(D) ? -3.45 : human ? -0.9 : -0.3) * SIDEW, tailY: tailbone(D) ? -25.6 : -25.4, tailFlip: 1 }); WP.on = 0; tail(D, P, pts); WP.on = bw; wide(); };
  wide();
  { const bw = WP.on; WP.on = 0; armSide(D, P, false, s); WP.on = bw; }
  drapeLegSide(D, P, false, s);
  if (human) tailSide();
  drapeLegSide(D, P, true, s);
  torsoSide(D, P, s);
  drapeBriefSide(D, P, s);
  drapeTopSide(D, P, s);
  if (!off(P, "corset")) drapeCorsetSide(D, P, s);
  if (!human) tailSide();
  drapePanelSide(D, P, s);
  if (human) drapeCordSide(D, P);
  drapeCollarSide(D, P, s);
  plain(); headSide(D, P, s); wide();
  { const bw = WP.on; WP.on = 0; armSide(D, P, true, s); WP.on = bw; }
  plain();
}

// the leg: the dark stocking to the thigh, ref 3's plate over it from mid-thigh (the cop winged, the greave, the broad
// sabaton with a strap over the instep); her cat leg steps forward
function drapeLegSide(D, P, near, s) {
  const dk = near ? 0 : 0.14, i = (near ? s < 0 : s > 0) ? 0 : 1, fwd = i === 1, lo = off(P, i ? "legL" : "legR");
  const Wk = P.wl ? P.wl[i] : null;   // round 42: walking
  const hx = Wk ? Wk.hx : fwd ? 0.85 : -0.05, kx = Wk ? Wk.kx : fwd ? 2.7 : 0.0, ax = Wk ? Wk.ax : fwd ? 2.1 : -1.3, ky = Wk ? Wk.ky : -13.2, ay = Wk ? Wk.ay : -2.4;
  const T = Wk ? sideChain(Wk) : [[hx, -24.2, 3.6 * Limb], [lerp(hx, kx, 0.45) + 0.4, -19.5, 2.4 * Limb], [kx + 0.1, ky, 1.6 * Limb], [kx - 0.35, -10.2, 1.85 * Limb], [ax, -5.5, 1.2 * Limb], [ax - 0.1, -2.4, 0.85 * Limb]];
  tube(body, T, info => {
    const { ly } = info;
    if (!lo && ly > STOCKR) return ly < STOCKR + 0.6 ? D.plate.at(clamp(info.val * 0.4 + 0.45, 0, 1)) : plateTone(D, info, 0.02 + dk);
    if (ly > STOCKY) return ly < STOCKY + 0.6 ? tone(STOCK, info, -0.12 + dk, 0.3, 10) : tone(STOCK, info, 0.02 + dk, 0.5, 10, [190, 196, 240]);
    return D.skin ? skinTone(D, info, 0.04 + dk) : furTone(D, info, 0.02 + dk, Math.PI / 2);
  }, { k: 1 });
  if (!lo) {
    const G = [[kx + 0.05, ky + 0.6, 2.05], [lerp(kx, ax, 0.45), lerp(ky, ay, 0.45), 1.6], [ax - 0.05, ay, 1.35]];
    tube(body, G, (info, q) => {
      let c = plateTone(D, info, 0.04 + dk);
      if (Math.abs(q.v) > 0.82) c = trimTone(D, info, 0.1 + dk);
      if (info.ly > ky + 3.5 && Math.abs(((info.ly - ky) % 3.4) - 0.1) < 0.16) c = D.plate.at(0.95);
      return c;
    }, { k: 1 });
    const cx = kx + 0.1 + 1.0 * Limb, cop = copXf([[cx - 0.4, ky - 3.3], [cx + 1.1, ky - 1.0], [cx + 1.0, ky + 1.9], [cx - 0.2, ky + 2.3], [cx - 1.2, ky + 0.4]], Wk);
    if (near) { const wg = copXf([[cx - 0.9, ky - 1.7], [cx - 3.0, ky - 0.6], [cx - 1.3, ky + 1.6]], Wk); part(polyBox(wg), (x, y) => up(pillow(polySd(wg, x, y), 0.9, 1.1), 3.8), info => polySd(wg, info.lx, info.ly) > -0.3 ? trimTone(D, info, dk) : plateTone(D, info, 0.06 + dk), { k: 1.6 }); }
    part(polyBox(cop), (x, y) => up(pillow(polySd(cop, x, y), 1.4, 1.7), 4.5), info => polySd(cop, info.lx, info.ly) > -0.35 ? trimTone(D, info, dk) : plateTone(D, info, -0.04 + dk), { k: 1.6 });
  }
  const fx = ax - 0.1, fp = footXf([[fx - 1.25, -2.7], [fx + 0.9, -2.9], [fx + 1.9, -1.7], [fx + 3.5, -0.5], [fx + 3.6, 0.1], [fx + 1.2, 0.35], [fx - 1.3, 0.25]], Wk);
  part(polyBox(fp), (x, y) => up(pillow(polySd(fp, x, y), 0.8, 1.1), 4), info => plateTone(D, info, 0.06 + dk), { k: 1.6 });
  line(body, footXf([[fx + 0.9, -2.75], [fx + 1.6, -0.1]], Wk), 0.7, () => D.plate.at(0.85));   // the strap over the instep
}

// the black brief from the side: a narrow front, the sides cut up over the hip bone, a high-cut back
function drapeBriefSide(D, P, s) {
  const fr = [[1.8, -26.9], [3.0, -26.8], [2.45, -22.9], [1.0, -21.9]], bk = [[-3.7, -26.6], [-2.3, -26.7], [-1.6, -23.2], [-3.4, -23.6]];
  for (const q of [fr, bk]) part(polyBox(q), (x, y) => up(pillow(polySd(q, x, y), 0.6, 0.8), 5.2), info => leatherTone(D, info, 0.08), { k: 2 });
  line(body, [[2.0, -26.8], [0.2, -28.6], [-2.4, -26.6]], 1.4, () => D.corsetL.at(0.3));   // the string over the hip bone
}

// the sheer top from the side: up the neck under the collar, over the shoulder under the plate, over the bust, and on
// down her front under the corset to the panel's point; behind, down to the corset. Her skin and the bust show through.
function drapeTopSide(D, P, s) {
  if (BZ !== null) return drapeTopSideBZ(D, P, s);
  const J = (P.jig || {})[s] || [0, 0, 0], jx = J[0] * 0.3, jy = J[1];
  let bx = 3.4 + jx, by = -38.3 + jy, ex = 1.6, ey = 2.25;
  if (ONEB) { const O = ONEB.side; bx = O.bx + jx; by = O.by + jy; ex = O.ex; ey = O.ey; }
  const inB = (x, y) => { const u = (x - bx) / ex, v = (y - by) / (y < by ? ey * 1.25 : ey * 0.95); return u * u + v * v; };
  // the bust, its skin, the underside in shadow; the areola at its front
  part([2.2, -43, 7.2, -34.4], (x, y) => {
    let d = inB(x, y); if (x < bx - 0.6 && y < by + 1.6) d = Math.min(d, ((y - by) / (ey * 1.25)) ** 2 + 0.2);
    if (x < 2.6) return -1; if (d > 1) return -(Math.sqrt(d) - 1) * 3;
    return 5.6 + 1.9 * Math.sqrt(1 - d);
  }, info => skinTone(D, info, 0.02 + 0.5 * sm((info.ly - by + 0.3) / ey) + 0.25 * sm((inB(info.lx, info.ly) - 0.75) / 0.25) * (info.ly > by ? 1 : 0)), { k: 1.8, noContact: true });
  const A = D.areola, nx = bx + ex - 0.18, ny = by + 0.1;
  if (A) for (let Y = PYi(ny - A.r) - 1; Y <= PYi(ny + A.r) + 1; Y++) for (let X = Math.min(PXi(nx - 0.9), PXi(nx + 0.5)); X <= Math.max(PXi(nx - 0.9), PXi(nx + 0.5)); X++) {
    const i = Y * W + X; if (body.a[i] < 0.5) continue;
    const rr = Math.hypot((LX(X) - nx) / 0.55, (LY(Y) - ny) / (A.r * 0.92)); if (rr > 1 || inB(LX(X), LY(Y)) > 1) continue;
    const c = [body.c[i * 3], body.c[i * 3 + 1], body.c[i * 3 + 2]], k = A.k * (1 - sm((rr - 0.72) / 0.28));
    const o = mixc(c, mixc(c.map(v => v * 0.34), [112, 50, 50], A.rose), k); body.c[i * 3] = o[0]; body.c[i * 3 + 1] = o[1]; body.c[i * 3 + 2] = o[2];
  }
  // the cloth
  const fbot = -22.9, cling = (x, y) => A ? Math.exp(-(((x - nx) / 0.6) ** 2) - (((y - ny) / A.r) ** 2)) : 0;
  part([-4.8, -46, 7.4, -22], (x, y) => {
    if (y < -45.6) return -1;
    const f = profAt(PROF_F, y) + 0.2, b = profAt(PROF_B, y) - 0.2, ib = inB(x, y);
    const bot = lerp(-27.6, fbot, sm((x - 0.4) / 2.2));   // round the waist under the corset; in front it runs on to the point
    if (y > bot) return -(y - bot) * 2;
    if (x < b) return -(b - x) * 2; if (x > f && ib >= 1) return -(x - f) * 2;
    const r = (x - (f + b) / 2) / ((f - b) / 2);
    let h = 3.0 * Math.sqrt(Math.max(0, 1 - Math.min(1, r * r))) + 7.6 + 0.22 * Math.sin(x * 1.6 + y * 0.5) + 0.15 * Math.sin(y * 2.1 - x * 0.7);
    if (ib < 1) h += 1.9 * Math.sqrt(1 - ib) + 0.25 * Math.sin(x * 1.2 - y * 0.8);
    return h;
  }, info => sheerTone(cling(info.lx, info.ly) > 0.05 ? { ...D, sheer: lerp(D.sheer || 1, 0.18, cling(info.lx, info.ly) * A.cling) } : D, info,
    linenTone(D, info, 0.02 + (inB(info.lx, info.ly) < 1 ? 0.3 * sm((info.ly - by) / ey) : 0))), { k: 2.4, noContact: (D.sheer || 1) < 1 });
}

// the corset from the side: under the bust to a deep point in front, cut high over the hip, a shallower point behind;
// the front lacing's edge, a rosette on the hip edge
function drapeCorsetSide(D, P, s) {
  const yT = -36.9, F = 2.95, B = -3.6;
  const yB = x => { const u = clamp((x - B) / (F - B), 0, 1); return u > 0.55 ? lerp(-28.0, -22.6, Math.pow((u - 0.55) / 0.45, 1.6)) : lerp(-26.5, -28.0, sm(u / 0.55)); };
  part([-5, yT - 0.5, 4.2, -22], (x, y) => {
    if (y < yT || y > yB(x)) return -1;
    const f = profAt(PROF_F, y) + 0.35, b = profAt(PROF_B, y) - 0.35; if (x > f) return -(x - f) * 2; if (x < b) return -(b - x) * 2;
    const r = (x - (f + b) / 2) / ((f - b) / 2);
    return 3.4 * Math.sqrt(Math.max(0, 1 - r * r)) + 9.4 + 0.2 * Math.abs(Math.sin(x * 1.3));
  }, info => {
    const { lx, ly } = info, f = profAt(PROF_F, ly) + 0.35, seam = Math.abs(Math.sin(lx * 1.3 + Math.PI / 2)) < 0.1;
    if (ly < yT + 0.35 || ly > yB(lx) - 0.35) return D.corsetL.at(0.9);
    if (f - lx < 0.45) return mixc(leatherTone(D, info), D.lace.at(0.7), 0.5);   // the lacing at the front edge
    if (seam) return mixc(leatherTone(D, info), D.corsetL[1], 0.35);
    return leatherTone(D, info);
  }, { k: 2.4 });
  for (let y = -35.2; y < -24.6; y += 1.2) { const f = profAt(PROF_F, y) + 0.35; line(front, [[f - 0.35, y], [f + 0.05, y + 1.2]], 0.9, () => D.lace.at(0.7)); }
  const rx = 0.6, ry = yB(0.6) + 0.1;   // the rosette on the hip edge
  for (let k = 0; k < 7; k++) { const a = k / 7 * Math.PI * 2; fillEll(front, rx + Math.cos(a) * 0.62, ry + Math.sin(a) * 0.58, 0.45, 0.42, (u, v) => D.rosette.at(clamp(0.3 + (u + v) * 0.3, 0, 1))); }
  fillEll(front, rx, ry, 0.42, 0.4, (u, v) => D.rosette.at(clamp(0.1 + (u + v) * 0.35, 0, 1)));
}

// the panel from the side: from the corset's point, over the front of her thighs, to the floor. It trails out to her
// left, so facing left it spreads toward us, its breadth sheer over the cat leg; facing right only its edge shows.
function drapePanelSide(D, P, s) {
  const human = s < 0, tat = P.tear ?? P.tatter ?? 0, top = -24.2;
  const fr = y => { const u = clamp((y - top) / 24.2, 0, 1); return 2.9 + 1.7 * sm(u / 0.45) + 0.5 * u; };
  const bk = y => { const u = clamp((y - top) / 24.2, 0, 1); return fr(y) - (human ? 1.1 + 0.9 * u : 0.9 + 4.8 * Math.pow(u, 1.6)); };
  const hem = x => 0.4 + 0.18 * Math.sin(x * 1.9) - (tat ? tat * (8 + 7 * hash(Math.floor(x * 1.5), 9, 43)) : 0);
  part([-2.5, top - 0.5, 6, 1.2], (x, y) => {
    if (y < top || y > hem(x)) return -1;
    const e = Math.min(x - bk(y), fr(y) - x); if (e < 0) return e * 2;
    const u = clamp((y - top) / 24.2, 0, 1);
    return 13 + 0.9 * Math.sin(x * 1.4 + u * 3) * (0.3 + u) + Math.min(e, 0.5) * 0.8;
  }, info => {
    const { lx, ly } = info;
    if (!human && lx - bk(ly) < 0.5 && ly > top + 6) return sheerTone(D, info, D.linen.at(clamp(info.val * 0.5 + 0.45, 0, 1)));   // the lining at the turned edge
    return sheerTone(D, info, linenTone(D, info, 0.0));
  }, { k: 2.8 });
}

// the braid from her right hip, swagged across the front of the thigh into the panel's top (seen on her human side)
function drapeCordSide(D, P) {
  const pts = []; for (let j = 0; j <= 20; j++) { const u = j / 20; pts.push([lerp(-0.4, 3.0, u), lerp(-27.6, -24.2, u) + Math.sin(u * Math.PI) * 3.6]); }
  for (let j = 0; j < pts.length - 1; j++) line(front, [pts[j], pts[j + 1]], 1.45, (u, sx, sy) => { const k = (j + u) % 2 < 1; return D.cordC.at(clamp((k ? 0.12 : 0.4) + (sx + sy) * 0.3 * (k ? 1 : -1), 0, 1)); });
}

// the high collar from the side: wrapped up the neck to under the jaw, bunched folds falling onto the top of her chest;
// the bar across the collarbones
function drapeCollarSide(D, P, s) {
  const DS = { ...D, sheer: Math.min(1, (D.sheer || 1) + 0.15) };
  part([-2.6, -48.2, 3.8, -40.4], (x, y) => {
    if (y < -47.4 + Math.max(0, x - 1.4) * 0.3 || y > -40.8) return -1;
    const b = y < -45 ? -1.9 : lerp(-1.9, 0.6, sm((y + 45) / 4)), f = y < -45.6 ? 2.3 : lerp(2.3, 3.2, sm((y + 45.6) / 2)) - Math.max(0, y + 42.4) * 0.9;
    const e = Math.min(x - b, f - x); if (e < 0) return e * 2;
    return 10.8 + 0.45 * Math.sin(y * 3.2 + x * 0.8) + 0.35 * Math.sin(x * 2.3 - y * 1.2) + Math.min(e, 0.5);
  }, info => sheerTone(DS, info, linenTone(D, info, -0.02)), { k: 2.7, noContact: true });
  if (D.bar && !off(P, "bar")) part([-1.2, -44.6, 3.6, -42.4], (x, y) => {   // the bar, end on: from under the pauldron to the front of the chest
    const yc = -43.5 + 0.1 * x; if (Math.abs(y - yc) > 0.5 || x < -0.8 || x > 3.0) return -1;
    return 12 + 0.4 * Math.sqrt(Math.max(0, 1 - ((y - yc) / 0.5) ** 2));
  }, info => plateTone(D, info, -0.02), { k: 2 });
}

// ref 3's pauldron from the side: four broad lames stepping down the upper arm, the rosette at its front
function bigPauldronSide(D, P, side, dk) {
  for (let k = 3; k >= 0; k--) {
    const cx = -0.5 + k * 0.08, cy = -44.0 + k * 1.45, rx = 2.45 - k * 0.12, ry = 1.75;
    part([cx - rx - 0.3, cy - ry - 0.3, cx + rx + 0.3, cy + ry * 0.7 + 0.3], (x, y) => {
      const u = (x - cx) / rx, v = (y - cy) / ry, d = Math.hypot(u, v); if (y > cy + ry * 0.62) return -1;
      return d > 1 ? -(d - 1) * 2 : 1.8 * Math.sqrt(1 - d * d) + 14 - k * 0.45;
    }, info => { const v = (info.ly - cy) / ry; return v > 0.42 ? D.plate.at(0.97) : v > 0.3 ? D.plate.at(0.55) : plateTone(D, info, -0.02 + dk); }, { k: 1.8 });
  }
  const rx = 1.45, ry = -43.6;
  for (let k = 0; k < 7; k++) { const a = k / 7 * Math.PI * 2; fillEll(front, rx + Math.cos(a) * 0.5, ry + Math.sin(a) * 0.58, 0.38, 0.42, (u, v) => D.plate.at(clamp(0.3 + (u + v) * 0.3, 0, 1))); }
  fillEll(front, rx, ry, 0.36, 0.4, (u, v) => D.plate.at(clamp(0.1 + (u + v) * 0.35, 0, 1)));
}

// ---------- from behind ----------
function backViewDrape(D, P) {
  HOLEAT = [];
  { const keep = HOLES; panelR(D, P); HOLES = keep; }   // the panel's trailing hem shows past her cat leg and between her legs
  drapeLegsBack(D, P);
  torsoBack(D, P);
  drapeBriefBack(D, P);
  drapeBackBodice(D, P);
  { const bw = WP.on; const pts = tailPts({ ...P, tailX: 0, tailY: -27.6 }); WP.on = 0; tail(D, P, pts); WP.on = bw; }
  if (!off(P, "corset")) drapeCorsetBack(D, P);
  { const bw = WP.on; WP.on = 0; armsBack(D, P); WP.on = bw; }
  for (const s of [-1, 1]) if (!off(P, s < 0 ? "plR" : "plL")) pauldron(D, P, s);
  drapeCollarBack(D, P);
  headBack(D, P);
}

function drapeLegsBack(D, P) {
  for (let i = 0; i < 2; i++) {
    const h = P.hip[i], k = P.knee[i], f = P.foot[i], T = [], lo = off(P, i ? "legL" : "legR");
    for (let j = 0; j <= 6; j++) { const u = j / 6; T.push([lerp(h[0], k[0], u), lerp(h[1], k[1], u), (lerp(3.6, 2.1, u) + Math.sin(u * Math.PI) * 0.25) * Limb]); }
    for (let j = 1; j <= 8; j++) { const u = j / 8; T.push([lerp(k[0], f[0], u), lerp(k[1], f[1], u), (1.9 + Math.sin(clamp(u * 1.4, 0, 1) * Math.PI) * 0.75 - u * 0.95) * Limb]); }
    tube(body, T, (info, q) => {
      const { ly } = info;
      if (!lo && ly > STOCKR) {
        let c = ly < STOCKR + 0.6 ? D.plate.at(clamp(info.val * 0.4 + 0.45, 0, 1)) : plateTone(D, info, 0.02);
        if (Math.abs(q.v) < 0.09 && ly > k[1] - 1) c = D.plate.at(0.9);   // the seam down the back
        if (Math.abs(ly - k[1]) < 1.1 && Math.abs(q.v) < 0.55) c = D.plate.at(0.85 - (Math.abs(((ly - k[1]) * 2.2) % 1) < 0.2 ? 0 : 0.2));   // the lames at the back of the knee
        return c;
      }
      if (ly > STOCKY) return ly < STOCKY + 0.6 ? tone(STOCK, info, -0.12, 0.3, 10) : tone(STOCK, info, 0.02, 0.5, 10, [190, 196, 240]);
      return D.skin ? skinTone(D, info, 0.04) : furTone(D, info, 0.02, Math.PI / 2);
    }, { k: 1 });
    if (!lo) { const o = i ? 1 : -1, wg = [[k[0] + o * 1.4, k[1] - 1.6], [k[0] + o * 3.2, k[1] - 0.4], [k[0] + o * 1.6, k[1] + 1.4]]; part(polyBox(wg), (x, y) => up(pillow(polySd(wg, x, y), 0.9, 1.1), 2.5), info => plateTone(D, info, 0.1), { k: 1.6 }); }
    fillEll(body, f[0], f[1] + 0.4, 1.45, 1.05, (u, v) => D.plate.at(clamp(0.4 + (u + v) * 0.28, 0, 1)));
  }
}

function drapeBriefBack(D, P) {
  const br = [[-5.5 * Hp, -26.9], [5.5 * Hp, -26.9], [3.0, -25.4], [0.9, -22.4], [-0.9, -22.4], [-3.0, -25.4]];
  part(polyBox(br), (x, y) => up(pillow(polySd(br, x, y), 0.8, 1), 5.4 + 0.9 * Math.sqrt(Math.max(0, 1 - ((Math.abs(x) - 2.45) / 3) ** 2))), info => leatherTone(D, info, 0.08), { k: 2 });
  for (const s of [-1, 1]) line(body, [[s * 5.6 * Hp, -26.9], [s * 6.6 * Hp, -28.6]], 1.4, () => D.corsetL.at(0.3));
}

// the sheer top across her back, from the shoulders down under the corset to the waist
function drapeBackBodice(D, P) {
  part([-9, -46, 9, -27], (x, y) => {
    if (y < -45.2 + Math.max(0, Math.abs(x) - 2.6) * 0.55 || y > -27.6 + 0.02 * x * x) return -1;
    const hw = Prof(y) + 0.25, e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; return 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 6.6 + Math.min(e, 0.35) + 0.22 * Math.sin(x * 1.6 + y * 0.5) + 0.15 * Math.sin(y * 2.1 - x * 0.7) + 0.4 * Math.exp(-(((Math.abs(x) - 2.5) / 1.3) ** 2) - (((y + 40.6) / 2.0) ** 2));
  }, info => sheerTone(D, info, linenTone(D, info, 0.02)), { k: 2.4, noContact: (D.sheer || 1) < 1 });
}

// the corset from behind: plain, its seams, a shallow point at the small of the back, cut high over the hips
function drapeCorsetBack(D, P) {
  const yT = x => -36.9 + 0.15 * (x / 4) ** 2, yB = x => { const ax = Math.abs(x); return lerp(-26.4, -28.0, Math.pow(clamp(ax / 6.2, 0, 1), 0.7)); };
  part([-9, -37.6, 9, -25], (x, y) => { if (y < yT(x) || y > yB(x)) return -1; const h = corsetH(x, y); return h > 0 ? h + 7 : h; }, info => {
    const { lx, ly } = info, seam = Math.abs(Math.sin(lx * 1.3 + Math.PI / 2)) < 0.1;
    if (ly < yT(lx) + 0.35 || ly > yB(lx) - 0.35) return D.corsetL.at(0.9);
    if (seam && Math.abs(lx) > 0.4) return mixc(leatherTone(D, info), D.corsetL[1], 0.35);
    return leatherTone(D, info);
  }, { k: 2.4 });
}

// the high collar from behind: wrapped round the back of the neck under the hair
function drapeCollarBack(D, P) {
  const DS = { ...D, sheer: Math.min(1, (D.sheer || 1) + 0.15) };
  part([-3.6, -48.2, 3.6, -44], (x, y) => {
    if (y < -47.4 || y > -44.4 + 0.25 * x * x / 4) return -1;
    const w = lerp(2.15, 2.85, sm((y + 47.6) / 2.2)), e = w - Math.abs(x); if (e < 0) return e;
    return 2.4 * Math.sqrt(Math.max(0, 1 - (x / w) ** 2)) + 8.6 + 0.45 * Math.sin(y * 3.2 + x * 0.8) + Math.min(e, 0.5);
  }, info => sheerTone(DS, info, linenTone(D, info, -0.02)), { k: 2.7, noContact: true });
}
