// ---------- round 33: one bust, part of her body. BZ (size, null = each outfit's own as in rounds 1-32) shapes the torso
// itself: a slope from under the collarbone to a rounded fullness, the lower curve tucking back to a crease. The profile line
// and the face-on height come from the same curve; the outfits lie on that surface (cups, plate, sheer cloth) and add none. ----------
let BZ = 0.65;   // round 33 pick: size B, for all three outfits
const BUST_SIZES = [["A", 0.35, "the Court's size"], ["B", 0.65, "between"], ["C", 0.95, "the Drape's fullness"], ["D", 1.25, "fuller"]];
function bustGeo(z = BZ) {
  return {
    P: 0.9 + 1.4 * z,              // how far it stands off the chest wall in profile
    yT: -44.1,                     // where the slope begins, under the collarbone
    yN: -38.25 - 0.6 * z,          // the fullest point (lower as it fills)
    yF: -38.25 - 0.6 * z + 1.9 + 0.9 * z,   // the crease under it
    cx: 2.35 + 0.35 * z, rx: 2.05 + 0.75 * z,   // face on: each one's centre and half-width
    HF: 1.5 + 1.3 * z,             // face on: its height over the chest (the light reads it)
    wid: 0.3 * z,                  // face on: how far its outer curve passes the ribcage's outline
  };
}
// the vertical shape, 0..1: a near-straight slope above, rounded at the fullest point, a round lower curve to the crease
function bustQ(y, yT, yN, yF) {
  if (y <= yT || y >= yF) return 0;
  const lo = yF - yN;
  if (y >= yN) { const s = (y - yN) / lo; return Math.sqrt(Math.max(0, 1 - s * s)); }
  const t = (y - yT) / (yN - yT), cap = Math.sqrt(Math.max(0, 1 - ((yN - y) / (lo * 1.75)) ** 2));
  return Math.min(1.06 * Math.pow(t, 1.12), cap);
}
// face on: the height added at (x, y) - the higher of the two, so a valley between; J = P.jig, each side's spring
function bustFrontH(x, y, J = {}) {
  const G = bustGeo(); let h = 0;
  for (const s of [-1, 1]) {
    const j = J[s] || [0, 0, 0], cx = s * G.cx + j[0], yN = G.yN + j[1], sq = 1 + (j[2] || 0);
    const u = (x - cx) / G.rx; if (Math.abs(u) >= 1) continue;
    const w = Math.sqrt(1 - u * u), yT = yN - (yN - G.yT) * Math.pow(w, 0.5), yF = yN + (G.yF - G.yN) * sq * Math.pow(w, 0.55);
    h = Math.max(h, G.HF * bustQ(y, yT, yN, yF) * Math.pow(w, 0.45));
  }
  return h;
}
// face on: the shadow in the crease under each, where the lower curve lies over the ribs
function bustFrontCrease(x, y, J = {}) {
  const G = bustGeo(); let k = 0;
  for (const s of [-1, 1]) {
    const j = J[s] || [0, 0, 0], cx = s * G.cx + j[0], yN = G.yN + j[1], sq = 1 + (j[2] || 0);
    const u = (x - cx) / G.rx; if (Math.abs(u) >= 1.02) continue;
    const w = Math.sqrt(Math.max(0, 1 - u * u)), yF = yN + (G.yF - G.yN) * sq * Math.pow(w, 0.55), s2 = (y - yN) / Math.max(0.3, yF - yN);
    k = Math.max(k, 0.32 * Math.exp(-(((y - yF + 0.15) / 0.32) ** 2)) * Math.pow(w, 0.6) + (s2 > 0 && s2 < 1 ? 0.18 * s2 * s2 * Math.pow(w, 0.5) : 0));
  }
  return k;
}
// face on: the outline widened where the outer curve passes the ribcage
const bustWiden = y => { const G = bustGeo(); return G.wid * bustQ(y, G.yT, G.yN, G.yF); };
// face on: the chest's height with the bust, for the pieces that lie on it
function chestFrontH(x, y, J) {
  const hw = Prof(y) + (BZ !== null ? bustWiden(y) : 0), r = x / hw; if (Math.abs(r) >= 1) return -1;
  return 3.2 * Math.sqrt(1 - r * r) + 0.4 + bustFrontH(x, y, J);
}

// profile: how far it stands off the chest wall at y (both sides lie together; jy drops it on its spring)
function bustSideP(y, jy = 0) { const G = bustGeo(); return G.P * bustQ(y - jy, G.yT, G.yN, G.yF); }
// profile: the skin's height over the chest and the bust. f0, b: the torso's front and back at y
function chestSideH(x, y, jy = 0) {
  const f0 = profAt(PROF_F, y), b = profAt(PROF_B, y), p = bustSideP(y, jy), f = f0 + p;
  if (x > f) return -(x - f) * 2; if (x < b) return -(b - x) * 2;
  const m = (f0 + b) / 2, hw = (f0 - b) / 2, r = (x - m) / hw;
  const torsoH = 3.0 * Math.sqrt(Math.max(0, 1 - Math.min(1, r * r))) + 0.4;
  if (p < 0.03) return torsoH;
  const xc = f0 + p / 2 - 0.5, bw = p / 2 + 0.9, v = (x - xc) / bw;
  const G = bustGeo(), q = bustQ(y - jy, G.yT, G.yN, G.yF);
  return Math.max(torsoH, 2.2 + (1.4 + 0.9 * BZ) * Math.sqrt(Math.max(0, 1 - v * v)) * Math.pow(q, 0.35));
}
// profile: the crease under it
function bustSideCrease(x, y, jy = 0) {
  const G = bustGeo(), f0 = profAt(PROF_F, y), yF = G.yF + jy;
  return 0.35 * Math.exp(-(((y - yF + 0.1) / 0.3) ** 2)) * Math.exp(-(((x - f0 - 0.2) / 0.9) ** 2)) + 0.22 * sm((y - G.yN - jy) / (G.yF - G.yN)) * (x > f0 - 0.3 ? 1 : 0) * (y < yF ? 1 : 0);
}

// ---------- the outfits on it ----------
// the Court face on: each linen cup lies on the bust over its lower part, the gold rim round it; the underband to the side
function topCupsBZ(D, P) {
  const G = bustGeo(), J = P.jig || {};
  for (const s of [-1, 1]) {
    const j = J[s] || [0, 0, 0], cxs = s * G.cx + j[0], yN = G.yN + j[1], sq = 1 + (j[2] || 0);
    const edge = (x, y) => {   // >0 inside the cup, its distance to the rim
      const u = (x - cxs) / (G.rx * 0.97); if (Math.abs(u) >= 1 || x * s < 0.25) return -1;
      const w = Math.sqrt(1 - u * u), yt = yN - (yN - G.yT) * 0.4 * Math.pow(w, 0.8), yf = yN + (G.yF - G.yN) * sq * Math.pow(w, 0.55) + 0.05;
      return Math.min(y - yt, yf - y, (1 - Math.abs(u)) * G.rx);
    };
    part([cxs - G.rx - 0.5, G.yT, cxs + G.rx + 0.5, G.yF + 1.5], (x, y) => { const e = edge(x, y); return e <= 0 ? -1 : chestFrontH(x, y, J) + 0.35 + Math.min(e, 0.3); }, info => {
      if (edge(info.lx, info.ly) < 0.42) return goldTone(D, info, info.ly > yN ? 0.12 : 0);
      let c = linenTone(D, info);
      if (D.pleats && Math.abs(Math.sin(((info.lx - cxs) * 0.6 + info.ly - yN) * 5)) < 0.15) c = mixc(c, D.linen.at(0.6), 0.25);
      return c;
    }, { k: 1.8 });
    line(body, [[s * (G.cx + G.rx * 0.3), yN - (yN - G.yT) * 0.36], [s * 2.5 * Sh + s * 0.4, -44.6]], 2, (u, sx) => Math.abs(sx) > 0.6 ? D.gold[2] : D.linen[1]);   // the strap to the collar
    const yc = G.yN + (G.yF - G.yN) * 0.78, x0 = G.cx + G.rx * 0.82, x1 = Prof(yc) + bustWiden(yc) + 0.15;   // the underband, round to the side
    part([Math.min(s * x0, s * x1) - 0.2, yc - 0.6, Math.max(s * x0, s * x1) + 0.2, yc + 0.6], (x, y) => (x * s < x0 - 0.1 || x * s > x1 || Math.abs(y - yc) > 0.48) ? -1 : chestFrontH(x, y, J) + 0.5,
      info => Math.abs(info.ly - yc) > 0.3 ? goldTone(D, info, 0.1) : linenTone(D, info, 0.1), { k: 2 });
  }
  fillEll(body, 0, G.yN + 0.4, 0.65, 0.75, (u, v) => u + v < -0.4 ? LAPIS[0] : u + v > 0.6 ? LAPIS[2] : LAPIS[1]);
  dot(body, -0.2, G.yN + 0.1, WHITE, 0.9);
}

// the Court in profile: the cup over the bust's lower part, its top edge rising back toward the arm; the underband; the strap
function cupsSideBZ(D, P, s) {
  const G = bustGeo(), jy = ((P.jig || {})[s] || [0, 0, 0])[1], yN = G.yN + jy, yF = G.yF + jy;
  const apex = profAt(PROF_F, yN) + G.P, yTop = x => yN - 1.9 - (apex - x) * 0.32;
  const edge = (x, y) => { const f0 = profAt(PROF_F, y); if (x < f0 - 0.9) return -1; return Math.min(y - yTop(x), yF + 0.05 - y, x - (f0 - 0.9)); };
  part([0.5, G.yT, 7.6, yF + 0.6], (x, y) => { const e = edge(x, y), hS = chestSideH(x, y, jy); if (e <= 0 || hS <= -0.3) return -1; return Math.max(0, hS) + 0.4 + Math.min(e, 0.3); }, info => {
    if (edge(info.lx, info.ly) < 0.4 || chestSideH(info.lx, info.ly, jy) < 0.6) return goldTone(D, info, info.ly > yN ? 0.12 : 0.04);
    let c = linenTone(D, info);
    if (D.pleats && Math.abs(Math.sin((info.lx * 0.7 + info.ly) * 3.4)) < 0.15) c = mixc(c, D.linen.at(0.6), 0.25);
    return c;
  }, { k: 1.8, noContact: true });
  const yc = G.yF + 0.25 + jy * 0.6;   // the underband round her ribs
  part([-3.4, yc - 0.8, 3.6, yc + 0.8], (x, y) => { const f = profAt(PROF_F, y) + 0.15, b = profAt(PROF_B, y) - 0.15; if (Math.abs(y - yc) > 0.6 || x > f || x < b) return -1; return 6.4 + 1.2 * Math.sqrt(Math.max(0, 1 - ((x - (f + b) / 2) / ((f - b) / 2)) ** 2)); },
    info => Math.abs(info.ly - yc) > 0.38 ? goldTone(D, info, 0.1) : linenTone(D, info, 0.1), { k: 2 });
  line(body, [[apex - 1.2, yTop(apex - 1.2) + 0.2], [1.2, -44.6]], 2, (u, sx) => Math.abs(sx) > 0.6 ? D.gold[2] : D.linen[1]);
}

// the Mail in profile: the plate shell on the chest and the bust's upper part, its edge level just under the fullest point
function cuirassSideBZ(D, P, s) {
  const G = bustGeo(), yCut = G.yN + (G.yF - G.yN) * 0.15;
  const yBot = x => x < 1.2 ? lerp(-38.6, -39.6, sm((x + 2.2) / 3.4)) : lerp(-39.6, yCut, sm((x - 1.2) / 1.4));
  part([-5, -45.8, 7.8, -34.5], (x, y) => {
    if (y < -45.3 || y > yBot(x)) return -1;
    const hS = chestSideH(x - 0.22, y, 0); if (hS < 0) return hS;
    return hS + 6.4;
  }, info => {
    const { lx, ly } = info, b = profAt(PROF_B, ly) - 0.3;
    if (ly > yBot(lx) - 0.45 || ly < -44.9 || lx < b + 0.4) return trimTone(D, info);
    return plateTone(D, info, -0.04);
  }, { k: 2.2 });
}

// the Drape in profile: the sheer cloth over her torso and the bust's own shape; the areola at its fullest point
function drapeTopSideBZ(D, P, s) {
  const G = bustGeo(), jy = ((P.jig || {})[s] || [0, 0, 0])[1], yN = G.yN + jy, A = D.areola;
  const nx = profAt(PROF_F, yN) + G.P - 0.12, ny = yN + 0.05;
  if (A) for (let Y = PYi(ny - A.r) - 1; Y <= PYi(ny + A.r) + 1; Y++) for (let X = Math.min(PXi(nx - 0.8), PXi(nx + 0.5)); X <= Math.max(PXi(nx - 0.8), PXi(nx + 0.5)); X++) {
    const i = Y * W + X; if (body.a[i] < 0.5) continue;
    const lx = LX(X), ly = LY(Y); if (lx > profAt(PROF_F, ly) + bustSideP(ly, jy)) continue;
    const rr = Math.hypot((lx - nx) / 0.5, (ly - ny) / (A.r * 0.92)); if (rr > 1) continue;
    const c = [body.c[i * 3], body.c[i * 3 + 1], body.c[i * 3 + 2]], k = A.k * (1 - sm((rr - 0.72) / 0.28));
    const o = mixc(c, mixc(c.map(v => v * 0.34), [112, 50, 50], A.rose), k); body.c[i * 3] = o[0]; body.c[i * 3 + 1] = o[1]; body.c[i * 3 + 2] = o[2];
  }
  const fbot = -22.9, cling = (x, y) => A ? Math.exp(-(((x - nx) / 0.6) ** 2) - (((y - ny) / A.r) ** 2)) : 0;
  part([-4.8, -46, 7.8, -22], (x, y) => {
    if (y < -45.6) return -1;
    const bot = lerp(-27.6, fbot, sm((x - 0.4) / 2.2));
    if (y > bot) return -(y - bot) * 2;
    const hS = chestSideH(x - 0.15, y, jy); if (hS < 0) return hS;
    return hS + 7.6 + 0.22 * Math.sin(x * 1.6 + y * 0.5) + 0.15 * Math.sin(y * 2.1 - x * 0.7);
  }, info => sheerTone(cling(info.lx, info.ly) > 0.05 ? { ...D, sheer: lerp(D.sheer || 1, 0.18, cling(info.lx, info.ly) * A.cling) } : D, info, linenTone(D, info, 0.02)), { k: 2.4, noContact: (D.sheer || 1) < 1 });
}
