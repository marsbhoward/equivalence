// ---------- round 26: the profile. Drawn facing +x (forward); MIRX turns it to face left for the cat half.
// s = -1: her RIGHT side toward us (the human half); s = 1: her LEFT (the cat half). ----------
const PROF_Y = [-47.2, -46, -45, -44, -42, -40, -38, -36, -34, -32, -30, -28, -26, -24, -22.4, -21.2];
const PROF_F = [1.5, 1.8, 2.3, 2.65, 2.95, 3.05, 3.0, 2.85, 2.55, 2.3, 2.4, 2.75, 2.95, 2.85, 2.35, 1.9];
const PROF_B = [-1.5, -1.95, -2.6, -2.95, -3.05, -2.95, -2.75, -2.4, -2.0, -1.7, -1.85, -2.6, -3.6, -4.05, -3.4, -2.6];
const profAt = (T, y) => { if (y <= PROF_Y[0]) return T[0]; for (let i = 1; i < PROF_Y.length; i++) if (y <= PROF_Y[i]) return lerp(T[i - 1], T[i], (y - PROF_Y[i - 1]) / (PROF_Y[i] - PROF_Y[i - 1])); return T[T.length - 1]; };
// the elbow behind (a profile arm bends back at the elbow)
function ikBack(a, b, l1, l2) {
  let dx = b[0] - a[0], dy = b[1] - a[1], m = Math.hypot(dx, dy); const reach = l1 + l2 - 0.01;
  if (m > reach) { b = [a[0] + dx / m * reach, a[1] + dy / m * reach]; dx = b[0] - a[0]; dy = b[1] - a[1]; m = reach; }
  const ca = (l1 * l1 + m * m - l2 * l2) / (2 * l1 * m), bs = Math.atan2(dy, dx), o = Math.acos(clamp(ca, -1, 1));
  const e1 = [a[0] + Math.cos(bs + o) * l1, a[1] + Math.sin(bs + o) * l1], e2 = [a[0] + Math.cos(bs - o) * l1, a[1] + Math.sin(bs - o) * l1];
  return e1[0] < e2[0] ? e1 : e2;
}

// round 39 ("the tail is coming out of the side hip instead of a tailbone region"): with no cape over her back (the Drape,
// the Mail) the tail leaves the tailbone at the back edge, the same point from either side. The Court keeps the hip (round 26).
let TAILBONE = true, TB_MAIL = true;   // round 41: the Mail takes the tailbone too (the Court keeps the hip under its cape)
const tailbone = D => TAILBONE && (D.outfit === "drape" || D.outfit === "mail" && TB_MAIL);
const SIDEW = 1.25;   // round 28: the profile body drawn 1.25x deeper (it read squeezed); the head and the tail's curl keep their shape
function sideView(D, P, s) {
  if (D.outfit === "mail") return sideViewMail(D, P, s);
  if (D.outfit === "drape") return sideViewDrape(D, P, s);
  const human = s < 0, sg = Math.sign(MIRX), wide = () => { MIRX = sg * SIDEW; }, plain = () => { MIRX = sg; };
  const capeOn = !D.noCape && !P.capeDrop;   // what fell lies in the room as its own pieces
  // the tail leaves her CAT hip: facing right it is the far hip (under the cape, showing past its back edge),
  // facing left the near hip (out from between the cape's front edge and her side, over the cape)
  const tailSide = () => { plain(); const bw = WP.on; const pts = tailPts({ ...P, tailX: (human ? -0.9 : -0.3) * SIDEW, tailY: -25.4, tailFlip: 1 }); WP.on = 0; tail(D, P, pts); WP.on = bw; wide(); };
  wide();
  { const bw = WP.on; WP.on = 0; armSide(D, P, false, s); WP.on = bw; }
  legSide(D, P, false, s);
  if (human) tailSide();
  legSide(D, P, true, s);
  torsoSide(D, P, s);
  briefSide(D, P, s);
  if (capeOn) capeSide(D, P);   // the cloak's near panel hangs over her back half
  if (!human) tailSide();
  cupsSide(D, P, s);
  collarSide(D, P, s);
  plain(); headSide(D, P, s); wide();
  if (!P.bikini) panelSide(D, P);
  { const bw = WP.on; WP.on = 0; armSide(D, P, true, s); WP.on = bw; }
  plain();
}

// the cape from the side: from the shoulder top, falling behind her, flaring back to the hem on the floor
function capeSide(D, P) {
  const back = y => lerp(-2.9, -9.8, Math.pow(clamp((y + 44.5) / 43, 0, 1), 0.9)) - 0.5 * Math.exp(-(((y + 40) / 3) ** 2)), frontE = y => lerp(0.4, -0.6, clamp((y + 44.5) / 43, 0, 1));
  part([-11, -45.5, 1.5, 0], (x, y) => {
    const hb = capeHem(D, x * 1.4); if (y > hb || y < -44.6) return -1;
    const b = back(y), f = frontE(y); if (x < b) return -(b - x) * 2; if (x > f) return -(x - f) * 2;
    const u = (x - b) / (f - b);
    return 1.4 + 1.6 * Math.sin(u * Math.PI * 0.5 + 0.3) + 0.35 * Math.abs(Math.sin((x - y * 0.06) * 1.5));
  }, info => {
    const { lx, ly } = info, hb = capeHem(D, lx * 1.4);
    if (ly > hb - 0.9) return goldTone(D, info, 0.05);
    if (ly > hb - 2.2) return D.trim === "crimson" ? ribbon(D, info) : NAVY.at(info.val * 0.7 + 0.1);
    if (ly > hb - 2.7) return goldTone(D, info, 0.2);
    if (lx - back(ly) < 0.4 || frontE(ly) - lx < 0.5) return D.trim === "crimson" ? ribbon(D, info) : goldTone(D, info, 0.15);
    return linenTone(D, info, 0.1);
  }, { k: 2.2 });
}

// a leg from the side: the thigh's front fuller, the calf behind; the plated boot, the knee cop in front, the pointed sabaton
function legSide(D, P, near, s) {
  const dk = near ? 0 : 0.14, i = (near ? s < 0 : s > 0) ? 0 : 1, fwd = i === 1;   // her left (cat) leg steps forward, the knee eased; her right carries the weight
  const Wk = P.wl ? P.wl[i] : null;   // round 42: walking
  const hx = Wk ? Wk.hx : fwd ? 0.85 : -0.05, kx = Wk ? Wk.kx : fwd ? 2.7 : 0.0, ax = Wk ? Wk.ax : fwd ? 2.1 : -1.3, ky = Wk ? Wk.ky : -13.2;
  const legOff = off(P, i ? "legL" : "legR");
  const T = Wk ? sideChain(Wk) : [[hx, -24.2, 2.75 * Limb], [lerp(hx, kx, 0.45) + 0.4, -19.5, 2.4 * Limb], [kx + 0.1, -13.2, 1.6 * Limb], [kx - 0.35, -10.2, 1.85 * Limb], [ax, -5.5, 1.2 * Limb], [ax - 0.1, -2.4, 0.85 * Limb]];
  if (!Wk) T[0][2] = 3.6 * Limb;
  tube(body, T, (info, q) => {
    const { ly } = info;
    if (!legOff && ly > BOOT + (Math.floor(info.lx * 1.6) % 2 ? 0.5 : 0) * 0) {
      let c = plateTone(D, info, 0.04 + dk);
      if (ly > -11.6 && Math.abs(((ly + 11.6) % 3.2) - 0.1) < 0.18) c = D.plate.at(0.95);
      if (D.plateTrim === "gold" && ly > BOOT && ly < BOOT + 0.7) c = goldTone(D, info, 0.1 + dk);
      return c;
    }
    return D.skin ? skinTone(D, info, 0.04 + dk) : furTone(D, info, 0.02 + dk, Math.PI / 2);
  }, { k: 1 });
  // the garter, its buckle on the outside of the thigh (toward us on the near leg)
  const GB = Wk ? thighBand(Wk, -20.8) : null, gc = GB ? GB[2][0] : lerp(hx, lerp(hx, kx, 0.45) + 0.4, 0.72), gx0 = gc - 2.4 * Limb - 0.2, gx1 = gc + 2.4 * Limb + 0.2;
  line(body, GB ? [GB[0], GB[1]] : [[gx0 + 0.1, -20.5], [gx1, -21.0]], 2.2, (u, sx, sy) => mixc(sy < -0.3 ? [168, 114, 74] : sy > 0.4 ? [78, 46, 26] : [122, 74, 42], [0, 0, 0], dk * 2));
  if (near) fillEll(body, gc - 0.15, GB ? GB[2][1] : -20.8, 0.5, 0.42, (u, v) => u + v < 0 ? D.gold[1] : D.gold[3]);
  // the knee cop: a pointed plate on the front of the knee
  const cx = kx + 0.1 + 1.25 * Limb, cy = ky, cop = copXf([[cx - 0.5, cy - 3.4], [cx + 0.7, cy - 0.8], [cx + 0.55, cy + 2.1], [cx - 0.2, cy + 2.4], [cx - 0.9, cy + 0.2]], Wk);
  if (!legOff) part(polyBox(cop), (x, y) => up(pillow(polySd(cop, x, y), 1.0, 1.4), 4.5), info => plateTone(D, info, -0.02 + dk), { k: 1.6 });
  // the sabaton: heel to a pointed toe
  const fx = ax - 0.1, fp = footXf([[fx - 1.15, -2.6], [fx + 0.75, -2.9], [fx + 1.6, -1.6], [fx + 3.7, -0.35], [fx + 3.9, 0.05], [fx + 1.2, 0.3], [fx - 1.25, 0.25]], Wk);
  part(polyBox(fp), (x, y) => up(pillow(polySd(fp, x, y), 0.8, 1.1), 4), info => plateTone(D, info, 0.06 + dk), { k: 1.6 });
}

function torsoSide(D, P, s) {
  const JS = (P.jig || {})[s] || [0, 0, 0], jy = JS[1];
  part([-5, -48, 7.6, -21], (x, y) => {
    if (y < -47.2) return -1;
    const f0 = profAt(PROF_F, y), p = BZ !== null ? bustSideP(y, jy) : 0, f = f0 + p, b = profAt(PROF_B, y), bot = -21.6 + 0.9 * sm((x - 0.3) / 2.6) - 0.7 * sm((-x - 1.2) / 2.4);
    if (y > bot) return -(y - bot) * 2;
    if (x > f) return -(x - f) * 2; if (x < b) return -(b - x) * 2;
    const m = (f0 + b) / 2, hw = (f0 - b) / 2, r = (x - m) / hw;
    let h = 3.0 * Math.sqrt(Math.max(0, 1 - Math.min(1, r * r))) + 0.4;
    if (p > 0.03) h = Math.max(h, chestSideH(x, y, jy));   // round 33: the bust is part of her body
    h += 0.35 * Math.exp(-(((x + 1.9) / 1.3) ** 2) - (((y + 40.8) / 2.2) ** 2));   // the shoulder blade
    h -= 0.25 * Math.exp(-(((y + 31.5) / 2) ** 2) - (((x - 0.3) / 1.4) ** 2));   // the waist's hollow
    h += 0.5 * Math.exp(-(((x + 2.3) / 1.6) ** 2) - (((y + 24.2) / 2.3) ** 2));  // the seat
    return h;
  }, info => D.skin ? skinTone(D, info, 0.02 + (BZ !== null ? bustSideCrease(info.lx, info.ly, jy) : 0)) : furTone(D, info, 0.04, Math.PI / 2), { k: 2.2 });
  // the fold under the seat
  pl(body, [[-3.5, -22.6], [-2.6, -21.7], [-1.4, -21.4]], SKIN.at(0.9), 0.7);
}

// the white bottom from the side: a strip down the front, the seat's high cut behind, the gold strings over the hip
function briefSide(D, P, s) {
  const fr = [[1.7, -26.5], [3.0, -26.4], [2.45, -22.9], [1.0, -21.9]];
  part(polyBox(fr), (x, y) => up(pillow(polySd(fr, x, y), 0.6, 0.8), 5.2), info => info.ly < -25.9 ? goldTone(D, info, 0.04) : linenTone(D, info, 0.04), { k: 2 });
  const bk = [[-3.7, -26.4], [-2.2, -26.4], [-1.6, -23.2], [-3.4, -23.6]];
  part(polyBox(bk), (x, y) => up(pillow(polySd(bk, x, y), 0.6, 0.8), 5.2), info => info.ly < -25.9 ? goldTone(D, info, 0.04) : linenTone(D, info, 0.08), { k: 2 });
  line(body, [[2.0, -26.4], [0.2, -28.2], [-2.4, -26.4]], 1.6, () => D.gold[2]);
}

// the long panel from the side: its edge, hanging from the front of the waist past the knees
function panelSide(D, P) {
  const pend = lerp(-3.5, -11, P.tear ?? P.tatter ?? 0), xAt = y => 2.85 + (y + 25.5) * 0.028;
  part([1.5, -26, 4.5, pend + 0.5], (x, y) => {
    if (y < -25.6 || y > pend) return -1;
    const e = 0.42 - Math.abs(x - xAt(y)); if (e < 0) return e * 2;
    return 6 + e * 2;
  }, info => {
    const { ly } = info;
    if (ly > -7 && ly < -5.6) return D.trim === "crimson" ? ribbon(D, info) : NAVY.at(info.val * 0.7 + 0.1);
    if (ly >= -5.6 && ly < -5) return goldTone(D, info);
    return info.lx > xAt(ly) + 0.3 ? (D.trim === "crimson" ? ribbon(D, info) : goldTone(D, info, 0.08)) : linenTone(D, info, 0.08);
  }, { k: 2 });
}

// the bust from the side: a skin round under a linen cup trimmed in gold, the underband round her ribs, the strap to the collar
function cupsSide(D, P, s) {
  if (BZ !== null) return cupsSideBZ(D, P, s);
  const J = (P.jig || {})[s] || [0, 0, 0], jx = J[0] * 0.3, jy = J[1];
  let bx = 4.05 + jx, by = -37.75 + jy, ex = 1.85, ey = 2.15;
  if (ONEB) { const O = ONEB.side; bx = O.bx + jx; by = O.by + jy; ex = O.ex; ey = O.ey; }
  const inB = (x, y) => { const u = (x - bx) / ex, v = (y - by) / (y < by ? ey * 1.25 : ey * 0.95); return u * u + v * v; };
  part([2.2, -43, 7.2, -34.4], (x, y) => {
    let d = inB(x, y); if (x < bx - 0.6 && y < by + 1.6) d = Math.min(d, ((y - by) / (ey * 1.25)) ** 2 + 0.2);   // blends into the chest behind
    if (x < 2.6) return -1; if (d > 1) return -(Math.sqrt(d) - 1) * 3;
    return 5.6 + 1.9 * Math.sqrt(1 - d);
  }, info => {
    const { lx, ly } = info, top = -40.0 + (lx - bx) * 0.32 + jy * 0.5;
    if (ly < top - 0.35) return D.skin ? skinTone(D, info, 0) : furTone(D, info, 0.04);
    if (ly < top + 0.05 || inB(lx, ly) > 0.8) return goldTone(D, info, 0.08);   // the cup's gold edge
    let c = linenTone(D, info);
    if (D.pleats && Math.abs(Math.sin((lx * 0.7 + ly) * 3.4)) < 0.15) c = mixc(c, D.linen.at(0.6), 0.25);
    return c;
  }, { k: 1.8, noContact: true });
  pl(body, [[2.9, -35.75 + jy * 0.6], [3.9, -35.55 + jy * 0.8], [4.8, -35.75 + jy * 0.8]], SKIN.at(0.88), 0.6);   // its shadow on the ribs
  part([-3.2, -38.2, 3.4, -36.6], (x, y) => { const yc = -37.4 + (x - 3) * 0.04, f = profAt(PROF_F, y) + 0.15, b = profAt(PROF_B, y) - 0.15; if (Math.abs(y - yc) > 0.6 || x > f || x < b) return -1; return 6.4 + 1.2 * Math.sqrt(Math.max(0, 1 - ((x - (f + b) / 2) / ((f - b) / 2)) ** 2)); },
    info => Math.abs(info.ly - (-37.4 + (info.lx - 3) * 0.04)) > 0.38 ? goldTone(D, info, 0.1) : linenTone(D, info, 0.1), { k: 2 });
  line(body, [[3.7, -40.1], [1.2, -44.6]], 2, (u, sx) => Math.abs(sx) > 0.6 ? D.gold[2] : D.linen[1]);
}

// the broad collar from the side: rings from the neck out over the shoulder and down the chest
function collarSide(D, P, s) {
  const IN = [[-1.6, -46.6], [0.2, -46.0], [1.6, -45.3], [2.4, -44.0]], OUTE = [[3.5, -41.2], [2.6, -42.6], [1.0, -43.7], [-1.0, -44.3], [-2.9, -44.7]];
  const poly = [...IN, ...OUTE];
  const distTo = (L, x, y) => { let d = 1e9; for (let i = 0; i < L.length - 1; i++) { const [ax, ay] = L[i], [bx, by] = L[i + 1], vx = bx - ax, vy = by - ay, t = clamp(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy), 0, 1); d = Math.min(d, Math.hypot(x - ax - vx * t, y - ay - vy * t)); } return d; };
  part(polyBox(poly), (x, y) => {
    const sd = polySd(poly, x, y); if (sd > 0) return -sd;
    const w = distTo(IN, x, y) / (distTo(IN, x, y) + distTo(OUTE, x, y)), f = w * 6 - Math.floor(w * 6);
    if (w > 0.86) { const k = Math.floor((x * 1.3 - y * 0.6) * 1.6); if ((k + 400) % 2) return -1; }
    return 7.2 + 0.35 * Math.sin(f * Math.PI) + Math.min(1, -sd / 0.5) * 0.6;
  }, info => {
    const w = distTo(IN, info.lx, info.ly) / (distTo(IN, info.lx, info.ly) + distTo(OUTE, info.lx, info.ly)), k = Math.floor(w * 6);
    if (w > 0.86) return goldTone(D, info, 0.1);
    switch (k % 6) { case 0: case 4: return goldTone(D, info); case 1: return tone(LAPIS, info, 0, 0.6, 20); case 2: return goldTone(D, info, -0.04); case 3: return tone(TURQ, info, 0, 0.6, 20); default: return tone(CARN, info, 0, 0.6, 20); }
  }, { k: 2 });
}

// an arm from the side: hanging from the shoulder, bent back at the elbow, the hand forward at her waist (dealing)
function armSide(D, P, near, s) {
  const side = near ? s : -s, dk = near ? 0 : 0.16;
  const sh = near ? [-0.2, -43.6] : [0.3, -43.9]; let hand = near ? [4.3, -30.6] : [4.9, -31.6];
  if (P.asw) { const a = P.asw[side < 0 ? 0 : 1]; hand = [hand[0] + a * P.walkW.arm, hand[1] - 0.5 * a * a]; }   // round 42: swung against the leg
  const raise = side > 0 ? sm(P.raise || 0) : sm(P.hand || 0), hd = side > 0 ? [lerp(hand[0], 3.2, raise), lerp(hand[1], -57.5, raise)] : [lerp(hand[0], 3.6, raise), lerp(hand[1], -55.6, raise)];
  const el = ikBack(sh, hd, 8, 7.6);
  const T = [[sh[0], sh[1], 2.0 * Limb], [lerp(sh[0], el[0], 0.5), lerp(sh[1], el[1], 0.5), 1.8 * Limb], [el[0], el[1], 1.45 * Limb], [lerp(el[0], hd[0], 0.5), lerp(el[1], hd[1], 0.5), 1.3 * Limb], [hd[0], hd[1], 1.05 * Limb]];
  tube(body, T, info => D.skin ? skinTone(D, info, 0.04 + dk) : furTone(D, info, 0.02 + dk, 0), { k: 1 });
  const armOff = off(P, side < 0 ? "armR" : "armL");
  const seg = (a, b, r0, r1, n) => tube(body, [[a[0], a[1], r0], [b[0], b[1], r1]], (info, q) => {
    const t = q.s / Math.hypot(b[0] - a[0], b[1] - a[1]);
    let c = plateTone(D, info, dk);
    if (((t * n) % 1) > 0.88) c = D.plate.at(0.97);
    if (D.plateTrim === "gold" && ((t * n) % 1) < 0.1 && Math.abs(q.v) > 0.2) c = goldTone(D, info, 0.15 + dk);
    return c;
  }, { k: 1 });
  if (!armOff) { seg(sh, lerp2(sh, el, 0.92), 2.1, 1.75, 4); seg(lerp2(el, hd, 0.08), lerp2(el, hd, 0.86), 1.75, 1.4, 4); }
  if (!armOff && (D.outfit === "mail" || D.outfit === "drape")) {   // ref 1's gauntlet: a flared cuff over the wrist
    const c0 = lerp2(el, hd, 0.6), c1 = lerp2(el, hd, 0.88);
    tube(body, [[c0[0], c0[1], 1.5], [c1[0], c1[1], 1.85]], (info, q) => Math.abs(q.v) > 0.8 || q.s > Math.hypot(c1[0] - c0[0], c1[1] - c0[1]) - 0.35 ? trimTone(D, info, dk) : plateTone(D, info, -0.04 + dk), { k: 1 });
  }
  if (!armOff) { fillEll(body, el[0], el[1], 1.15, 1.15, (u, v) => D.plate.at(clamp(0.35 + dk + (u + v) * 0.3 - (u * u + v * v < 0.15 ? 0.25 : 0), 0, 1))); }
  const plated = D.accurate && !armOff, handC = plated ? D.plate : D.skin ? SKIN : D.fur;   // ref 3: plated gauntlet hands
  fillEll(body, hd[0], hd[1], 1.3, 1.35, (u, v) => handC.at(clamp(0.45 + dk + (u + v) * 0.25 - (plated && u + v < -0.9 ? 0.35 : 0), 0, 1)));
  for (let k = -1; k <= 1; k++) dot(body, hd[0] + 1.0, hd[1] + k * 0.55, handC.at(plated ? 0.95 : 0.2 + dk));   // the fingers, curled forward
  const clawK = side > 0 ? (P.claws || 0) : 0;
  if (clawK > 0) for (let k = -1; k <= 1; k++) line(front, [[hd[0] + 1.0, hd[1] + k * 0.6], [hd[0] + 1.0 + 2.6 * clawK, hd[1] + k * 0.6 - 0.5], [hd[0] + 1.3 + 3.0 * clawK, hd[1] + k * 0.6 - 0.1]], 1.4, u => u > 0.55 ? WHITE : [220, 206, 196]);
  if (near && side < 0 && !(P.hand > 0.2)) for (let k = 0; k < 3; k++) card(D, hd[0] + 0.9 + k * 0.3, hd[1] - 1.6 - k * 0.35, false, 0.15 + k * 0.12);   // the deck, fanned
  if (side > 0 && P.tell === "sleeve" && near) { const w = lerp2(el, hd, 0.72); card(D, w[0], w[1] - 1.3, true, 0); glint(front, w[0] + 0.6, w[1] - 2.5, 1, 4); }
  if (near && !off(P, side < 0 ? "plR" : "plL")) pauldronSide(D, P, side, dk);
}
function pauldronSide(D, P, side, dk) {
  if (D.accurate) return bigPauldronSide(D, P, side, dk);
  for (let k = 2; k >= 0; k--) {
    const cx = -0.35 + k * 0.08, cy = -43.7 + k * 1.15, rx = 2.55 - k * 0.15, ry = 1.5;
    part([cx - rx - 0.3, cy - ry - 0.3, cx + rx + 0.3, cy + ry * 0.6 + 0.3], (x, y) => {
      const u = (x - cx) / rx, v = (y - cy) / ry, d = Math.hypot(u, v); if (y > cy + ry * 0.55) return -1;
      return d > 1 ? -(d - 1) * 2 : 1.6 * Math.sqrt(1 - d * d) + 8.5 - k * 0.4;
    }, info => { const v = (info.ly - cy) / ry; if (v > 0.38) return D.plateTrim === "gold" ? goldTone(D, info, 0.15) : D.plate.at(0.95); return plateTone(D, info, dk); }, { k: 1.6 });
  }
  if (!D.noSpikes) for (let k = 0; k < 2; k++) {
    const a = [k ? -1.3 : 0.5, -44.9 + k * 0.5], len = 2.4, b = [a[0] - 0.5 + k * -0.4, a[1] - len];
    tube(body, [[a[0], a[1], 0.6], [lerp(a[0], b[0], 0.6), lerp(a[1], b[1], 0.6), 0.32], [b[0], b[1], 0.06]], info => D.plateTrim === "gold" && info.ly < b[1] + 0.6 ? goldTone(D, info) : plateTone(D, info, -0.05), { k: 1 });
  }
}

// the head from the side. The face's silhouette is her middle line, shared by both halves: the brow, a small nose with
// the cat's pink leather at its tip, lips, the chin. The near half's colour and features: skin and the human eye, or
// fur, whiskers, the ruff and the band over the cat eye.
const segD = (px, py, ax, ay, bx, by) => { const vx = bx - ax, vy = by - ay, t = clamp(((px - ax) * vx + (py - ay) * vy) / (vx * vx + vy * vy), 0, 1); return Math.hypot(px - ax - vx * t, py - ay - vy * t); };
// the planes' outline: the same brow, nose and lips; the chin pointed, the jaw on a steep diagonal to its angle under the ear
const JAW = [[0.7, -49.75], [3.9, -47.65]];
// the jaw softened by s (0 = round 36's P): the angle lower and rounded, the line bowed out, the chin's point a curve
// round 38 ("the chin is extremely pointy"): s now reshapes the jaw - behind the chin the underside runs nearly flat before
// it rises (t^(1+s)), the angle sits lower, the chin's front rounds into the underside
function jawLine(s) {
  const yA = -49.75 + 0.85 * s, yC = -47.65 + 0.18 * s, xC = 3.9 - 0.1 * s;
  const jy = x => { const t = clamp((xC - x) / (xC - 0.7), 0, 1); return yC + (yA - yC) * t ** (1 + s); };
  const chin = s ? [[4.4, -48.35], [4.41, -48.1 + 0.05 * s], [4.33, -47.85 + 0.12 * s], [4.15, -47.66 + 0.16 * s], [3.95, -47.62 + 0.15 * s]] : [[4.4, -48.35], [4.32, -47.9]];
  const pts = []; for (let k = 8; k >= 0; k--) { const x = 0.7 + (xC - 0.7) * k / 8; pts.push([x, jy(x)]); }
  const tail = s ? [[0.45, yA - 0.2 * s], [-0.3, -50.4]] : [[-0.3, -50.4]];
  return { jy, poly: [...chin, ...pts, ...tail] };
}
const headP2 = s => [...HEADP2.slice(0, HEADP2.findIndex(p => p[0] === 4.4 && p[1] === -48.35)), ...jawLine(s).poly];
const HEADP2 = [[-2.4, -47.6], [-4.6, -50.2], [-5.1, -53.4], [-4.4, -56.6], [-2.6, -58.7], [0, -59.5], [2.5, -58.9], [3.8, -57.4], [4.3, -55.7], [4.45, -54.7], [4.25, -54.0],
  [4.4, -53.3], [5.2, -51.95], [5.05, -51.5], [4.6, -51.3], [4.72, -50.65], [4.82, -50.25], [4.58, -49.95], [4.7, -49.6], [4.45, -49.15], [4.22, -48.9], [4.4, -48.35], [4.32, -47.9], [3.9, -47.65], [0.7, -49.75], [-0.3, -50.4]];
const HEADP = [[-2.4, -47.6], [-4.6, -50.2], [-5.1, -53.4], [-4.4, -56.6], [-2.6, -58.7], [0, -59.5], [2.5, -58.9], [3.8, -57.4], [4.3, -55.7], [4.45, -54.7], [4.25, -54.0],
  [4.4, -53.3], [5.2, -51.95], [5.05, -51.5], [4.6, -51.3], [4.72, -50.65], [4.82, -50.25], [4.58, -49.95], [4.7, -49.6], [4.45, -49.15], [4.2, -48.85], [4.42, -48.25], [4.2, -47.55], [3.1, -47.1], [1.2, -47.6], [-0.4, -48.6]];
// round 35: the head's shape from the side. fwd: the face brought forward of the hair (ramped from the cheek to the brow,
// nose and lips); chin: the jaw and chin longer; edge: the bob's side edge moved back (more cheek and jaw show); back: the
// bob's depth behind the crown
// round 36 (the user: "angular, sleek and womanly from the front; that cat-like allure isn't there from the side"):
// eye: the front's eye in profile (big, slanted up and back, the lash block, the wing); planes: the cheekbone ridge, the
// hollow under it, the jaw cut on the front's steep diagonal to a pointed chin; sleek: the bob closer to the skull, cut angled
const HEADVS = { now: { fwd: 0, chin: 0, edge: 0, back: 1 },
  E: { fwd: 0, chin: 0, edge: 0, back: 1, eye: 1 }, P: { fwd: 0, chin: 0, edge: 0, back: 1, eye: 1, planes: 1 }, S: { fwd: 0, chin: 0, edge: 0, back: 1, eye: 1, planes: 1, sleek: 1 },
  // round 37 (P picked, "soften the jaw and chin just a bit"): the angle lower and rounder, the jawline bowed, the chin's point a curve
  P1: { fwd: 0, chin: 0, edge: 0, back: 1, eye: 1, planes: 1, soft: 0.55 }, P2: { fwd: 0, chin: 0, edge: 0, back: 1, eye: 1, planes: 1, soft: 1 }, A: { fwd: 0.8, chin: 0.7, edge: 0, back: 1 }, B: { fwd: 0.8, chin: 0.7, edge: -1.3, back: 1 }, C: { fwd: 0.8, chin: 0.7, edge: -1.3, back: 0.86 } };
let HEADV = HEADVS.P2;   // round 38 pick: P with the chin rounded
function headSide(D, P, s) {
  const V = HEADV;
  HWX = V.fwd ? { a: 1.2, w: 2.6, f: V.fwd } : null; HWY = V.chin ? { a: -50.6, w: 3.5, f: V.chin } : null;
  try { headSide0(D, P, s, V); } finally { HWX = null; HWY = null; }
}
function headSide0(D, P, s, V) {
  const human = s < 0, skin = human || D.skin && false;
  tube(body, [[-0.1, -45.2, 1.8], [0.6, -48.7, 1.65]], info => human || D.skinNeck ? skinTone(D, info, 0.1) : (D.skin ? skinTone(D, info, 0.12) : furTone(D, info, -0.05, Math.PI / 2)), { k: 1 });
  const SOFT = V.soft || 0, JL = jawLine(SOFT), HP = V.planes ? headP2(SOFT) : HEADP;
  // the planes: a ridge along the cheekbone from under the eye back to the ear, a hollow under it, the jaw's edge turned down
  // flat tone planes with crisp edges (pixel art, not airbrush): the lit band along the cheekbone, the shadow wedge under it
  // from the ear to the mouth's corner, and the jaw's underside turned down
  const CHK = [[0.5, -52.55], [3.6, -51.55]], WEDGE = [[0.45, -52.05], [3.55, -51.05], [3.75, -50.55], [0.65, -49.95]];
  const side = (x, y, a, b) => (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0]);
  const ridge = (x, y) => segD(x, y, CHK[0][0], CHK[0][1], CHK[1][0], CHK[1][1]) < 0.3 ? 1 : 0;
  const hollow = (x, y) => polySd(WEDGE, x, y) < 0 ? 1 : 0;
  const jawE = (x, y) => x > 0.7 && x < 4.2 - 0.5 * SOFT && y < JL.jy(x) && JL.jy(x) - y < 0.36 - 0.12 * SOFT ? 1 : 0;
  part(polyBox(HP), (x, y) => {
    const sd = polySd(HP, x, y); if (sd > 0) return -sd * 3;
    if (V.planes) return 3.6 * Math.sqrt(Math.min(1, -sd / 0.9)) + 6 - 0.35 * (x - 2) / 3;   // the side of the head a flat plane, turned a little toward the face
    let h = 3.6 * Math.sqrt(Math.min(1, -sd / 2.2)) + 6;
    h += 0.3 * Math.exp(-(((x - 2.6) / 1.0) ** 2) - (((y + 51.4) / 0.9) ** 2));   // the cheekbone
    h -= 0.25 * Math.exp(-(((x - 3.4) / 0.6) ** 2) - (((y + 53.0) / 0.6) ** 2));  // the eye's hollow
    return h;
  }, info => {
    const pk = V.planes ? (jawE(info.lx, info.ly) ? 0.14 - 0.05 * SOFT : ridge(info.lx, info.ly) ? -0.09 : hollow(info.lx, info.ly) ? 0.07 : 0) : 0;
    if (human) { let c = skinTone(D, info, -0.02 + pk); const bl = V.planes ? Math.exp(-(((info.lx - 2.6) / 1.0) ** 2) - (((info.ly + 51.6) / 0.6) ** 2)) : Math.exp(-(((info.lx - 2.7) / 1.0) ** 2) - (((info.ly + 51.2) / 0.8) ** 2)); if (bl > 0.1) c = mixc(c, [214, 120, 104], bl * 0.28); return c; }
    const pad = Math.exp(-(((info.lx - 3.9) / 0.9) ** 2) - (((info.ly + 50.6) / 0.8) ** 2)), chk = Math.exp(-(((info.lx - 2.4) / 1.2) ** 2) - (((info.ly + 51.2) / 1.1) ** 2));
    return furTone(D, info, -0.27 - pad * 0.26 - chk * (V.planes ? 0 : 0.1) + pk * 1.4, Math.PI / 2);
  }, { k: 2.2 });
  if (V.planes) {   // the jaw's shadow on the throat, on the neck only
    const jy = JL.jy;
    between(body, JAW[0][0], 2.6, x => jy(x) + 0.05, x => jy(x) + 0.75, (x, y) => segD(x, y, -0.1, -45.2, 0.6, -48.7) < 1.65 ? (human || D.skinNeck ? SKIN.at(0.72) : D.fur.at(0.92)) : null);
  }
  const lash = [22, 12, 16];
  // the nose's pink leather at the tip, the nostril
  between(body, 4.7, 5.2, x => -51.85 + (x - 4.7) * 0.1, x => -51.4, (x, y, t) => t < 0.4 ? [226, 150, 166] : [186, 100, 122]);
  // round 36: the front's eye in profile - the outer corner up and back, the lash block across its top, the iris dark
  // under the lash and light below filling its front, the wing past the corner; a thin brow at the band's edge
  const bigEye = cat => {
    const x0 = 2.2, x1 = 4.05, tt = x => clamp((x - x0) / (x1 - x0), 0, 1);
    const top = x => { const t = tt(x); return -53.7 - (1.133 * t - 0.833 * t * t); }, bot = x => { const t = tt(x); return -53.7 + (1.6 * t - 0.5 * t * t); };
    between(body, x0, x1, top, bot, (x, y, t) => {
      if (t < 0.28) return lash;
      if (cat && Math.abs(x - 3.66) < 0.09 && t < 0.95) return [14, 8, 6];                                 // the slit
      if (!cat && ((x - 3.58) / 0.19) ** 2 + ((y + 53.05) / 0.32) ** 2 < 1) return [26, 12, 8];           // the round pupil, side on
      if (!cat && x < 3.0) return [244, 238, 230];                                                          // the white at the back corner
      return t < 0.55 ? (cat ? [214, 150, 36] : [150, 84, 22]) : t < 0.8 ? (cat ? [250, 200, 70] : [214, 140, 40]) : (cat ? [255, 234, 140] : [244, 178, 70]);
    });
    pl(body, [[2.35, -53.9], [1.95, -54.15], [1.55, -54.4]], lash); pl(body, [[2.3, -53.68], [1.95, -53.9]], lash);   // the wing
    pl(body, [[2.3, -53.6], [3.0, -52.85], [3.7, -52.5]], [92, 52, 40], 0.55);                                      // the lower lid
    dot(body, 3.85, -53.35, WHITE);                                                                                   // the glint
  };
  if (human && V.eye) {
    bigEye(false);
    pl(body, [[2.3, -55.3], [3.1, -55.55], [3.8, -55.4]], D.fur.at(0.85));   // the brow, arched, under the band's edge
  }
  if (human) {
    // the human eye in profile: a wedge, the amber iris at its front, the lashes winged back
    if (!V.eye) between(body, 2.9, 3.85, x => -53.35 + Math.abs(x - 3.5) * 0.25, x => -52.55 - Math.abs(x - 3.45) * 0.35, (x, y, t) => x > 3.35 ? (t < 0.45 ? [214, 140, 40] : t < 0.8 ? [150, 84, 22] : [244, 178, 70]) : [244, 238, 230]);
    if (!V.eye) { pl(body, [[2.75, -53.5], [3.4, -53.55], [3.9, -53.2]], lash); pl(body, [[2.75, -53.5], [2.35, -53.85]], lash);
    dot(body, 3.55, -53.15, WHITE);
    pl(body, [[2.4, -54.85], [3.2, -55.05], [4.0, -54.85]], D.fur.at(0.85)); }   // the brow
    // the lips: the human half's colour, a fang under the corner only in the smirk
    between(body, 4.25, 4.85, x => -50.65, x => -49.95, (x, y, t) => t < 0.5 ? [160, 76, 86] : [132, 58, 70]);
    between(body, 4.2, 4.75, x => -49.92, x => -49.35, (x, y, t) => t < 0.45 ? [214, 138, 140] : [170, 88, 98]);
    pl(body, [[3.9, -49.95], [4.75, -49.95]], [92, 36, 48]);
    const sk = P.tell === "smirk" ? (P.smirkK ?? 1) : 0;
    if (sk > 0.5) { pl(body, [[3.7, -50.4], [3.95, -49.95]], [92, 36, 48]); between(body, 4.1, 4.45, x => -49.9, x => -49.9 + 1.3 * sk - Math.abs(x - 4.27) * 2.6, (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE); glint(front, 4.0, -48.4, 1, 3); }
  } else {
    pl(body, [[3.9, -49.95], [4.7, -49.95]], [10, 8, 14]);   // the cat half: a lip line on the fur
    pl(body, [[4.0, -49.6], [4.55, -49.6]], D.fur.at(0.42), 0.8);
    if (FANGS) between(body, 4.1, 4.5, x => -49.9, x => -49.9 + FANG - Math.abs(x - 4.3) * 2.4, (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE);
    for (const [y0, sl] of [[-51.0, -0.5], [-50.5, 0], [-50.0, 0.45]]) pl(body, [[3.7, y0], [5.4, y0 + sl * 0.5], [7.3, y0 + sl * 1.2 - 0.15]], u => mixc([214, 210, 226], D.fur[1], u * 0.6), u => 0.75 - u * 0.4);
    if (V.planes) for (let i = 0; i < 2; i++) line(body, [[1.7 - i * 0.6, -49.55 - i * 0.15 + 0.25 * SOFT], [1.05 - i * 0.75, -48.5 - i * 0.1 + 0.25 * SOFT]], 1.6, () => D.fur.at(0.36 + i * 0.06));   // two tufts at the jaw's angle
    else for (let i = 0; i < 3; i++) line(body, [[2.9 - i * 0.7, -48.5 + i * 0.25], [1.9 - i * 0.8, -46.9 + i * 0.3]], 1.7, () => D.fur.at(0.36 + i * 0.06));   // the ruff, under the cheek
  }
  // the ears: the far one behind, the near one in front, the pink just showing on the front edge
  for (const nearE of [false, true]) {
    const o = nearE ? 0 : 0.55, ea = !human && nearE && P.tell === "ear" ? (P.earK ?? 1) : 0, tip = [lerp(o + 0.25, o - 4.8, ea), lerp(-64.3, -59.8, ea) + (nearE ? 0 : 0.5)];
    const E = [[o - 2.3, -59.2], [o + 1.9, -59.6], tip], I = [[o + 0.7, -59.8], [o + 1.55, -59.9], [lerp(o + 0.55, o - 3.2, ea), lerp(-62.9, -59.8, ea)]];
    part(polyBox(E), (x, y) => up(pillow(polySd(E, x, y), 1.0, 1.4), nearE ? 3.4 : 2.6), info => {
      if (ea < 0.5 && nearE && polySd(I, info.lx, info.ly) < 0) return PINK.at(0.25 + info.val * 0.35);
      return furTone(D, info, 0.04 + (nearE ? 0 : 0.14), 0);
    }, { k: 1.4 });
    if (ea > 0.5) glint(front, tip[0] - 0.4, tip[1] - 0.3, 1, 5);
  }
  // the bob from the side: over the crown to a blunt cut at the jaw, the fringe over her brow, its edge in front of the ear
  const e = V.edge, bk = x => x < -0.6 ? -0.6 + (x + 0.6) * (V.sleek ? 0.87 : V.back) : x;
  // planes: the side edge cut back so the jaw's angle shows; sleek: the back closer to the skull, the cut rising toward the nape
  const HB = V.planes ? [[4.1, -56.35], [2.4, -56.05], [1.15, -55.25], [0.55, -53.1], [0.4, -50.6], [0.25, -47.6], [bk(-6.0), V.sleek ? -48.3 : -46.9], [bk(-6.35), -50.5]]
    : [[4.1, -56.35], [2.4 + e * 0.3, -56.05], [1.2 + e * 0.8, -55.2], [0.55 + e, -53.0], [0.75 + e, -50.2], [0.95 + e, -47.4], [bk(-6.0), -46.9], [bk(-6.35), -50.5]];
  for (let k = 0; k <= 16; k++) { const a = Math.PI * (1 - k / 16 * 0.7); HB.push([bk(-0.6 + Math.cos(a) * 5.75), -53.2 - Math.sin(a) * (V.sleek ? 6.45 : 6.75)]); }
  HB.push([3.9, -57.5]);
  part(polyBox(HB), (x, y) => { const sd = polySd(HB, x, y); if (sd > 0) return -sd; return 9 + 2.4 * Math.sqrt(Math.min(1, -sd / 1.6)) + 0.08 * Math.sin((x + 0.8) / (y + 63.5) * 18); }, info => {
    const { lx, ly } = info, a = Math.atan2(lx + 0.8, ly + 63), str = Math.sin(a * 34 + vn(a * 6, ly * 0.2, 4) * 2.4);
    let c = furTone(D, info, 0.06 + str * 0.06, Math.PI / 2);
    const sh = Math.exp(-(((Math.hypot(lx + 0.6, (ly + 52.8) * 0.95) - 6.4) / 0.6) ** 2)) * (ly < -55 ? 1 : 0.35);
    if (sh > 0.1) c = mixc(c, D.sheen, sh * 0.45);
    if (ly > (V.sleek ? -47.7 - Math.max(0, -lx - 0.15) * 0.12 : -47.7)) c = mixc(c, D.fur.at(0.9), 0.4);
    return c;
  }, { k: 1.5 });
  // the mask worn as a crown, seen edge-on: the near half's face (the white smile on her human side, the dark frown on the cat's)
  const swap = P.tell === "mask" ? -1 : 1, whiteHalf = (human ? 1 : -1) * swap > 0;
  const M = [[2.0, -63.4], [2.9, -62.8], [3.6, -60.8], [3.45, -58.9], [2.7, -57.9], [1.75, -58.3], [2.15, -60.6], [1.5, -62.9]];
  part(polyBox(M), (x, y) => up(pillow(polySd(M, x, y), 0.5, 0.8), 12), info => {
    if (Math.hypot(info.lx - 3.2, info.ly + 61.0) < 0.3) return OUT;   // the eye hole's edge
    if (polySd(M, info.lx, info.ly) > -0.3 && info.lx < 2.6) return D.gold[2];   // the rim
    return whiteHalf ? tone(ramp("ffffff", "f4f0ec", "d8d0cc", "9a9090"), info, 0, 0.8, 20) : tone(ramp("6a6478", "2c2838", "16141e", "08070c"), info, 0, 1, 30);
  }, { k: 1.4 });
  line(body, [[2.1, -59.6], [0.4, -58.9]], 1.4, () => CRIM.at(0.5));
  if (swap < 0) glint(front, 3.4, -62.4, 1, 5);
  // the band: on the cat side, flat across the eye to the knot at her temple; on the human side, up over the temple
  if (!P.fall) {
    const slip = P.slip || 0, BW = 1.2;
    const yc = human ? (x => lerp(-60.2, -54.3, (x + 2.8) / 7.4) - (V.eye ? 0.75 : 0) + slip * 1.2 * sm((x - 1) / 3.5)) : (x => (x > -0.9 ? -53.1 : lerp(-53.2, -54.9, (-0.9 - x) / 5.2)) + slip * 1.7 * sm((x + 0.5) / 4));
    const xf = human ? 4.5 : 4.62;
    part([-6.8, -60.5, 5, -50], (x, y) => {
      if (x > xf || x < -6.3) return -1;
      const d = Math.abs(y - yc(x)); if (d > BW) return -(d - BW) * 2;
      const ins = Math.min(polySd(HB, x, y), polySd(HP, x, y)); if (ins > 0.25) return -(ins - 0.25) * 3;   // round the head, never past it
      return 13 + 0.5 * Math.cos(d / BW * Math.PI / 2);
    }, info => tone(CRIM, info, 0.02, D.satin ? 0.7 : 0.3, D.satin ? 14 : 10, [255, 220, 220]), { k: 1.6 });
    if (!human) {
      const kx = -0.9, ky = -53.1 + slip * 1.2;
      fillEll(body, kx, ky, 1.15, 0.95, (u, v) => CRIM.at(clamp(0.3 + (u + v) * 0.3, 0, 1)));
      for (let j = 0; j < 2; j++) {
        const tp = []; for (let i = 0; i <= 6; i++) tp.push([kx - 0.5 - i * 0.38 - j * 0.6, ky + 0.7 + i * 0.85 + Math.sin(P.t * 3 + i * 0.7 + j * 1.6) * i * 0.18 + j * 0.5]);
        stroke(body, tp, u => lerp(1.25, 0.8, u), (u, sx) => CRIM.at(u > 0.86 ? 0.8 : sx > 0 ? 0.55 : 0.3));
      }
      if (slip > 0.5) { catEyeSide(); glint(front, 3.5, -53.1, 1, 6); }   // the cat eye, uncovered
    }
  }
  if (!human && P.fall) catEyeSide();   // the band gone: the cat eye in the open
  function catEyeSide() {   // the slit-pupilled cat eye in profile: a wedge, gold, the slit at its front
    if (V.eye) return bigEye(true);
    between(body, 2.9, 3.9, x => -53.4 + Math.abs(x - 3.45) * 0.3, x => -52.5 - Math.abs(x - 3.4) * 0.35, (x, y, t) => x > 3.5 && x < 3.68 ? [14, 8, 6] : t < 0.4 ? [214, 150, 36] : t < 0.8 ? [250, 200, 70] : [255, 234, 140]);
    pl(body, [[2.75, -53.55], [3.4, -53.6], [3.95, -53.25]], [22, 12, 16]); pl(body, [[2.75, -53.55], [2.3, -53.95]], [22, 12, 16]);
  }
}
