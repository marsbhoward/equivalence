// ---------- round 29: the Mail turned. No cape. The cuirass is a shell (a backplate behind), the corset buckles in front and
// laces behind, the open-ring skirt is closed round her human side and the back and slit across her cat thigh, so facing
// right her cat leg steps out in front of the skirt and facing left it stands clear of it. ----------

// the profile: s = -1 her human side toward us, 1 her cat side (as sideView)
function sideViewMail(D, P, s) {
  const human = s < 0, sg = Math.sign(MIRX), wide = () => { MIRX = sg * SIDEW; }, plain = () => { MIRX = sg; };
  const skirtOn = !off(P, "mail");
  const tailSide = () => { plain(); const bw = WP.on; const pts = tailPts({ ...P, tailX: (tailbone(D) ? -3.45 : human ? -0.9 : -0.3) * SIDEW, tailY: tailbone(D) ? -25.6 : -25.4, tailFlip: 1 }); WP.on = 0; tail(D, P, pts); WP.on = bw; wide(); };
  wide();
  { const bw = WP.on; WP.on = 0; armSide(D, P, false, s); WP.on = bw; }
  mailLegSide(D, P, false, s);
  if (human) tailSide();
  torsoSide(D, P, s);
  briefSide(D, P, s);   // under the open rings, and bare once the skirt has gone
  if (human) { mailLegSide(D, P, true, s); if (skirtOn) skirtSide(D, P, s); }
  else { if (skirtOn) skirtSide(D, P, s); mailLegSide(D, P, true, s); tailSide(); }
  corsetSide(D, P, s);
  cuirassSide(D, P, s);
  if (!off(P, "gorget")) gorgetSide(D, P);
  if (D.collar && !off(P, "collar")) collarSide(D, P, s);
  plain(); headSide(D, P, s); wide();
  { const bw = WP.on; WP.on = 0; armSide(D, P, true, s); WP.on = bw; }
  plain();
}

// a leg from the side in the Mail: the bare thigh, the red strap, ref 1's boot from the knee (a broad cop winged to the
// outside, a flared greave, a broad sabaton in two lames). Her left (cat) leg steps forward, as in the Court.
function mailLegSide(D, P, near, s) {
  const dk = near ? 0 : 0.14, i = (near ? s < 0 : s > 0) ? 0 : 1, fwd = i === 1, lo = off(P, i ? "legL" : "legR");
  const Wk = P.wl ? P.wl[i] : null;   // round 42: walking
  const hx = Wk ? Wk.hx : fwd ? 0.85 : -0.05, kx = Wk ? Wk.kx : fwd ? 2.7 : 0.0, ax = Wk ? Wk.ax : fwd ? 2.1 : -1.3, ky = Wk ? Wk.ky : -13.2, ay = Wk ? Wk.ay : -2.4;
  const T = Wk ? sideChain(Wk) : [[hx, -24.2, 2.75 * Limb], [lerp(hx, kx, 0.45) + 0.4, -19.5, 2.4 * Limb], [kx + 0.1, ky, 1.6 * Limb], [kx - 0.35, -10.2, 1.85 * Limb], [ax, -5.5, 1.2 * Limb], [ax - 0.1, -2.4, 0.85 * Limb]];
  T[0][2] = 3.6 * Limb;
  tube(body, T, info => D.skin ? skinTone(D, info, 0.04 + dk) : furTone(D, info, 0.02 + dk, Math.PI / 2), { k: 1 });
  // the strap round the thigh, its buckle on the outside (toward us on the near leg)
  const GB = Wk ? thighBand(Wk, STOCKY + 0.5) : null, gc = GB ? GB[2][0] : lerp(hx, lerp(hx, kx, 0.45) + 0.4, 0.72), gy = GB ? GB[2][1] : STOCKY + 0.5;
  line(body, GB ? [GB[0], GB[1]] : [[gc - 2.4 * Limb - 0.1, gy + 0.2], [gc + 2.4 * Limb + 0.2, gy - 0.3]], 2.2, (u, sx, sy) => mixc(D.strap.at(sy < -0.3 ? 0.25 : sy > 0.4 ? 0.75 : 0.5), [0, 0, 0], dk * 2));
  if (near) fillEll(body, gc - 0.15, gy, 0.5, 0.42, (u, v) => (D.buckle === "gold" ? D.gold : STEEL)[u + v < 0 ? 1 : 3]);
  if (!lo) {
    // the greave: flared at the knee, down to the ankle, its seam lines
    const G = [[kx + 0.05, ky + 0.6, 2.05], [lerp(kx, ax, 0.45), lerp(ky, ay, 0.45), 1.6], [ax - 0.05, ay, 1.35]];
    tube(body, G, (info, q) => {
      let c = plateTone(D, info, 0.04 + dk);
      if (Math.abs(q.v) > 0.82) c = trimTone(D, info, 0.1 + dk);
      if (info.ly > ky + 3.5 && Math.abs(((info.ly - ky) % 3.4) - 0.1) < 0.16) c = D.plate.at(0.95);
      return c;
    }, { k: 1 });
    // the knee cop: a broad shell over the front of the knee, the wing to the outside seen flat on the near leg
    const cx = kx + 0.1 + 1.0 * Limb, cop = copXf([[cx - 0.4, ky - 3.3], [cx + 1.1, ky - 1.0], [cx + 1.0, ky + 1.9], [cx - 0.2, ky + 2.3], [cx - 1.2, ky + 0.4]], Wk);
    if (near) { const wg = copXf([[cx - 0.9, ky - 1.7], [cx - 3.0, ky - 0.6], [cx - 1.3, ky + 1.6]], Wk); part(polyBox(wg), (x, y) => up(pillow(polySd(wg, x, y), 0.9, 1.1), 3.8), info => polySd(wg, info.lx, info.ly) > -0.3 ? trimTone(D, info, dk) : plateTone(D, info, 0.06 + dk), { k: 1.6 }); }
    part(polyBox(cop), (x, y) => up(pillow(polySd(cop, x, y), 1.4, 1.7), 4.5), info => polySd(cop, info.lx, info.ly) > -0.35 ? trimTone(D, info, dk) : plateTone(D, info, -0.04 + dk), { k: 1.6 });
  }
  // the sabaton: broad, its toe blunt-pointed, two lames over the instep
  const fx = ax - 0.1, fp = footXf([[fx - 1.25, -2.7], [fx + 0.9, -2.9], [fx + 1.9, -1.7], [fx + 3.5, -0.5], [fx + 3.6, 0.1], [fx + 1.2, 0.35], [fx - 1.3, 0.25]], Wk);
  part(polyBox(fp), (x, y) => up(pillow(polySd(fp, x, y), 0.8, 1.1), 4), info => {
    const { lx, ly } = info;
    if (!lo && (Math.abs(lx - (fx + 1.3)) < 0.13 || Math.abs(lx - (fx + 2.3)) < 0.13) && ly < -0.4) return D.plate.at(0.92);
    return plateTone(D, info, 0.06 + dk);
  }, { k: 1.6 });
}

// the open-ring skirt from the side. Facing right (her human side): closed from the back round to the front of her thigh,
// to the floor; her cat leg steps out past its front edge. Facing left: only the back half, its edge falling behind her
// cat thigh from the slit's top at the hip; the band across the hip above the slit.
function skirtSide(D, P, s) {
  const human = s < 0, top = -26.4, tat = P.tear ?? P.tatter ?? 0;
  const hem = x => -0.8 + 0.25 * Math.sin(x * 0.9) - (tat ? tat * (6 + 6 * hash(Math.floor(x * 1.4), 3, 41)) : 0);
  const bk = y => lerp(-4.4, -8.2, Math.pow(clamp((y - top) / 26, 0, 1), 1.2));   // the back edge, over the seat and flaring
  const fr = human ? (y => lerp(3.0, 2.0, clamp((y - top) / 26, 0, 1)))   // the front: the middle of her front, over the human thigh
    : (y => y < -22.6 ? lerp(3.0, -0.6, sm((y - top) / 3.8)) : lerp(-0.6, -1.9, clamp((y + 22.6) / 22, 0, 1)));   // the slit: across the hip, then behind the cat thigh
  part([-8, top - 0.5, 3.6, 0.5], (x, y) => {
    if (y < top || y > hem(x)) return -1;
    const e = Math.min(x - bk(y), fr(y) - x); if (e < 0) return e * 2;
    const u = (x - bk(y)) / (fr(y) - bk(y));
    return 4.4 + 1.6 * Math.sin(u * Math.PI * 0.85 + 0.2) + 0.5 * Math.sin(x * 1.3 + y * 0.06) * (0.3 + clamp((y + 22) / 20, 0, 1)) + Math.min(e, 0.5) * 0.9;
  }, info => {
    const { lx, ly } = info;
    if (ly > hem(lx) - 1.1 && D.mailHem === "gold" && !tat) return mailTone(D, info, -0.05, D.gold, true);
    const edge = Math.min(lx - bk(ly), fr(ly) - lx, hem(lx) - ly);
    return mailTone(D, info, edge < 0.5 ? 0.12 : 0, D.mail, edge < 0.55 || ly < top + 0.9);
  }, { k: 1.8 });
}

// the corset from the side: steel panels round the waist, the three straps buckled at the front, the lacing's edge behind
function corsetSide(D, P, s) {
  const human = s < 0, yT = -33.5, yB = x => -25.4 + 0.9 * sm((x - 0.6) / 2.2);
  part([-5, yT - 0.5, 4.2, -24], (x, y) => {
    if (y < yT || y > yB(x)) return -1;
    const f = profAt(PROF_F, y) + 0.3, b = profAt(PROF_B, y) - 0.3; if (x > f) return -(x - f) * 2; if (x < b) return -(b - x) * 2;
    const r = (x - (f + b) / 2) / ((f - b) / 2);
    return 3.4 * Math.sqrt(Math.max(0, 1 - r * r)) + 4.6 + 0.2 * Math.abs(Math.sin(x * 1.45));
  }, info => {
    const { lx, ly } = info, f = profAt(PROF_F, ly) + 0.3, b = profAt(PROF_B, ly) - 0.3, seam = Math.abs(Math.sin(lx * 1.45 + Math.PI / 2)) < 0.13;
    if (ly < yT + 0.45 || ly > yB(lx) - 0.45) return trimTone(D, info);
    if (lx < b + 0.5) return trimTone(D, info, 0.08);   // the lacing's edge behind
    if (seam) return D.plate.at(clamp(info.val * 0.4 + 0.55, 0, 1));
    return plateTone(D, info, -0.02);
  }, { k: 2.2 });
  // the laces crossing at the back edge
  for (let k = 0; k < 4; k++) { const y = yT + 1.2 + k * 1.9, b = profAt(PROF_B, y) - 0.3; line(body, [[b + 0.15, y], [b - 0.25, y + 0.9]], 1, () => D.strap.at(0.4)); }
  // the straps: from the human side's rivet round the front to the buckle on the cat side
  for (const ys of [-31.9, -29.9, -27.9]) {
    const f = profAt(PROF_F, ys) + 0.3, x0 = human ? f - 2.4 : f - 1.3;
    part([x0 - 0.3, ys - 0.8, f + 0.5, ys + 0.8], (x, y) => (x < x0 || x > f + 0.15 || Math.abs(y - ys) > 0.45) ? -1 : 9.6 + 0.3 * Math.cos((y - ys) * 3), info => strapTone(D, info), { k: 2 });
    if (human) dot(body, x0 + 0.3, ys, D.plate[1]);   // the rivet at the strap's root
    else { const bc = D.buckle === "gold" ? D.gold : STEEL, bx = f - 0.9; for (let y = ys - 0.62; y <= ys + 0.62; y += 0.25) { dot(front, bx - 0.35, y, bc[1]); dot(front, bx + 0.35, y, bc[3]); } dot(front, bx, ys - 0.62, bc[1]); dot(front, bx, ys + 0.62, bc[3]); }
  }
}

// the cuirass from the side: a moulded shell from the neck over the shoulder, cut away under the bust in front (the
// underside bare) and level with the shoulder blades behind
function cuirassSide(D, P, s) {
  if (BZ !== null) return cuirassSideBZ(D, P, s);
  const J = (P.jig || {})[s] || [0, 0, 0], jx = J[0] * 0.3, jy = J[1];
  let bx = 3.25 + jx, by = -38.5 + jy, ex = 1.4, ey = 1.9;   // round 30: less forward than the Court's (it stuck out too far)
  if (ONEB) { const O = ONEB.side; bx = O.bx + jx; by = O.by + jy; ex = O.ex; ey = O.ey; }   // round 32: the one bust
  const inB = (x, y) => { const u = (x - bx) / ex, v = (y - by) / (y < by ? ey * 1.25 : ey * 0.95); return u * u + v * v; };
  // the bust: skin, the underside in shadow below the plate's edge
  part([2.2, -43, 7.2, -34.4], (x, y) => {
    let d = inB(x, y); if (x < bx - 0.6 && y < by + 1.6) d = Math.min(d, ((y - by) / (ey * 1.25)) ** 2 + 0.2);
    if (x < 2.6) return -1; if (d > 1) return -(Math.sqrt(d) - 1) * 3;
    return 5.6 + 1.9 * Math.sqrt(1 - d);
  }, info => skinTone(D, info, 0.02 + 0.3 * sm((info.ly - by) / ey) + (inB(info.lx, info.ly) > 0.78 && info.ly > by ? 0.2 : 0)), { k: 1.8, noContact: true });
  // the plate's lower edge: level behind, dipping under the arm, then over the top of the bust to its middle
  const yBot = x => x < 1.2 ? lerp(-38.6, -39.6, sm((x + 2.2) / 3.4)) : lerp(-39.6, by + ey * 0.15, sm((x - 1.2) / 1.4));   // as in front: the plate down to just below the bust's middle, only the underside bare
  const plateF = (x, y) => {
    if (y < -45.3 || y > yBot(x)) return -1;
    const f = Math.max(profAt(PROF_F, y) + 0.3, inB(x, y) < 1 ? x + 0.01 : -99), b = profAt(PROF_B, y) - 0.3;
    const fb = inB(x, y) < 1 ? 99 : profAt(PROF_F, y) + 0.3;
    if (x < b) return -(b - x) * 2; if (x > fb && inB(x, y) >= 1) return -(x - fb) * 2;
    const r = (x - (fb < 99 ? (fb + b) / 2 : (bx + b) / 2)) / 3.4;
    let h = 2.6 * Math.sqrt(Math.max(0, 1 - Math.min(1, r * r))) + 8.6;
    if (inB(x, y) < 1) h += 1.9 * Math.sqrt(1 - inB(x, y));
    return h;
  };
  part([-5, -45.8, 7.4, -35], plateF, info => {
    const { lx, ly } = info, b = profAt(PROF_B, ly) - 0.3;
    if (ly > yBot(lx) - 0.45 || ly < -44.9 || lx < b + 0.4) return trimTone(D, info);
    return plateTone(D, info, -0.04);
  }, { k: 2.2 });
}

// the gorget from the side: two lames round the neck, the top one flared
function gorgetSide(D, P) {
  part([-2.8, -48, 3.2, -44.2], (x, y) => {
    if (y < -47.6 || y > -44.6) return -1;
    const hw = lerp(2.5, 2.05, clamp((y + 47.6) / 1.4, 0, 1)), cx = 0.25 + (y + 46) * -0.12, e = hw - Math.abs(x - cx); if (e < 0) return e;
    return 2 * Math.sqrt(Math.max(0, 1 - ((x - cx) / hw) ** 2)) + 10.6 + (Math.abs(y + 46.1) < 0.15 ? -0.3 : 0);
  }, info => Math.abs(info.ly + 46.1) < 0.2 ? D.plate.at(0.95) : info.ly < -47.2 ? trimTone(D, info) : plateTone(D, info), { k: 2 });
}

// ---------- from behind ----------
function backViewMail(D, P) {
  mailLegsBack(D, P);
  torsoBack(D, P);
  briefBack(D, P);
  if (!off(P, "mail")) skirtBack(D, P);
  { const bw = WP.on; const pts = tailPts({ ...P, tailX: 0, tailY: -27.6 }); WP.on = 0; tail(D, P, pts); WP.on = bw; }
  corsetBack(D, P);
  backplate(D, P);
  { const bw = WP.on; WP.on = 0; armsBack(D, P); WP.on = bw; }
  if (!off(P, "gorget")) gorgetBack(D, P);
  if (D.collar && !off(P, "collar")) collarBack(D, P);
  for (const s of [-1, 1]) if (!off(P, s < 0 ? "plR" : "plL")) pauldron(D, P, s);
  headBack(D, P);
}

function mailLegsBack(D, P) {
  for (let i = 0; i < 2; i++) {
    const h = P.hip[i], k = P.knee[i], f = P.foot[i], T = [], lo = off(P, i ? "legL" : "legR");
    for (let j = 0; j <= 6; j++) { const u = j / 6; T.push([lerp(h[0], k[0], u), lerp(h[1], k[1], u), (lerp(3.6, 2.1, u) + Math.sin(u * Math.PI) * 0.25) * Limb]); }
    for (let j = 1; j <= 8; j++) { const u = j / 8; T.push([lerp(k[0], f[0], u), lerp(k[1], f[1], u), (1.9 + Math.sin(clamp(u * 1.4, 0, 1) * Math.PI) * 0.75 - u * 0.95) * Limb]); }
    tube(body, T, info => D.skin ? skinTone(D, info, 0.04) : furTone(D, info, 0.02, Math.PI / 2), { k: 1 });
    { const bx = legAt(i, P, STOCKY + 0.5), bw = legW(i, P, STOCKY + 0.5) + 0.2; line(body, [[bx - bw, STOCKY + 0.5], [bx + bw, STOCKY + 0.5]], 2.2, (u, sx, sy) => D.strap.at(sy < -0.3 ? 0.25 : sy > 0.4 ? 0.75 : 0.5)); }
    if (lo) { fillEll(body, f[0], f[1] + 0.4, 1.25, 1.0, (u, v) => D.plate.at(clamp(0.4 + (u + v) * 0.28, 0, 1))); continue; }
    // the greave from behind: it closes round the calf, its seam down the back; the knee's back bare above it
    const G = [[k[0], k[1] + 1.4, 2.0], [lerp(k[0], f[0], 0.4), lerp(k[1], f[1], 0.4), 2.05], [f[0], f[1] - 1.4, 1.35]];
    tube(body, G, (info, q) => {
      let c = plateTone(D, info, 0.04);
      if (Math.abs(q.v) < 0.09) c = D.plate.at(0.9);
      if (q.s < 0.45) c = trimTone(D, info, 0.08);
      if (info.ly > k[1] + 3.5 && Math.abs(((info.ly - k[1]) % 3.4) - 0.1) < 0.16) c = D.plate.at(0.95);
      return c;
    }, { k: 1 });
    // the cop's wing shows past the knee on the outside
    const o = i ? 1 : -1, wg = [[k[0] + o * 1.4, k[1] - 1.6], [k[0] + o * 3.2, k[1] - 0.4], [k[0] + o * 1.6, k[1] + 1.4]];
    part(polyBox(wg), (x, y) => up(pillow(polySd(wg, x, y), 0.9, 1.1), 2.5), info => plateTone(D, info, 0.1), { k: 1.6 });
    fillEll(body, f[0], f[1] + 0.4, 1.45, 1.05, (u, v) => D.plate.at(clamp(0.4 + (u + v) * 0.28, 0, 1)));
  }
}

// the skirt from behind: whole across the back, flaring to the floor; the slit's top shows at her cat hip
function skirtBack(D, P) {
  const top = -26.4, tat = P.tear ?? P.tatter ?? 0;
  const hem = x => -0.8 + 0.25 * Math.sin(x * 0.9) - (tat ? tat * (6 + 6 * hash(Math.floor(x * 1.4), 3, 41)) : 0);
  const xr = y => lerp(7.3, 8.8, Math.pow(clamp((y - top) / 26, 0, 1), 1.6));
  const xc = y => y < -22.6 ? xr(y) : lerp(xr(-22.6), 4.6, clamp((y + 22.6) / 4, 0, 1)) + 0.6 * clamp((y + 18.6) / 18, 0, 1);   // her cat side (+x): the slit's edge falls behind her thigh
  part([-9.5, top - 0.5, 9.5, 0.5], (x, y) => {
    if (y < top || y > hem(x)) return -1;
    const e = Math.min(x + xr(y), xc(y) - x); if (e < 0) return e * 2;
    return 1.4 + Math.cos(x / 8 * 1.4) * 0.9 + 0.75 * Math.sin(x * 1.1 + y * 0.05) * (0.3 + clamp((y + 22) / 20, 0, 1)) + 1.0 * Math.exp(-(((Math.abs(x) - 2.55 * Hp) / 2.2) ** 2)) * sm((-y - 20) / 3) + Math.min(e, 0.5) * 0.9 + 6;
  }, info => {
    const { lx, ly } = info;
    if (ly > hem(lx) - 1.1 && D.mailHem === "gold" && !tat) return mailTone(D, info, -0.05, D.gold, true);
    const edge = Math.min(lx + xr(ly), xc(ly) - lx, hem(lx) - ly);
    return mailTone(D, info, edge < 0.5 ? 0.12 : 0, D.mail, edge < 0.55 || ly < top + 0.9);
  }, { k: 1.8 });
}

// the corset from behind: the steel panels, laced up the middle over a gap of skin
function corsetBack(D, P) {
  const yT = x => -33.5 + 0.22 * (x / 4) ** 2, yB = x => -25.4 + 0.3 * Math.max(0, 1 - Math.abs(x) / 3.4);
  part([-9, -34.5, 9, -24], (x, y) => {
    if (y < yT(x) || y > yB(x) || Math.abs(x) < 0.55) return -1;
    const h = corsetH(x, y); return h > 0 ? h + 6 : h;
  }, info => {
    const { lx, ly } = info, seam = Math.abs(Math.sin(lx * 1.45 + Math.PI / 2)) < 0.13;
    if (ly < yT(lx) + 0.45 || ly > yB(lx) - 0.45 || Math.abs(lx) < 1.0) return trimTone(D, info, Math.abs(lx) < 1.0 ? 0.05 : 0);
    if (seam) return D.plate.at(clamp(info.val * 0.4 + 0.55, 0, 1));
    return plateTone(D, info, -0.02);
  }, { k: 2.2 });
  // the eyelets and the laces crossing
  for (let k = 0; k < 6; k++) {
    const y = -32.6 + k * 1.25;
    for (const s of [-1, 1]) dot(front, s * 0.8, y, STEEL[1]);
    if (k < 5) { line(front, [[-0.8, y], [0.8, y + 1.25]], 0.9, () => D.strap.at(0.35)); line(front, [[0.8, y], [-0.8, y + 1.25]], 0.9, () => D.strap.at(0.55)); }
  }
}

// the backplate: the cuirass's back half, over the shoulder blades to a level edge, a ridge down the spine
function backplate(D, P) {
  const yB = x => -38.6 + 0.12 * (x / 3) ** 2;
  part([-8, -46, 8, -37], (x, y) => {
    if (y < -45.0 + Math.max(0, Math.abs(x) - 2.4) * 0.5 || y > yB(x)) return -1;
    const hw = Prof(y) + 0.3, e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 6.8 + Math.min(e, 0.35);
    h += 0.4 * Math.exp(-(((Math.abs(x) - 2.5) / 1.4) ** 2) - (((y + 40.8) / 2.0) ** 2));   // over the shoulder blades
    h += 0.3 * Math.exp(-((x / 0.4) ** 2));   // the ridge down the spine
    return h;
  }, info => {
    const { lx, ly } = info, hw = Prof(ly) + 0.3;
    if (ly > yB(lx) - 0.45 || hw - Math.abs(lx) < 0.4 || ly < -44.6 + Math.max(0, Math.abs(lx) - 2.4) * 0.5) return trimTone(D, info);
    return plateTone(D, info, -0.02);
  }, { k: 2.2 });
}

function gorgetBack(D, P) {
  part([-3, -47.8, 3, -44.4], (x, y) => {
    if (y < -47.6 || y > -44.6) return -1;
    const hw = lerp(2.75, 2.25, clamp((y + 47.6) / 1.4, 0, 1)), e = hw - Math.abs(x); if (e < 0) return e;
    return 2 * Math.sqrt(Math.max(0, 1 - (x / hw) ** 2)) + 8.2 + (Math.abs(y + 46.1) < 0.15 ? -0.3 : 0);
  }, info => Math.abs(info.ly + 46.1) < 0.2 ? D.plate.at(0.95) : info.ly < -47.2 ? trimTone(D, info) : plateTone(D, info), { k: 2 });
}
