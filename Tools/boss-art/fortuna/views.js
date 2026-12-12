// ---------- round 26: her other views. figureView(key, P, view): view "front" | "back" | "right" (facing right: her RIGHT side,
// the human half, toward us) | "left" (facing left: the cat half). Drawn in her own coordinates and turned on screen by MIRX,
// so the light stays on the screen's upper left. ----------
function figureView(key, P = {}, view = "front") {
  if (P.one !== undefined) ONEB = P.one ? ONEB_ON : null;   // round 32: the one bust, for the before/after
  if (P.tb !== undefined) TAILBONE = !!+P.tb;
  if (P.tbm !== undefined) TB_MAIL = !!+P.tbm;
  if (P.hv !== undefined) HEADV = HEADVS[P.hv] || HEADVS.now;   // round 35: the head's shape from the side
  if (P.bz !== undefined) BZ = P.bz === "" || P.bz === null ? null : +P.bz;   // round 33: the bust as part of her body, by size
  if (view === "front") { MIRX = 1; return figure(key, P); }
  const D = DESIGNS[key];
  P = { t: 1.3, mood: "sway", ...P };
  back.clear(); body.clear(); front.clear(); comp.clear(); HOLE.fill(0); NEXT = 10; TAT = P.crack ?? P.tatter ?? 0; HOLES = P.holes || 0; HOLEAT = []; FAKE = !!P.fake;
  P.hipX = Math.sin(P.t * 1.1) * 0.4;
  P.hip = [[-3.9 * Hp + P.hipX, -24], [3.9 * Hp + P.hipX, -24]];
  P.knee = [[-3.6 * Hp, -13], [2.1 * Hp, -13.3]];
  P.foot = [[-3.4 * Hp, -1], [1.8 * Hp, -1]];
  if (P.walk !== undefined) walkPose(P, view);   // round 42: the walk
  MIRX = view === "back" || view === "left" ? -1 : 1;
  for (let y = -1.6; y <= 1.6; y += 0.25) for (let x = -16; x <= 16; x += 0.25) if (x * x / 256 + y * y / 2.6 <= 1) back.at(x, y, OUT, 0.3);
  try { if (view === "back") backView(D, P); else sideView(D, P, view === "right" ? -1 : 1); }
  finally { MIRX = 1; }
  MIRX = view === "back" || view === "left" ? -1 : 1;   // finish() only reads buffers; PX is not used, but keep it consistent
  const out = finish(D); MIRX = 1; return out;
}

// ---------- the back: her right on the screen's right. Hair over the whole head, the band round the back of it to the knot,
// the collar's counterweight between the shoulder blades, the cape over all of it (the enrage drops it) ----------
function backView(D, P) {
  if (D.outfit === "mail") return backViewMail(D, P);
  if (D.outfit === "drape") return backViewDrape(D, P);
  legsBack(D, P);   // what fell lies in the room as its own pieces: not drawn with her in the turned views
  torsoBack(D, P);
  briefBack(D, P);
  { const bw = WP.on; WP.on = 0; armsBack(D, P); WP.on = bw; }
  { const bw = WP.on; const pts = tailPts({ ...P, tailX: 0, tailY: -27.6 }); WP.on = 0; tail(D, P, pts); WP.on = bw; }
  collarBack(D, P);
  if (!D.noCape && !P.capeDrop) cape(D, P);
  for (const s of [-1, 1]) if (!off(P, s < 0 ? "plR" : "plL")) pauldron(D, P, s);
  headBack(D, P);
}

function legsBack(D, P) {
  for (let i = 0; i < 2; i++) {
    const h = P.hip[i], k = P.knee[i], f = P.foot[i], T = [];
    for (let j = 0; j <= 6; j++) { const u = j / 6; T.push([lerp(h[0], k[0], u), lerp(h[1], k[1], u), (lerp(3.6, 2.1, u) + Math.sin(u * Math.PI) * 0.25) * Limb]); }
    for (let j = 1; j <= 8; j++) { const u = j / 8; T.push([lerp(k[0], f[0], u), lerp(k[1], f[1], u), (1.9 + Math.sin(clamp(u * 1.4, 0, 1) * Math.PI) * 0.75 - u * 0.95) * Limb]); }   // the calf, fuller from behind
    const legOff = off(P, i ? "legL" : "legR");
    tube(body, T, (info, q) => {
      const { ly } = info;
      if (!legOff && ly > BOOT + (Math.floor((info.lx - legAt(i, P, BOOT)) * 1.6) % 2 ? 0.5 : 0)) {
        let c = plateTone(D, info, 0.04);
        if (ly > k[1] + 1.5 && Math.abs(((ly - k[1]) % 3.2) - 0.1) < 0.18) c = D.plate.at(0.95);
        if (Math.abs(q.v) < 0.09 && ly > k[1] - 1) c = D.plate.at(0.9);   // the seam down the back of the boot
        if (D.plateTrim === "gold" && ly > BOOT && ly < BOOT + 0.7) c = goldTone(D, info, 0.1);
        if (Math.abs(ly - k[1]) < 1.1 && Math.abs(q.v) < 0.55) c = D.plate.at(0.85 - (Math.abs(((ly - k[1]) * 2.2) % 1) < 0.2 ? 0 : 0.2));   // the bend at the back of the knee: folded lames
        return c;
      }
      return D.skin ? skinTone(D, info, 0.04) : furTone(D, info, 0.02, Math.PI / 2);
    }, { k: 1 });
    const bx = legAt(i, P, -20.8), bw = legW(i, P, -20.8) + 0.2;
    line(body, [[bx - bw, -20.8], [bx + bw, -20.8]], 2.2, (u, sx, sy) => sy < -0.3 ? [168, 114, 74] : sy > 0.4 ? [78, 46, 26] : [122, 74, 42]);
    // the heel: the sabaton seen from behind, its point away from us
    fillEll(body, f[0], f[1] + 0.4, 1.25, 1.0, (u, v) => D.plate.at(clamp(0.4 + (u + v) * 0.28, 0, 1)));
  }
}

function torsoBack(D, P) {
  part([-10, -48, 10, -22.5], (x, y) => {
    const hw = Prof(y); if (y < -47.2 || y > -24.4 + 0.5 * (Math.abs(x) / hw) ** 2) return -1;
    const e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw, ax = Math.abs(x);
    let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.4;
    h -= 0.42 * Math.exp(-((x / 0.5) ** 2)) * sm((y + 45) / 3) * (0.6 + 0.4 * sm((y + 36) / 6));   // the spine's groove, deeper at the small of the back
    h += 0.5 * Math.exp(-(((ax - 2.5) / 1.3) ** 2) - (((y + 40.6) / 2.0) ** 2));   // the shoulder blades
    h -= 0.22 * Math.exp(-(((ax - 1.25) / 0.38) ** 2) - (((y + 26.6) / 0.42) ** 2));   // the dimples of the lower back
    if (y < -42) h += 0.3 * Math.exp(-(((ax - 4.4) / 1.2) ** 2) - (((y + 44.2) / 1.1) ** 2));   // the tops of the shoulders
    return h;
  }, info => D.skin ? skinTone(D, info, 0.02) : furTone(D, info, 0.04, Math.PI / 2), { k: 2.4 });
  // the seat: two rounds under the waist, the fold under each, the cleft between
  for (const s of [-1, 1]) {
    const cx = s * 2.55 * Hp, cy = -24.0, rx = 3.25 * Hp, rt = 3.0, rb = 2.9;
    part([cx - rx - 0.5, cy - rt - 0.5, cx + rx + 0.5, cy + rb + 0.5], (x, y) => {
      if (x * s < 0.08) return -1;
      const u = (x - cx) / rx, v = (y - cy) / (y < cy ? rt : rb), d = u * u + v * v; if (d > 1) return -(Math.sqrt(d) - 1) * 2;
      return 3.0 * Math.sqrt(1 - d) + 3.0;
    }, info => D.skin ? skinTone(D, info, 0.02) : furTone(D, info, 0.05, Math.PI / 2), { k: 2.4 });
    const fold = []; for (let k = 0; k <= 6; k++) { const u = -0.15 + k * 0.17; fold.push([cx + s * u * rx * 0.9, cy + rb * Math.sqrt(Math.max(0, 1 - u * u)) * 0.92]); }
    pl(body, fold, SKIN.at(0.9), 0.7);
  }
  pl(body, [[0, -24.6], [0, -21.4]], SKIN.at(0.95), 0.85);
}

// the white bottom from behind: the gold band across the hips, cut high, narrowing between
function briefBack(D, P) {
  const br = [[-5.5 * Hp, -26.3], [5.5 * Hp, -26.3], [3.0, -25.0], [0.9, -22.4], [-0.9, -22.4], [-3.0, -25.0]];
  part(polyBox(br), (x, y) => up(pillow(polySd(br, x, y), 0.8, 1), 5.4 + 0.9 * Math.sqrt(Math.max(0, 1 - ((Math.abs(x) - 2.45) / 3) ** 2))),
    info => info.ly < -25.8 ? goldTone(D, info, 0.04) : linenTone(D, info, 0.04), { k: 2 });
  for (const s of [-1, 1]) line(body, [[s * 5.6 * Hp, -26.3], [s * 6.3 * Hp, -28.4]], 1.6, () => D.gold[2]);
}

// the arms from behind: the same arms, the deck's backs in her right hand; the pauldrons go on after the cape
function armsBack(D, P) {
  const ly = -28.5, hp = sm(P.hand || 0), rz = sm(P.raise || 0);
  const handR = [lerp(-8.6 * Wa, -6.4, hp), lerp(ly, -56.2, hp)];
  const handL = [lerp(8.6 * Wa, 7.6, rz), lerp(ly - 1, -57.5, rz)];
  const keep = P.off; P.off = [...(P.off || []), "plR", "plL"];   // no pauldrons yet
  const caped = !D.noCape && !P.capeDrop, cardKeep = NOCARD; NOCARD = caped;   // under the cape: no deck in sight
  try { arm(D, P, -1, [-7.4 * Sh, -43.5], handR, { holding: hp < 0.2 }); arm(D, P, 1, [7.4 * Sh, -43.5], handL, { claws: P.claws || 0, raised: rz }); }
  finally { P.off = keep; NOCARD = cardKeep; }
}

// the broad collar from behind: a narrower band of the same rings round the neck, and its counterweight (a menat) hanging
function collarBack(D, P) {
  part([-6.5, -48.6, 6.5, -42.5], (x, y) => {
    const d = Math.hypot(x, (y + 47.6) * 1.18); if (d < 2.2 || d > 4.9 || y > -42.8 || Math.abs(x) > Prof(y) + 0.4) return -1;
    if (d > 4.3) { const k = Math.floor(Math.atan2(y + 47.6, x) * 14 / Math.PI); if ((k + 40) % 2) return -1; }
    const ring = (d - 2.2) / 0.7, f = ring - Math.floor(ring);
    return 7.6 + 0.35 * Math.sin(f * Math.PI) + 1.2 * Math.sqrt(Math.max(0, 1 - (x / 6) ** 2));
  }, info => {
    const d = Math.hypot(info.lx, (info.ly + 47.6) * 1.18), k = Math.floor((d - 2.2) / 0.7);
    if (d > 4.3) return goldTone(D, info, 0.1);
    switch (((k % 4) + 4) % 4) { case 0: return goldTone(D, info); case 1: return tone(LAPIS, info, 0, 0.6, 20); case 2: return tone(TURQ, info, 0, 0.6, 20); default: return tone(CARN, info, 0, 0.6, 20); }
  }, { k: 2 });
  // the menat: a cord down the spine to a gold keyhole weight, a lapis inlay
  if ((!D.noCape && !P.capeDrop) || P.noMenat) return;   // under the cape
  stroke(body, [[0, -43.2], [0, -40.4]], 0.32, (u, sx) => D.gold.at(sx < 0 ? 0.3 : 0.6));
  const M = [[-0.7, -40.4], [0.7, -40.4], [0.55, -38.6], [1.35, -37.6], [1.1, -36.0], [0, -35.4], [-1.1, -36.0], [-1.35, -37.6], [-0.55, -38.6]];
  part(polyBox(M), (x, y) => up(pillow(polySd(M, x, y), 0.6, 0.9), 7.2), info => Math.hypot(info.lx, info.ly + 36.9) < 0.55 ? tone(LAPIS, info, 0, 0.6, 20) : goldTone(D, info), { k: 1.6 });
}

// the head from behind: the mask's back above the crown, the ears' backs, the hair over all of it, the band round the back
function headBack(D, P) {
  tube(body, [[0, -45.5, 1.7], [0, -49.5, 1.55]], info => D.skin ? skinTone(D, info, 0.16) : furTone(D, info, 0, Math.PI / 2), { k: 1 });
  // the mask worn as a crown, seen from behind: its plain back, lacquered dark, the gold seam down the middle
  const cx = 0, cy = -60.6, size = 2.55;
  part([cx - size - 0.3, cy - size - 0.3, cx + size + 0.3, cy + size + 0.3], (x, y) => {
    const u = (x - cx) / size, v = (y - cy) / size, d = u * u + v * v * 1.1; if (d > 1) return -(Math.sqrt(d) - 1) * 3;
    return 1.0 * Math.sqrt(1 - d) + 6;
  }, info => Math.abs(info.lx - cx) < 0.18 ? D.gold[2] : tone(D.mask === "porcelain" ? ramp("6a6478", "2c2838", "16141e", "08070c") : D.plate, info, 0.05, 0.6, 20), { k: 1.2 });
  // the ears from behind: all fur, a little tuft at the base
  for (const s of [-1, 1]) {
    const e = s > 0 && P.tell === "ear" ? (P.earK ?? 1) : 0, tip = [s * lerp(4.8, 8.9, e), lerp(-62.4, -57.6, e)];
    const E = [[s * 1.6, lerp(-56.3, -56.9, e)], [s * lerp(5.7, 5.2, e), lerp(-54.9, -55.0, e)], tip];
    part(polyBox(E), (x, y) => pillow(polySd(E, x, y), 1.4, 1.6), info => furTone(D, info, 0.06, 0), { k: 1.4 });
    if (e > 0.5) glint(front, tip[0] - 0.6 * s, tip[1] - 0.3, 1, 5);
  }
  // the bob from behind: a round back of the head, the strands falling straight to a blunt cut at the nape
  const crown = [[-5.2, -57.9], [-4.1, -59.0], [-2.4, -59.65], [0, -59.9], [2.4, -59.65], [4.1, -59.0], [5.2, -57.9]];
  const shape = [[-5.85, -56.4], ...crown, [5.85, -56.4], [6.2, -53.5], [6.1, -50.4], [5.8, -47.6], [5.2, -46.8], [-5.2, -46.8], [-5.8, -47.6], [-6.1, -50.4], [-6.2, -53.5]];
  part(polyBox(shape), (x, y) => {
    const sd = polySd(shape, x, y); if (sd > 0) return -sd;
    const u = x / 6.3, v = (y + 51.5) / 8.6, dome = Math.sqrt(Math.max(0, 1 - u * u * 0.9 - (y < -51.5 ? v * v : 0)));
    return 6.4 + 3.2 * dome * Math.min(1, -sd / 0.8) + 0.1 * Math.sin(x * 3.1 + vn(x, y * 0.2, 6) * 2);
  }, info => {
    const { lx, ly } = info, str = Math.sin(lx * 3.4 + vn(lx * 1.2, ly * 0.15, 4) * 2.2);
    let c = furTone(D, info, 0.06 + str * 0.06, Math.PI / 2);
    const sh = Math.exp(-(((ly + 56.6 + 0.045 * lx * lx) / 0.6) ** 2)) * (lx < 1.5 ? 1 : 0.45);
    if (sh > 0.1) c = mixc(c, D.sheen, sh * 0.45);
    if (ly > -47.4) c = mixc(c, D.fur.at(0.9), 0.4);   // the blunt ends, tucked in shadow
    return c;
  }, { k: 1.6 });
  // the band round the back of her head: up from the knot at her cat-side temple to the human temple
  if (!P.fall) {
    const slip = P.slip || 0, yc = x => lerp(-53.2, -58.4, sm((6.4 - x) / 12.8)) + slip * 1.6 * sm((x + 2.4) / 8.8), BW = 1.3;
    part([-6.9, -60, 7.2, -50.5], (x, y) => {
      if (x < -6.4 || x > 6.9) return -1;
      const d = Math.abs(y - yc(x)); if (d > BW) return -(d - BW) * 2;
      return 9.4 + 0.5 * Math.cos(d / BW * Math.PI / 2) + 1.4 * Math.sqrt(Math.max(0, 1 - (x / 7) ** 2));
    }, info => tone(CRIM, info, 0.02, D.satin ? 0.7 : 0.3, D.satin ? 14 : 10, [255, 220, 220]), { k: 1.6 });
    const kx = 6.6, ky = -53.0 + slip * 1.6;
    fillEll(body, kx, ky, 1.15, 0.95, (u, v) => CRIM.at(clamp(0.3 + (u + v) * 0.3, 0, 1)));
    for (let j = 0; j < 2; j++) {
      const tp = []; for (let i = 0; i <= 7; i++) tp.push([kx + 0.2 + i * 0.32 - j * 0.9, ky + 0.8 + i * 1.05 + Math.sin(P.t * 3 + i * 0.7 + j * 1.6) * i * 0.18 + j * 0.5]);
      stroke(body, tp, u => lerp(1.6, 1.0, u), (u, sx) => CRIM.at(u > 0.86 ? 0.8 : sx > 0 ? 0.55 : 0.3));
    }
  }
}


