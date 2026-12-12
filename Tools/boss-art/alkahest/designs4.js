// ---------- round 4: the other eight flourishes, and the moments round 1 left for later ----------
const TRANS4 = [["Fire", "Earth", "The flame dies to ash; the ash falls and cakes into stone."],
  ["Fire", "Air", "The flame thins to smoke and the smoke is spun out into wind."],
  ["Water", "Fire", "The water boils away; the steam goes red and catches."],
  ["Water", "Air", "It evaporates: the level falls, mist rising into the turning wind."],
  ["Earth", "Fire", "The stone heats red, softens and bursts into flame."],
  ["Earth", "Water", "The stone dissolves, silt bleeding off it as the water rises."],
  ["Air", "Water", "The wind condenses: mist, then rain filling it."],
  ["Air", "Earth", "The dust it carries thickens, falls and packs down into stone."]];

// THE BURST: the cleared gel breaks into curved shards flying out, a splash crown; then the spill that stays
function burstPic(stage) {
  const P = Pic(-3.2, 3.2, -1.2, 3.0); floor(P); const el = "Fire", E = ELS[el];
  if (stage === "spill") {   // a flat glossy pool of clear gel, its edge lobed, a faint tint left in it
    floorEll(P, 0.1, -0.05, 2.6, 0.75, -0.25);
    for (let j = 0; j < P.H; j++) for (let i = 0; i < P.W; i++) { const x = PX(P, i), y = PY(P, j), th = Math.atan2(y / 0.7, x / 2.6);
      const rr = 1 + 0.12 * Math.sin(5 * th + 1) + 0.07 * Math.sin(9 * th + 3), q = Math.hypot(x / 2.6, (y + 0.05) / 0.72) / rr; if (q > 1) continue;
      const k = j * P.W + i, edge = (1 - q) * 0.72 * G, n = norm3(-x / 2.6 * 0.5 * (q > 0.85 ? 1 : 0.2), -(y + 0.05) / 0.72 * (q > 0.85 ? 0.8 : 0.1), 1);
      const sp = Math.pow(Math.max(0, n[0] * HALF[0] + n[1] * HALF[1] + n[2] * HALF[2]), 60);
      let c = mix(mix(MILK, E.c, 0.12), WHITE, clamp(sp + (Math.abs(y - 0.25 + x * 0.05) < 0.03 && x < 0 && x > -1.4 ? 0.6 : 0))), a = 0.32 + 0.3 * clamp(1 - edge / 10);
      if (edge < 1.3) { c = mix(E.d, [10, 10, 16], 0.4); a = 0.9; }
      put(P, k, c, a); }
    return P;
  }
  floorEll(P, 0.05, -0.02, 2.0, 0.6, -0.4);
  // the splash crown and droplets
  for (let k = 0; k < 40; k++) { const a = Math.PI * (0.05 + 0.9 * hash(k, 1, 103)), r = 1.2 + 1.6 * hash(k, 2, 103);
    dome(P, Math.cos(a) * r * 1.1, 0.2 + Math.sin(a) * r * 0.9, (3 + 9 * hash(k, 3, 103)) / G, mix(MILK, E.c, 0.12), 0.55); }
  // shards of the skin: curved slivers flying out, lit on their outer face
  for (let k = 0; k < 14; k++) { const a = Math.PI * (k / 13), r = 1.7 + 0.5 * hash(k, 4, 104), cx = Math.cos(a) * r * 1.15, cy = 0.25 + Math.sin(a) * r * 0.95, rot = a + (hash(k, 5, 104) - 0.5);
    const len = 0.35 + 0.25 * hash(k, 6, 104), wd = 0.07;
    for (let j = 0; j < P.H; j++) { const y = PY(P, j); if (Math.abs(y - cy) > len) continue;
      for (let i = 0; i < P.W; i++) { const x = PX(P, i); if (Math.abs(x - cx) > len) continue;
        const dx = x - cx, dy = y - cy, al = dx * -Math.sin(rot) + dy * Math.cos(rot), ac = dx * Math.cos(rot) + dy * Math.sin(rot) - al * al * 0.6;
        const w = wd * (1 - Math.abs(al) / len); if (Math.abs(al) > len || Math.abs(ac) > w) continue;
        const out = ac > 0, kk = j * P.W + i, edge = (w - Math.abs(ac)) * G;
        put(P, kk, edge < 1.2 ? mix(E.d, [10, 10, 16], 0.3) : out ? mix(MILK, WHITE, 0.6) : mix(MILK, COOL, 0.4), edge < 1.2 ? 1 : 0.75); } } }
  return P;
}

// THE SPLIT: two halves at R 1.44, opposite elements
function splitPic() {
  const P = Pic(-4.4, 4.4, -0.9, 2.3), D = DESIGNS1.drop, q = 1.44 / 2.0; floor(P);
  for (const [ox, el] of [[-2.05, "Fire"], [2.05, "Water"]]) { floorEll(P, ox, -0.02, 1.8, 0.55, -0.55); floorEll(P, ox + 0.9, -0.45, 0.8, 0.2, 0.45, ELS[el].c); }
  for (const [ox, el, sd] of [[-2.05, "Fire", 1234], [2.05, "Water", 77]]) { const S = scaled(D.rest(), q), T = { ...S, f: (x, y) => S.f(x - ox, y), nrm: S.nrm ? (x, y) => S.nrm(x - ox, y) : null,
      box: [S.box[0] + ox, S.box[1] + ox, S.box[2], S.box[3]], inside: { ...S.inside, ox: S.inside.ox + ox } };
    body(P, T, { el, seed: sd }, D); }
  return P;
}

// SPLINTERING (band 4): the spikes crack white in turn and burst into three shards fanned at the player
function splinterPic(el) {
  const P = Pic(-4.6, 4.6, -1.1, 4.6), D = DESIGNS1.drop; floor(P); floorEll(P, 0.05, -0.02, 3.3, 1.0, -0.55); floorEll(P, 1.6, -0.82, 1.6, 0.3, 0.45, ELS[el].c);
  const S = D.stamp(), list = [];
  for (const v of [0.22, 0.62]) for (const side of [-1, 1]) list.push([side * S.w(v * STAMP_H) * 0.98, v * STAMP_H, side, 0.25]);
  for (const f of [-0.7, -0.35, 0, 0.35, 0.7]) list.push([S.top.rx * 0.9 * f, S.top.cy + S.top.ry * 0.6 * (1 - f * f) + 0.05, f, 1]);
  const px = 3.6, py = -0.9;   // the player, low right
  list.forEach(([bx, by, dx, dy], q) => {
    const st = [2, 2, 0, 1, 0, 0, 1, 2, 0][q];   // 0 whole, 1 cracking white, 2 burst
    if (st < 2) { cone3(P, bx, by, dx, dy, el, q); if (st === 1) crackCone(P, bx, by, dx, dy, el); return; }
    const L = Math.hypot(dx, dy), tx = bx + dx / L * 1.0, ty = by + dy / L * 1.0, aim = Math.atan2(py - ty, px - tx);
    for (const off of [-0.22, 0, 0.22]) { const a = aim + off, sx = tx + Math.cos(a) * 0.5, sy = ty + Math.sin(a) * 0.5;
      cone3sz(P, sx - Math.cos(a) * 0.25, sy - Math.sin(a) * 0.25, Math.cos(a), Math.sin(a), el, q, 0.5, 0.11); }
  });
  body(P, S, { el, atk: 1, t: 1.7 }, D);
  return P;
}
function cone3sz(P, bx, by, dx, dy, el, seed, len, half) { const save = [cone3len, cone3half]; cone3len = len; cone3half = half; cone3(P, bx, by, dx, dy, el, seed); [cone3len, cone3half] = save; }
let cone3len = 0, cone3half = 0;
function crackCone(P, bx, by, dx, dy, el) {
  const L = Math.hypot(dx, dy); dx /= L; dy /= L; const nx = -dy, ny = dx, len = 1.28, half = 0.27;
  for (let j = 0; j < P.H; j++) for (let i = 0; i < P.W; i++) { const x = PX(P, i) - bx, y = PY(P, j) - by, al = x * dx + y * dy; if (al < 0 || al > len) continue;
    const ac = x * nx + y * ny, w = half * (1 - al / len); if (Math.abs(ac) > w * 0.9) continue;
    if (Math.abs(ac - Math.sin(al * 14) * w * 0.4) * G < 1.1 || Math.abs(ac + Math.sin(al * 9 + 1) * w * 0.5) * G < 0.9 && al > 0.4) put(P, j * P.W + i, WHITE, 1); }
}

// THE FALSE FLOURISH (band 3+): it starts turning to a false element, cracks white, then shows its real one
function feintPic() { const P = restPic("Air"), D = DESIGNS1.drop; body(P, D.rest(), { el: "Air", trans: { from: "Fire", to: "Air", k: 0.55 }, t: 3.0, crack: 0.7 }, D); return P; }

function paint4(key) {
  const [kind, a, b, k] = key.split("-");
  if (kind === "trans") return paint3(key);
  if (kind === "burst") return burstPic(a);
  if (kind === "split") return splitPic();
  if (kind === "splinter") return splinterPic(a);
  if (kind === "feint") return feintPic();
}
