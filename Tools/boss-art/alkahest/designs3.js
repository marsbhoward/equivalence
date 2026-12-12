// ---------- round 3: the Drop's matter, the ideas the user picked to mock ----------
// THE WINDOW (open): at the landing it lets go of the attack state and the matter falls into the state its opposite
//   would force: fire smothered to embers, water boiling off to steam, the wall crumbling to sand, the air drawn out.
// FEEDING (feed): a wrong-quarter blow adds matter where it landed.  WEAR (thin): the matter runs low as it wears.
// THE FLOURISH (trans): the old element turns into the new in place.  SPIKES of the worked matter.  DEATH (dis):
//   the matter dissolves into the gel, the colour bleeding out, until it is clear; then it cracks as now.
const BASE3 = { ...INSIDE };
const SAND = [[96, 76, 48], [146, 120, 80], [192, 166, 116], [226, 206, 160]];

function prep3(C, show) {
  const els = C.trans ? [C.trans.from, C.trans.to] : [show];
  C.thinOf = {};
  for (const e of els) C.thinOf[e] = C.trans ? (e === C.trans.from ? clamp(1 - C.trans.k * 1.7) : clamp((C.trans.k - 0.35) / 0.65)) : C.thin;
  if (els.includes("Earth")) { const th = C.thinOf.Earth; C.rocks = earthRocks(C).slice(0, Math.round(7 * th));
    if (C.trans && C.trans.from === "Earth") for (const R of C.rocks) { R.r *= 0.4 + 0.6 * th; R.v = R.v.map(([a, b]) => [a * (0.4 + 0.6 * th), b * (0.4 + 0.6 * th)]); }
    if (C.open) C.rocks = [];
    if (C.feed) { const R = earthRocks({ ...C, s: C.s + 77 })[2]; R.x = C.ox + C.hitX * C.wR * 0.62; R.y = C.oy + 0.55 * C.hR; R.r *= 1.2; R.v = R.v.map(([a, b]) => [a * 1.2, b * 1.2]); R.fresh = true; C.rocks.push(R); } }
  if (els.includes("Air")) { const th = C.thinOf.Air; C.leaves = airLeaves(C).slice(0, Math.round(7 * th));
    if (C.open) C.leaves = C.leaves.map((L, k) => { const an = Math.PI * (0.1 + 0.8 * ((k * 0.618 + 0.1) % 1)), px = Math.cos(an) * C.wR * 0.93, py = Math.sin(an) * C.hR * 0.92, tx = -Math.sin(an) * C.wR, ty = Math.cos(an) * C.hR, tl = Math.hypot(tx, ty);
      return { ...L, x: C.ox + px, y: C.oy + py, c: tx / tl, s: ty / tl, pressed: true }; });
    if (C.feed) for (let k = 0; k < 3; k++) C.leaves.push({ k: 20 + k, x: C.ox + C.hitX * C.wR * (0.75 - k * 0.18), y: C.oy + (0.45 + 0.1 * k) * C.hR, r: 16 / G, c: Math.cos(k * 2), s: Math.sin(k * 2) }); }
  if (els.includes("Water")) C.level = C.levelOf = clamp(0.5 * C.thinOf.Water + 0.12 * C.feed - 0.3 * C.open, 0.06, 0.62);
}

INSIDE.Water = c => {
  if (c.trans && !c.inT) return insideTrans(c);
  c.level = c.levelOf ?? c.level;
  const r = BASE3.Water(c);
  if (c.open) {   // boiling off: steam billowing above the water, lit from the upper left
    const ly = c.y - c.oy, top = (c.level + 0.06) * c.hR;
    if (ly > top || !r) { const b = fbm(c.u * 2.2, c.v * 2.6 - c.t * 0.3, 71), k = clamp((b - 0.36) * 3.2) * clamp((ly - top + 0.1) * 4) * c.open;
      if (k > 0.02) { const lit = clamp(0.55 + (c.v - 0.5) * 0.6 - c.u * 0.3 + (b - 0.5)); return [mix([170, 182, 196], [246, 250, 255], lit), 0.62 * k]; } }
  }
  if (c.feed && r) { const fx = c.ox + c.hitX * c.wR * 0.55, sur = Math.abs(c.y - c.oy - c.level * c.hR);   // rings spreading on the surface from where it landed
    const q = Math.hypot((c.x - fx) / 1, (c.y - c.oy - c.level * c.hR) / 0.3); if (sur < 0.2 && (Math.abs(q - 0.32) < 0.025 || Math.abs(q - 0.6) < 0.02)) return [WHITE, 0.85]; }
  return r;
};
INSIDE.Fire = c => {
  if (c.trans && !c.inT) return insideTrans(c);
  const th = c.thinOf?.Fire ?? c.thin, open = c.open || 0;
  let boost = 1 + 0.35 * (c.feed || 0) * Math.exp(-(((c.x - c.ox) / c.wR - c.hitX * 0.55) ** 2) / 0.12);
  const k = Math.max(0.08, th * (1 - open * 0.92)) * boost, v0 = c.v; c.v = v0 / k;
  let r = BASE3.Fire(c); c.v = v0;
  if (th < 0.04 && !open) r = null;
  if (open) {   // smothered: a bed of coals crusted dark, glowing in the cracks, thin wisps rising
    const ly = c.y - c.oy, u = c.u, bed = (0.17 * (1 - u * u) + (fbm(c.x * 5, 0, 61) - 0.5) * 0.06) * c.hR * open;
    if (ly < bed) { const [f1, f2, id] = cellsId(c.x * 4, c.y * 5.5, 62), e = f2 - f1, lit = clamp(0.35 + (ly - bed + 0.12) * 3), hot = hash(id[0], id[1], 69);
      if (e < 0.05 && hot < 0.6) return [ramp(FIRE, 0.45 + 0.5 * (1 - e / 0.05) * (0.5 + hot) - 0.3 * (ly / Math.max(0.01, bed))), 1];
      if (e < 0.03) return [[22, 16, 14], 1];
      if (hot > 0.88) return [ramp(FIRE, 0.15 + 0.55 * clamp(1 - f1 * 1.8)), 1];
      return [mix([34, 24, 22], [92, 72, 64], lit * (0.5 + 0.5 * (1 - f1))), 1]; }
    const wisp = Math.sin(c.x * 9 + Math.sin(c.y * 5 - c.t) * 1.6) * Math.sin(c.x * 3.3 + 1.2);
    if (wisp > 0.82 && c.v > 0.12) return [[150, 144, 146], 0.32 * open * clamp(1 - c.v)];
    return r && r[1] > 0.3 ? null : [[255, 120, 50], 0.12 * open * clamp(1 - ly / (bed + 0.4))];
  }
  return r;
};
INSIDE.Earth = c => {
  if (c.trans && !c.inT) return insideTrans(c);
  const th = c.thinOf?.Earth ?? c.thin;
  if (c.open) {   // crumbled: a big heap of sand, grains sifting down, chips of the wall half-buried
    const ly = c.y - c.oy, u = c.u, top = (0.3 * Math.pow(Math.max(0, 1 - u * u), 0.7) + (fbm(c.x * 4, 0, 63) - 0.5) * 0.05) * c.hR * c.open;
    if (ly < top) { const g = hash(Math.floor(c.x * G), Math.floor(c.y * G), 64), slope = -u * 0.6, lit = clamp(0.5 + slope * 0.5 + (ly - top) * 1.5);
      if (hash(Math.floor(c.x * G / 9), Math.floor(c.y * G / 9), 65) < 0.05 && (ly - top) > -0.12) return [ramp(ROCK, 0.3 + 0.5 * lit), 1];
      return [ramp(SAND, lit * 0.9 + (g - 0.5) * 0.35), 1]; }
    for (const sx of [-0.55, 0.12, 0.6]) { const dx = (c.x - c.ox) / c.wR - sx; if (Math.abs(dx) < 0.012 + 0.012 * (0.8 - c.v) && c.v < 0.8 && hash(Math.floor(c.x * G), Math.floor((c.y * G + c.t * 200) / 3), 66) < 0.45) return [ramp(SAND, 0.75), 0.7]; }
    if (hash(Math.floor(c.x * G / 2), Math.floor(c.y * G / 2), 67) < 0.006) return [ramp(SAND, 0.8), 0.8];
    return [[196, 170, 120], 0.06];
  }
  c.heapK = 0.2 + 0.8 * th + 0.4 * (c.feed || 0);
  const r = BASE3.Earth(c);
  if (c.feed) { const fx = c.ox + c.hitX * c.wR * 0.62, fy = c.oy + 0.55 * c.hR, dx = (c.x - fx), dy = c.y - fy;   // the new rock's wake: dust trailing from the wall
    if (dx * c.hitX > 0 && Math.abs(dy - dx * 0.15) < 0.12 * Math.abs(dx) + 0.04 && Math.abs(dx) < 0.9 && hash(Math.floor(c.x * G / 2), Math.floor(c.y * G / 2), 68) < 0.35) return [[180, 160, 120], 0.6 * (1 - Math.abs(dx) / 0.9)]; }
  return r;
};
INSIDE.Air = c => {
  if (c.trans && !c.inT) return insideTrans(c);
  const th = c.thinOf?.Air ?? c.thin;
  c.gustK = th * (1 - (c.open || 0)) + (c.feed ? 0.5 : 0);
  const r = BASE3.Air(c);
  if (c.open) {   // drawn out: nothing moves, the leaves pressed flat to the gel, a dark hollow at its heart
    if (r && r[1] >= 1) return r;
    const q = Math.hypot(c.u, (c.v - 0.45) * 1.4);
    return [[20, 26, 36], 0.28 * c.open * clamp(1.1 - q)];
  }
  if (c.feed && r && r[1] < 1) { const fx = c.hitX, dv = Math.abs(c.v - 0.5 - 0.08 * Math.sin(c.u * 5)); const along = (c.u - fx * 0.95) * -fx;
    if (dv < 0.025 && along > 0 && along < 1.2) return [WHITE, 0.75 * (1 - along / 1.2)]; }
  return r;
};

// THE FLOURISH as a transmutation: the old element giving way in place as the new one forms, with what joins them
function insideTrans(c) {
  const { from, to, k } = c.trans; c.inT = true;
  if (from === "Water" || to === "Water") c.level = c.levelOf = clamp(0.5 * c.thinOf.Water, 0.0, 0.5);
  const A = c.thinOf[from] > 0.02 ? INSIDE[from](c) : null, B = c.thinOf[to] > 0.02 ? INSIDE[to](c) : null; c.inT = false;
  let col = A ? A[0] : [0, 0, 0], a = A ? A[1] : 0;
  const over = (cc, aa) => { if (aa <= 0) return; const o = aa + a * (1 - aa); col = mix(col, cc, aa / o); a = o; };
  const mid = Math.sin(Math.PI * clamp(k));
  if (from === "Fire" && to === "Water") {   // the flame goes to steam, the steam condenses and falls as rain
    const st = fbm(c.u * 2, c.v * 2.4 - c.t * 0.2, 72), sk = clamp((st - 0.35) * 3) * clamp(1.6 * mid) * clamp((c.v - 0.1) * 3) * clamp(1.4 - k);
    over(mix([176, 184, 196], [240, 244, 250], st), 0.6 * sk);
    { const col = Math.floor(c.x * G + c.y * G * 0.15), yy = c.y * G + c.t * 400 + hash(col, 0, 73) * 40;
      if (k > 0.3 && hash(col, Math.floor(yy / 22), 73) < 0.09 * clamp((k - 0.3) * 4) && yy % 22 < 11) over([180, 220, 250], 0.8); }
  } else if (from === "Water" && to === "Earth") {   // the silt clouds the water, settles and sets to stone
    if (A) { const m = fbm(c.u * 3, c.v * 3 + c.t * 0.1, 74); over(mix([140, 110, 66], [88, 68, 40], m), clamp(k * 2) * 0.92); }
  } else if (from === "Earth" && to === "Air") {   // the stone crumbles to dust and the wind takes it up
    const cx = c.ox, cy = c.oy + 0.48 * c.hR, dx = (c.x - cx) / c.wR, dy = (c.y - cy) / (c.hR * 0.62), r = Math.hypot(dx, dy), th = Math.atan2(dy, dx);
    const sw = Math.sin((th + Math.log(r + 0.08) * 1.6 + c.t) * 3) * 0.5 + 0.5;
    if (sw > 0.8 && hash(Math.floor(c.x * G / 2), Math.floor(c.y * G / 2), 75) < 0.25 * mid) over([176, 156, 116], 0.8);
  } else if (from === "Air" && to === "Fire") {   // the gusts tighten and kindle: sparks in the wind, the flame rising
    if (A && A[1] < 0.9 && A[1] > 0.2) over(mix(A[0], [255, 170, 80], clamp(k * 1.5)), A[1]);
    if (hash(Math.floor(c.x * G / 2), Math.floor(c.y * G / 2), 76) < 0.012 * mid) over([255, 220, 150], 1);
  }
  else if (from === "Fire" && to === "Earth") {   // the flame dies to ash; the ash falls and cakes into stone
    const col0 = Math.floor(c.x * G / 2), yy = c.y * G + c.t * 120 + hash(col0, 1, 93) * 30;
    if (hash(col0, Math.floor(yy / 9), 93) < 0.05 * mid && yy % 9 < 3) over([120, 116, 112], 0.9);
    if (A) over([90, 86, 84], clamp(k * 1.6) * 0.7 * A[1]);
  } else if (from === "Fire" && to === "Air") {   // the flame thins to smoke and the smoke is spun out into wind
    const cx = c.ox, cy = c.oy + 0.48 * c.hR, dx = (c.x - cx) / c.wR, dy = (c.y - cy) / (c.hR * 0.62), r = Math.hypot(dx, dy), th = Math.atan2(dy, dx);
    const sw = fbm(Math.cos(th + Math.log(r + 0.1) * 1.6) * 2 + 5, r * 3 + Math.sin(th) * 2, 94);
    if (r < 1.05) over(mix([60, 56, 60], [150, 150, 156], k), clamp((sw - 0.45) * 3) * mid * 0.7);
  } else if (from === "Water" && to === "Fire") {   // the water boils away and the steam goes red and catches
    const st = fbm(c.u * 2, c.v * 2.4 - c.t * 0.3, 95), sk = clamp((st - 0.38) * 3) * mid * clamp((c.v - 0.15) * 3);
    over(mix([226, 230, 236], [255, 150, 80], clamp(k * 1.4)), 0.6 * sk);
    if (A && Math.abs(c.y - c.oy - c.level * c.hR) < 0.06 && hash(Math.floor(c.x * G / 3), Math.floor(c.y * G / 3), 96) < 0.3 * mid) over(WHITE, 0.8);
  } else if (from === "Water" && to === "Air") {   // it evaporates: the level falls, mist rising into the turning wind
    const ms = fbm(c.u * 3, c.v * 2 - c.t * 0.5, 97), rise = clamp((c.v - c.level) * 3);
    over([226, 238, 248], clamp((ms - 0.45) * 3) * mid * 0.55 * rise);
  } else if (from === "Earth" && to === "Fire") {   // the stone heats red, softens, and bursts into flame
    if (A && A[1] >= 0.9) { const hot = clamp(k * 1.8); over(ramp(FIRE, 0.3 + 0.5 * hot * (0.6 + 0.4 * fbm(c.x * 20, c.y * 20, 98))), 0.9 * hot); }
  } else if (from === "Earth" && to === "Water") {   // the stone dissolves: silt bleeding off it as the water rises
    if (A && A[1] >= 0.9) over([110, 136, 150], clamp(k * 1.5) * 0.6);
    if (B) { const m = fbm(c.u * 3, c.v * 3, 99); over(mix([140, 120, 84], [90, 80, 60], m), (1 - k) * 0.6 * B[1]); }
  } else if (from === "Air" && to === "Water") {   // the wind condenses: mist, beads gathering, rain filling it
    const ms = fbm(c.u * 2.5 + c.t * 0.2, c.v * 2.5, 100); over([214, 228, 240], clamp((ms - 0.45) * 3) * mid * 0.5);
    const col0 = Math.floor(c.x * G + c.y * G * 0.12), yy = c.y * G + c.t * 380 + hash(col0, 0, 101) * 40;
    if (k > 0.35 && hash(col0, Math.floor(yy / 20), 101) < 0.07 * clamp((k - 0.35) * 4) && yy % 20 < 10) over([180, 220, 250], 0.8);
  } else if (from === "Air" && to === "Earth") {   // the dust it carries thickens, falls and packs down into stone
    const cx = c.ox, cy = c.oy + 0.48 * c.hR, dx = (c.x - cx) / c.wR, dy = (c.y - cy) / (c.hR * 0.62), r = Math.hypot(dx, dy), th = Math.atan2(dy, dx);
    const sw = Math.sin((th + Math.log(r + 0.08) * 1.6 + c.t) * 3) * 0.5 + 0.5;
    if (sw > 0.7 * (1 + 0.3 * k) && hash(Math.floor(c.x * G / 2), Math.floor((c.y + k * 0.5) * G / 2), 102) < 0.35 * (1 - k)) over([170, 150, 110], 0.85);
  }
  if (B) over(B[0], B[1] * clamp((k - 0.3) * 2));
  return a > 0 ? [col, a] : null;
}

function post3(IN, C, show) {
  if (show === "Water" && C.open) for (let k = 0; k < 26; k++) {   // the boil: bubbles crowding the surface
    const x = C.ox + (hash(k, 81, C.s) - 0.5) * 1.6 * C.wR * Math.sqrt(1 - C.levelOf ** 2), y = C.oy + C.levelOf * C.hR - 0.05 - 0.2 * hash(k, 82, C.s) ** 2;
    dome(IN, x, y, (2 + 6 * hash(k, 83, C.s)) / G, [226, 244, 255], 0.8, true); }
  if (show === "Water" && C.feed) for (let k = 0; k < 9; k++) {   // the splash thrown up where it landed
    const a = Math.PI * (0.15 + 0.7 * k / 8), x = C.ox + C.hitX * C.wR * 0.55 + Math.cos(a) * 0.32, y = C.oy + C.levelOf * C.hR + Math.sin(a) * (0.22 + 0.12 * hash(k, 84, 1));
    dome(IN, x, y, (3 + 3 * hash(k, 85, 1)) / G, [214, 240, 255], 0.9); }
  if (C.feed) for (const rr of [0.35, 0.62]) {   // the gel's own ripple from the blow (as now)
    const cx = C.ox + C.hitX * C.wR * 0.9, cy = C.oy + 0.5 * C.hR;
    for (let j = 0; j < IN.H; j++) for (let i = 0; i < IN.W; i++) { const d = Math.hypot(PX(IN, i) - cx, PY(IN, j) - cy); if (Math.abs(d - rr) * G < 1.3) put(IN, j * IN.W + i, mix(WHITE, ELS[show].c, 0.35), 0.65 * (1 - rr)); } }
  if (show === "Fire" && C.trans && C.trans.from === "Air") fireSparks(IN, C, Math.round(16 * C.trans.k));
}

// SPIKES of the worked matter: icicles, stone shards, dust-glass needles, molten glass flame-tipped
function spikes3(P, S, el) {
  const list = [];
  for (const v of [0.22, 0.62]) for (const side of [-1, 1]) list.push([side * S.w(v * STAMP_H) * 0.98, v * STAMP_H, side, 0.25]);
  for (const f of [-0.7, -0.35, 0, 0.35, 0.7]) list.push([S.top.rx * 0.9 * f, S.top.cy + S.top.ry * 0.6 * (1 - f * f) + 0.05, f, 1]);
  list.forEach(([bx, by, dx, dy], q) => cone3(P, bx, by, dx, dy, el, q));
}
function cone3(P, bx, by, dx, dy, el, seed) {
  const L = Math.hypot(dx, dy); dx /= L; dy /= L; const nx = -dy, ny = dx;
  let len = el === "Air" ? 1.4 : el === "Earth" ? 1.2 : 1.28, half = el === "Air" ? 0.16 : el === "Earth" ? 0.33 : 0.27;
  if (typeof cone3len !== "undefined" && cone3len) { half *= cone3half / 0.27; len = cone3len; }
  const ext = len + half + 0.3, i0 = Math.floor((bx - ext - P.x0) * G), i1 = Math.ceil((bx + ext - P.x0) * G), j0 = Math.floor((P.y1 - by - ext) * G), j1 = Math.ceil((P.y1 - by + ext) * G);
  for (let j = Math.max(0, j0); j <= Math.min(P.H - 1, j1); j++) for (let i = Math.max(0, i0); i <= Math.min(P.W - 1, i1); i++) {
    const x = PX(P, i) - bx, y = PY(P, j) - by, al = x * dx + y * dy, s = al / len;
    if (el === "Fire" && s > 0.96 && s < 1.25) {   // the flame on the tip
      const fw = 0.1 * Math.sin(Math.PI * clamp((s - 0.96) / 0.29)) * (1 + 0.3 * Math.sin(s * 30)), ac = (x * nx + y * ny) / Math.max(1e-3, fw);
      if (Math.abs(ac) < 1) { put(P, j * P.W + i, ramp(FIRE, 0.95 - 0.6 * Math.abs(ac) - 0.5 * (s - 0.96)), 0.9); continue; } }
    if (al < -0.03 || al > len) continue;
    let w = half * (1 - s);
    if (el === "Earth") w *= 1 + 0.35 * (vn(s * 7, seed, 91) - 0.5) + (s < 0.5 && Math.abs(s - 0.3) < 0.05 ? 0.15 : 0);
    const ac = (x * nx + y * ny) / w; if (Math.abs(ac) > 1) continue;
    const edgeT = (1 - Math.abs(ac)) * w * G, k = j * P.W + i, side = ac < 0 === (dx < 0) ? 1 : 0;   // which flat face, lit or not
    let c, a = 1;
    if (el === "Water") { c = side ? [222, 244, 255] : [140, 196, 232]; if (Math.abs(ac) < 0.08) c = WHITE; c = mix(c, WHITE, s * s * 0.5); a = 0.88; }
    else if (el === "Earth") { c = ramp(ROCK, (side ? 0.75 : 0.3) + (fbm(al * 30, ac * 3, seed) - 0.5) * 0.3); if (Math.abs(ac) < 0.06) c = ROCK[3]; }
    else if (el === "Air") { c = mix([200, 186, 150], [246, 240, 222], side ? 0.7 : 0.2); a = 0.62; if (hash(i, j, 92) < 0.06) { c = [150, 130, 96]; a = 0.9; } if (Math.abs(ac) < 0.1) { c = WHITE; a = 0.85; } }
    else { const core = Math.abs(ac) < 0.28; c = core ? ramp(FIRE, 0.55 + 0.4 * (1 - Math.abs(ac) / 0.28)) : side ? [70, 56, 66] : [28, 20, 26]; if (!core && Math.abs(ac) > 0.85 && side) c = [140, 120, 132]; }
    if (edgeT < 1.3 || (len - al) * G < 1.2) { c = mix(ELS[el].d, [10, 10, 16], 0.3); a = 1; }
    put(P, k, c, a);
  }
}

// a shape at a scale (the wear's shrink)
function scaled(S, q) {
  return { ...S, f: (x, y) => S.f(x / q, y / q) * q, nrm: S.nrm ? (x, y) => S.nrm(x / q, y / q) : null, round: S.round * q, box: S.box.map(v => v * q),
    inside: { ...S.inside, ox: S.inside.ox * q, oy: S.inside.oy * q, wR: S.inside.wR * q, hR: S.inside.hR * q } };
}

const ELS3 = ["Earth", "Water", "Air", "Fire"];
const OPEN3 = { Fire: "Smothered: the flame falls to a bed of coals, crusted dark and glowing in the cracks, wisps of smoke.",
  Water: "Boiling off: the water drops low and boils at the surface, steam billowing in the empty gel.",
  Earth: "Crumbled: the wall falls to a heap of sand with chips of it half-buried, grains still sifting down.",
  Air: "Drawn out: nothing moves, the leaves pressed flat to the gel, a dark hollow at its heart." };
const FEED3 = { Water: "The level jumps; a splash thrown up and rings spreading on the surface from the side it was struck.",
  Fire: "The flame swells, most on the side it was struck.", Earth: "A new rock thrown in from the side it was struck, dust in its wake; the heap deepens.",
  Air: "A fresh gust drives in from the side it was struck, leaves carried in on it." };
const TRANS3 = [["Fire", "Water", "The flame goes to steam; the steam condenses and falls as rain; the water rises."],
  ["Water", "Earth", "The water clouds with silt; the silt settles and sets into stone."],
  ["Earth", "Air", "The stone crumbles to dust and the wind takes it up."],
  ["Air", "Fire", "The gusts tighten and kindle: sparks in the wind, then the flame rises."]];

function restPic(el) { const P = Pic(-2.7, 2.7, -0.95, 2.75); floor(P); floorEll(P, 0.05, -0.02, 2.5, 0.75, -0.55);
  floorEll(P, 1.25, -0.6, 1.1, 0.26, 0.45, ELS[el].c); floorEll(P, 0, 0, 2.18, 0.68, 0.22, [190, 210, 230], true); return P; }
function paint3(key) {
  const D = DESIGNS1.drop, [kind, a, b] = key.split("-");
  if (kind === "open") { const P = restPic(a); body(P, D.rest(), { el: a, open: 1 }, D); return P; }
  if (kind === "feed") { const P = restPic(a); body(P, D.rest(), { el: a, feed: 1, hitX: -1 }, D); return P; }
  if (kind === "wear") { const q = 1 - 0.25 * 0.7, P = Pic(-2.3, 2.3, -0.8, 2.3); floor(P); floorEll(P, 0.05, -0.02, 2.5 * q, 0.75 * q, -0.55); floorEll(P, 1.1, -0.5, 1.0, 0.24, 0.4, ELS[a].c);
    body(P, scaled(D.rest(), q), { el: a, thin: 0.35 }, D); return P; }
  if (kind === "trans") { const k = +key.split("-")[3], P = restPic(b); body(P, D.rest(), { el: b, trans: { from: a, to: b, k }, t: 2.5 + k }, D); return P; }
  if (kind === "spike") { const P = Pic(-4.2, 4.2, -1.1, 4.4); floor(P); floorEll(P, 0.05, -0.02, 3.3, 1.0, -0.55); floorEll(P, 1.6, -0.82, 1.6, 0.3, 0.45, ELS[a].c);
    const S = D.stamp(); spikes3(P, S, a); body(P, S, { el: a, atk: 1, t: 1.7 }, D); return P; }
  if (kind === "death") { const k = +a, P = restPic("Fire");
    body(P, D.rest(), { el: "Fire", dis: Math.min(1, k), bleed: Math.min(1, k) * (1 - Math.max(0, k - 0.6) * 1.5), crack: k > 1 ? 1 : 0 }, D); return P; }
  if (kind === "fire") return paint2("Fire", a);
}
