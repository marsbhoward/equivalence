// ---------- outfit 3: the Drape (round 8, ref 3): a white cowl top, an underbust corset, a long front panel, thigh-high plate ----------
const BLACKP = ramp("eef2fa", "9aa0b0", "4a4e5a", "22242a", "101114", "060607");
const NAVYL = ramp("8a96d0", "4a5694", "2a3262", "161a38", "0a0c1c");
DESIGNS.dressA = { ...DESIGNS.court2, name: "As drawn", outfit: "drape", plate: BLACKP, plateGloss: 1.35, plateP: 34, plateTrim: "dark", corsetL: BLACKP, lace: BLACKP, rosette: BLACKP, cordC: DESIGNS.court.linen, panelTrim: null, noSpikes: true, noCape: true, thighPlate: true };
DESIGNS.dressB = { ...DESIGNS.court2, name: "Court colours", outfit: "drape", corsetL: NAVYL, lace: DESIGNS.court.gold, rosette: DESIGNS.court.gold, cordC: DESIGNS.court.gold, panelTrim: "crimson", noSpikes: true, noCape: true, thighPlate: true };
DESIGNS.dressC = { ...DESIGNS.court2, name: "Black and gold", outfit: "drape", plate: BLACKP, plateGloss: 1.35, plateP: 34, plateTrim: "gold", corsetL: BLACKP, lace: DESIGNS.court.gold, rosette: DESIGNS.court.gold, cordC: DESIGNS.court.linen, panelTrim: "gold", noSpikes: true, noCape: true, thighPlate: true };
const leatherTone = (D, info, k = 0) => tone(D.corsetL, info, 0.06 + k, 1.0, 22, [230, 236, 255]);

// the top: a fitted white bodice to under the bust, a cowl of soft rolls round the neck
function drapeTop(D, P) {
  const by = -38.6, cx = Math.max(2.3, Prof(-38.4) * 0.47), rx = 2.6, ry = 2.5;
  part([-8, -46, 8, -35.8], (x, y) => {
    if (y < -45.2 + Math.max(0, Math.abs(x) - 2.6) * 0.55 || y > -36.4) return -1;
    const hw = Prof(y) + 0.2, e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.6 + Math.min(e, 0.35);
    for (const s of [-1, 1]) { const d = ((x - s * cx) / rx) ** 2 + ((y - by) / ry) ** 2; if (d < 1) h += 1.9 * Math.sqrt(1 - d); }
    h += 0.22 * Math.sin(x * 1.3 - y * 0.9) * (y > -40 ? 1 : 0.4);   // the cloth pulled across the bust
    return h;
  }, info => linenTone(D, info, 0.02), { k: 2.4 });
  // the cowl: soft rolls round the neck under the chin, falling in U's onto the chest
  part([-5.6, -47.2, 5.6, -40.4], (x, y) => {
    const d = Math.hypot(x * 0.95, (y + 46.4) * 1.1); if (d < 1.4 || d > 5.4 || y < -46.6 || y > -40.8) return -1;
    const ring = (d - 1.4) / 1.0, f = ring - Math.floor(ring);
    return 2.6 + 0.6 * Math.sin(f * Math.PI) + 1.2 * Math.sqrt(Math.max(0, 1 - (x / 5.6) ** 2)) - (d > 5.0 ? (d - 5.0) * 3 : 0);
  }, info => { const d = Math.hypot(info.lx * 0.95, (info.ly + 46.4) * 1.1), f = ((d - 1.4) / 1.0) % 1; return linenTone(D, info, f < 0.16 ? 0.24 : 0); }, { k: 2.6 });
}

// the corset: underbust to the hips, a point at the front, rounded hip flaps, laced up the front, rosettes at the hips
function corset3(D, P) {
  const yT = x => -36.8 + 0.2 * (x / 4) ** 2;
  const yB = x => { const ax = Math.abs(x); return -25.9 + 2.4 * Math.max(0, 1 - ax / 2.6) + 1.0 * Math.exp(-(((ax - 6.2) / 1.1) ** 2)); };
  part([-9, -37.6, 9, -23], (x, y) => (y < yT(x) || y > yB(x)) ? -1 : corsetH(x, y), info => {
    const { lx, ly } = info, seam = Math.abs(Math.sin(lx * 1.45 + Math.PI / 2)) < 0.12;
    if (ly < yT(lx) + 0.4 || ly > yB(lx) - 0.4) return D.plateTrim === "gold" ? goldTone(D, info, 0.1) : leatherTone(D, info, 0.12);
    if (seam && Math.abs(lx) > 1) return D.corsetL.at(0.95);
    return leatherTone(D, info);
  }, { k: 2.2 });
  // the lacing: crossed laces between two rows of eyelets
  for (let y = -36.1; y < -26.4; y += 1.1) {
    line(front, [[-0.65, y], [0.65, y + 1.1]], 1.0, () => D.lace.at(0.25));
    line(front, [[0.65, y], [-0.65, y + 1.1]], 1.0, () => D.lace.at(0.55));
    dot(front, -0.75, y, D.lace.at(0.1)); dot(front, 0.75, y, D.lace.at(0.1));
  }
  // the rosettes at the hips
  for (const s of [-1, 1]) {
    const rx = s * 5.6, ry = -25.4;
    for (let k = 0; k < 6; k++) { const a = k / 6 * Math.PI * 2; fillEll(front, rx + Math.cos(a) * 0.6, ry + Math.sin(a) * 0.55, 0.42, 0.4, (u, v) => D.rosette.at(clamp(0.35 + (u + v) * 0.3, 0, 1))); }
    fillEll(front, rx, ry, 0.38, 0.36, (u, v) => D.rosette.at(clamp(0.15 + (u + v) * 0.3, 0, 1)));
  }
}

// a black brief, cut high on the hips
function brief3(D, P) {
  const br = [[-6.0 * Hp, -27.2], [6.0 * Hp, -27.2], [1.1, -22.4], [-1.1, -22.4]];
  part(polyBox(br), (x, y) => up(pillow(polySd(br, x, y), 1, 1.2), 2.6 * Math.sqrt(Math.max(0, 1 - (x / 7) ** 2))), info => leatherTone(D, info, 0.08), { k: 2.2 });
}

// the front panel: from the corset's point to the floor, widening, trailing to her left, gathered at the top
function panel3(D, P) {
  const tat = P.tatter || 0, top = -25.6;
  const xl = y => lerp(-1.7, -3.0, clamp((y - top) / 25.6, 0, 1)), xr = y => lerp(1.9, 6.2, Math.pow(clamp((y - top) / 25.6, 0, 1), 1.9));
  const hem = x => 0.5 - Math.max(0, -x) * 0.25 + 0.2 * Math.sin(x * 1.7) - (tat ? tat * (8 + 7 * hash(Math.floor(x * 1.5), 9, 43)) : 0);
  part([-4.5, top - 0.5, 8, 1.2], (x, y) => {
    if (y < top || y > hem(x)) return -1;
    const e = Math.min(x - xl(y), xr(y) - x); if (e < 0) return e;
    const u = clamp((y - top) / 25.6, 0, 1);
    return 1.3 + 0.45 * Math.sin(x * 2.6) * (1 - u) + 1.0 * Math.sin(x * 1.25 + u * 2.6) * (0.3 + u) + Math.min(e, 0.5) * 0.8;
  }, info => {
    const { lx, ly } = info, edge = Math.min(lx - xl(ly), xr(ly) - lx, hem(lx) - ly);
    if (D.panelTrim && edge < 0.4) return D.panelTrim === "gold" ? goldTone(D, info, 0.08) : ribbon(D, info);
    return linenTone(D, info, 0.02);
  }, { k: 2.6 });
}

// the braided cord: from her right hip flap, swagged across the thigh, into the panel
function cord3(D, P) {
  const pts = []; for (let j = 0; j <= 24; j++) { const u = j / 24; pts.push([lerp(-6.6, -1.6, u), lerp(-25.8, -23.4, u) + Math.sin(u * Math.PI) * 3.4]); }
  for (let j = 0; j < pts.length - 1; j++) {
    const a = pts[j], b = pts[j + 1];
    line(front, [a, b], 1.25, (u, sx, sy) => { const k = (j + u) % 2 < 1; return D.cordC.at(clamp((k ? 0.15 : 0.35) + (sx + sy) * 0.25 * (k ? 1 : -1), 0, 1)); });
  }
}

// ---------- round 9: the Drape as drawn in ref 3 ----------
const WARMLIN = ramp("ffffff", "fefdfb", "faf5ee", "f3e4d2", "e2b48c", "b8784e");   // white cloth with the reference's warm shadows
const GLOSSB = ramp("ffffff", "a4aab8", "4c505c", "1e2026", "0d0e11", "050506");
DESIGNS.dressR = { ...DESIGNS.dressA, name: "As drawn (ref 3)", accurate: true, plate: GLOSSB, plateGloss: 1.6, plateP: 40, corsetL: GLOSSB, lace: GLOSSB, rosette: GLOSSB, cordC: WARMLIN, linen: WARMLIN, pleats: 0 };
DESIGNS.dressRn = { ...DESIGNS.dressR, name: "Cool shadows", linen: DESIGNS.court.linen, cordC: DESIGNS.court.linen };

// sheer cloth (round 10): what lies under shows through; over nothing, the cloth itself is part clear
let HOLES = 0, HOLEAT = [];   // round 19: the Drape's cloth torn open in holes as she is hurt (P.holes 0..1)
function sheerTone(D, info, c) {
  const i = info.Y * W + info.X;
  if (HOLES > 0) {
    let n = vn(info.lx * 0.62 + 17, info.ly * 0.62, 57) + (hash(Math.floor(info.lx * 3), Math.floor(info.ly * 3), 58) - 0.5) * 0.1;
    for (const [hx, hy, hr, ha] of HOLEAT) n += ha * Math.exp(-(((info.lx - hx) ** 2 + (info.ly - hy) ** 2) / (hr * hr)));
    if (n > 1 - HOLES * 0.42) { if (body.a[i] > 0.5) return [body.c[i * 3], body.c[i * 3 + 1], body.c[i * 3 + 2]]; HOLE[i] = 1; return null; }
    if (n > 1 - HOLES * 0.53) return mixc(D.linen.at(clamp(info.val * 0.4 + 0.02, 0, 1)), [255, 252, 244], 0.3);   // the frayed edge: bunched threads, opaque, catching the light
    if (n > 1 - HOLES * 0.58) c = mixc(c, D.linen.at(0.8), 0.5), D = { ...D, sheer: Math.min(1, (D.sheer || 1) + 0.3) };   // and their shadow
  }
  const op = D.sheer || 1; if (op >= 1) return c;
  const f = clamp(1.3 - info.val * 0.62, 0.5, 1.2);   // the cloth's light and shadow fall on what it covers
  if (body.a[i] > 0.5) return mixc([body.c[i * 3], body.c[i * 3 + 1], body.c[i * 3 + 2]].map(v => clamp(v * f, 0, 255)), c, op);
  info.alpha = op; return c;
}
DESIGNS.dressS = { ...DESIGNS.dressRn, name: "The Drape (picked)", highCollar: true, bar: true };
for (const [k, op, n] of [["1", 0.82, "Light"], ["2", 0.66, "Medium"], ["3", 0.5, "Sheer"]]) DESIGNS["dressS" + k] = { ...DESIGNS.dressS, sheer: op, name: n };

// ref 3's pauldron: four broad lames stepping down the upper arm, a rosette at the front
function bigPauldron(D, P, s) {
  for (let k = 3; k >= 0; k--) {
    const cx = s * (7.4 * Sh + 0.5 + k * 0.5), cy = -44.4 + k * 1.55, rx = 3.4 - k * 0.22, ry = 1.95;
    part([cx - rx - 0.3, cy - ry - 0.3, cx + rx + 0.3, cy + ry * 0.7 + 0.3], (x, y) => {
      const u = (x - cx) / rx, v = (y - cy) / ry, dd = Math.hypot(u, v); if (y > cy + ry * 0.62) return -1;
      return dd > 1 ? -(dd - 1) * 2 : 1.8 * Math.sqrt(1 - dd * dd) + 5 - k * 0.45;
    }, info => { const v = (info.ly - cy) / ry; return v > 0.42 ? D.plate.at(0.97) : v > 0.3 ? D.plate.at(0.55) : plateTone(D, info, -0.02); }, { k: 1.8 });
  }
  const rx = s * (7.4 * Sh - 1.3), ry = -44.0;
  for (let k = 0; k < 7; k++) { const a = k / 7 * Math.PI * 2; fillEll(front, rx + Math.cos(a) * 0.62, ry + Math.sin(a) * 0.58, 0.45, 0.42, (u, v) => D.plate.at(clamp(0.3 + (u + v) * 0.3, 0, 1))); }
  fillEll(front, rx, ry, 0.42, 0.4, (u, v) => D.plate.at(clamp(0.1 + (u + v) * 0.35, 0, 1)));
}

// the top as drawn: the white cloth up over the shoulders under the plate, a high bunched scarf at the throat
function drapeTopR(D, P) {
  // round 12: D.bust scales the bust (1 = round 11); D.nip 0 none, 1 subtle, 2 visible, under the sheer cloth
  const B = D.bust || 1; let by = -38.6 + (B - 1) * 1.1, cx = Math.max(2.3, Prof(-38.4) * 0.47) + (B - 1) * 0.5, rx = 2.6 * (1 + (B - 1) * 0.6), ry = 2.5 * B;
  if (ONEB) { const O = ONEB.front; by = O.by; cx = O.cx; rx = O.rx; ry = (O.rt + O.rb) / 2; }
  if (BZ !== null) { const G = bustGeo(); by = G.yN; cx = G.cx; rx = G.rx; ry = G.yF - G.yN; }
  // round 22: P.jig[s] = [dx, dy, squash], each breast's offset from the spring that follows her movement
  const J = P.jig || {}, CX = s => s * cx + (J[s] ? J[s][0] : 0), BY = s => by + (J[s] ? J[s][1] : 0), RY = s => ry * (1 + (J[s] ? J[s][2] : 0)), RX = s => rx * (1 - (J[s] ? J[s][2] : 0) * 0.5);
  const nip = s => D.areola ? [CX(s) + s * 0.2 * B, BY(s) + 0.02 * B] : [CX(s) + s * 0.25 * B, BY(s) + 0.35 * B];
  HOLEAT = HOLES > 0 && D.areola ? [[nip(-1)[0] + 0.3 * B, nip(-1)[1] - 0.2 * B, 1.25 * B, sm((HOLES - 0.25) / 0.2) * 0.8]] : [];   // round 23: on the areola, its lower edge still under the cloth   // round 22: one hole always opens over part of her right areola
  const areolaLit = (x, y) => { if (!D.areola) return 0; let k = 0; for (const s of [-1, 1]) { const [nx, ny] = nip(s), rr = Math.hypot(x - nx, y - ny) / (D.areola.r * B * 2); k = Math.max(k, 1 - sm((rr - 0.45) / 0.55)); } return k; };   // round 23: the shadow eased round the areola so it reads against her skin
  const areolaK = (x, y) => { if (!D.areola) return 0; let k = 0; for (const s of [-1, 1]) { const [nx, ny] = nip(s), rr = Math.hypot((x - nx) / (D.areola.r * B), (y - ny) / (D.areola.r * B * 0.92)); k = Math.max(k, 1 - sm((rr - 0.6) / 0.5)); } return k; };
  // round 15: her skin under ALL of the bust (it is wider than the torso, and the sheer cloth showed the dark behind it)
  const bustField = (x, y, skinOnly) => {
    let yb = D.highCollar ? -37.0 : -36.6 + 0.3 * Math.max(0, 1 - Math.abs(x) / 3);
    if (D.highCollar) for (const s of [-1, 1]) { const u = (x - CX(s)) / RX(s); if (Math.abs(u) < 1) yb = Math.max(yb, BY(s) + RY(s) * Math.sqrt(1 - u * u) + 0.25); }
    if (y < -46 || y > yb) return -1;
    const hw = Prof(y) + 0.3 + (BZ !== null ? bustWiden(y) : (B - 1) * 2.2 * Math.exp(-(((y - by) / 2.2) ** 2))), e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.6 + Math.min(e, 0.35);
    for (const s of [-1, 1]) {
      const dd = ((x - CX(s)) / RX(s)) ** 2 + ((y - BY(s)) / RY(s)) ** 2; if (BZ === null && dd < 1) h += 2.6 * B * Math.sqrt(1 - dd);
      if (D.nip && !skinOnly) { const [nx, ny] = nip(s); h += (D.nip > 1 ? 0.8 : 0.5) * Math.exp(-(((x - nx) / 0.33) ** 2) - (((y - ny) / 0.33) ** 2)); }
    }
    if (BZ !== null) h += bustFrontH(x, y, J);   // round 33: the cloth lies on the bust's own shape
    if (D.bust && y > by - ry * 0.6 && y < by + ry * 0.75) h -= 0.45 * Math.exp(-((x / 0.5) ** 2));
    if (!skinOnly) h += 0.25 * Math.sin(x * 1.2 - y * 0.8) * (y > -40.5 ? 1 : 0.3);
    return h;
  };
  // round 16: shading that rounds the bust (D.bshade 1 soft, 2 rounded, 3 dramatic): the underside in shadow, a crease where it
  // meets the corset, the cleavage darker low and fading up, the upper-outer curve catching the light
  const BS = [null, { under: 0.35, crease: 0.35, cleave: 0.25, hi: 0.22 }, { under: 0.6, crease: 0.6, cleave: 0.45, hi: 0.35 }, { under: 0.85, crease: 0.85, cleave: 0.65, hi: 0.5 }][D.bshade || 0];   // round 17: doubled, it did not show through the cloth
  const bustShade = (x, y) => {
    if (!BS) return 0; let k = 0;
    for (const s of [-1, 1]) {
      const u = (x - CX(s)) / RX(s), v = (y - BY(s)) / RY(s), dd = u * u + v * v; if (dd >= 1.05) continue;
      k += BS.under * sm((v + 0.1) / 0.9) * (1 - sm((dd - 0.85) / 0.2) * 0.3);
      k += BS.crease * sm((dd - 0.72) / 0.28) * (v > 0.2 ? 1 : 0);
      k -= BS.hi * Math.exp(-(((u - s * 0.35) / 0.45) ** 2) - (((v + 0.45) / 0.35) ** 2));
    }
    k += BS.cleave * Math.exp(-((x / 0.7) ** 2)) * sm((y - (by - ry * 0.5)) / (ry * 1.1));
    return k;
  };
  if (D.bust && BZ === null) part([-8.6, -42.5, 8.6, -33.5], (x, y) => y < -42 ? -1 : bustField(x, y, true), info => D.skin || Math.abs(info.lx) < Prof(info.ly) * 0.62 ? skinTone(D, info, 0.02 + bustShade(info.lx, info.ly) * (1 - 0.65 * areolaLit(info.lx, info.ly))) : furTone(D, info, 0.04, Math.PI / 2), { k: 3.2, noContact: true });
  if (D.areola) for (const s of [-1, 1]) {   // round 21: the areola at the front of the bust, darker and rosier; it darkens the shaded skin, so the shading carries through
    const A = D.areola, [nx, ny] = nip(s), ar = A.r * B;
    for (let Y = PYi(ny - ar) - 1; Y <= PYi(ny + ar) + 1; Y++) for (let X = PXi(nx - ar) - 1; X <= PXi(nx + ar) + 1; X++) {
      const i = Y * W + X; if (body.a[i] < 0.5) continue;
      const rr = Math.hypot((LX(X) - nx) / ar, (LY(Y) - ny) / (ar * 0.92)); if (rr > 1) continue;
      const c = [body.c[i * 3], body.c[i * 3 + 1], body.c[i * 3 + 2]], k = A.k * (1 - sm((rr - 0.72) / 0.28));
      let t = mixc(c.map(v => v * 0.34), [112, 50, 50], A.rose);
      if (rr < 0.34) t = rr < 0.18 && LX(X) - nx < 0 && LY(Y) - ny < 0 ? mixc(c, [255, 236, 220], 0.25) : t.map(v => v * 0.82);   // the nipple, a glint on its lit side
      const o = mixc(c, t, k); body.c[i * 3] = o[0]; body.c[i * 3 + 1] = o[1]; body.c[i * 3 + 2] = o[2];
    }
  } else if (D.nip) for (const s of [-1, 1]) {   // the areola and nipple on the skin, seen through the cloth
    const [nx, ny] = nip(s), ar = D.nip > 1 ? 0.62 : 0.5;
    fillEll(body, nx, ny, ar, ar * 0.92, (u, v) => SKIN.at(clamp((D.nip > 1 ? 0.7 : 0.6) + (u + v) * 0.08, 0, 1)));
    if (D.nip > 1) fillEll(body, nx, ny, 0.27, 0.27, (u, v) => SKIN.at(clamp(0.84 + (u + v) * 0.1, 0, 1)));
  }
  part([-8.6, -46.5, 8.6, -33.5], (x, y) => bustField(x, y, false)
  , info => { const bs = bustShade(info.lx, info.ly) * (1 - 0.65 * areolaLit(info.lx, info.ly)), ak = areolaK(info.lx, info.ly); let c = sheerTone(ak > 0 ? { ...D, sheer: lerp(D.sheer || 1, 0.18, ak * D.areola.cling) } : D, info, linenTone(D, info, bs));   /* round 21: the cloth clings over the areola, more see-through */ if (!c) return c; if (bs > 0) c = c.map(v => v * (1 - Math.min(0.42, bs * 0.6))); else if (bs < 0) c = mixc(c, [255, 252, 246], Math.min(0.6, -bs * 1.6)); return c; }, { k: D.bust ? 3.2 : 2.6, noContact: (D.sheer || 1) < 1 });   // the shading on top of the cloth too
  if (!D.highCollar) {
  // the scarf: bunched folds wrapped high round the throat, hanging to the top of the chest
  part([-4.2, -48.2, 4.2, -40.6], (x, y) => {
    const hw = y < -45.6 ? 2.6 : lerp(2.9, 1.2, clamp((y + 45.6) / 4.6, 0, 1)), e = hw - Math.abs(x + 0.4 * Math.sin(y * 0.9)); if (e < 0 || y < -47.9 || y > -41) return -1;
    return 3.2 + 0.7 * Math.sin(y * 3.1 + x * 0.9) + 0.5 * Math.sin(x * 2.3 - y * 1.2) + Math.min(e, 0.6);
  }, info => sheerTone({ ...D, sheer: Math.min(1, (D.sheer || 1) + 0.15) }, info, linenTone(D, info, -0.02)), { k: 2.8 });
  // the bar: a black plate strap across the chest from shoulder to shoulder, over the scarf's hem
  if (D.bar) part([-7, -43.4, 7, -41.2], (x, y) => {
    const yc = -42.3 + 0.3 * (1 - (x / 5.4) ** 2); if (Math.abs(y - yc) > 0.5 || Math.abs(x) > 5.6) return -1;
    return 4.6 * Math.sqrt(Math.max(0, 1 - (x / 7) ** 2)) + 1.6 + 0.4 * Math.sqrt(Math.max(0, 1 - ((y - yc) / 0.5) ** 2));
  }, info => plateTone(D, info, -0.02), { k: 2 });
  }
}
// the high collar (round 11): ONE piece of fabric, wrapped up the neck to under the jaw and falling in bunched folds
// onto the chest; painted after the head (the neck would cover it), the bar over its hem
function highCollar(D, P) {
  const yT = x => -47.0 - 0.6 * (Math.abs(x) / 2.1) ** 2, sw = y => y > -45.4 ? 0.4 * Math.sin(y * 0.9) * sm((y + 45.4) / 1.5) : 0;
  const hw = y => y < -45.4 ? lerp(2.15, 2.85, sm((y + 47.6) / 2.2)) : lerp(2.85, 1.2, clamp((y + 45.4) / 4.4, 0, 1));
  const DS = { ...D, sheer: Math.min(1, (D.sheer || 1) + 0.15) };
  part([-3.6, -48.2, 3.6, -40.6], (x, y) => {
    if (y < yT(x) || y > -41) return -1;
    const xs = x + sw(y), w = hw(y), e = w - Math.abs(xs); if (e < 0) return e;
    return 2.4 * Math.sqrt(Math.max(0, 1 - (xs / w) ** 2)) + 0.6 + 0.45 * Math.sin(y * 3.2 + x * 0.8) + 0.35 * Math.sin(x * 2.3 - y * 1.2) * sm((y + 45.6) / 1.2) + Math.min(e, 0.5);
  }, info => sheerTone(DS, info, linenTone(D, info, -0.02)), { k: 2.7, noContact: (D.sheer || 1) < 1 });
  if (D.bar && !off(P, "bar")) part([-7, -44.6, 7, -42.4], (x, y) => {   // round 14: up at the collarbones, off the bust
    const yc = -43.5 + 0.2 * (1 - (x / 5.4) ** 2); if (Math.abs(y - yc) > 0.5 || Math.abs(x) > 5.6) return -1;
    return 4.6 * Math.sqrt(Math.max(0, 1 - (x / 7) ** 2)) + 1.6 + 0.4 * Math.sqrt(Math.max(0, 1 - ((y - yc) / 0.5) ** 2));
  }, info => plateTone(D, info, -0.02), { k: 2 });
}
// round 21: the sheer cloth runs on down her abdomen under the corset to the panel at its point, one piece with the top;
// it shows (and tears into holes) once the corset breaks off
const corsetYB = x => { const ax = Math.abs(x); return lerp(-22.6, -28.0, Math.pow(clamp(ax / 6.2, 0, 1), 0.8)); };
function drapeBodice(D, P) {
  part([-9, -40.5, 9, -22], (x, y) => {
    if (y < -40 || y > corsetYB(x)) return -1;
    const hw = Prof(y) + 0.3, e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw; return 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.7 + Math.min(e, 0.35) + 0.22 * Math.sin(x * 1.6 + y * 0.5) + 0.15 * Math.sin(y * 2.1 - x * 0.7);
  }, info => sheerTone(D, info, linenTone(D, info, 0.02)), { k: 2.4, noContact: (D.sheer || 1) < 1 });
}
// the corset as drawn: under the bust, cut high over the hips, a deep point at the front, rosettes on the hip edge
function corsetR(D, P) {
  const yT = x => -36.9 + 0.15 * (x / 4) ** 2;
  const yB = x => { const ax = Math.abs(x); return lerp(-22.6, -28.0, Math.pow(clamp(ax / 6.2, 0, 1), 0.8)); };
  part([-9, -37.6, 9, -22], (x, y) => (y < yT(x) || y > yB(x)) ? -1 : corsetH(x, y), info => {
    const { lx, ly } = info, seam = Math.abs(Math.sin(lx * 1.3 + Math.PI / 2)) < 0.1;
    if (ly < yT(lx) + 0.35 || ly > yB(lx) - 0.35) return D.corsetL.at(0.9);
    if (seam && Math.abs(lx) > 1) return mixc(leatherTone(D, info), D.corsetL[1], 0.35);
    return leatherTone(D, info);
  }, { k: 2.4 });
  for (let y = D.highCollar ? -35.2 : -36.2; y < -24.6; y += 1.2) { line(front, [[-0.55, y], [0.55, y + 1.2]], 0.9, () => D.lace.at(0.75)); line(front, [[0.55, y], [-0.55, y + 1.2]], 0.9, () => D.lace.at(0.6)); }
  for (const s of [-1, 1]) {
    const rx = s * 4.6, ry = yB(4.6) + 0.1;
    for (let k = 0; k < 7; k++) { const a = k / 7 * Math.PI * 2; fillEll(front, rx + Math.cos(a) * 0.62, ry + Math.sin(a) * 0.58, 0.45, 0.42, (u, v) => D.rosette.at(clamp(0.3 + (u + v) * 0.3, 0, 1))); }
    fillEll(front, rx, ry, 0.42, 0.4, (u, v) => D.rosette.at(clamp(0.1 + (u + v) * 0.35, 0, 1)));
  }
}
// a black brief, its sides cut up over the hip bones
function briefR(D, P) {
  const br = [[-3.4, -27.2], [3.4, -27.2], [1.0, -22.2], [-1.0, -22.2]];
  part(polyBox(br), (x, y) => up(pillow(polySd(br, x, y), 1, 1.2), 2.6 * Math.sqrt(Math.max(0, 1 - (x / 7) ** 2))), info => leatherTone(D, info, 0.08), { k: 2.2 });
  for (const s of [-1, 1]) line(body, [[s * 3.3, -27.1], [s * 6.6 * Hp, -28.6]], 1.4, () => D.corsetL.at(0.3));
}
// the panel as drawn: broad, from the corset's point, falling to the floor and trailing out to her left; its lining turns at the near edge
function panelR(D, P) {
  const tat = P.tear ?? P.tatter ?? 0, top = -24.6;
  const xl = y => lerp(-1.9, -3.4, clamp((y - top) / 24.6, 0, 1)), xr = y => lerp(2.2, 9.6, Math.pow(clamp((y - top) / 24.6, 0, 1), 2.2));
  const hem = x => 0.6 + Math.max(0, x - 3) * 0.07 + 0.18 * Math.sin(x * 1.9) - (tat ? tat * (8 + 7 * hash(Math.floor(x * 1.5), 9, 43)) : 0);
  part([-4.5, top - 0.5, 10.5, 1.6], (x, y) => {
    if (y < top || y > hem(x)) return -1;
    const e = Math.min(x - xl(y), xr(y) - x); if (e < 0) return e;
    const u = clamp((y - top) / 24.6, 0, 1);
    return 1.4 + 0.5 * Math.sin(x * 2.8) * (1 - u) + 1.2 * Math.sin(x * 1.1 + u * 3.0) * (0.3 + u) + Math.min(e, 0.5) * 0.8;
  }, info => {
    const { lx, ly } = info;
    if (lx - xl(ly) < 0.55 && ly > top + 6) return sheerTone(D, info, D.linen.at(clamp(info.val * 0.5 + 0.45, 0, 1)));   // the lining at the turned edge
    return sheerTone(D, info, linenTone(D, info, 0.0));
  }, { k: 2.8 });
}
// the braid as drawn: thick, from her right hip, hanging across the thigh, back up to the panel's top
function cordR(D, P) {
  const pts = []; for (let j = 0; j <= 28; j++) { const u = j / 28; pts.push([lerp(-6.4, -1.8, u), lerp(-27.6, -24.0, u) + Math.sin(u * Math.PI) * 3.8]); }
  for (let j = 0; j < pts.length - 1; j++) line(front, [pts[j], pts[j + 1]], 1.45, (u, sx, sy) => { const k = (j + u) % 2 < 1; return D.cordC.at(clamp((k ? 0.12 : 0.4) + (sx + sy) * 0.3 * (k ? 1 : -1), 0, 1)); });
}
DESIGNS.drape11 = { ...DESIGNS.dressS3, name: "The Drape" };
DESIGNS.drape12 = { ...DESIGNS.drape11 };
for (const [k, b] of [["b1", 1], ["b2", 1.15], ["b3", 1.3], ["b4", 1.45]]) DESIGNS["drape12" + k] = { ...DESIGNS.drape12, bust: b };
for (const [k, n] of [["n0", 0], ["n1", 1], ["n2", 2]]) DESIGNS["drape12" + k] = { ...DESIGNS.drape12, bust: 1.3, nip: n };
DESIGNS.drape12x = { ...DESIGNS.drape12, bust: 1.15, nip: 1 };
DESIGNS.drape13 = { ...DESIGNS.drape12, bust: 1.15, nip: 1, name: "The Drape" };
DESIGNS.drape14 = { ...DESIGNS.drape13 };
for (const [k, v] of [["v0", 0], ["v1", 0.3], ["v2", 0.55], ["v3", 0.85]]) DESIGNS["court14" + k] = { ...DESIGNS.court2, abV: v };
DESIGNS.mail14s = { ...DESIGNS.mail8, skin: true }; DESIGNS.court14s = { ...DESIGNS.court2, skin: true }; DESIGNS.drape14s = { ...DESIGNS.drape14, skin: true };
for (const k of ["court2", "mail8", "drape14"]) DESIGNS[k.replace(/\d+$/, "") + "15"] = { ...DESIGNS[k], skin: true, abV: 0.55 };
for (const [k, s] of [["s0", 0], ["s1", 1], ["s2", 2], ["s3", 3]]) DESIGNS["drape16" + k] = { ...DESIGNS.drape15, bshade: s };
for (const [k, s] of [["s0", 0], ["s1", 1], ["s2", 2], ["s3", 3]]) DESIGNS["drape17" + k] = { ...DESIGNS.drape15, bshade: s };
DESIGNS.mailF = { ...DESIGNS.mail17u3, name: "The Mail" }; DESIGNS.drapeF = { ...DESIGNS.drape17s2, name: "The Drape" }; DESIGNS.courtF = { ...DESIGNS.court15, name: "The Court" };
// round 19: the game picks the piece. At each health mark (80 / 60 / 35 the enrage / 15%) the blow that crosses it
// breaks the piece it landed nearest; armour falls off whole (no cracks) and lies where it fell.
// POOL: what can break per outfit. The Court only breaks on her right, so by 15% her right side is bare.
const POOL = { courtF: ["plR", "armR", "legR"], mailF: ["plR", "plL", "armR", "armL", "legR", "legL", "gorget", "collar", "mail"], drapeF: ["plR", "plL", "armR", "armL", "legR", "legL", "bar", "corset"] };
const PIECE = { plR: "right pauldron", plL: "left pauldron", armR: "right arm plate", armL: "left arm plate", legR: "right greave + knee", legL: "left greave + knee", gorget: "gorget", collar: "broad collar", mail: "the chainmail", bar: "chest bar", corset: "the corset" };
const BLOW = { plR: "high, her right", plL: "high, her left", armR: "mid, her right", armL: "mid, her left", legR: "low, her right", legL: "low, her left", gorget: "high, centre", collar: "high, centre", mail: "low, centre", bar: "high, centre", corset: "mid, centre" };
function fight(design, breaks, cloth) {   // breaks[i]: the piece the mark's blow takes (null: none); cloth(i): the cloth's state
  const st = [{}], lab = [["WHOLE", ""]], gone = [];
  breaks.forEach((k, i) => {
    if (k) gone.push(k);
    const P = { off: [...gone], floor: [...gone], ...cloth(i) };
    if (i >= 2) Object.assign(P, { fall: 1, mood: "lash" }, design === "courtF" ? { capeDrop: 1 } : {});
    st.push(P);
    lab.push([["80%", "60%", "35% · ENRAGE", "15%"][i], k ? "blow " + BLOW[k] + " → " + PIECE[k] : "band" + (design === "courtF" ? " + cape" : "") + " fall"]);
  });
  return { design, st, lab };
}
const courtCloth = i => [{}, {}, { tear: 0.45 }, { tear: 1, bikini: true }][i];
const drapeCloth = i => [{ holes: 0.12 }, { holes: 0.2 }, { tear: 0.5, holes: 0.35 }, { tear: 0.9, holes: 0.5 }][i];   // round 22: fewer
const FIGHTS = {
  courtA: fight("courtF", ["plR", "armR", null, "legR"], courtCloth),
  courtB: fight("courtF", ["legR", "plR", null, "armR"], courtCloth),
  mailA: fight("mailF", ["plL", "gorget", "armL", "collar"], () => ({})),
  mailB: fight("mailF", ["mail", "legR", "legL", "armR"], () => ({})),
  drapeA: fight("drapeF", ["plR", "bar", "corset", "plL"], drapeCloth),
  drapeB: fight("drapeF", ["legL", "corset", "armL", "legR"], drapeCloth),
};
for (const [k, f] of Object.entries(FIGHTS)) { DESIGNS[k] = DESIGNS[f.design]; }
const ALLOFF = { courtF: { off: POOL.courtF, floor: POOL.courtF, tear: 1, bikini: true, fall: 1, capeDrop: 1, mood: "lash" },
  mailF: { off: POOL.mailF, floor: POOL.mailF, fall: 1, mood: "lash" }, drapeF: { off: POOL.drapeF, floor: POOL.drapeF, tear: 0.9, holes: 0.5, fall: 1, mood: "lash" } };
const STAGES = Object.fromEntries([...Object.entries(FIGHTS).map(([k, f]) => [k, f.st]), ...Object.entries(ALLOFF).map(([k, P]) => [k, [P]])]);

// round 21: the areola levels
const AREOLA = { a1: { r: 0.8, k: 0.7, rose: 0.2, cling: 0.6 }, a2: { r: 1.0, k: 0.85, rose: 0.28, cling: 0.8 }, a3: { r: 1.25, k: 1, rose: 0.35, cling: 1 } };
for (const k in AREOLA) DESIGNS["drapeF" + k] = { ...DESIGNS.drapeF, areola: AREOLA[k] };
AREOLA.a2s = { r: 1.0, k: 0.7, rose: 0.2, cling: 0.7 };   // round 22: medium and soft (picked)
DESIGNS.drapeF = { ...DESIGNS.drapeF, areola: AREOLA.a2s };
for (const k of ["drapeA", "drapeB"]) DESIGNS[k] = DESIGNS.drapeF;
for (const k in AREOLA) STAGES["drapeF" + k] = [{}, ALLOFF.drapeF, { off: ["corset"], floor: ["corset"] }];
STAGES.drapeF.push({}, { off: ["corset"], floor: ["corset"] });
