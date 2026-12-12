// ---------- outfit 2: the Mail (round 6). Ref 1's cuirass and boots, ref 2's buckled corset and slit mail skirt ----------
const STEEL = ramp("ffffff", "dfe3ea", "abb1bd", "737a88", "434852", "1c1e24");
const BLUED = ramp("eef0ff", "b0b8e4", "7480b4", "465080", "262c4a", "10132a");
const GUNM = ramp("d4d7de", "989ca6", "666a74", "3e4148", "202227", "0d0e10");
const IRON = ramp("a6aab4", "666a74", "40434a", "282a30", "17181b", "0a0a0c");
const BROWNL = ramp("c49a70", "8a6040", "5e3e26", "3a2414", "1c1008");
const BLACKL = ramp("7a706a", "443c38", "282322", "161313", "0a0808");
const STOCK = ramp("7a7890", "4a4858", "2e2c3a", "1c1b26", "0e0d14");
DESIGNS.mailA = { ...DESIGNS.court2, name: "Bright steel", outfit: "mail", plate: STEEL, plateGloss: 1.1, plateP: 30, plateTrim: "dark", mail: STEEL, strap: BLACKL, buckle: "steel", slit: -1, collar: false };
DESIGNS.mailB = { ...DESIGNS.court2, name: "Court steel", outfit: "mail", mail: BLUED, mailHem: "gold", strap: CRIM, buckle: "gold", slit: -1, collar: true };
DESIGNS.mailC = { ...DESIGNS.court2, name: "Blackened", outfit: "mail", plate: IRON, plateGloss: 0.6, plateP: 18, plateTrim: "dark", mail: GUNM, strap: BROWNL, buckle: "gold", slit: 1, collar: false };

// mail: D.loose 0 = close rings (round 6), 1 open, 2 loose rings, 3 a net; the gaps show what lies under, or nothing
const LOOSE = { 1: { dx: 4, dy: 3, rx: 2.1, ry: 1.75, t: 0.55 }, 2: { dx: 6, dy: 3.5, rx: 3.1, ry: 2.3, t: 0.36 }, 3: { dx: 8, dy: 4.5, rx: 4.2, ry: 2.9, t: 0.24 } };
function ringAt(X, Y, L) {   // the nearest ring's elliptical distance and the pixel's offset from its centre
  const row0 = Math.round(Y / L.dy); let best = null;
  for (let r = row0 - 1; r <= row0 + 1; r++) {
    const off = (r & 1) * L.dx / 2, c0 = Math.round((X - off) / L.dx);
    for (let c = c0 - 1; c <= c0 + 1; c++) {
      const cx = c * L.dx + off, cy = r * L.dy, u = (X + 0.5 - cx) / L.rx, v = (Y + 0.5 - cy) / L.ry, d = Math.hypot(u, v), band = Math.abs(d - (1 - L.t / 2)) / (L.t / 2);
      if (!best || band < best.band) best = { band, u, v };
    }
  }
  return best;
}
function mailTone(D, info, k = 0, ring = D.mail, dense = false) {
  const { X, Y } = info, lz = dense ? 0 : (D.loose || 0);
  let hole, sh = 0, torn = false;
  if (lz === 0) {
    const row = Math.floor(Y / 3), r = ((Y % 3) + 3) % 3, c = (((X + (row & 1) * 2) % 4) + 4) % 4;
    hole = r === 1 && (c === 1 || c === 2);
    if (!hole && r !== 1 && (c === 0 || c === 3)) return ring.at(clamp(info.val * 0.6 + 0.3 + k, 0, 0.96));
    sh = r === 0 ? -0.16 : r === 2 ? 0.16 : c === 0 ? -0.06 : 0.1;
  } else {
    const q = ringAt(X, Y, LOOSE[lz]); hole = q.band > 1; sh = q.v * 0.2 - q.u * 0.06;
  }
  if (TAT > 0) torn = vn(info.lx * 0.5 + 4, info.ly * 0.5, 61) > 1 - TAT * 0.3;
  if (hole || torn) {
    const i = Y * W + X, under = body.a[i] > 0.5 ? [body.c[i * 3], body.c[i * 3 + 1], body.c[i * 3 + 2]] : null;
    if (lz === 0 && !torn) return under ? mixc(under, ring.at(0.97), 0.72) : ring.at(0.97);
    if (!under) { HOLE[i] = 1; return null; }
    return mixc(under, ring.at(0.97), torn ? 0.25 : 0.18);
  }
  let col = ring.at(clamp(info.val * 0.6 + 0.08 + k + sh, 0, 1));
  const g = spec(info.n, 12) * (sh < 0 ? 0.9 : 0.35); if (g > 0.05) col = mixc(col, [255, 255, 255], Math.min(0.85, g));
  return col;
}
const strapTone = (D, info, k = 0) => tone(D.strap, info, 0.04 + k, 0.45, 12, [255, 236, 226]);
const trimTone = (D, info, k = 0) => D.plateTrim === "gold" ? goldTone(D, info, 0.08 + k) : D.plate.at(clamp(info.val * 0.4 + 0.5 + k, 0, 1));

// the skirt: from under the corset to the floor, slit up one leg to the hip (the slit side s: -1 her right, 1 her left)
function skirt(D, P) {
  const s = D.slit, tat = P.tear ?? P.tatter ?? 0, top = -26.4;
  const hem = x => -0.8 + 0.25 * Math.sin(x * 0.9) - (tat ? tat * (6 + 6 * hash(Math.floor(x * 1.4), 3, 41)) : 0);
  const xr = y => lerp(7.3, 8.8, Math.pow(clamp((y - top) / 26, 0, 1), 1.6));                       // the closed side
  const xl = y => y < -22 ? lerp(-7.2, -1.4, sm((y + 26.4) / 4.4)) : lerp(-1.4, -0.5, (y + 22) / 22);   // the slit: across the hip, then down the front
  const covered = s < 0 ? 1 : 0;
  const fld = (x, y) => {
    const xx = s < 0 ? x : -x;
    if (y < top || y > hem(x)) return -1;
    const e = Math.min(xx - xl(y), xr(y) - xx); if (e < 0) return e;
    const u = clamp((y + 22) / 20, 0, 1);
    return 1.4 + Math.cos(x / 8 * 1.4) * 0.9 + 0.75 * Math.sin(x * 1.1 + y * 0.05) * (0.3 + u) + 0.8 * Math.exp(-(((x - legAt(covered, P, y)) / 1.9) ** 2)) * (y < -4 ? 1 : 0.4) + Math.min(e, 0.5) * 0.9;
  };
  if (D.loose) waist(D, { ...P, bikini: true });
  if (off(P, "mail")) return;   // round 19: the chainmail breaks off whole
  part([-9, top - 0.5, 9, 0.5], fld, info => {
    const { lx, ly } = info, xx = s < 0 ? lx : -lx;
    if (ly > hem(lx) - 1.1 && D.mailHem === "gold" && !tat) return mailTone(D, info, -0.05, D.gold, true);
    const edge = Math.min(xx - xl(ly), hem(lx) - ly);
    return mailTone(D, info, edge < 0.5 ? 0.12 : 0, D.mail, edge < 0.55 || ly < top + 0.9);
  }, { k: 1.8 });
}

// the corset: steel panels, rivets at each seam's ends, three buckled straps across the front
function corsetH(x, y) {
  const hw = Prof(y) + 0.35, e = hw - Math.abs(x); if (e < 0) return e;
  const r = x / hw; return 3.5 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.9 + Math.min(e, 0.4) + 0.2 * Math.abs(Math.sin(x * 1.45));
}
function corset(D, P) {
  const yT = x => -33.5 + 0.22 * (x / 4) ** 2, yB = x => -25.4 + 1.0 * Math.max(0, 1 - Math.abs(x) / 3.4);
  part([-9, -34.5, 9, -24], (x, y) => (y < yT(x) || y > yB(x)) ? -1 : corsetH(x, y), info => {
    const { lx, ly } = info, seam = Math.abs(Math.sin(lx * 1.45 + Math.PI / 2)) < 0.13;
    if (ly < yT(lx) + 0.45 || ly > yB(lx) - 0.45) return (seam && Math.abs(Math.cos(lx * 1.45)) > 0.9) ? D.plate.at(0.1) : trimTone(D, info);
    if (seam) return D.plate.at(clamp(info.val * 0.4 + 0.55, 0, 1));
    return plateTone(D, info, -0.02);
  }, { k: 2.2 });
  for (const ys of [-31.9, -29.9, -27.9]) {
    const x0 = -3.2, x1 = 2.9, bx = 1.0;
    part([x0 - 0.5, ys - 0.8, x1 + 0.5, ys + 0.8], (x, y) => (x < x0 || x > x1 || Math.abs(y - ys) > 0.45) ? -1 : corsetH(x, y) + 0.45 + (x > x1 - 0.6 ? -0.15 : 0), info => strapTone(D, info), { k: 2 });
    dot(body, x0 + 0.3, ys, D.plate[1]);   // the rivet at the strap's root
    // the buckle: a frame, its tongue across the strap
    const bc = D.buckle === "gold" ? D.gold : STEEL;
    for (let x = bx - 0.6; x <= bx + 0.6; x += 0.25) { dot(front, x, ys - 0.62, bc[x < bx ? 1 : 2]); dot(front, x, ys + 0.62, bc[3]); }
    for (let y = ys - 0.62; y <= ys + 0.62; y += 0.25) { dot(front, bx - 0.62, y, bc[1]); dot(front, bx + 0.62, y, bc[3]); }
    for (let x = bx - 0.5; x <= bx + 0.3; x += 0.25) dot(front, x, ys, bc[2]);
  }
}

// the cuirass: one moulded plate over the chest, cropped under the bust to a point; a gorget at the neck
function cuirass(D, P) {
  let by = -38.6, cx = Math.max(2.3, Prof(-38.4) * 0.47), rx = 2.6, ry = 2.5;
  if (ONEB) { const O = ONEB.front; by = O.by; cx = O.cx; rx = O.rx; ry = (O.rt + O.rb) / 2; }
  const KB = ONEB ? ONEB.k : 1;
  if (BZ !== null) { const G = bustGeo(); by = G.yN; cx = G.cx; rx = G.rx; ry = G.yF - G.yN; }
  const f = D.neck || 0, yTop0 = x => -45.0 + Math.max(0, Math.abs(x) - 2.4) * 0.5;
  const yTop = x => { if (!f) return yTop0(x); const ax = Math.abs(x); return ax <= cx ? by - ry * f * Math.sqrt(Math.max(0, 1 - ((ax - cx) / rx) ** 2)) : Math.max(yTop0(x), by - ry * f - (ax - cx) * 0.55); };   // round 16: a sweetheart line over the cups, the cleavage open
  const g = D.under, yBot0 = x => -36.3 + 0.9 * Math.max(0, 1 - Math.abs(x) / 1.6);
  const yBot = x => { if (g === undefined) return yBot0(x); const ax = Math.abs(x), u = (ax - cx) / rx; return ax <= cx + rx ? by + ry * g - ry * 0.55 * (1 - Math.sqrt(Math.max(0, 1 - u * u))) : by + ry * (g - 0.55) - (ax - cx - rx) * 0.4; };   // round 17: cut from below, the bust's underside bare
  const fld = (x, y) => {
    if (y < yTop(x) || y > yBot(x)) return -1;
    const hw = Prof(y) + 0.3 + (BZ !== null ? bustWiden(y) : 0), e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.8 + Math.min(e, 0.35);
    if (BZ !== null) h += bustFrontH(x, y) + 0.15;   // round 33: the plate lies on the bust's own shape
    else for (const s of [-1, 1]) { const d = ((x - s * cx) / rx) ** 2 + ((y - by) / ry) ** 2; if (d < 1) h += 1.8 * KB * Math.sqrt(1 - d); }
    if (y > -41.5) h += 0.3 * Math.exp(-((x / 0.4) ** 2));   // the ridge down the centre
    return h;
  };
  // round 23: the bare underside below the plate bounces on its spring (P.jig); the plate itself holds still
  const J = P.jig || {}, jx = s => s * cx + (J[s] ? J[s][0] * 0.6 : 0), jy = s => by + (J[s] ? J[s][1] : 0), jr = s => ry * (1 + (J[s] ? J[s][2] : 0));
  const bb = x => { let y = -99; for (const s of [-1, 1]) { const u = (x - jx(s)) / rx; if (Math.abs(u) < 1) y = Math.max(y, jy(s) + jr(s) * Math.sqrt(1 - u * u) + 0.25); } return y; };
  if (BZ === null && (f || g !== undefined)) part([-8, -45.5, 8, -32.5], (x, y) => {   // her bust under the plate, bare where the plate is cut away
    if (y < -45 || y > (g !== undefined ? Math.max(bb(x), -36.4) : yBot(x))) return -1;
    const hw = Prof(y) + 0.3, e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.7 + Math.min(e, 0.35);
    for (const s of [-1, 1]) { const d = ((x - jx(s)) / rx) ** 2 + ((y - jy(s)) / jr(s)) ** 2; if (d < 1) h += 1.9 * KB * Math.sqrt(1 - d); }
    return h - 0.7 * Math.exp(-((x / 0.4) ** 2)) * sm((y - by + ry) / 1.5);
  }, info => { let k = 0.02 + 0.14 * Math.exp(-((info.lx / 0.6) ** 2)) * sm((info.ly - by + ry) / 1.5);
    if (g !== undefined) { k += 0.28 * sm((info.ly - (info.lx < 0 ? jy(-1) : jy(1))) / ry); const e = bb(info.lx) - info.ly; if (e < 0.5) k += 0.25 * (1 - e / 0.5); }   // the underside in shadow, a crease at its edge
    return skinTone(D, info, k); }, { k: 2.6, noContact: true });
  part([-8, -46, 8, -35], fld, info => {
    const { lx, ly } = info, hw = Prof(ly) + 0.3;
    if (ly < yTop(lx) + 0.45 || ly > yBot(lx) - 0.45 || hw - Math.abs(lx) < 0.4) return trimTone(D, info);
    return plateTone(D, info, -0.04);
  }, { k: 2.2 });
  // the gorget: two lames round the neck, the top one flared
  if (!off(P, "gorget")) part([-3, -47.8, 3, -44.4], (x, y) => {
    if (y < -47.6 || y > -44.6) return -1;
    const hw = lerp(2.75, 2.25, clamp((y + 47.6) / 1.4, 0, 1)), e = hw - Math.abs(x); if (e < 0) return e;
    return 2 * Math.sqrt(Math.max(0, 1 - (x / hw) ** 2)) + 0.6 + (Math.abs(y + 46.1) < 0.15 ? -0.3 : 0);
  }, info => Math.abs(info.ly + 46.1) < 0.2 ? D.plate.at(0.95) : info.ly < -47.2 ? trimTone(D, info) : plateTone(D, info), { k: 2 });
}

// ref 1's boots: a dark stocking to mid-thigh, a broad knee cop with a wing, a flared greave, a broad sabaton
const STOCKY = -21.6, STOCKR = -20.6;   // ref 3's boots reach mid-thigh
function mailLegShade(D, P, i, info) {
  const { ly } = info, k = P.knee[i], lo = off(P, i ? "legL" : "legR");
  if (!lo && ly > k[1] - 1.2) return plateTone(D, info, 0.04);
  if (!lo && D.thighPlate) { const t = D.accurate ? STOCKR : STOCKY - 0.4; if (ly > t) return ly < t + 0.6 ? D.plate.at(clamp(info.val * 0.4 + 0.45, 0, 1)) : plateTone(D, info, 0.02); }
  if (ly > STOCKY && !D.noStock) return ly < STOCKY + 0.6 ? tone(STOCK, info, -0.12, 0.3, 10) : tone(STOCK, info, 0.02, 0.5, 10, [190, 196, 240]);
  return D.skin ? skinTone(D, info, 0.04) : furTone(D, info, 0.02, Math.PI / 2);
}
function mailBoot(D, P, i) {
  const k = P.knee[i], f = P.foot[i], o = i ? 1 : -1, lo = off(P, i ? "legL" : "legR");
  // the greave, flared at the top
  const g = [[k[0], k[1] + 0.6, 2.05], [lerp(k[0], f[0], 0.45), lerp(k[1], f[1], 0.45), 1.6], [f[0], f[1] - 1.4, 1.35]];
  if (!lo) tube(body, g, (info, q) => {
    let c = plateTone(D, info, 0.04);
    if (Math.abs(q.v) > 0.82) c = trimTone(D, info, 0.1);
    if (info.ly > k[1] + 3.5 && Math.abs(((info.ly - k[1]) % 3.4) - 0.1) < 0.16) c = D.plate.at(0.95);
    return c;
  }, { k: 1 });
  // the knee cop: a broad shell, a wing to the outside
  const kx = k[0], ky = k[1], cop = [[kx, ky - 3.2], [kx + 2.1, ky - 0.9], [kx + 1.3, ky + 2.2], [kx, ky + 1.6], [kx - 1.3, ky + 2.2], [kx - 2.1, ky - 0.9]];
  const wing = [[kx + o * 1.5, ky - 1.6], [kx + o * 3.3, ky - 0.4], [kx + o * 1.7, ky + 1.5]];
  if (!lo) part(polyBox(wing), (x, y) => pillow(polySd(wing, x, y), 0.9, 1.1), info => plateTone(D, info, 0.06), { k: 1.6 });
  if (!lo) part(polyBox(cop), (x, y) => up(pillow(polySd(cop, x, y), 1.6, 1.8), Math.abs(x - kx) < 0.25 ? 0.25 : 0), info => polySd(cop, info.lx, info.ly) > -0.35 ? trimTone(D, info) : plateTone(D, info, -0.04), { k: 1.6 });
  // the strap round the stocking top
  if (!D.thighPlate) {
  const bx = legAt(i, P, STOCKY + 0.5), bw = legW(i, P, STOCKY + 0.5) + 0.2;
  line(body, [[bx - bw, STOCKY + 0.5], [bx + bw, STOCKY + 0.5]], 2.2, (u, sx, sy) => D.strap.at(sy < -0.3 ? 0.25 : sy > 0.4 ? 0.75 : 0.5));
  fillEll(body, bx + o * 0.7, STOCKY + 0.5, 0.5, 0.42, (u, v) => (D.buckle === "gold" ? D.gold : STEEL)[u + v < 0 ? 1 : 3]);
  }
  // the sabaton: broad, pointed, two lames
  const fy = f[1] + 1, fp = [[f[0] - 1.6, -2.1 + fy], [f[0] + 1.6, -2.1 + fy], [f[0] + 1.35, fy], [f[0], 0.7 + fy], [f[0] - 1.35, fy]];
  part(polyBox(fp), (x, y) => pillow(polySd(fp, x, y), 1, 1.3), info => Math.abs(info.ly + 1.3 - fy) < 0.13 || Math.abs(info.ly + 0.5 - fy) < 0.13 ? D.plate.at(0.92) : plateTone(D, info, 0.06), { k: 1.6 });
  if (D.thighPlate) line(body, [[f[0] - 1.3, -0.9 + fy], [f[0] + 1.3, -0.9 + fy]], 0.7, () => D.plate.at(0.85));   // the shoe's strap across the instep
}
DESIGNS.mail7 = { ...DESIGNS.mailB, name: "Court steel (picked)", slit: 1, noCape: true };
for (const [k, lz, n] of [["o1", 1, "Open"], ["o2", 2, "Loose"], ["o3", 3, "Net"]]) DESIGNS["mail7" + k] = { ...DESIGNS.mail7, loose: lz, name: n };
DESIGNS.mail8 = { ...DESIGNS.mail7o1, name: "The Mail" };
DESIGNS.mail16 = { ...DESIGNS.mail8, skin: true, abV: 0.55, noStock: true };
for (const [k, f] of [["n1", 0.95], ["n2", 0.7], ["n3", 0.45]]) DESIGNS["mail16" + k] = { ...DESIGNS.mail16, neck: f };
DESIGNS.mail16n0 = { ...DESIGNS.mail16 };
for (const [k, g] of [["u1", 0.75], ["u2", 0.45], ["u3", 0.15]]) DESIGNS["mail17" + k] = { ...DESIGNS.mail16, under: g };
