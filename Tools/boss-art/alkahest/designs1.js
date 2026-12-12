// ---------- round 1: three designs, each in the fight's shapes (at rest, the chase sphere, the spiked stamp, the flourish) ----------
// A THE DROP: the look-3 dome at density: a pear-heavy drop of clear gel, beads on its skin, a wet foot.
// B THE CELL: a lobed membrane on pseudopod feet; the element held in a nucleus sac, vesicles drifting round it.
// C THE BELL: a jellyfish bell raised on its margin, radial canals and four horseshoes in the gel, tentacles coiled
//   on the floor. Every one keeps the fight's sizes: R 2.0 (rest half-width), the sphere 1.7 across, the stamp 2.75.
const R = 2.0, KZ = 0.3, REACH = 2.75, STAMP_H = 1.4 * R, SPH = 1.7;

// ----- silhouettes: each returns { f, round, cyl, hw, top (stamp's face), inside: container, extra } -----
function dropRest() {
  const wR = R, hR = 1.25 * R, a = y => wR * (1 + 0.06 * clamp(1 - y / hR));
  const f = (x, y) => smin(Math.max(ell(x * wR / a(y), y, wR, hR), -y), ell(x, y, a(0), KZ * a(0)), 0.12);
  const nrm = (x, y) => radialN(x / a(Math.max(0, y)), y >= 0 ? y / hR : y / (KZ * a(0)));
  return { f, nrm, round: 1.7, box: [-2.3, 2.3, -0.7, 2.6], inside: { ox: 0, oy: 0, wR: wR * 0.97, hR: hR * 0.96 } };
}
function dropSphere(lift) {
  const cy = lift + SPH;
  const f = (x, y) => smin(ell(x, y - cy, SPH, SPH * 1.02), ell(x, y - (cy - SPH - 0.05), 0.2, 0.32), 0.4);
  const nrm = (x, y) => y > cy - SPH * 0.92 ? radialN(x / SPH, (y - cy) / (SPH * 1.02)) : null;
  return { f, nrm, round: 1.5, box: [-1.9, 1.9, lift - 0.5, cy + 1.85], inside: { ox: 0, oy: cy - SPH, wR: SPH * 0.96, hR: 2 * SPH * 0.97, sphere: true } };
}
function stampF(w0, lobes) {
  const w = y => w0 * (1 - 0.1 * clamp(y / STAMP_H)), wT = w(STAMP_H), Hd = STAMP_H - KZ * wT;
  const f = (x, y) => {
    const lob = lobes ? 0.06 * Math.sin(y * 5.5 + (x > 0 ? 0 : 2)) : 0;
    const box = Math.max(Math.abs(x) - w(y) - lob, Math.max(-y, y - Hd));
    return smin(smin(box, ell(x, y, w(0), KZ * w(0)), 0.1), ell(x, y - Hd, wT, KZ * wT), 0.1);
  };
  return { f, w, wT, Hd };
}
function dropStamp() {
  const s = stampF(REACH, false);
  return { f: s.f, round: 0.55, cyl: 0.9, hw: REACH, top: { cy: s.Hd, rx: s.wT, ry: KZ * s.wT }, w: s.w, box: [-2.9, 2.9, -0.9, 2.85], inside: { ox: 0, oy: 0, wR: REACH * 0.97, hR: STAMP_H * 0.96, stamp: true } };
}

// B: lobes round the outline, pseudopods at the foot, the nucleus sac
function lobed(x, y, a, b, cy, amp, ph) {
  const X = x / a, Y = (y - cy) / b, rho = Math.hypot(X, Y), th = Math.atan2(Y, X);
  const lobe = 1 + amp * (Math.sin(3 * th + ph) * 0.6 + Math.sin(5 * th + 2.1 + ph) * 0.3 + Math.sin(8 * th + 0.7) * 0.12);
  return (rho - lobe) * Math.min(a, b);
}
function pods(x, y, a0, f) {
  for (const [ph, s] of [[-0.12, 0.22], [-0.36, 0.2], [-0.64, 0.19], [-0.88, 0.22]]) {
    const th = ph * Math.PI, px = a0 * 1.02 * Math.cos(th), py = KZ * a0 * 1.02 * Math.sin(th);
    f = smin(f, ell(x - px, y - py, s * 1.3, s * 0.7), 0.16);
  }
  return f;
}
function cellRest() {
  const wR = R, hR = 1.25 * R;
  const f = (x, y) => pods(x, y, wR, smin(Math.max(lobed(x, y, wR, hR, 0, 0.07, 0.6), -y), ell(x, y, wR, KZ * wR), 0.14));
  const sac = { cx: 0.12, cy: 1.15, rx: 1.12, ry: 0.98 };
  const nrm = (x, y) => { const X = x / wR, Y = y >= 0 ? y / hR : y / (KZ * wR), th = Math.atan2(Y, X), lobe = y >= 0 ? 1 + 0.07 * (Math.sin(3 * th + 0.6) * 0.6 + Math.sin(5 * th + 2.7) * 0.3 + Math.sin(8 * th + 0.7) * 0.12) : 1; return radialN(X / lobe, Y / lobe); };
  return { f, nrm, round: 1.7, box: [-2.45, 2.45, -0.85, 2.7], sac, inside: { ox: sac.cx, oy: sac.cy - sac.ry, wR: sac.rx, hR: 2 * sac.ry, sphere: true } };
}
function cellSphere(lift) {
  const cy = lift + SPH, f = (x, y) => lobed(x, y, SPH, SPH * 1.02, cy, 0.06, 1.4);
  const sac = { cx: 0.1, cy: cy + 0.05, rx: 1.05, ry: 1.0 };
  const nrm = (x, y) => { const X = x / SPH, Y = (y - cy) / (SPH * 1.02), th = Math.atan2(Y, X), lobe = 1 + 0.06 * (Math.sin(3 * th + 1.4) * 0.6 + Math.sin(5 * th + 3.5) * 0.3 + Math.sin(8 * th + 0.7) * 0.12); return radialN(X / lobe, Y / lobe); };
  return { f, nrm, round: 1.5, box: [-2.0, 2.0, lift - 0.2, cy + 1.95], sac, inside: { ox: sac.cx, oy: sac.cy - sac.ry, wR: sac.rx, hR: 2 * sac.ry, sphere: true } };
}
function cellStamp() {
  const s = stampF(REACH, true), f = (x, y) => pods(x, y, REACH, s.f(x, y));
  const sac = { cx: 0.1, cy: 1.25, rx: 1.9, ry: 0.85 };
  return { f, round: 0.6, cyl: 0.9, hw: REACH, top: { cy: s.Hd, rx: s.wT, ry: KZ * s.wT }, w: s.w, box: [-3.15, 3.15, -1.05, 2.85], sac, inside: { ox: sac.cx, oy: sac.cy - sac.ry, wR: sac.rx, hR: 2 * sac.ry, sphere: true } };
}

// C: the bell on its margin, scalloped; canals and horseshoes drawn on it; tentacles under it
function bellF(wR, top, m, scal) {
  const hb = top - m;
  return (x, y) => {
    const dome = Math.max(ell(x, y - m, wR, hb), m - y - 0.02);
    const sc = scal * (1 - Math.abs(Math.sin(x * Math.PI / 0.42)));   // lappets: the margin notched between them
    const rim = ell(x, y - m, wR * 1.02, KZ * wR) + (y < m ? sc : 0);
    return smin(dome, rim, 0.1);
  };
}
function bellRest() {
  const wR = R, top = 1.25 * R, m = 0.62;
  return { f: bellF(wR, top, m, 0.07), nrm: bellN(wR, top, m), round: 1.7, box: [-2.15, 2.15, -0.1, 2.55], bell: { wR, top, m },
    tent: tentacles(wR, m, 0, 3.3, false), inside: { ox: 0, oy: m - 0.15, wR: wR * 0.97, hR: (top - m + 0.15) * 0.97 } };
}
function bellSphere(lift) {
  const wR = SPH, top = lift + 2 * SPH + 0.2, m = lift + 0.9;
  return { f: bellF(wR, top, m, 0.06), nrm: bellN(wR, top, m), round: 1.5, box: [-1.85, 1.85, m - 0.6, top + 0.06], bell: { wR, top, m },
    tent: tentacles(wR, m, lift - 0.25, 1.7, true), inside: { ox: 0, oy: m - 0.15, wR: wR * 0.97, hR: (top - m + 0.15) * 0.97 } };
}
function bellStamp() {
  const wR = REACH, top = STAMP_H, m = 0.45;
  return { f: bellF(wR, top, m, 0.06), nrm: bellN(wR, top, m, 0.5), round: 1.0, cyl: 0.5, hw: wR, box: [-2.9, 2.9, 0, 2.85], bell: { wR, top, m },
    tent: tentacles(wR, m, 0, 5.1, false, true), inside: { ox: 0, oy: m - 0.12, wR: wR * 0.97, hR: (top - m + 0.12) * 0.97 } };
}
const bellN = (wR, top, m, cyl) => (x, y) => radialN(x / wR, y >= m ? (y - m) / (top - m) : (y - m) / (KZ * wR), cyl);
// tentacles: from the front of the margin down to the floor and coiled there (or trailing, when it floats)
function tentacles(wR, m, floorY, seed, trailing, splay) {
  const out = [], drop = m - floorY;
  for (let k = 0; k < 9; k++) {
    const a = -Math.PI * (0.08 + 0.84 * k / 8), x0 = wR * 0.93 * Math.cos(a), y0 = m + KZ * wR * 0.93 * Math.sin(a), pts = [];
    const dir = Math.cos(a) >= 0 ? 1 : -1, coil = (0.12 + 0.07 * hash(k, 3, seed)) * (splay ? 1.3 : 1), turns = 1.3 + 0.5 * hash(k, 5, seed);
    if (trailing) {
      const len = 1.0 + 0.6 * hash(k, 2, seed);
      for (let q = 0; q <= 30; q++) { const s = q / 30; pts.push([x0 + Math.sin(s * 3.5 + k * 1.3) * 0.13 * s + Math.cos(a) * 0.1 * s, y0 - s * len]); }
    } else {
      const hang = 24, fx = x0 + Math.cos(a) * 0.08, fy = floorY + 0.03 + (y0 - m) * 0.6;
      for (let q = 0; q <= hang; q++) { const s = q / hang; pts.push([x0 + (fx - x0) * s + Math.sin(s * 3 + k) * 0.03, y0 + (fy - y0) * s]); }
      // out along the floor a little, then a loop that winds in
      const lead = splay ? 0.5 : 0.18, cx = fx + Math.cos(a) * lead + dir * coil, cy = fy + Math.sin(a) * lead * 0.35;
      for (let q = 1; q <= 40; q++) { const s = q / 40, ph = Math.PI + s * turns * 2 * Math.PI, r = coil * (1 - 0.65 * s);
        pts.push([cx + dir * Math.cos(ph) * r * (q < 3 ? 1 : 1), cy + Math.sin(ph) * r * 0.42]); }
    }
    out.push({ pts, w0: 0.032 + 0.012 * hash(k, 4, seed), oral: false });
  }
  // the oral arms: four frilled ribbons from under the middle
  for (let k = 0; k < 4; k++) {
    const x0 = (k - 1.5) * 0.3, pts = [], len = trailing ? 1.5 : drop + 0.25;
    for (let q = 0; q <= 30; q++) { const s = q / 30, yy = m - 0.05 - Math.min(s * len, trailing ? 9 : drop - 0.04);
      const xx = x0 + Math.sin(s * 5 + k * 2) * 0.07 + (k - 1.5) * s * 0.22; if (!trailing && s * len > drop) break; pts.push([xx, yy]); }
    out.push({ pts, w0: 0.1, oral: true });
  }
  return out;
}

// ----- the painting -----
function paintTentacles(P, tents, el) {
  const E = ELS[el], body = mix(MILK, E.c, 0.35);
  for (const T of tents) for (let q = 1; q < T.pts.length; q++) {
    const [x0, y0] = T.pts[q - 1], [x1, y1] = T.pts[q], s = q / T.pts.length, w = T.w0 * (T.oral ? 1 - 0.4 * s : 1 - 0.65 * s);
    const i0 = Math.floor((Math.min(x0, x1) - w - P.x0) * G), i1 = Math.ceil((Math.max(x0, x1) + w - P.x0) * G), j0 = Math.floor((P.y1 - Math.max(y0, y1) - w) * G), j1 = Math.ceil((P.y1 - Math.min(y0, y1) + w) * G);
    const dx = x1 - x0, dy = y1 - y0, L2 = dx * dx + dy * dy || 1e-6, nx = -dy / Math.sqrt(L2), ny = dx / Math.sqrt(L2);
    for (let j = Math.max(0, j0); j <= Math.min(P.H - 1, j1); j++) for (let i = Math.max(0, i0); i <= Math.min(P.W - 1, i1); i++) {
      const x = PX(P, i), y = PY(P, j), t = clamp(((x - x0) * dx + (y - y0) * dy) / L2), ex = x - x0 - dx * t, ey = y - y0 - dy * t;
      const wv = T.oral ? w * (1 + 0.28 * Math.sin((q + t) * 2.2 + Math.sign(ex * nx + ey * ny) * 1.3)) : w;
      let across = (ex * nx + ey * ny) / wv; if (Math.abs(across) > 1) continue;
      const nz = Math.sqrt(1 - across * across), n = [nx * across, ny * across, nz], lam = Math.max(0, n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]);
      const k = j * P.W + i, edge = Math.abs(across) > 0.72;
      let c = mix(mul(body, 0.5 + 0.6 * lam), WHITE, Math.pow(Math.max(0, n[0] * HALF[0] + n[1] * HALF[1] + n[2] * HALF[2]), 24));
      if (!T.oral && Math.sin(s * 90) > 0.86) c = mix(c, E.c, 0.6);   // the stinging rings
      if (T.oral && Math.abs(across) < 0.14) c = mix(c, mix(E.c, WHITE, 0.3), 0.6);   // the arm's lit fold
      if (edge) c = mix(c, E.d, 0.55);
      put(P, k, c, edge ? 0.85 : T.oral ? 0.5 : 0.62);
    }
  }
}

// the spikes the stamp bristles with: lit cones, the style the design's
function spikes(P, S, el, style) {
  const len = 1.28, half = 0.29, list = [];
  for (const v of [0.22, 0.62]) for (const side of [-1, 1]) list.push([side * S.w(v * STAMP_H) * 0.98, v * STAMP_H, side, 0.25]);
  for (const f of [-0.7, -0.35, 0, 0.35, 0.7]) list.push([S.top.rx * 0.9 * f, S.top.cy + S.top.ry * 0.6 * (1 - f * f) + 0.05, f, 1]);
  for (const [bx, by, dx0, dy0] of list) cone(P, bx, by, dx0, dy0, len, half, el, style);
}
function cone(P, bx, by, dx, dy, len, half, el, style) {
  const L = Math.hypot(dx, dy); dx /= L; dy /= L; const nx = -dy, ny = dx, E = ELS[el];
  const ext = len + half, i0 = Math.floor((bx - ext - P.x0) * G), i1 = Math.ceil((bx + ext - P.x0) * G), j0 = Math.floor((P.y1 - by - ext) * G), j1 = Math.ceil((P.y1 - by + ext) * G);
  for (let j = Math.max(0, j0); j <= Math.min(P.H - 1, j1); j++) for (let i = Math.max(0, i0); i <= Math.min(P.W - 1, i1); i++) {
    const x = PX(P, i) - bx, y = PY(P, j) - by, al = x * dx + y * dy; if (al < -0.03 || al > len) continue;
    const s = al / len; let w = half * Math.pow(1 - s, style === "barb" ? 1.4 : 1);
    if (style === "barb") w += half * 0.35 * Math.max(0, Math.sin(s * 22)) * (1 - s);   // barbs along it
    const ac = (x * nx + y * ny) / w; if (Math.abs(ac) > 1) continue;
    const nz = Math.sqrt(1 - ac * ac), n = [nx * ac * 0.9 + dx * 0.25, ny * ac * 0.9 + dy * 0.25, nz], lam = Math.max(0, n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]);
    const sp = Math.pow(Math.max(0, n[0] * HALF[0] + n[1] * HALF[1] + n[2] * HALF[2]), 40), edgeT = (1 - Math.abs(ac)) * w * G;
    let c, a;
    if (style === "gel") { c = mix(mix(MILK, E.c, 0.35 + 0.4 * (1 - Math.abs(ac))), WHITE, s * s * 0.6); c = mul(c, 0.6 + 0.55 * lam); a = 0.7 + 0.3 * Math.abs(ac); }
    else if (style === "thorn") { c = mix(E.d, mix(E.c, WHITE, 0.25), lam); if (Math.sin(al * 70) > 0.7) c = mul(c, 0.8); c = mix(c, [243, 239, 230], sstep(0.72, 0.95, s)); a = 1; }
    else { c = mul(mix(MILK, E.c, 0.5), 0.55 + 0.55 * lam); if (Math.sin(s * 40) > 0.8) c = mix(c, E.d, 0.5); a = 0.85; }
    c = mix(c, WHITE, clamp(sp * 1.1));
    if (edgeT < 1.3 || (len - al) * G < 1.2) { c = mix(E.d, [10, 10, 16], 0.3); a = 1; }
    put(P, j * P.W + i, c, a);
  }
}

// one body: the inside layer, then the gel over it, then the design's marks
function body(P, S, pose, design) {
  const el = pose.el, t = pose.t ?? 3.3, s = pose.seed ?? 1234, C = { ...S.inside, t, s, atk: pose.atk || 0, open: pose.open || 0, feed: pose.feed || 0, thin: pose.thin ?? 1, dis: pose.dis || 0, trans: pose.trans, hitX: pose.hitX ?? -1 };
  const IN = { x0: P.x0, y1: P.y1, W: P.W, H: P.H, c: new Float32Array(P.W * P.H * 3), a: new Float32Array(P.W * P.H) };
  const sd = new Float32Array(P.W * P.H).fill(9), gx = new Float32Array(P.W * P.H), gy = new Float32Array(P.W * P.H);
  const ib = [Math.max(0, Math.floor((S.box[0] - P.x0) * G)), Math.min(P.W - 1, Math.ceil((S.box[1] - P.x0) * G)), Math.max(0, Math.floor((P.y1 - S.box[3]) * G)), Math.min(P.H - 1, Math.ceil((P.y1 - S.box[2]) * G))];
  for (let j = ib[2]; j <= ib[3]; j++) for (let i = ib[0]; i <= ib[1]; i++) { const k = j * P.W + i, r = sdg(S.f, PX(P, i), PY(P, j)); sd[k] = r[0]; gx[k] = r[1]; gy[k] = r[2]; }
  // what fills it: its element, or in a flourish the old draining and the new rising
  let show = el, lvl = 2;
  if (pose.fill != null) { const f = pose.fill, cap0 = pose.from === "Water" ? 0.5 : 1, cap1 = el === "Water" ? 0.5 : 1;
    lvl = f < 0.5 ? cap0 * (1 - f * 2) : cap1 * Math.min(1, (f - 0.5) * 2.1); if (f < 0.5) show = pose.from; }
  if (show === "Earth") C.rocks = earthRocks(C);
  if (show === "Air") C.leaves = airLeaves(C);
  if (show === "Water") C.level = Math.min(0.5, lvl);
  if (typeof prep3 === "function") prep3(C, show);
  const wall = 0.075, mask = new Uint8Array(P.W * P.H);
  for (let j = ib[2]; j <= ib[3]; j++) for (let i = ib[0]; i <= ib[1]; i++) {
    const k = j * P.W + i, d = -sd[k]; if (d < wall) continue;
    const x = PX(P, i), y = PY(P, j);
    if (S.sac) { const q = Math.hypot((x - S.sac.cx) / S.sac.rx, (y - S.sac.cy) / S.sac.ry); if (q > 0.96) continue; }
    C.x = x; C.y = y; C.u = (x - C.ox) / C.wR; C.v = (y - C.oy) / C.hR; C.d = d; mask[k] = 1;
    if (lvl < 2 && show !== "Water") {   // a non-water element rising or draining: its own surface, lit
      const yl = C.oy + lvl * C.hR; if (y > yl + 1.5 / G) continue;
      if (y > yl - 1.5 / G) { put(IN, k, mix(ELS[show].c, WHITE, 0.6), 0.95); continue; }
    }
    const r = INSIDE[show](C); if (r) put(IN, k, r[0], r[1] * clamp(d / 0.18 + 0.3) * (1 - C.dis));
  }
  if (show === "Water") waterBubbles(IN, C, 9);
  if (show === "Fire" && lvl > 0.6) fireSparks(IN, C, 12 + Math.round(14 * C.atk));
  if (typeof post3 === "function") post3(IN, C, show);
  for (let k = 0; k < mask.length; k++) if (!mask[k]) IN.a[k] = 0;
  // B: the nucleus sac's membrane and the vesicles in the clear gel round it
  if (S.sac) cellParts(IN, S, el, s);
  // C: tentacles under the bell first (seen through it)
  if (S.tent) paintTentacles(P, S.tent, el);
  // the gel over everything
  for (let j = ib[2]; j <= ib[3]; j++) for (let i = ib[0]; i <= ib[1]; i++) {
    const k = j * P.W + i; if (sd[k] > 0) continue;
    const x = PX(P, i), y = PY(P, j), d = -sd[k];
    let n = (S.nrm && S.nrm(x, y)) || volumeN(d, gx[k], gy[k], S.round, x, S.hw ?? 1, S.cyl ?? 0);
    if (d * G < 6) { const v = volumeN(d, gx[k], gy[k], S.round, x, S.hw ?? 1, S.cyl ?? 0), b = 1 - d * G / 6; n = norm3(n[0] + (v[0] - n[0]) * b, n[1] + (v[1] - n[1]) * b, n[2] + (v[2] - n[2]) * b); }
    if (S.top) { const q = Math.hypot(x / S.top.rx, (y - S.top.cy) / S.top.ry); if (q < 1) { const b = sstep(1, 0.8, q); n = norm3(n[0] * (1 - b), n[1] * (1 - b) + 0.75 * b, n[2] * (1 - b) + 0.66 * b); }
      if (Math.abs(q - 1) * S.top.ry * G < 1.1 && y < S.top.cy) { put(P, k, mix(MILK, WHITE, 0.5), 0.6); } }
    const inside = IN.a[k] > 0 ? [[IN.c[k * 3], IN.c[k * 3 + 1], IN.c[k * 3 + 2]], IN.a[k]] : null;
    const g = gel({ el, d, n, milk: design.milk, clear: design.clear, bleed: pose.bleed }, inside);
    put(P, k, g[0], g[1]);
    if (S.bell) bellMarks(P, k, x, y, S.bell, el, d);
    if (pose.crack && d * G > 2) { const nn = Math.abs(fbm(x * 0.9 + 11, y * 0.9, 87) - 0.5), m2 = Math.abs(fbm(x * 2.0 + 4, y * 2.0, 88) - 0.5);
      if (nn < 0.009 * pose.crack || (m2 < 0.006 * pose.crack && nn < 0.12)) put(P, k, WHITE, 1); else if (nn < 0.018 * pose.crack) put(P, k, mix(WHITE, ELS[el].c, 0.3), 0.45); }
  }
  if (design.beads) beads(P, S.f, [S.box[0], S.box[1], Math.max(S.box[2], 0.35), S.box[3]], design.beads, s + 3, el);
}

function cellParts(IN, S, el, s) {
  const E = ELS[el], sac = S.sac;
  for (let j = 0; j < IN.H; j++) for (let i = 0; i < IN.W; i++) {
    const x = PX(IN, i), y = PY(IN, j), q = Math.hypot((x - sac.cx) / sac.rx, (y - sac.cy) / sac.ry);
    if (q > 1.03 || q < 0.9) continue;
    const k = j * IN.W + i, th = Math.atan2((y - sac.cy) / sac.ry, (x - sac.cx) / sac.rx), lit = clamp(0.5 - Math.cos(th - 2.3) * 0.5);
    if (Math.abs(q - 0.985) * sac.rx * G < 1.1) put(IN, k, mix(E.d, mix(E.c, WHITE, 0.4), lit), 0.55 + 0.3 * lit);
    else if (q < 0.96) put(IN, k, mix(E.c, WHITE, 0.3), 0.25 * (1 - (0.96 - q) / 0.06));
  }
  for (let j = 0; j < IN.H; j += 1) for (let i = 0; i < IN.W; i += 1) {   // granules in the cytoplasm
    if (hash(i, j, 41) > 0.012) continue; const x = PX(IN, i), y = PY(IN, j);
    if (S.f(x, y) > -0.1 || Math.hypot((x - sac.cx) / sac.rx, (y - sac.cy) / sac.ry) < 1.06) continue;
    put(IN, j * IN.W + i, mix(E.c, WHITE, 0.5), 0.55);
  }
  for (let k = 0; k < 34; k++) {   // vesicles: little lit spheres, kept out of the sac
    const x = S.box[0] * 0.75 + (S.box[1] - S.box[0]) * 0.75 * hash(k, 21, s), y = S.box[2] + 0.25 + (S.box[3] - S.box[2] - 0.6) * hash(k, 22, s);
    if (Math.hypot((x - sac.cx) / sac.rx, (y - sac.cy) / sac.ry) < 1.15 || S.f(x, y) > -0.2) continue;
    dome(IN, x, y, (3 + 8 * hash(k, 23, s) ** 2) / G, mix(MILK, E.c, 0.55), 0.6);
  }
}

function bellMarks(P, k, x, y, B, el, d) {
  const E = ELS[el], hb = B.top - B.m, ue = x / B.wR, ve = (y - B.m) / hb; if (ve < 0 || d * G < 3) return;
  const cl = Math.sqrt(Math.max(0, 1 - ue * ue - ve * ve) + ve * 0) || 0, cosLat = Math.sqrt(Math.max(1e-4, 1 - ve * ve)), sa = ue / cosLat;
  if (Math.abs(sa) > 1) return;
  const a = Math.asin(sa);
  // eight radial canals (the five that face us) and the ring canal near the margin
  for (let q = 0; q < 16; q++) { const ai = -Math.PI / 2 + q * Math.PI / 8 + Math.PI / 16; if (Math.abs(ai) > Math.PI / 2) continue;
    if (Math.abs(a - ai) * cosLat * B.wR * G < (q % 2 ? 0.9 : 1.4) && ve > 0.06 && ve < 0.9) { put(P, k, mix(E.c, WHITE, 0.35), (q % 2 ? 0.28 : 0.5) * clamp(ve * 4) * clamp((0.9 - ve) * 6)); return; } }
  if (Math.abs(ve - 0.07) * hb * G < 1.3) { put(P, k, mix(E.c, WHITE, 0.3), 0.55); return; }
  // four horseshoes round the crown, seen from the front: rings on the upper bell
  for (const ag of [0, -Math.PI / 2, Math.PI / 2]) { const gx = Math.sin(ag) * 0.4, gy = 0.8 + 0.06 * Math.abs(Math.sin(ag)), sx = 0.17 * Math.max(0.35, Math.cos(ag));
    const r = Math.hypot((ue - gx) / sx, (ve - gy) / 0.09); if (r > 0.68 && r < 1.0 && (ve - gy) > -0.05) { put(P, k, mix(E.d, E.c, 0.6), 0.42); return; } }
}

// ----- the designs and the moments -----
const DESIGNS1 = {
  drop: { name: "The Drop", rest: dropRest, sphere: dropSphere, stamp: dropStamp, spike: "gel", milk: 0.6, clear: 0.1, beads: 40,
    text: "The look-3 dome at density: a heavy drop of clear gel, the milk only at its rim, beads of moisture on its skin, its foot spreading wet on the floor. Spikes are gel with the element in them." },
  cell: { name: "The Cell", rest: cellRest, sphere: cellSphere, stamp: cellStamp, spike: "thorn", milk: 0.5, clear: 0.07, beads: 0,
    text: "A living cell: a lobed membrane that crawls on pseudopod feet, the element held in a nucleus sac inside it, vesicles drifting in the clear gel round the sac. Spikes are hard ridged thorns." },
  bell: { name: "The Bell", rest: bellRest, sphere: bellSphere, stamp: bellStamp, spike: "barb", milk: 0.5, clear: 0.08, beads: 0,
    text: "A jellyfish bell raised on its scalloped margin: radial canals and four horseshoes lit in the element, tentacles coiled on the floor and four frilled arms under it. It floats with them trailing; the spikes are barbed stingers." },
};
const MOMENTS1 = [
  ["rest-Water", "Water", "At rest: half full, its surface seen from above"],
  ["rest-Fire", "Fire", "At rest: flame from the bottom, sparks into smoke"],
  ["rest-Earth", "Earth", "At rest: rocks turning in silt, a heap settled"],
  ["rest-Air", "Air", "At rest: a vortex with leaves and dust"],
  ["sphere", "The chase", "Gathered into the sphere, floating after the player (lifted 1 unit here; 3.2 in the fight)"],
  ["stamp", "The slam", "Locked as the stamp, as wide as its reach, bristling for a spiked slam"],
  ["flourish", "The flourish", "Drain and fill: the fire gone, water rising"],
];
function paint1(dk, mk) {
  const D = DESIGNS1[dk];
  if (mk.startsWith("rest")) { const el = mk.split("-")[1], P = Pic(-2.7, 2.7, -0.95, 2.75); floor(P);
    floorEll(P, 0.05, -0.02, 2.5, 0.75, -0.55); floorEll(P, 1.25, -0.6, 1.1, 0.26, 0.45, ELS[el].c);
    if (dk === "drop") floorEll(P, 0, 0, 2.18, 0.68, 0.22, [190, 210, 230], true);
    body(P, D.rest(), { el }, D); return P; }
  if (mk === "sphere") { const P = Pic(-2.3, 2.3, -0.75, 4.6), el = "Water"; floor(P);
    floorEll(P, 0.15, 0, 1.6, 0.48, -0.45); floorEll(P, 0.3, -0.03, 0.7, 0.2, 0.5, ELS[el].c);
    body(P, D.sphere(1.0), { el, t: 2.1 }, D); return P; }
  if (mk === "stamp") { const P = Pic(-4.2, 4.2, -1.1, 4.3), el = "Fire"; floor(P);
    floorEll(P, 0.05, -0.02, 3.3, 1.0, -0.55); floorEll(P, 1.6, -0.82, 1.6, 0.3, 0.45, ELS[el].c);
    const S = D.stamp(); if (S.w) spikes(P, S, el, D.spike); else bellSpikes(P, S, el, D.spike);
    body(P, S, { el, t: 1.7 }, D); return P; }
  const P = Pic(-2.7, 2.7, -0.95, 2.75), el = "Water"; floor(P);
  floorEll(P, 0.05, -0.02, 2.5, 0.75, -0.55); floorEll(P, 1.25, -0.6, 1.1, 0.26, 0.4, ELS[el].c);
  body(P, D.rest(), { el, from: "Fire", fill: 0.78, t: 2.5 }, D); return P;
}
function bellSpikes(P, S, el, style) {   // the bell has no drum: the spikes come off its dome and margin
  const B = S.bell, hb = B.top - B.m;
  for (const a of [-1.25, -0.75, -0.25, 0.25, 0.75, 1.25].map(v => v * Math.PI / 2.9)) cone(P, Math.sin(a) * B.wR * 0.96, B.m + Math.cos(a) * hb * 0.96, Math.sin(a), Math.cos(a) * 0.9, 1.28, 0.29, el, style);
  for (const sd of [-1, 1]) cone(P, sd * B.wR * 0.98, B.m + 0.05, sd, 0.15, 1.28, 0.29, el, style);
}
