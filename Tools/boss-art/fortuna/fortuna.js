// ---- Fortuna, redrawn from her description: three designs at the player's density (4 px a body texel) ----
// Her coordinates are FortunaArt.cs's: lx right of her centre line (the viewer's right = HER LEFT = the cat half),
// ly DOWN, the feet at 0, the crown at -58, the ear tips at -62. 4 px a body texel puts her crown 232 px up:
// 2.06 world units at 112.5, Icarus's height (her spec: as tall as Icarus).
const HV = (() => { const v = [L[0], L[1], L[2] + 1], m = Math.hypot(...v); return v.map(x => x / m); })();
const spec = (n, p) => Math.pow(Math.max(0, n[0] * HV[0] + n[1] * HV[1] + n[2] * HV[2]), p);
const WHITE = [255, 255, 255];

const SKIN = ramp("f0c098", "d6a274", "b07a50", "86583a", "5c3824", "331d12");
const CRIM = ramp("ffb0b0", "f05a68", "c42a40", "8a1628", "4a0a16");
const NAVY = ramp("8090d0", "4a5aa0", "2a3468", "141c3c");
const LAPIS = ramp("9ac0ff", "4a7ad8", "24489a", "102458");
const TURQ = ramp("b0fff4", "4ac8c0", "1e8a86", "0c4a4a");
const CARN = ramp("ffb08a", "e0643a", "983a1a", "4a1a0a");
const VIOL = ramp("c0a0f0", "8058c8", "4c2c8c", "28164c");
const PINK = ramp("ffd0dc", "f0a0b4", "c06a80", "7a3a4a");
const CARDF = ramp("ffffff", "f2ece2", "cfc4b2", "8a8070");

const DESIGNS = {
  court: { name: "The Court",
    fur: ramp("9a98c0", "64627e", "3c3a54", "24222f", "15141c", "0a0a10"), sheen: [150, 176, 240], sheenK: 0.55, sheenP: 9, strand: 0.05,
    gold: ramp("fff8d0", "f8dc6a", "dca232", "9a6216", "4a2a08"), goldGloss: 1, goldP: 30,
    linen: ramp("ffffff", "f6f1e4", "e2d8c0", "bcae8e", "807662"), pleats: 1,
    plate: ramp("d6dcf6", "98a2d0", "626ca0", "3a4068", "20243c", "0e1020"), plateGloss: 0.9, plateP: 26, plateTrim: "gold",
    hair: "bob", serpent: "cobra", mask: "gold", tuft: 0.35, cape: "pleat" },
  house: { name: "The House",
    fur: ramp("a690cc", "68567e", "3e3252", "241c32", "140f1e", "08060c"), sheen: [196, 160, 255], sheenK: 0.75, sheenP: 12, strand: 0.04,
    gold: ramp("fff4e0", "fcd89a", "e8a85a", "a8642a", "54280e"), goldGloss: 1, goldP: 40,
    linen: ramp("fffdf8", "f6ecda", "e0cca8", "b49a74", "6e5a44"), pleats: 0, satin: 1,
    plate: ramp("b8b0d2", "625a7e", "302a40", "1a1626", "0e0c16", "060509"), plateGloss: 1.2, plateP: 44, plateTrim: "suits",
    hair: "waves", serpent: "viper", mask: "porcelain", tuft: 0.3, cape: "lined" },
  stray: { name: "The Stray",
    fur: ramp("8e8494", "5e5462", "3c3440", "26202a", "16121a", "0c0a0e"), sheen: [170, 160, 190], sheenK: 0.22, sheenP: 6, strand: 0.12,
    gold: ramp("f4e2a4", "d4b05a", "a88032", "6e4e18", "34220a"), goldGloss: 0.4, goldP: 12,
    linen: ramp("f2ead6", "dcd0b2", "b8a886", "8a7a5c", "52483a"), pleats: 0, rough: 1,
    plate: ramp("aea6a2", "7c7476", "545054", "38343a", "222024", "100e12"), plateGloss: 0.35, plateP: 10, plateTrim: "rivets",
    hair: "mane", serpent: "fanged", mask: "cracked", tuft: 1, cape: "frayed" },
};
DESIGNS.court2 = { ...DESIGNS.court, name: "The Court (picked)", trim: "crimson", mask: "porcelain" };
const ORDER = ["court", "house", "stray"];

// ---------- the build (FortunaArt.cs: slender, the back and waist slimmer still, the hips wider, the fuller bust) ----------
const Sh = 0.71, Wa = 0.68, Hp = 0.97, Limb = 0.74, Bump = 0.55;
const ProfY = [-47, -46, -45, -44, -42, -40, -38, -36, -35, -33, -31, -29, -27, -25, -23];
const ProfW = [1.8, 2.4, 5.8, 7.7, 7.5, 6.9, 6.9, 6.3, 5.7, 5.1, 5.1, 5.9, 7.1, 7.5, 7.0];
const BuildAt = y => y <= -40 ? Sh : y <= -33 ? Sh + (Wa - Sh) * (y + 40) / 7 : y <= -29 ? Wa : y <= -25 ? Wa + (Hp - Wa) * (y + 29) / 4 : Hp;
function Prof0(y) { if (y <= ProfY[0]) return ProfW[0]; for (let i = 1; i < ProfY.length; i++) if (y <= ProfY[i]) return ProfW[i - 1] + (ProfW[i] - ProfW[i - 1]) * (y - ProfY[i - 1]) / (ProfY[i] - ProfY[i - 1]); return ProfW[ProfW.length - 1]; }
const Prof = y => Prof0(y) * BuildAt(y) + (y > -41 && y < -35.5 ? Bump * Math.exp(-(((y + 38.4) / 1.6) ** 2)) : 0);

// ---------- tones ----------
function tone(r, info, k = 0, gloss = 0, p = 20, tint = WHITE) {
  let c = r.at(info.val * 0.82 + 0.06 + k);
  const g = gloss > 0 ? spec(info.n, p) * gloss : 0; if (g > 0.04) c = mixc(c, tint, Math.min(0.9, g));
  return c;
}
// fur: a sheen across the form (blue on black), strands running with the form
function furTone(D, info, k = 0, dir = 0) {
  const { lx, ly } = info;
  const ax = dir ? lx * Math.cos(dir) + ly * Math.sin(dir) : lx, ay = dir ? -lx * Math.sin(dir) + ly * Math.cos(dir) : ly;
  const st = (vn(ax * 2.2, ay * 0.32, 3) - 0.5) * D.strand * 2;
  let c = D.fur.at(info.val * 0.8 + 0.12 + k + st);
  const g = spec(info.n, D.sheenP) * D.sheenK * (0.7 + vn(ax * 1.6, ay * 0.4, 5) * 0.6); if (g > 0.04) c = mixc(c, D.sheen, Math.min(0.75, g));
  return c;
}
const skinTone = (D, info, k = 0) => tone(SKIN, info, k, 0.28, 16, [255, 236, 214]);
const goldTone = (D, info, k = 0) => tone(D.gold, info, k - 0.04, D.goldGloss, D.goldP, [255, 252, 236]);
// the body's definition (round 5): how deep the abdomen's lines, the navel and the collarbones are cut
const DEFS = { now: { rows: 0.11, line: 0.17, obl: 0.18, navel: 0.6, coll: 0.5 },
  d1: { rows: 0, line: 0.12, obl: 0.12, navel: 0.45, coll: 0.35 },
  d2: { rows: 0, line: 0.08, obl: 0.06, navel: 0.35, coll: 0.25, lineTop: true },
  d3: { rows: 0, line: 0, obl: 0, navel: 0.3, coll: 0.18 } };
let TAT = 0, FACE = "player", FANGS = true, MOUTH = "mix", FANG = 0.7, TAIL = "t3", DEF = "d2", SK = 1;   // round 5 picks: the thin, even tail and the centre line
WP.c = -26.4;   // round 5 pick: the shorter torso   // the enrage's breakage, read by the plate as it is painted
function plateTone(D, info, k = 0) {
  if (TAT > 0) {   // holes through to the fur, chipped dark edges round them
    const h2 = vn(info.lx * 0.55 + 9, info.ly * 0.55, 13) + (hash(Math.floor(info.lx * 2), Math.floor(info.ly * 2), 14) - 0.5) * 0.12;
    if (h2 > 1 - TAT * 0.36) return D.skin ? skinTone(D, info, 0.1) : furTone(D, info, 0.18, Math.PI / 2);
    if (h2 > 1 - TAT * 0.44) return D.plate.at(0.97);
  }
  let c = tone(D.plate, info, k, D.plateGloss, D.plateP, [236, 240, 255]);
  if (D.plateTrim === "rivets") {   // the Stray: worn iron, pitted and scratched
    const { lx, ly } = info, s = vn(lx * 0.9 + 3, ly * 0.9, 77);
    if (s > 0.72) c = mixc(c, D.plate.at(0.85), 0.5);
    const sc = Math.abs(((lx * 0.8 - ly * 0.5) * 2.3 + vn(lx * 0.5, ly * 0.5, 4) * 3) % 3 - 1.5);
    if (sc < 0.05 && vn(lx * 0.6, ly * 0.6, 9) > 0.55) c = mixc(c, D.plate[0], 0.55);
  }
  return c;
}
function linenTone(D, info, k = 0) {
  let c = D.linen.at(info.val * 0.62 + 0.02 + k);
  if (D.satin) { const g = spec(info.n, 8) * 0.55; if (g > 0.05) c = mixc(c, [255, 252, 244], g); }
  if (D.rough) { const w = hash(Math.floor(info.lx * 4), Math.floor(info.ly * 4), 21); if (w > 0.8) c = mixc(c, D.linen.at(0.5), 0.3); }
  return c;
}

const ribbon = (D, info, k = 0) => tone(CRIM, info, 0.02 + k, D.satin ? 0.7 : 0.3, D.satin ? 14 : 10, [255, 220, 220]);
// ---------- helpers ----------
const up = (h, add) => h > 0 ? h + add : h;   // raise a field inside its shape only
const ID = () => NEXT++;
// a rectangle-ish part from a field over a box, its shade from a function
function part(box, field, shade, opt) { mass(body, opt?.id || ID(), box, field, shade, opt || {}); }
// a polygon's signed distance (negative inside), for flat cut shapes
function polySd(P, x, y) {
  let d = 1e9, ins = false;
  for (let i = 0, j = P.length - 1; i < P.length; j = i++) {
    const [xi, yi] = P[i], [xj, yj] = P[j];
    if (((yi > y) !== (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) ins = !ins;
    const vx = xj - xi, vy = yj - yi, t = clamp(((x - xi) * vx + (y - yi) * vy) / (vx * vx + vy * vy || 1e-6), 0, 1);
    d = Math.min(d, Math.hypot(x - xi - vx * t, y - yi - vy * t));
  }
  return ins ? -d : d;
}
const polyBox = (P, m = 1) => [Math.min(...P.map(p => p[0])) - m, Math.min(...P.map(p => p[1])) - m, Math.max(...P.map(p => p[0])) + m, Math.max(...P.map(p => p[1])) + m];
// a two-bone limb (the elbow or knee out, away from the body)
function ik(a, b, l1, l2) {
  let dx = b[0] - a[0], dy = b[1] - a[1], m = Math.hypot(dx, dy); const reach = l1 + l2 - 0.01;
  if (m > reach) { b = [a[0] + dx / m * reach, a[1] + dy / m * reach]; dx = b[0] - a[0]; dy = b[1] - a[1]; m = reach; }
  m = Math.max(m, Math.abs(l1 - l2) + 0.01);
  const ca = (l1 * l1 + m * m - l2 * l2) / (2 * l1 * m), bs = Math.atan2(dy, dx), off = Math.acos(clamp(ca, -1, 1));
  const e1 = [a[0] + Math.cos(bs + off) * l1, a[1] + Math.sin(bs + off) * l1], e2 = [a[0] + Math.cos(bs - off) * l1, a[1] + Math.sin(bs - off) * l1];
  return Math.abs(e1[0]) > Math.abs(e2[0]) ? e1 : e2;
}
const lerp = (a, b, t) => a + (b - a) * t, lerp2 = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t)];
// a texel by pixel (for the face's fine work)
const PXi = lx => Math.round(PX(lx) - 0.5), PYi = ly => Math.round(PY(ly) - 0.5);
function dot(B, lx, ly, c, a = 1) { B.put(PXi(lx), PYi(ly), c, a); }
function fillEll(B, cx, cy, rx, ry, col, a = 1) {
  for (let y = Math.floor(PY(cy - ry)); y <= PY(cy + ry); y++) for (let x = Math.floor(Math.min(PX(cx - rx), PX(cx + rx))); x <= Math.max(PX(cx - rx), PX(cx + rx)); x++) {
    const u = (LX(x) - cx) / rx, v = (LY(y) - cy) / ry; if (u * u + v * v <= 1) { const c = col(u, v); if (c) B.put(x, y, c, a); }
  }
}
function line(B, pts, w, col, a = 1) { stroke(B, pts, w / S, (u, sx, sy) => col(u, sx, sy), () => a); }

// ---------- the moments ----------
const MOMENTS = [
  ["idle", "DEALING", {}],
  ["tell", "A TELL · THE BAND SLIPS", { slip: 1, hand: 1, mood: "flick", tell: "slip" }],
  ["bluff", "THE BLUFF · CLAWS OUT", { raise: 1, claws: 1, mood: "alert" }],
  ["enraged", "ENRAGED · BAND 4", { fall: 1, capeDrop: 1, tatter: 1, bikini: true, mood: "lash" }],
];
// round 25: each mood loops in L seconds; tip(ph) bends the tip (last `tf` of the tail) through the loop
const g_ = (d, w) => Math.exp(-((d / w) ** 2));
const snap = (ph, p0) => { const d = ph - p0; return d < 0 ? g_(d, 0.022) : Math.exp(-d / 0.075); };   // out fast, back slow
const MOODS = {
  sway: { L: 3.2, base: 0.45, turn: -2.25, curl: -0.25, amp: 0.13, cyc: 1, lag: 0.28, tf: 0.22, tip: ph => -1.0 * (g_(ph - 0.62, 0.028) - 0.35 * g_(ph - 0.68, 0.035)) },   // a slow rolling S, the tip twitching now and then
  alert: { L: 3.2, base: 0.1, turn: -1.95, curl: -2.3, amp: 0.035, cyc: 1, lag: 0.2, tf: 0.3, tip: ph => -0.55 * (g_(ph - 0.3, 0.025) + g_(ph - 0.4, 0.025)) },   // held up, the tip a question mark that ticks
  flick: { L: 1.6, base: 0.45, turn: -2.25, curl: -0.5, amp: 0.05, cyc: 1, lag: 0.28, tf: 0.38, tip: ph => 1.5 * snap(ph, 0.14) - 1.1 * snap(ph, 0.6) },   // the tip snaps out and back, twice a loop
  lash: { L: 1.2, base: 0.2, turn: -1.8, curl: -0.3, amp: 0.46, cyc: 1, lag: 0.34, swing: 0.5, tf: 0, tip: () => 0 },   // the whole tail whips side to side
  low: { L: 3.2, base: 0.55, turn: 1.1, curl: -1.6, amp: 0.04, cyc: 1, lag: 0.25, floor: true, tf: 0.25, tip: ph => 0.45 * Math.sin(ph * 2 * Math.PI) },   // down on the floor, only the tip lifts and settles
  puff: { L: 1.6, base: -0.15, turn: -1.85, curl: 1.7, amp: 0.014, cyc: 9, lag: 0.12, puff: 1.95, tf: 0, tip: () => 0 },   // bristled, stiff and up, trembling
};

// ---------- the figure ----------
function figure(key, P = {}) {
  const D = DESIGNS[key];
  P = { t: 1.3, mood: "sway", ...P };
  back.clear(); body.clear(); front.clear(); comp.clear(); HOLE.fill(0); NEXT = 10; TAT = P.crack ?? P.tatter ?? 0; HOLES = P.holes || 0; HOLEAT = []; FAKE = !!P.fake;
  P.hipX = Math.sin(P.t * 1.1) * 0.4;
  P.hip = [[-3.9 * Hp + P.hipX, -24], [3.9 * Hp + P.hipX, -24]];
  P.knee = [[-3.6 * Hp, -13], [2.1 * Hp, -13.3]];
  P.foot = [[-3.4 * Hp, -1], [1.8 * Hp, -1]];
  if (P.walk !== undefined) walkPose(P, "front");   // round 42: the walk
  // the contact shadow
  for (let y = -1.6; y <= 1.6; y += 0.25) for (let x = -16; x <= 16; x += 0.25) if (x * x / 256 + y * y / 2.6 <= 1) back.at(x, y, OUT, 0.3);

  if (P.floor) floorPieces(D, P);   // round 18: pieces broken off lie where they fell, over the shadow
  if (!D.noCape) { if (!P.capeDrop) cape(D, P); else capeFloor(D, P); }
  { const bw = WP.on; const pts = tailPts({ ...P, ...(tailbone(D) ? { tailX: 0 } : {}) }); WP.on = 0; tail(D, P, pts); WP.on = bw; }   // round 39: from the tailbone, behind her hips
  hairBack(D, P);
  legs(D, P);
  torso(D, P);
  if (D.outfit === "mail") { skirt(D, P); corset(D, P); cuirass(D, P); if (D.collar && !off(P, "collar")) broadCollar(D); }
  else if (D.outfit === "drape" && D.accurate) { briefR(D, P); if (D.highCollar) { drapeBodice(D, P); if (!off(P, "corset")) corsetR(D, P); drapeTopR(D, P); } else { drapeTopR(D, P); corsetR(D, P); } panelR(D, P); if (!off(P, "cord")) cordR(D, P); }
  else if (D.outfit === "drape") { brief3(D, P); drapeTop(D, P); corset3(D, P); panel3(D, P); cord3(D, P); }
  else { waist(D, P); topWear(D, P); }
  head(D, P);
  if (D.highCollar) highCollar(D, P);
  { const bw = WP.on; WP.on = 0; arms(D, P); WP.on = bw; }
  band(D, P);
  mask(D, P);
  if (P.fall) bandFloor(D, P);
  if (P.tell === "slip") glint(front, FACE === "r1" ? 4.3 : 4.9, FACE === "r1" ? -55.1 : -54.4, 1, 6);
  return finish(D);
}

const HOLE = new Uint8Array(NPX);   // see-through gaps in the mail: no outline, no rim round them
// ---------- round 18: breaking off. P.off names the pieces gone; P.floor the ones lying at her feet ----------
const off = (P, k) => !!(P.off && P.off.includes(k));
function floorPieces(D, P) {
  const t0 = TAT; TAT = 0;   // what fell is whole plate
  const w = !D.noCape ? 3 : 0;   // round 19: bigger, and spread in depth (y > 0 lies in front of her feet)
  const at = { plR: [-12.5 - w, -1.2], plL: [13.5 + w, -1.0], armR: [-21 - w, 1.8], armL: [22 + w, 2.0], legR: [-9.5 - w, 4.6], legL: [10.5 + w, 4.4],
    gorget: [-2.6, 6.6], bar: [3.6, 6.8], cord: [-3.4, 7.0], knee: [7.6, 2.4], collar: [5.2, 6.4], scrap: [3.4, 3.4], mail: [0.4, 3.8], corset: [0.4, 5.2] };
  const ring = (info, x0) => Math.abs((((info.lx - x0) * 1.1 + 99) % 1.6) - 0.8) < 0.1 ? D.plate.at(0.95) : plateTone(D, info, 0.04);
  const metal = D.outfit === "mail" || D.outfit === "drape";
  const order = Object.keys(at).filter(k => P.floor.includes(k)).sort((a, b) => at[a][1] - at[b][1]);   // the far ones first
  for (const k of order) {
    const [x0, y0] = at[k], id = 200 + Object.keys(at).indexOf(k) * 8;
    if (k === "plR" || k === "plL") {   // the pauldron on its back: three lames, the rim toward us
      const s = k === "plR" ? -1 : 1;
      for (let q = 2; q >= 0; q--) { const cx = x0 + s * q * 0.7, cy = y0 - q * 0.5, rx = 4.0 - q * 0.5, ry = 2.1 - q * 0.2;
        mass(back, id + q, [cx - rx - 1, cy - ry - 2, cx + rx + 1, cy + ry + 1], (x, y) => { const u = (x - cx) / rx, v = (y - cy) / ry, dd = u * u + v * v; return dd > 1 ? -1 : 2.2 * Math.sqrt(1 - dd) + 1 + q * 0.6; },
          info => { const v = (info.ly - cy) / ry; return v > 0.6 ? (D.plateTrim === "gold" ? goldTone(D, info, 0.1) : D.plate.at(0.95)) : plateTone(D, info, 0.02); }, { k: 1.6 }); }
      if (!D.noSpikes && !D.accurate) tube(back, [[x0 - s * 1, y0 - 1.2, 0.6], [x0 - s * 3.2, y0 - 2.6, 0.08]], info => plateTone(D, info, -0.05), { k: 1 });
    } else if (k === "armR" || k === "armL") {   // the cannon and vambrace lying end to end, the elbow cop between
      const s = k === "armR" ? -1 : 1;
      tube(back, [[x0 - s * 4.2, y0 - 0.9, 1.6], [x0 - s * 0.6, y0 - 0.3, 1.35]], info => ring(info, x0), { k: 1 });
      tube(back, [[x0 + s * 0.4, y0 + 0.1, 1.3], [x0 + s * 4.0, y0 + 0.6, 1.1]], info => ring(info, x0), { k: 1 });
      if (metal) tube(back, [[x0 + s * 2.6, y0 + 0.4, 1.3], [x0 + s * 4.0, y0 + 0.6, 1.5]], info => trimTone(D, info), { k: 1 });
      fillEll(back, x0, y0 - 0.15, 1.1, 1.0, (u, v) => D.plate.at(clamp(0.35 + (u + v) * 0.3, 0, 1)));
    } else if (k === "legR" || k === "legL") {   // the greave on its side, the knee cop rolled against it
      const s = k === "legR" ? -1 : 1;
      tube(back, [[x0 - s * 3.2, y0 - 0.6, 1.8], [x0 + s * 3.4, y0 - 0.2, 1.3]], info => metal && Math.abs(info.ly - y0 + 0.4) > 1.25 ? trimTone(D, info, 0.1) : ring(info, x0), { k: 1 });
      const kx = x0 - s * 5.4, ky = y0 - 0.8;
      mass(back, id + 5, [kx - 3, ky - 3, kx + 3, ky + 2], (x, y) => { const dd = Math.hypot((x - kx) / 2.4, (y - ky) / 1.4); return dd > 1 ? -1 : 1.8 * Math.sqrt(1 - dd * dd) + 0.8; }, info => metal && Math.hypot((info.lx - kx) / 2.4, (info.ly - ky) / 1.4) > 0.8 ? trimTone(D, info) : plateTone(D, info, -0.02), { k: 1.6 });
    } else if (k === "corset") {   // round 19: the Drape's leather corset, fallen open, its laces loose
      const yT = x => y0 - 2.4 + 0.05 * x * x, yB = x => y0 + 2.2 - 1.2 * Math.max(0, 1 - Math.abs(x - x0) / 2.4);
      mass(back, id, [x0 - 7, y0 - 3, x0 + 7, y0 + 3], (x, y) => { const u = (x - x0) / 6; if (Math.abs(u) > 1 || y < yT(x - x0) || y > yB(x)) return -1; return 2.2 * Math.sqrt(1 - u * u) + 0.6 + 0.2 * Math.abs(Math.sin((x - x0) * 1.3)); },
        info => { const e = Math.min(info.ly - yT(info.lx - x0), yB(info.lx) - info.ly); return e < 0.3 ? D.corsetL.at(0.9) : leatherTone(D, info); }, { k: 2 });
      for (let q = 0; q < 4; q++) { const lx = x0 - 0.6 + q * 0.5; line(back, [[lx, y0 - 1.8 + q * 0.5], [lx + 1.1, y0 - 0.2 + q * 0.6]], 1, () => D.lace.at(0.7)); }
      for (const s of [-1, 1]) { const rx = x0 + s * 4.4, ry = y0 + 0.2; for (let q = 0; q < 7; q++) { const a = q / 7 * Math.PI * 2; fillEll(back, rx + Math.cos(a) * 0.62, ry + Math.sin(a) * 0.58, 0.45, 0.42, (u, v) => D.rosette.at(clamp(0.3 + (u + v) * 0.3, 0, 1))); } }
    } else if (k === "mail") {   // the chainmail in a heap, its gold hem in the folds
      mass(back, id, [x0 - 8, y0 - 4, x0 + 8, y0 + 3], (x, y) => { const u = (x - x0) / 6.6, v = (y - y0) / 2.2, dd = u * u + v * v + (vn(x * 0.6, y * 1.1, 21) - 0.5) * 0.3; return dd > 1 ? -1 : 2.4 * Math.sqrt(1 - dd) + 0.6 + 0.6 * Math.sin(x * 1.3 + y * 0.8); },
        info => Math.abs(Math.sin(info.lx * 0.8 + info.ly * 1.9)) > 0.94 ? mailTone(D, info, 0, D.gold, true) : mailTone(D, info, 0.04, D.mail, true), { k: 1.6 });
    } else if (k === "gorget") mass(back, id, [x0 - 3, y0 - 2, x0 + 3, y0 + 2], (x, y) => { const dd = Math.hypot((x - x0) / 2.4, (y - y0) / 1.0); return dd > 1 || dd < 0.5 ? -1 : 1.4; }, info => plateTone(D, info, 0.04), { k: 1.6 });
    else if (k === "bar") mass(back, id, [x0 - 4, y0 - 1.5, x0 + 4, y0 + 1], (x, y) => Math.abs(y - y0) < 0.6 && Math.abs(x - x0) < 3.4 ? 1.2 + 0.4 * Math.cos((y - y0) * 2.6) : -1, info => plateTone(D, info, 0), { k: 1.6 });
    else if (k === "knee") mass(back, id, [x0 - 3, y0 - 2, x0 + 3, y0 + 1], (x, y) => { const dd = Math.hypot((x - x0) / 2.2, (y - y0) / 1.2); return dd > 1 ? -1 : 1.6 * Math.sqrt(1 - dd * dd) + 0.6; }, info => plateTone(D, info, 0.02), { k: 1.6 });
    else if (k === "collar") for (let j = 0; j < 18; j++) { const bx = x0 + Math.cos(j * 2.1) * 2.6 * (0.4 + hash(j, 3, 9)), by = y0 + Math.sin(j * 2.1) * 0.8; fillEll(back, bx, by, 0.42, 0.34, (u, v) => [D.gold, LAPIS, TURQ, CARN][j % 4].at(clamp(0.3 + (u + v) * 0.3, 0, 1))); }
    else if (k === "cord") stroke(back, [[x0 - 3, y0], [x0 - 1.4, y0 + 0.5], [x0 + 0.4, y0 - 0.2], [x0 + 2.2, y0 + 0.4], [x0 + 3.2, y0]], 1.4, (u, sx, sy) => D.cordC.at(clamp(0.15 + (sx + sy) * 0.25 + (Math.floor(u * 14) % 2) * 0.2, 0, 1)));
    else if (k === "scrap") for (let q = 0; q < 4; q++) { const bx = x0 + (q - 1.5) * 2.4 * (q % 2 ? 1 : -1), by = y0 + (q % 2) * 0.5; mass(back, id + q, [bx - 2, by - 1.2, bx + 2, by + 1.2], (x, y) => { const dd = Math.hypot((x - bx) / (1.2 + hash(q, 1, 5) * 0.6), (y - by) / 0.5) + (hash(Math.floor(x * 3), Math.floor(y * 3), 8) - 0.5) * 0.4; return dd > 1 ? -1 : 0.8; }, info => D.outfit === "mail" ? mailTone(D, info, 0.05, D.mail, true) : linenTone(D, info, 0.05), { k: 1.4 }); }
  }
  TAT = t0;
}
function finish(D) {
  // a cool rim on the far edges (right and below), the room's light behind her
  for (let i = W; i < NPX - W; i++) { if (body.a[i] < 0.5) continue; if ((body.a[i + 1] < 0.5 && !HOLE[i + 1]) || (body.a[i + W] < 0.5 && !HOLE[i + W])) for (let k = 0; k < 3; k++) body.c[i * 3 + k] += ([150, 160, 210][k] - body.c[i * 3 + k]) * 0.22; }
  comp.over(back);
  const solid = i => body.a[i] >= 0.5 || front.a[i] >= 0.5;
  for (let i = W; i < NPX - W; i++) { if (solid(i) || HOLE[i]) continue; if (solid(i - 1) || solid(i + 1) || solid(i - W) || solid(i + W)) comp.put(i % W, i / W | 0, OUT, 0.95); }
  comp.over(body); comp.over(front);
  return comp;
}

// a gold star, every REAL tell's honest sign
let FAKE = false;   // round 24: a fake tell (band 4) never glints
function glint(B, lx, ly, g, n = 5) {
  if (FAKE) return;
  const x = PXi(lx), y = PYi(ly);
  B.put(x, y, WHITE, g);
  for (let k = 1; k <= n; k++) { const c = k < 2 ? [255, 250, 220] : k < n - 1 ? [255, 214, 96] : [240, 170, 50], a = g * (1 - k / (n + 1) * 0.5); B.put(x + k, y, c, a); B.put(x - k, y, c, a); B.put(x, y + k, c, a); B.put(x, y - k, c, a); }
  for (const [dx, dy] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) B.put(x + dx, y + dy, [255, 236, 160], g * 0.8);
}

// ---------- the cape: white, from the shoulders to the floor behind her, gold edges, a navy and gold hem ----------
function capeHem(D, x) { return -1.4 - 0.7 * Math.sin(x * 0.55 + 1.3) - (D.cape === "frayed" ? (hash(Math.floor(x * 2), 5, 1) * 0.9 + Math.max(0, Math.sin(x * 0.9)) * 0.6) : 0); }
function cape(D, P) {
  const top = -44.5, hwAt = y => lerp(6.6 * Sh, 14, Math.pow(clamp((y - top) / 43.5, 0, 1), 0.8));
  part([-15, top - 1, 15, 0], (x, y) => {
    const hw = hwAt(y), hb = capeHem(D, x); if (y > hb || y < top) return -1;
    if (D.cape === "frayed" && Math.abs(x - 8.6 - (y + 1) * 0.12) < 0.18 + (y + 9) * 0.05 && y > -9) return -1;
    const e = hw - Math.abs(x); if (e < 0) return e;
    const u = (y - top) / 43.5;
    let h = 2.2 + Math.cos(x / hw * 1.5) * 1.2;
    const f = D.cape === "pleat" ? 0.55 * Math.abs(Math.sin(x * 1.35)) : 0.9 * Math.sin(x * 0.75 + u * 1.2) * u;   // pleats or loose folds
    return h + f + Math.min(e, 0.8) * 0.8;
  }, info => {
    const { lx, ly } = info, hb = capeHem(D, lx), hw = hwAt(ly);
    if (ly > hb - 0.9) return goldTone(D, info, 0.05);
    if (ly > hb - 2.2) return D.trim === "crimson" ? ribbon(D, info) : D.cape === "lined" ? CRIM.at(info.val * 0.7 + 0.15) : NAVY.at(info.val * 0.7 + 0.1);
    if (ly > hb - 2.7) return goldTone(D, info, 0.2);
    if (hw - Math.abs(lx) < 0.45) return D.trim === "crimson" ? ribbon(D, info) : goldTone(D, info, 0.15);
    if (D.cape === "lined" && hw - Math.abs(lx) < 1.3 + (ly + 44.5) * 0.03) return tone(CRIM, info, 0.12, 0.7, 12, [255, 210, 210]);
    let c = linenTone(D, info, 0.06);
    if (D.cape === "frayed" && hash(Math.floor(lx * 4), Math.floor(ly * 4), 33) > 0.985) c = mixc(c, D.linen.at(0.8), 0.6);
    return c;
  }, { k: 2.2 });
}
// the enrage: the cape slips off and crumples on the floor behind her, and stays
function capeFloor(D, P) {
  part([-14, -5, 14, 0.6], (x, y) => {
    const top = -2.2 - 1.6 * Math.exp(-(((x + 2) / 6) ** 2)) - 0.8 * Math.sin(x * 0.7 + 1) ** 2;
    if (y < top || y > 0.4 || Math.abs(x) > 13.5 - (y - top) * 0.2) return -1;
    return 1 + Math.sin(x * 0.9) * 0.7 + Math.cos(x * 0.45 + y) * 0.5;
  }, info => {
    const { lx, ly } = info;
    if (ly > 0) return goldTone(D, info, 0.1);
    if (Math.sin(lx * 0.9 + ly * 0.4) > 0.86) return D.cape === "lined" || D.trim === "crimson" ? CRIM.at(0.4) : NAVY.at(0.4);
    return linenTone(D, info, 0.12);
  }, { k: 2.5 });
}

// ---------- the tail: a cat's, a chain bent link by link; it ends in a gold serpent head ----------
function tailPts(P) {
  const M = MOODS[P.mood] || MOODS.sway, n = 24, len = 45, seg = len / n, pts = [[0, 0]];
  const t = P.tt ?? P.t, ph = ((t / M.L) % 1 + 1) % 1, w = 2 * Math.PI * M.cyc / M.L, tipA = M.tip(ph), by = wy(P.tailY ?? -24);
  let a = M.base + (M.swing || 0) * Math.sin(ph * 2 * Math.PI), x = 0, y = 0;
  for (let i = 0; i < n; i++) {
    const u = i / n;
    a += M.turn / n + (u > 0.62 ? M.curl / (n * 0.38) : 0);
    a += M.amp * Math.sin(t * w - i * M.lag) * (0.4 + u) / n * 6;
    if (P.walk !== undefined) a += WALKS[P.gait || "strut"].tail * Math.sin(2 * Math.PI * P.walk - i * 0.2) * (0.3 + u) / n * 6;   // round 42: swaying with her steps, the sway running down to the tip
    if (M.tf && u > 1 - M.tf) a += tipA / (n * M.tf);
    if (M.floor && by + y + Math.sin(a) * seg > -1.0) a = Math.cos(a) >= 0 ? Math.min(a, 0) : Math.max(a, Math.PI);   // lies along the floor
    x += Math.cos(a) * seg; y += Math.sin(a) * seg; pts.push([x, y]);
  }
  return pts.map(([x, y]) => [(P.tailX ?? 3) + (P.tailFlip ? -x : x), by + y]);
}
function tail(D, P, pre) {
  const pts0 = pre || tailPts(P), shag = D.tuft > 0.9, pts = [], PF = (MOODS[P.mood] || {}).puff || 0;
  if (shag || PF) { for (let i = 0; i < pts0.length - 1; i++) for (let j = 0; j < 3; j++) pts.push(lerp2(pts0[i], pts0[i + 1], j / 3)); pts.push(pts0[pts0.length - 1]); } else pts.push(...pts0);
  const n = pts.length - 1, T = [];
  for (let i = 0; i <= n; i++) {
    const u = i / n, w0 = lerp(1.5, 2.2, Math.sin(u * Math.PI) * 0.8 + u * 0.2) * (1 - u * 0.25) * (shag ? 1.12 : 1);
    const w = TAIL === "t1" ? w0 * 0.72 : TAIL === "t2" ? lerp(1.45, 0.8, u) : TAIL === "t3" ? lerp(1.05, 0.85, u) : w0;
    T.push([pts[i][0], pts[i][1], PF ? w * lerp(PF * 0.8, PF, Math.sin(Math.min(1, u * 1.6) * Math.PI / 2)) : w]);
  }
  if (PF) for (let i = 2; i < n - 3; i += 2) {   // round 25, PUFF: the fur stands on end, tapered tufts all along both edges
    const [ax, ay] = pts[i], [bx, by] = pts[i + 1], l = Math.hypot(bx - ax, by - ay) || 1, ux = (bx - ax) / l, uy = (by - ay) / l;
    for (const sd of [-1, 1]) { const h = hash(i, sd + 7, 9), r = T[i][2] * 0.45, len = 1.6 + h * 1.1, sw = 0.75 + hash(i, sd, 11) * 0.45, ox = -uy * sd, oy = ux * sd, o = ((i >> 1) & 1) * 0.6;
      const x0 = ax + ux * o + ox * r, y0 = ay + uy * o + oy * r;
      tube(body, [[x0, y0, 1.0], [x0 + ox * len * 0.5 + ux * len * sw * 0.45, y0 + oy * len * 0.5 + uy * len * sw * 0.45, 0.62], [x0 + ox * len + ux * len * sw, y0 + oy * len + uy * len * sw, 0.1]], (info, q) => { const c = furTone(D, info, 0.04 + h * 0.05 + q.s * 0.08, 0); return oy > 0 ? mixc(c, D.fur.at(0.5), 0.55) : c; }, { k: 1 }); }
  }
  tube(body, T, (info, q) => {
    let c = furTone(D, info, 0.04, 0);
    if (D.tuft > 0.9 && hash(Math.floor(q.s * 3), Math.floor(q.v * 3), 8) > 0.86) c = mixc(c, D.fur[1], 0.35);
    return c;
  }, { k: 1 });
  if (shag) for (let i = 2; i < n - 4; i += 3) {   // the Stray: tufts along both edges, swept toward the tip
    const [ax, ay] = pts[i], [bx, by] = pts[i + 1], l = Math.hypot(bx - ax, by - ay) || 1, ux = (bx - ax) / l, uy = (by - ay) / l;
    for (const sd of [-1, 1]) { if (hash(i, sd + 3, 5) < 0.45) continue; const r = T[i][2] * 0.9, len = 0.6 + hash(i, sd, 6) * 0.7; line(body, [[ax - uy * sd * r, ay + ux * sd * r], [ax - uy * sd * (r + len * 0.6) + ux * len, ay + ux * sd * (r + len * 0.6) + uy * len]], 2, u => D.fur.at(0.5 + u * 0.15)); }
  }
  serpent(D, pts, P);
}
function serpent(D, pts, P) {
  SK = TAIL === "t1" ? 0.72 : TAIL === "t2" ? 0.66 : TAIL === "t3" ? 0.7 : 1;
  const n = pts.length - 1, [ax, ay] = pts[n - 1], [bx, by] = pts[n], l = Math.hypot(bx - ax, by - ay) || 1, ux = (bx - ax) / l, uy = (by - ay) / l, nx = -uy, ny = ux;
  const hx = bx + ux * 0.4 * SK, hy = by + uy * 0.4 * SK;
  if (D.serpent === "cobra") {   // a hooded cobra, the uraeus: a gold hood banded with lapis
    const T = [[hx - ux * 1.2 * SK, hy - uy * 1.2 * SK, 1.5 * SK], [hx + ux * 0.8 * SK, hy + uy * 0.8 * SK, 2.4 * SK], [hx + ux * 2.6 * SK, hy + uy * 2.6 * SK, 1.8 * SK], [hx + ux * 4.2 * SK, hy + uy * 4.2 * SK, 1.0 * SK]];
    tube(body, T, (info, q) => { const band = Math.floor(q.s * 1.4) % 2 === 1 && Math.abs(q.v) < 0.7; return band ? LAPIS.at(info.val * 0.7 + 0.1) : goldTone(D, info); });
    tube(body, [[hx + ux * 3.4 * SK, hy + uy * 3.4 * SK, 1.0 * SK], [hx + ux * 5.4 * SK, hy + uy * 5.4 * SK, 0.7 * SK]], info => goldTone(D, info, 0.05));
  } else {
    const T = [[hx - ux * 1 * SK, hy - uy * 1 * SK, 1.3 * SK], [hx + ux * 1.2 * SK, hy + uy * 1.2 * SK, 1.5 * SK], [hx + ux * 3.4 * SK, hy + uy * 3.4 * SK, 1.05 * SK], [hx + ux * 4.8 * SK, hy + uy * 4.8 * SK, 0.55 * SK]];
    tube(body, T, (info, q) => { let c = goldTone(D, info, D.serpent === "fanged" ? 0.08 : 0); if (D.serpent === "viper" && Math.abs(q.v) < 0.25 && Math.floor(q.s * 2) % 2) c = mixc(c, D.gold.at(0.7), 0.6); return c; });
  }
  const ex = hx + ux * 2.4 * SK + nx * 0.7 * SK, ey = hy + uy * 2.4 * SK + ny * 0.7 * SK;
  if (P.tell === "serpent") {   // round 24: the eye burns red, a glow round it; the forked tongue flicks out
    for (let r = 1.6; r > 0.6; r -= 0.25) fillEll(front, ex, ey, r * SK, r * SK, () => [255, 70, 40], 0.12);
    fillEll(front, ex, ey, 0.62 * SK, 0.62 * SK, (u, v) => u + v < -0.3 ? [255, 236, 200] : [255, 50, 36]);
    const mx0 = hx + ux * 4.9 * SK, my0 = hy + uy * 4.9 * SK, tl = 2.2 * (P.tongue ?? 1);
    const fx = mx0 + ux * tl, fy = my0 + uy * tl;
    line(front, [[mx0, my0], [fx, fy]], 1.1, () => [214, 40, 60]);
    for (const s of [-1, 1]) line(front, [[fx, fy], [fx + ux * 0.8 + nx * s * 0.55, fy + uy * 0.8 + ny * s * 0.55]], 0.9, () => [190, 30, 52]);
    glint(front, ex + 0.5, ey - 0.6, 1, 5);
  } else fillEll(front, ex, ey, 0.42 * Math.max(0.75, SK), 0.42 * Math.max(0.75, SK), () => CRIM.at(0.3));
  if (D.serpent === "fanged") for (const s of [-1, 1]) line(front, [[hx + ux * 4.4 * SK + nx * s * 0.5, hy + uy * 4.4 * SK + ny * s * 0.5], [hx + ux * 4.9 * SK + nx * s * 0.2 + ux * 0.2 * SK, hy + uy * 4.9 * SK + ny * s * 0.2 + uy * 0.2 * SK]], 1.2, () => [250, 246, 236]);
}

// ---------- hair: black, the fur's own colour, to the shoulders behind her ----------
function hairBack(D, P) {
  const crown = [[-5.0, -58.2], [-3.4, -59.3], [-1.2, -59.75], [1.2, -59.75], [3.4, -59.3], [5.0, -58.2]];
  const shape = D.hair === "bob" ? [[-5.7, -56.4], ...crown, [5.7, -56.4], [6.15, -52], [6.0, -48.4], [5.2, -47], [-5.2, -47], [-6.0, -48.4], [-6.15, -52]]
    : D.hair === "waves" ? [[-5.9, -56.4], ...crown, [5.9, -56.4], [6.8, -52], [6.4, -46], [5.8, -40.5], [3.8, -38.8], [-3.8, -38.8], [-5.8, -40.5], [-6.4, -46], [-6.8, -52]]
      : [[-6.2, -56.4], ...crown, [6.2, -56.4], [7.8, -52], [8.2, -47], [7.6, -41], [5.2, -38], [-5.2, -38], [-7.6, -41], [-8.2, -47], [-7.8, -52]];
  part(polyBox(shape), (x, y) => {
    let sd = polySd(shape, x, y);
    if (D.hair === "mane") sd += (vn(x * 0.9, y * 0.25, 12) - 0.5) * 1.6;   // ragged locks at the edge
    if (D.hair === "waves") sd += Math.sin(y * 0.9 + (x > 0 ? 1 : 0)) * 0.35 * clamp((-x * x + 49) / 49, 0, 1) * (Math.abs(x) > 4 ? 1 : 0);
    return up(pillow(sd, 2.2, 2.4), Math.sin(x * 2.2 + Math.sin(y * 0.5) * 1.5) * 0.12);
  }, info => {
    const ang = Math.atan2(info.lx, -(info.ly + 49)), str = Math.sin(ang * 46 + vn(ang * 8, 0, 4) * 3);
    let c = furTone(D, info, 0.1 + str * 0.07, Math.PI / 2);
    const sh = Math.exp(-(((info.ly + 55.2 + 0.05 * info.lx * info.lx) / 0.5) ** 2)) * (info.lx < 0 ? 1 : 0.5);
    if (sh > 0.1) c = mixc(c, D.sheen, sh * 0.35);
    return c;
  }, { k: 1.4 });
}

// ---------- legs, in the dark plated thigh-high boots with garters ----------
function legW(i, P, y) { const h = P.hip[i], k = P.knee[i], f = P.foot[i]; return (y <= k[1] ? lerp(3.6, 2.1, clamp((y - h[1]) / (k[1] - h[1]), 0, 1)) : lerp(2.2, 1.0, clamp((y - k[1]) / (f[1] - k[1]), 0, 1))) * Limb; }
function legAt(i, P, y) { const h = P.hip[i], k = P.knee[i], f = P.foot[i]; return y <= k[1] ? lerp(h[0], k[0], clamp((y - h[1]) / (k[1] - h[1]), 0, 1)) : lerp(k[0], f[0], clamp((y - k[1]) / (f[1] - k[1]), 0, 1)); }
const BOOT = -19.4;
function legs(D, P) {
  for (let i = 0; i < 2; i++) {
    const h = P.hip[i], k = P.knee[i], f = P.foot[i], T = [];
    const nj = D.tuft > 0.9 ? 14 : 6; for (let j = 0; j <= nj; j++) { const u = j / nj, jag = D.tuft > 0.9 && u < 0.45 && j % 2 ? 1.14 : 1; T.push([lerp(h[0], k[0], u), lerp(h[1], k[1], u), (lerp(3.6, 2.1, u) + Math.sin(u * Math.PI) * 0.25) * Limb * jag]); }
    for (let j = 1; j <= 8; j++) { const u = j / 8; T.push([lerp(k[0], f[0], u), lerp(k[1], f[1], u), (1.9 + Math.sin(clamp(u * 1.4, 0, 1) * Math.PI) * 0.55 - u * 0.95) * Limb]); }
    if (D.outfit === "mail" || D.outfit === "drape") { tube(body, T, info => mailLegShade(D, P, i, info), { k: 1 }); mailBoot(D, P, i); continue; }
    const legOff = off(P, i ? "legL" : "legR");   // round 19: the leg's plate broken off whole
    tube(body, T, (info, q) => {
      const { ly } = info;
      if (!legOff && ly > BOOT + (Math.floor((info.lx - legAt(i, P, BOOT)) * 1.6) % 2 ? 0.5 : 0)) {
        let c = plateTone(D, info, 0.04);
        // the plates' joins: thin dark lines round the shin
        if (ly > k[1] + 1.5 && Math.abs(((ly - k[1]) % 3.2) - 0.1) < 0.18) c = D.plate.at(0.95);
        if (D.plateTrim === "gold" && ly > BOOT && ly < BOOT + 0.7) c = goldTone(D, info, 0.1);
        return c;
      }
      return D.skin ? skinTone(D, info, 0.04) : furTone(D, info, 0.02, Math.PI / 2);
    }, { k: 1 });
    // the knee cop, a pointed plate
    const kx = k[0], ky = k[1], cop = [[kx, ky - 3.4], [kx + 1.6, ky - 0.6], [kx + 0.9, ky + 2.4], [kx, ky + 1.5], [kx - 0.9, ky + 2.4], [kx - 1.6, ky - 0.6]];
    if (!legOff) part(polyBox(cop), (x, y) => up(pillow(polySd(cop, x, y), 1.4, 1.6), Math.abs(x - kx) < 0.25 ? 0.25 : 0), info => {
      if (D.plateTrim === "suits" && Math.hypot(info.lx - kx, info.ly - ky + 0.5) < 0.5) return goldTone(D, info, -0.05);
      return plateTone(D, info, -0.02);
    }, { k: 1.6 });
    // the garter: a leather strap round the thigh above the boot top, a gold buckle
    const bx = legAt(i, P, -20.8), bw = legW(i, P, -20.8) + 0.2;
    line(body, [[bx - bw, -20.8], [bx + bw, -20.8]], 2.2, (u, sx, sy) => sy < -0.3 ? [168, 114, 74] : sy > 0.4 ? [78, 46, 26] : [122, 74, 42]);
    fillEll(body, bx + (i ? 0.6 : -0.6), -20.8, 0.5, 0.42, (u, v) => u + v < 0 ? D.gold[1] : D.gold[3]);
    // the foot: a pointed sabaton, front on
    const fy = f[1] + 1, fp = [[f[0] - 1.2, -1.4 + fy], [f[0] + 1.2, -1.4 + fy], [f[0] + 0.9, fy], [f[0], 0.5 + fy], [f[0] - 0.9, fy]];
    part(polyBox(fp), (x, y) => pillow(polySd(fp, x, y), 0.9, 1.2), info => plateTone(D, info, 0.06), { k: 1.6 });
  }
}

// ---------- the torso: black fur at the sides, brown skin down the front (chest and abdomen human) ----------
function isSkin(D, x, y, rel) {
  if (y < -45.2 || y > -23.6) return false;
  const j = (vn(x * 1.1, y * 0.18, 31) - 0.5) * 0.28 * (0.6 + D.tuft * 0.5) + (hash(Math.floor(y * 4), 3, 77) - 0.5) * 0.08 * D.tuft;
  return Math.abs(rel) < 0.62 + j && y > -44.6 + (Math.abs(rel) > 0.38 ? 1 : 0);
}
function torso(D, P) {
  const JB = P.jig || {};
  part([-10, -48, 10, -22.5], (x, y) => {
    const hw = Prof(y) + (BZ !== null ? bustWiden(y) : 0); if (y < -47.2) return -1;
    const e = hw - Math.abs(x); if (e < 0) return e;
    const r = x / hw;
    let h = 3.2 * Math.sqrt(Math.max(0, 1 - r * r)) + 0.4;
    if (y > -35 && y < -27.5) {   // the abdomen: a centre line, three rows, the obliques
      const ax = Math.abs(x);
      const K = DEFS[DEF];
      if (ax < 2.8 && K.rows) for (const row of [-33.3, -31.5, -29.8]) h -= K.rows * Math.exp(-(((y - row) / 0.32) ** 2));
      h -= K.line * Math.exp(-((x / 0.42) ** 2)) * (K.lineTop ? sm((-29.5 - y) / 2) : 1);
      h -= K.obl * Math.exp(-(((ax - (3.3 - (y + 33.5) * 0.17)) / 0.35) ** 2));
    }
    if (D.abV) for (const s of [-1, 1]) {   // round 14: the abdominal V, a groove from the hip toward the groin
      const ax = s * 4.4, ay = -30.0, bx = s * 1.3, byy = -24.6, vx = bx - ax, vy = byy - ay, t = clamp(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy), 0, 1);
      const dd = Math.hypot(x - ax - vx * t, y - ay - vy * t); h -= D.abV * Math.exp(-((dd / 0.38) ** 2)) * (0.5 + t * 0.5);
      if ((x - ax - vx * t) * s < 0) h += D.abV * 0.35 * Math.exp(-((dd / 0.9) ** 2)) * (0.5 + t * 0.5);   // the plane above it
    }
    h -= DEFS[DEF].navel * Math.exp(-((x / 0.5) ** 2 + ((y + 28.4) / 0.55) ** 2));   // the navel
    if (y < -40.5) h += DEFS[DEF].coll * Math.exp(-(((Math.abs(x) - 2.6) / 1.4) ** 2) - (((y + 43.6) / 1.2) ** 2));   // collarbones
    if (BZ !== null) h += bustFrontH(x, y, JB);   // round 33: the bust is part of her body
    return h;
  }, info => {
    const { lx, ly } = info, rel = lx / Prof(ly);
    if (D.skin || isSkin(D, lx, ly, rel)) {
      let c = skinTone(D, info, 0.02 + (BZ !== null ? bustFrontCrease(lx, ly, JB) : 0));
      return c;
    }
    return furTone(D, info, 0.04, Math.PI / 2);
  }, { k: 2.4 });
  // fur tufts on the silhouette
  const tufts = [[-8 * Sh, -43, -1], [8 * Sh, -43, 1], [-8.4 * Hp, -25, -1], [8.4 * Hp, -25, 1], [-7.4 * Wa, -33, -1], [7.4 * Wa, -31, 1]];
  for (const [x, y, d] of tufts) if (D.tuft > 0.3 && !D.skin) {
    const len = 0.9 + D.tuft * 0.9;
    for (let k = 0; k < (D.tuft > 0.9 ? 3 : 1); k++) line(body, [[x, y + k * 0.7], [x + d * len, y + k * 0.7 - 0.5 - k * 0.2]], 2.2 - k * 0.4, () => D.fur.at(0.55 + k * 0.1));
  }
}

// ---------- the waist: a white bottom with gold strings high on the hips, the long gold-worked panel ----------
function waist(D, P) {
  const br = [[-5.6 * Hp, -26.3], [5.6 * Hp, -26.3], [1.2, -22.4], [-1.2, -22.4]];
  part(polyBox(br), (x, y) => up(pillow(polySd(br, x, y), 1, 1.2), 2.6 * Math.sqrt(Math.max(0, 1 - (x / 7) ** 2))), info => info.ly < -25.8 ? goldTone(D, info, 0.04) : linenTone(D, info, 0.02), { k: 2.2 });
  for (const s of [-1, 1]) line(body, [[s * 5.6 * Hp, -26.3], [s * 6.3 * Hp, -28.4]], 1.6, () => D.gold[2]);
  if (P.bikini) return;
  const pend = lerp(-3.5, -11, P.tear ?? P.tatter ?? 0);
  const pw = y => 1.8 + (y + 25) / 21.5 * 0.5;
  part([-3, -25.5, 3, pend + 0.5], (x, y) => {
    if (y < -25.2 || y > pend) return -1;
    if (P.tatter && y > pend - 2.6 * P.tatter * hash(Math.floor(x * 4), 7) - 0.3) return -1;
    const e = pw(y) - Math.abs(x); if (e < 0) return e;
    return 1.2 + Math.min(e, 0.5) + (D.pleats ? 0.18 * Math.abs(Math.sin(x * 3.2)) : 0) + 0.25 * Math.sin(y * 0.35);
  }, info => {
    const { lx, ly } = info, hw = pw(ly);
    if (Math.abs(Math.abs(lx) - hw) < 0.35) return D.trim === "crimson" ? ribbon(D, info) : goldTone(D, info, 0.08);
    if (ly > -7 && ly < -5.6) return D.trim === "crimson" ? ribbon(D, info) : NAVY.at(info.val * 0.7 + 0.1);
    if (ly >= -5.6 && ly < -5) return goldTone(D, info);
    if (Math.abs(lx) < hw - 0.6 && ly > -18 && ly < -8) {   // the gold work: a lattice
      const z2 = ((lx * 1.4 + ly * 0.9) % 2 + 2) % 2 - 1, z3 = ((-lx * 1.4 + ly * 0.9) % 2 + 2) % 2 - 1;
      return goldTone(D, info, Math.abs(z2) < 0.22 || Math.abs(z3) < 0.22 ? 0.25 : 0);
    }
    return linenTone(D, info, 0.02);
  }, { k: 2 });
}

// ---------- the top: the broad collar (gold, lapis, turquoise, carnelian), two fitted linen cups trimmed in gold ----------
function topWear(D, P) {
  broadCollar(D);
  if (BZ !== null) return topCupsBZ(D, P);
  let by = -38.6, cx = Math.max(2.3, Prof(-38.4) * 0.47), rx = 2.2 + Bump * 0.7, rt = 2.0 + Bump * 0.35, rb = 2.2 + Bump * 0.4;
  if (ONEB) ({ by, cx, rx, rt, rb } = ONEB.front);
  topCups(D, by, cx, rx, rt, rb, P.jig || {});
}
function broadCollar(D) {
  part([-8.5, -48.6, 8.5, -39.5], (x, y) => {
    const d = Math.hypot(x, (y + 47.6) * 1.18); if (d < 2.4 || d > 6.95 || Math.abs(x) > Prof(y) + 0.6 || y > -39.8) return -1;
    if (d > 6.2) { const k = Math.floor(Math.atan2(y + 47.6, x) * 14 / Math.PI); if ((k + 40) % 2) return -1; }
    const ring = (d - 2.4) / 0.75, f = ring - Math.floor(ring);
    return 1.8 + 0.35 * Math.sin(f * Math.PI) + 1.6 * Math.sqrt(Math.max(0, 1 - (x / 8) ** 2));
  }, info => {
    const { lx, ly } = info, d = Math.hypot(lx, (ly + 47.6) * 1.18), k = Math.floor((d - 2.4) / 0.75);
    if (d > 6.2) return goldTone(D, info, 0.1);
    const v = info.val * 0.7 + 0.08;
    switch (((k % 6) + 6) % 6) { case 0: case 4: return goldTone(D, info); case 1: return tone(LAPIS, info, 0, 0.6, 20); case 2: return goldTone(D, info, -0.04); case 3: return tone(TURQ, info, 0, 0.6, 20); default: return tone(CARN, info, 0, 0.6, 20); }
  }, { k: 2 });
}
function topCups(D, by0, cx0, rx, rt, rb, J = {}) {
  // the cleavage line between the cups
  line(body, [[0, by0 - rt * 0.9], [0, by0 + rb * 0.4]], 1.4, () => SKIN.at(0.92), 0.85);
  for (const s of [-1, 1]) {
    const by = by0 + (J[s] ? J[s][1] : 0), cx = cx0 + s * (J[s] ? J[s][0] : 0);   // round 22: each cup rides its own spring
    part([s * cx - rx - 0.5, by - rt - 0.5, s * cx + rx + 0.5, by + rb + 0.5], (x, y) => {
      if (x * s < 0.3) return -1;
      const us = (x - s * cx) / rx, v = (y - by) / (y < by ? rt : rb), d = us * us + v * v; if (d > 1) return -(Math.sqrt(d) - 1) * 2;
      return 1.9 * (ONEB ? ONEB.k : 1) * Math.sqrt(1 - d) + 3 + (D.pleats && d < 0.66 ? 0.12 * Math.abs(Math.sin((us * 0.6 + v) * 5)) : 0);
    }, info => {
      const us = (info.lx - s * cx) / rx, v = (info.ly - by) / (info.ly < by ? rt : rb), d = us * us + v * v;
      if (d > 0.68) return goldTone(D, info, v > 0.2 ? 0.12 : 0);
      return linenTone(D, info);
    }, { k: 1.8 });
    // the shadow under each cup, the strap to the collar, the underband to the side
    for (let x = s * 0.6; x * s <= cx + rx * 0.8; x += s * 0.25) { const u = (x - s * cx) / rx, yy = by + rb * Math.sqrt(Math.max(0, 1 - u * u)) + 0.3; if (u * s < 0.85) dot(body, x, yy, SKIN.at(0.85), 0.7); }
    line(body, [[s * (cx + rx * 0.35), by - rt * 0.85], [s * 2.5 * Sh + s * 0.4, -44.6]], 2, (u, sx) => Math.abs(sx) > 0.6 ? D.gold[2] : D.linen[1]);
    const sw = Prof(-37.6) + 0.15;
    part([Math.min(s * (cx + rx * 0.8), s * sw) - 0.2, by + 0.3, Math.max(s * (cx + rx * 0.8), s * sw) + 0.2, by + 1.5], (x, y) => (x * s < cx + rx * 0.8 - 0.1 || x * s > sw || Math.abs(y - by - 0.9) > 0.48) ? -1 : 1.4 + 2.5 * Math.sqrt(Math.max(0, 1 - (x / 6) ** 2)),
      info => Math.abs(info.ly - by - 0.9) > 0.3 ? goldTone(D, info, 0.1) : linenTone(D, info, 0.1), { k: 2 });
  }
  fillEll(body, 0, by0 + 0.5, 0.65, 0.75, (u, v) => u + v < -0.4 ? LAPIS[0] : u + v > 0.6 ? LAPIS[2] : LAPIS[1]);
  dot(body, -0.2, by0 + 0.2, WHITE, 0.9);
}

// ---------- the head: split down the middle, human on her right (the viewer's left), cat on her left ----------
const HX = 0, HY = -52.5;
const splitAt = y => Math.round(Math.sin(y * 1.7) * 0.6 * 2) / 2 * 0.5;
function head(D, P) {
  // the neck, skin on her right, fur on her left
  tube(body, [[0, -45.5, 1.7], [0, -49.5, 1.55]], (info) => info.lx < 0 || D.skin ? skinTone(D, info, 0.12) : furTone(D, info, -0.05, Math.PI / 2), { k: 1 });
  part([-5.6, -57.6, 6.4, -46.8], (x, y) => {
    const by = y - HY, u = x / 4.8, v = by / (by > 0 && FACE !== "r1" ? 5.2 : 4.6);
    let d = u * u + v * v;
    if (x < splitAt(y) && by > 1.6 && -x > 4.7 - (by - 1.6) * (FACE !== "r1" ? 1.3 : 1.55)) return -0.3;   // the human jaw, trimmed to a chin
    if (x > 0 && by > 1.2) d = u * u * 0.86 + v * v * 1.04;                     // the cat cheek, rounder
    if (d > 1) return -(Math.sqrt(d) - 1) * 4;
    let h = 3.4 * Math.sqrt(1 - d) + 0.5;
    if (FACE === "r1" || MOUTH === "painted") h += (MOUTH === "painted" ? 0.45 : 0.35) * Math.exp(-(((x + 0.1) / 0.6) ** 2) - (((by - 1.6) / 1.4) ** 2));   // the nose (round 1)
    if (FACE === "r1") for (const s of [-1, 1]) h -= 0.3 * Math.exp(-(((x - s * 2.5) / 1.2) ** 2) - (((by + 1.5) / 0.9) ** 2));   // the eye hollows
    if (x < 0) h += 0.3 * Math.exp(-(((x + 3) / 1) ** 2) - (((by - 0.6) / 0.9) ** 2));   // the human cheekbone
    if (x > 0) h += 0.4 * Math.exp(-(((x - 1.4) / 1.3) ** 2) - (((by - 2.1) / 0.9) ** 2));   // the whisker pad
    return h;
  }, info => {
    const { lx, ly } = info;
    if (lx < splitAt(ly)) {
      let c = skinTone(D, info, -0.02);
      const bl = Math.exp(-(((lx + 3.1) / 1.1) ** 2) - (((ly + 51.4) / 0.8) ** 2)); if (bl > 0.1) c = mixc(c, [214, 120, 104], bl * 0.28);   // a warm cheek
      return c;
    }
    const pad = Math.exp(-(((lx - 1.4) / 1.25) ** 2) - (((ly + 50.4) / 0.85) ** 2));
    return furTone(D, info, -0.2 - pad * 0.16, Math.PI / 2);
  }, { k: 2.2 });
  // the cat cheek's ruff
  for (let i = 0; i < (D.tuft > 0.9 ? 3 : 2); i++) { const a = [0.8, 1.6, 2.4][i], b = [1.2, 2.2, 3.2][i], l = [1.6, 1.2, 1.0][i]; line(body, [[HX + 4.2, HY + a], [HX + 4.2 + l, HY + b]], 1.8, () => D.fur.at(0.4)); }
  ears(D, P);
  if (FACE === "r1") face(D, P); else facePlayer(D, P);
  fringe(D, P);
}
// a one-texel line (the engine's stroke is two at its thinnest)
function pl(B, pts, col, a = 1) {
  for (let k = 0; k < pts.length - 1; k++) {
    const [ax, ay] = pts[k], [bx, by] = pts[k + 1], n = Math.max(1, Math.ceil(Math.hypot(bx - ax, by - ay) * S * 1.4));
    for (let j = 0; j <= n; j++) { const u = (k + j / n) / (pts.length - 1); B.put(PXi(ax + (bx - ax) * j / n), PYi(ay + (by - ay) * j / n), typeof col === "function" ? col(u) : col, typeof a === "function" ? a(u) : a); }
  }
}
// fill between two curves over x (top(x) above bottom(x)), for lids and lips
function between(B, x0, x1, topF, botF, col) {
  for (let X = Math.min(PXi(x0), PXi(x1)); X <= Math.max(PXi(x0), PXi(x1)); X++) { const lx = LX(X), t = topF(lx), b = botF(lx); if (b <= t) continue; for (let Y = PYi(t); Y <= PYi(b); Y++) { const c = col(lx, LY(Y), (LY(Y) - t) / (b - t)); if (c) B.put(X, Y, c); } }
}
function ears(D, P) {
  const ea = P.tell === "ear" ? (P.earK ?? 1) : 0;   // round 24: the cat ear PINS BACK - swung out flat to the side, foreshortened, its pink turned away
  for (const s of [-1, 1]) {
    const e = s > 0 ? ea : 0, tip = [s * lerp(4.8, 8.9, e), lerp(-62.4, -57.6, e)];
    const E = [[s * 1.6, lerp(-56.3, -56.9, e)], [s * lerp(5.7, 5.2, e), lerp(-54.9, -55.0, e)], tip], I = [[s * lerp(2.6, 3.0, e), -56.4], [s * lerp(4.9, 4.8, e), -55.7], [s * lerp(4.5, 7.0, e), lerp(-60.4, -57.0, e)]];
    part(polyBox(E), (x, y) => pillow(polySd(E, x, y), 1.4, 1.6), info => {
      const di = polySd(I, info.lx, info.ly);
      if (di < 0 && e < 0.5) { const c = PINK.at(0.2 + info.val * 0.4 + (info.ly > -57.4 ? 0.3 : 0)); return D.tuft > 0.3 && hash(Math.floor(info.lx * 4), Math.floor(info.ly * 4), 3) > 0.8 - D.tuft * 0.1 ? mixc(c, D.fur.at(0.3), 0.5) : c; }
      return furTone(D, info, 0.04, 0);
    }, { k: 1.4 });
    if (D.tuft > 0.9) line(body, [tip, [tip[0] + s * 0.4, tip[1] - 1.4]], 1.4, () => D.fur.at(0.4));   // a lynx tip
    if (e > 0.5) glint(front, tip[0] - 0.6, tip[1] - 0.3, 1, 5);
  }
}
function fringe(D, P) {
  // the fringe across the brow, a lock past the human cheek
  const arch = [[-4.9, -57.4], [-3.4, -58.9], [-1.2, -59.45], [1.2, -59.45], [3.4, -58.9], [4.9, -57.4]];
  const fr = D.hair === "bob" ? [...arch, [5.0, -56.3], [-5.0, -56.3]] : D.hair === "waves" ? [...arch, [4.4, -56.9], [2.6, -56.5], [-1, -56], [-4.6, -55.4]] : [...arch, [4.6, -56.4], [2, -55.6], [0, -56.4], [-2.4, -55.4], [-4.8, -55.8]];
  part(polyBox(fr), (x, y) => {
    let sd = polySd(fr, x, y);
    if (D.hair !== "bob") sd += (Math.abs(Math.sin(x * 2.1)) - 0.5) * 0.5 * clamp((y + 57.4) / 1.5, 0, 1);
    return up(pillow(sd, 1, 1.2), 3.6);
  }, info => { const ang = Math.atan2(info.lx, -(info.ly + 49)), str = Math.sin(ang * 46 + vn(ang * 8, 0, 4) * 3); let c = furTone(D, info, -0.02 + str * 0.08, Math.PI / 2); const sh = Math.exp(-(((info.ly + 58.3 + 0.03 * info.lx * info.lx) / 0.45) ** 2)) * (info.lx < 1 ? 1 : 0.4); if (sh > 0.1) c = mixc(c, D.sheen, sh * 0.45); return c; }, { k: 1.2 });
  const lock = D.hair === "bob" ? [[-5.0, -57], [-5.5, -52], [-5.3, -47.8]] : D.hair === "waves" ? [[-4.6, -56.8], [-5.8, -53], [-5.0, -50], [-5.9, -46.5]] : [[-4.6, -57], [-6.2, -52], [-5.4, -49], [-6.6, -45.5]];
  stroke(body, lock, u => (D.hair === "bob" ? 1.6 : 1.1) * (1 - u * 0.4), (u, sx) => D.fur.at(sx < -0.2 ? 0.45 : 0.75));
}

// the face, where the density is spent: a human eye under a brow, a slit cat eye, a nose, lips, fangs, whiskers
function face(D, P) {
  const B = body, ink = [30, 16, 20], amber = [[255, 214, 110], [238, 168, 52], [168, 92, 24]];
  // her right: the human eye, an almond, a heavy upper lid winged at the outer corner
  const eTop = x => -54.0 - 0.62 * Math.sqrt(Math.max(0, 1 - ((x + 2.55) / 1.4) ** 2)), eBot = x => -54.0 + 0.36 * Math.sqrt(Math.max(0, 1 - ((x + 2.55) / 1.4) ** 2));
  between(B, -3.95, -1.15, eTop, eBot, (x, y) => {
    const ir = Math.hypot(x + 2.4, y + 54.05);
    if (ir < 0.2) return [20, 10, 8];
    if (ir < 0.52) return y < -54.25 ? amber[2] : ir < 0.3 ? amber[0] : amber[1];
    return y < eTop(x) + 0.25 ? [196, 178, 170] : [246, 240, 232];
  });
  pl(B, [[-4.0, -53.95], [-3.4, -54.5], [-2.55, -54.7], [-1.7, -54.55], [-1.15, -54.1]], ink);
  pl(B, [[-3.9, -54.2], [-3.3, -54.75], [-2.55, -54.95], [-1.7, -54.8]], ink);
  pl(B, [[-4.0, -54.05], [-4.55, -54.45], [-4.75, -54.6]], ink);   // the wing
  pl(B, [[-3.6, -53.7], [-2.6, -53.55], [-1.6, -53.75]], SKIN.at(0.78), 0.7);
  dot(B, -2.6, -54.25, WHITE);
  pl(B, [[-4.3, -55.1], [-3.4, -55.5], [-2.3, -55.55], [-1.4, -55.3]], D.fur.at(0.85));   // the brow, under the band
  pl(B, [[-4.0, -55.25], [-3.0, -55.6], [-2.0, -55.55]], D.fur.at(0.85));
  // her left: the cat's eye, larger, slanted up and out, gold, the slit (seen when the band slips)
  const cTop = x => -54.2 - 0.85 * Math.sqrt(Math.max(0, 1 - ((x - 2.65) / 1.55) ** 2)) - (x - 2.65) * 0.3, cBot = x => -54.2 + 0.6 * Math.sqrt(Math.max(0, 1 - ((x - 2.65) / 1.55) ** 2)) - (x - 2.65) * 0.3;
  between(B, 1.1, 4.2, cTop, cBot, (x, y, t) => Math.abs(x - 2.6) < 0.16 && t > 0.08 && t < 0.94 ? [16, 10, 6] : t < 0.3 ? [255, 236, 140] : t < 0.75 ? [250, 196, 70] : [196, 120, 30]);
  pl(B, [[1.05, -54.0], [1.7, -54.85], [2.65, -55.25], [3.6, -55.2], [4.3, -55.0], [4.8, -55.1]], ink);
  pl(B, [[1.1, -54.1], [2.0, -53.6], [3.2, -53.75], [4.15, -54.6]], ink, 0.85);
  dot(B, 2.2, -54.7, WHITE);
  // the nose: a bridge in shade on the human side, the cat's nose leather at the tip
  pl(B, [[-0.6, -53.3], [-0.65, -52.0], [-0.5, -51.4]], SKIN.at(0.7), 0.45);
  between(B, -0.55, 0.95, x => -51.3, x => -51.3 + 0.75 * (1 - Math.abs(x - 0.2) / 0.75), (x, y, t) => t < 0.35 ? [246, 164, 184] : [212, 110, 138]);
  pl(B, [[0.2, -50.6], [0.2, -49.9]], [96, 40, 56]);
  // the lips across the human half; the cat's mouth on the other; a fang under each corner
  const lip = [[236, 156, 160], [200, 104, 116], [146, 62, 78], [96, 34, 48]];
  between(B, -2.5, 0.15, x => -49.85 + (Math.abs(x + 0.75) < 0.4 ? 0.12 : 0) + Math.max(0, -x - 1.9) * 0.4, x => -49.45, (x, y, t) => t < 0.5 ? lip[1] : lip[2]);
  between(B, -2.2, 0.0, x => -49.45, x => -49.45 + 0.55 * Math.sqrt(Math.max(0, 1 - ((x + 1.1) / 1.15) ** 2)), (x, y, t) => t < 0.4 ? lip[0] : lip[1]);
  pl(B, [[-2.55, -49.4], [-1.2, -49.45], [0.2, -49.45]], lip[3]);
  pl(B, [[0.2, -49.9], [0.25, -49.55], [0.9, -49.35], [1.7, -49.6]], ink);
  for (const fx of [-2.0, 0.45]) { between(B, fx - 0.18, fx + 0.18, x => -49.4, x => -48.55 - Math.abs(x - fx) * 1.6, (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE); }
  // whiskers from the cat's muzzle, fanning out past the cheek
  for (const [y0, sl] of [[-50.9, -0.55], [-50.35, 0], [-49.8, 0.5]]) pl(B, [[1.9, y0], [3.8, y0 + sl * 0.5], [6.6, y0 + sl * 1.3 - 0.15]], u => mixc([236, 232, 244], D.fur[1], u * 0.5), u => 0.95 - u * 0.35);
  for (const [x, y] of [[1.5, -50.6], [1.9, -50.2], [1.4, -49.9]]) dot(B, x, y, D.fur.at(0.85));   // whisker roots
}

// the face in the player's language (BodyLook's drawn eyes): the eyes carry it alone - no nose, no mouth. Each eye
// wide-set and low, a heavy lash block across its top, the iris dark under the lash and light below, a white glint on
// the inner side. The human eye on her right; the cat's on her left, gold with a slit (under the band unless it slips).
function facePlayer(D, P) {
  const B = body, lash = [22, 12, 16], EY = -52.9;
  // round 3: both eyes take the cat's angled shape (the outer corner up); each keeps its own iris and pupil
  const eye = (cx, cat) => {
    const s = cat ? 1 : -1, hw = 1.75, top = EY - 1.15, bot = EY + 0.95, tilt = -0.22;
    const tl = x => top + (x - cx) * s * tilt + 0.25 * ((x - cx) / hw) ** 2, bl = x => bot + (x - cx) * s * tilt - 0.55 * ((x - cx) / hw) ** 2;
    between(B, cx - hw, cx + hw, tl, bl, (x, y, t) => {
      const u = (x - cx) / hw;
      if (t < 0.3) return lash;                                   // the lash block
      if (!cat && Math.abs(u) > 0.8) return [244, 238, 230];      // the human eye's white at the corners
      if (cat && Math.abs(x - cx - 0.1) < 0.17 && t < 0.95) return [14, 8, 6];   // the slit
      if (!cat && Math.abs(u) < 0.22 && t < 0.62) return [26, 12, 8];           // the round pupil
      return t < 0.55 ? (cat ? [214, 150, 36] : [150, 84, 22]) : t < 0.8 ? (cat ? [250, 200, 70] : [214, 140, 40]) : (cat ? [255, 234, 140] : [244, 178, 70]);
    });
    pl(B, [[cx + s * hw - s * 0.1, tl(cx + s * hw) + 0.1], [cx + s * (hw + 0.55), tl(cx + s * hw) - 0.35]], lash);   // the flick at the outer corner
    pl(B, [[cx - s * hw * 0.55, EY - 0.45], [cx - s * hw * 0.55, EY - 0.2]], WHITE);   // the glint, on the inner side
  };
  eye(-2.75, false);
  eye(2.85, true);
  pl(B, [[-4.5, -54.75], [-3.4, -55.15], [-2.2, -55.1], [-1.5, -54.85]], D.fur.at(0.85));   // the brow, under the band's edge
  pl(B, [[-4.2, -54.9], [-3.1, -55.25], [-2.1, -55.2]], D.fur.at(0.85));
  // whiskers: the cat's one feature below the eyes, from the cheek outward
  for (const [y0, sl] of [[-51.1, -0.55], [-50.55, 0], [-50.0, 0.5]]) pl(B, [[2.3, y0], [4.0, y0 + sl * 0.5], [6.2, y0 + sl * 1.2 - 0.15]], u => mixc([214, 210, 226], D.fur[1], u * 0.6), u => 0.75 - u * 0.4);
  noseMouth(D, P);
  if (FANGS && MOUTH === "none") for (const fx of [-1.5, 0.75]) between(B, fx - 0.26, fx + 0.26, x => -49.55, x => -48.4 - Math.abs(x - fx) * 2.4, (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE);
}

// the nose and mouth (round 3: the user wants them back, mocked three ways), in the face's own tones - no black ink
function noseMouth(D, P) {
  const B = body, sh = SKIN.at(0.72), line = SKIN.at(0.92), furL = D.fur.at(0.97), fang = (fx, y0, len) => between(B, fx - 0.24, fx + 0.24, x => y0, x => y0 + len - Math.abs(x - fx) * 2.2, (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE);
  if (MOUTH === "soft") {   // 1: the player's restraint - the nose a shadow on its far side and under it, the mouth one line
    pl(B, [[-0.3, -52.4], [-0.25, -51.55]], sh, 0.75);                       // the nose's shaded side (light from the upper left)
    pl(B, [[-1.05, -51.3], [-0.6, -51.15], [-0.2, -51.3]], sh);              // under the tip
    dot(B, -0.85, -51.4, line); dot(B, -0.7, -51.7, SKIN.at(0.2), 0.8);      // a nostril, the tip's light
    pl(B, [[-1.95, -49.95], [-1.6, -49.8], [-0.6, -49.78], [0.15, -49.8]], [74, 36, 32]);
    pl(B, [[0.15, -49.8], [0.8, -49.9], [1.3, -50.1]], furL);
    pl(B, [[-1.3, -49.4], [-0.6, -49.4]], SKIN.at(0.45), 0.7);
    if (FANGS) { fang(-1.2, -49.7, 0.7); fang(0.5, -49.7, 0.7); }
  } else if (MOUTH === "feline") {   // 2: one cat nose across the split, the cat's mouth running into a human lip
    between(B, -0.6, 0.95, x => -51.7, x => -51.7 + 0.8 * (1 - Math.abs(x - 0.18) / 0.78), (x, y, t) => t < 0.35 ? [238, 160, 178] : [196, 104, 130]);
    pl(B, [[0.18, -50.9], [0.18, -50.35]], [120, 54, 70]);
    pl(B, [[0.18, -50.35], [-0.4, -50.0], [-1.2, -49.95], [-1.9, -50.15]], line);
    pl(B, [[0.18, -50.35], [0.75, -50.0], [1.4, -50.0], [1.95, -50.2]], furL);
    fillEll(B, -0.95, -49.55, 0.8, 0.28, (u, v) => v < -0.2 ? [168, 84, 92] : u < -0.3 && v < 0.3 ? [214, 132, 132] : [190, 104, 110]);
    if (FANGS) { fang(-0.5, -49.9, 0.75); fang(0.85, -49.9, 0.75); }
  } else if (MOUTH === "mix") {   // round 4 (the user's mix): Feline's nose, Painted's mouth CENTRED ON THE SPLIT - its human half
    // in lips on her human side, its cat half a lip line on the fur; one fang, on the cat half only (FANG its length)
    const mx = 0.05;
    between(B, -0.62, 0.86, x => -51.7, x => -51.7 + 0.8 * (1 - Math.abs(x - 0.12) / 0.74), (x, y, t) => t < 0.35 ? [238, 160, 178] : [196, 104, 130]);
    pl(B, [[0.12, -50.9], [mx, -50.25]], [120, 54, 70]);   // the philtrum, down to the mouth's centre
    const sk = P.tell === "smirk" ? (P.smirkK ?? 1) : 0, lift = x => sk * 0.75 * sm((mx - 0.35 - x) / 0.95);   // round 24: the SMIRK - her human corner lifts
    const upT = x => { const ax = Math.abs(x - mx); return -50.18 + 0.12 * Math.exp(-((ax / 0.16) ** 2)) - 0.06 * Math.exp(-(((ax - 0.36) / 0.18) ** 2)) + Math.max(0, ax - 0.85) * 0.55 - lift(x); };
    const loB = x => -49.85 + 0.48 * Math.sqrt(Math.max(0, 1 - ((x - mx) / 1.12) ** 2)) - lift(x) * 0.8;
    between(B, mx - 1.3, mx, upT, x => -49.85 - lift(x), (x, y, t) => t < 0.5 ? [160, 76, 86] : [132, 58, 70]);          // the human upper lip, half the bow
    between(B, mx - 1.12, mx, x => -49.85 - lift(x), loB, (x, y, t) => x < mx - 0.45 && x > mx - 0.85 && t < 0.45 ? [226, 150, 148] : t < 0.55 ? [194, 112, 116] : [160, 80, 92]);   // the human lower lip
    pl(B, [[mx - 1.35, -49.8 - lift(mx - 1.35)], [mx - 0.5, -49.86 - lift(mx - 0.5)], [mx, -49.85]], [92, 36, 48]);
    if (sk > 0.5) {   // the long fang under the lifted corner, a crease in her cheek, the glint on its tip
      const fx = mx - 0.85, top = -49.85 - lift(fx) + 0.1, len = 1.35 * sk;
      between(B, fx - 0.26, fx + 0.26, x => top, x => top + len - Math.abs(x - fx) * 2.6, (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE);
      pl(B, [[mx - 1.55, -50.75], [mx - 1.75, -50.2]], SKIN.at(0.7), 0.7);
      glint(front, fx - 0.55, top + len + 0.15, 1, 3);
    }
    pl(B, [[mx + 0.15, -50.1], [mx + 0.6, -50.05], [mx + 1.05, -50.13], [mx + 1.3, -50.35]], D.fur.at(0.38), 0.75);   // the whisker pad's light above the cat's lip
    pl(B, [[mx, -49.85], [mx + 0.55, -49.8], [mx + 1.0, -49.88], [mx + 1.35, -50.12]], [10, 8, 14]);   // the cat half: a lip line on the fur
    pl(B, [[mx + 0.2, -49.5], [mx + 0.85, -49.55]], D.fur.at(0.42), 0.8);                       // the cat's lower lip, a light on the fur
    if (FANGS) { const fx = mx + 0.6, w = FANG < 0.6 ? 0.18 : 0.24; between(B, fx - w, fx + w, x => -49.8, x => -49.8 + FANG - Math.abs(x - fx) * (FANG < 0.6 ? 2.6 : 2.2), (x, y, t) => t > 0.65 ? [226, 218, 206] : WHITE); }
  } else if (MOUTH === "painted") {   // 3: a human nose with volume and full, shaped lips; the cat's leather and mouth line on the fur side
    pl(B, [[-0.75, -53.2], [-0.8, -51.9]], SKIN.at(0.12), 0.55);   // the bridge's lit edge
    between(B, -0.95, 0.15, x => -51.45, x => -51.05, (x, y, t) => x < -0.5 && t < 0.5 ? SKIN.at(0.18) : SKIN.at(0.76));   // the tip and its shadow
    dot(B, -0.7, -51.15, line); dot(B, -0.05, -51.15, line);
    between(B, 0.3, 0.95, x => -51.55, x => -51.55 + 0.45 * (1 - Math.abs(x - 0.62) / 0.33), () => [150, 80, 100]);   // the cat's leather, on her fur side
    const lipT = x => -50.15 + (Math.abs(x + 0.95) < 0.22 ? 0.12 : 0) + Math.max(0, -x - 1.6) * 0.35;
    between(B, -1.95, -0.05, lipT, x => -49.85, (x, y, t) => t < 0.5 ? [160, 76, 86] : [132, 58, 70]);          // the upper lip, its bow
    between(B, -1.75, -0.2, x => -49.85, x => -49.85 + 0.5 * Math.sqrt(Math.max(0, 1 - ((x + 0.97) / 0.8) ** 2)),
      (x, y, t) => x < -1.1 && x > -1.5 && t < 0.45 ? [226, 150, 148] : t < 0.55 ? [194, 112, 116] : [160, 80, 92]);   // the fuller lower lip, a highlight
    pl(B, [[-2.0, -49.82], [-1.0, -49.86], [0.15, -49.84]], [92, 36, 48]);
    pl(B, [[0.15, -49.84], [0.8, -49.95], [1.35, -50.2]], furL);
    if (FANGS) { fang(-1.6, -49.8, 0.7); fang(0.35, -49.8, 0.7); }
  }
}

// ---------- arms: the dark spiked plate, layered pauldrons; her right hand deals, her left winds up the Bluff ----------
function arms(D, P) {
  const ly = -28.5, hp = sm(P.hand || 0), rz = sm(P.raise || 0);
  const handR = [lerp(-8.6 * Wa, -6.4, hp), lerp(ly, -56.2, hp)];
  const handL = [lerp(8.6 * Wa, 7.6, rz), lerp(ly - 1, -57.5, rz)];
  if (P.asw) { handR[1] += P.asw[0] * 0.8 * (1 - hp); handL[1] += P.asw[1] * 0.8 * (1 - rz); }   // round 42: walking toward us, each hand swings out and back
  arm(D, P, -1, [-7.4 * Sh, -43.5], handR, { holding: hp < 0.2 });
  arm(D, P, 1, [7.4 * Sh, -43.5], handL, { claws: P.claws || 0, raised: rz });
  // the card in flight from hand to hand (dealing)
  if (!P.hand && !P.raise && !P.fall) card(D, lerp(-7.5, 8.2, 0.45), ly - 2 - Math.sin(0.45 * Math.PI) * 4.5, true, 0.4);
}
function arm(D, P, side, sh, hand, o) {
  const el = ik(sh, hand, 8, 7.6), z = side;
  const T = [[sh[0], sh[1], 2.0 * Limb], [lerp(sh[0], el[0], 0.5), lerp(sh[1], el[1], 0.5), 1.8 * Limb], [el[0], el[1], 1.45 * Limb], [lerp(el[0], hand[0], 0.5), lerp(el[1], hand[1], 0.5), 1.3 * Limb], [hand[0], hand[1], 1.05 * Limb]];
  tube(body, T, info => D.skin ? skinTone(D, info, 0.04) : furTone(D, info, 0.02, 0), { k: 1 });
  const armOff = off(P, side < 0 ? "armR" : "armL");   // round 19: the arm's plate broken off whole
  // the plate: an upper cannon and a vambrace, banded lames with dark joins
  const seg = (a, b, r0, r1, n) => {
    tube(body, [[a[0], a[1], r0], [b[0], b[1], r1]], (info, q) => {
      const s = q.s / Math.hypot(b[0] - a[0], b[1] - a[1]);
      let c = plateTone(D, info, 0);
      if (((s * n) % 1) > 0.88) c = D.plate.at(0.97);
      if (D.plateTrim === "gold" && ((s * n) % 1) < 0.1 && Math.abs(q.v) > 0.2) c = goldTone(D, info, 0.15);
      if (D.plateTrim === "suits" && Math.abs(q.v) < 0.3 && Math.abs(((s * n) % 1) - 0.45) < 0.12) c = goldTone(D, info, 0.05);
      if (D.plateTrim === "rivets" && Math.abs(Math.abs(q.v) - 0.62) < 0.13 && Math.abs(((s * n) % 1) - 0.45) < 0.08) c = D.plate.at(0.15);
      return c;
    }, { k: 1 });
  };
  if (!armOff) { seg(sh, lerp2(sh, el, 0.92), 2.1, 1.75, 4); seg(lerp2(el, hand, 0.08), lerp2(el, hand, 0.86), 1.75, 1.4, 4); }
  if (!armOff && (D.outfit === "mail" || D.outfit === "drape")) {   // ref 1's gauntlet: a flared cuff over the wrist
    const c0 = lerp2(el, hand, 0.6), c1 = lerp2(el, hand, 0.88);
    tube(body, [[c0[0], c0[1], 1.5], [c1[0], c1[1], 1.85]], (info, q) => Math.abs(q.v) > 0.8 || q.s > Math.hypot(c1[0] - c0[0], c1[1] - c0[1]) - 0.35 ? trimTone(D, info) : plateTone(D, info, -0.04), { k: 1 });
  }
  // the elbow cop
  if (!armOff) fillEll(body, el[0], el[1], 1.15, 1.15, (u, v) => D.plate.at(clamp(0.35 + (u + v) * 0.3 - (u * u + v * v < 0.15 ? 0.25 : 0), 0, 1)));
  // the hand: a fur mitt, the fingers a row of pads; claws out for the Bluff
  const up = o.raised > 0.5;
  const plated = D.accurate && !armOff, handC = plated ? D.plate : D.skin ? SKIN : D.fur;   // ref 3: plated gauntlet hands
  fillEll(body, hand[0], hand[1], 1.35, 1.4, (u, v) => handC.at(clamp(0.45 + (u + v) * 0.25 - (plated && u + v < -0.9 ? 0.35 : 0), 0, 1)));
  for (let k = -1; k <= 1; k++) dot(body, hand[0] + k * 0.6, hand[1] + (up ? -1.0 : 1.0), handC.at(plated ? 0.95 : 0.2));
  const clawK = o.claws || (D.tuft > 0.9 ? 0.35 : 0);
  if (clawK > 0) for (let k = -1; k <= 1; k++) {
    const dy = up ? -1 : 1, x0 = hand[0] + k * 0.7, y0 = hand[1] + dy * 0.9;
    line(front, [[x0, y0], [x0 + k * 0.35, y0 + dy * 2.6 * clawK], [x0 + k * 0.35 + 0.35, y0 + dy * 3.1 * clawK]], 1.4, u => u > 0.55 ? WHITE : [220, 206, 196]);
  }
  if (!off(P, side < 0 ? "plR" : "plL")) pauldron(D, P, side);
  if (D.plateTrim === "suits") { const m = lerp2(el, hand, 0.45); pip(front, side < 0 ? "spade" : "heart", side * (7.4 * Sh + 0.4), -44.6, 0.75, D); pip(front, side < 0 ? "club" : "diamond", m[0], m[1], 0.6, D); }
  // the deck in her right hand: three cards fanned
  if (o.holding) for (let i = 0; i < 3; i++) card(D, hand[0] + i * 0.7 - 0.6, hand[1] - 1.8 - i * 0.4, false, 0);
  if (side > 0 && P.tell === "sleeve") { const wx = lerp(el[0], hand[0], 0.72) + 1.4, wy = lerp(el[1], hand[1], 0.72) - 0.6; card(D, wx, wy, true, 0); glint(front, wx + 0.6, wy - 1.2, 1, 4); }
}
function pauldron(D, P, s) {
  const tat = P.tatter || 0;
  if (D.accurate) { bigPauldron(D, P, s); return; }
  for (let k = 2; k >= 0; k--) {
    const cx = s * (7.4 * Sh + 0.2 + k * 0.35), cy = -44.2 + k * 1.35, rx = 2.75 - k * 0.15, ry = 1.75;
    part([cx - rx - 0.3, cy - ry - 0.3, cx + rx + 0.3, cy + ry * 0.6 + 0.3], (x, y) => {
      const u = (x - cx) / rx, v = (y - cy) / ry, d = Math.hypot(u, v); if (y > cy + ry * 0.55) return -1;
      return d > 1 ? -(d - 1) * 2 : 1.6 * Math.sqrt(1 - d * d) + 4.5 - k * 0.4;
    }, info => {
      const v = (info.ly - cy) / ry;
      if (v > 0.38) return D.plateTrim === "gold" ? goldTone(D, info, 0.15) : D.plate.at(0.95);
      return plateTone(D, info, 0);
    }, { k: 1.6 });
  }
  const spikes = tat > 0.75 ? (s < 0 ? 1 : 0) : tat > 0.4 ? 1 : 2;
  if (!D.noSpikes) for (let k = 0; k < 2; k++) {
    const dx = k === 0 ? 1.2 : 2.6, dy = k === 0 ? 0 : 1.4, len = D.plateTrim === "rivets" ? 3.2 : 2.6;
    const a = [s * (7.4 * Sh + dx), -45 + dy];
    if (k >= spikes) { tube(body, [[a[0], a[1], 0.55], [a[0] + s * 0.5, a[1] - 0.6, 0.45]], info => plateTone(D, info, 0.2)); continue; }   // broken off
    const b = [a[0] + s * len * 0.66, a[1] - len], c2 = D.plateTrim === "rivets" ? [b[0] + s * 0.7, b[1] + 0.2] : b;
    tube(body, [[a[0], a[1], 0.6], [lerp(a[0], b[0], 0.6), lerp(a[1], b[1], 0.6), 0.32], [c2[0], c2[1], 0.06]], info => D.plateTrim === "gold" && info.ly < b[1] + 0.6 ? goldTone(D, info) : plateTone(D, info, -0.05), { k: 1 });
  }
}
// a card suit in gold, for the House
function pip(B, kind, cx, cy, r, D) {
  const col = (u, v) => mixc(D.gold.at(0.25 + (u + v) * 0.2), WHITE, u + v < -0.9 ? 0.4 : 0);
  for (let Y = PYi(cy - r * 1.3); Y <= PYi(cy + r * 1.3); Y++) for (let X = Math.min(PXi(cx - r * 1.2), PXi(cx + r * 1.2)); X <= Math.max(PXi(cx - r * 1.2), PXi(cx + r * 1.2)); X++) {
    const u = (LX(X) - cx) / r, v = (LY(Y) - cy) / r; let ins = false;
    const heart = (u, v) => Math.hypot(Math.abs(u) - 0.42, v + 0.25) < 0.48 || (v >= -0.25 && Math.abs(u) < 0.9 - (v + 0.25) * 0.85 && v < 0.85);
    if (kind === "heart") ins = heart(u, v);
    else if (kind === "spade") ins = heart(u, -v + 0.2) || (Math.abs(u) < 0.14 + (v - 0.5) * 0.4 && v > 0.5 && v < 1.05);
    else if (kind === "diamond") ins = Math.abs(u) / 0.75 + Math.abs(v) < 1;
    else ins = Math.hypot(u, v + 0.42) < 0.36 || Math.hypot(u - 0.42, v + 0.05) < 0.36 || Math.hypot(u + 0.42, v + 0.05) < 0.36 || (Math.abs(u) < 0.12 + (v - 0.2) * 0.4 && v > 0.1 && v < 1.0);
    if (ins) B.put(X, Y, col(u, v));
  }
}
// a tarot card: the cat-and-moon back (violet, gold rim), or its face
let NOCARD = false;   // round 26: the deck hidden (her hands under the cape, seen from behind)
function card(D, cx, cy, faceUp, tilt) {
  if (NOCARD) return;
  const w = 1.05, h = 1.55, ca = Math.cos(tilt), sa = Math.sin(tilt);
  for (let y = Math.floor(PY(cy - 2)); y <= PY(cy + 2); y++) for (let x = Math.floor(Math.min(PX(cx - 2), PX(cx + 2))); x <= Math.max(PX(cx - 2), PX(cx + 2)); x++) {
    const dx = LX(x) - cx, dy = LY(y) - cy, u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
    if (Math.abs(u) > w || Math.abs(v) > h) continue;
    const rim = Math.abs(u) > w - 0.28 || Math.abs(v) > h - 0.28;
    let c = faceUp ? (rim ? CARDF[2] : CARDF[0]) : (rim ? D.gold[2] : VIOL[1]);
    if (!faceUp && !rim && Math.hypot(u, v + 0.25) < 0.42 && Math.hypot(u + 0.18, v + 0.33) > 0.36) c = D.gold[1];   // the moon
    if (faceUp && !rim && Math.hypot(u, v) < 0.35) c = CRIM[2];
    front.put(x, y, c);
  }
}

// ---------- the band over the cat eye (it slips for a tell, falls at the enrage); the two-faced mask worn as a crown ----------
function band(D, P) {
  if (P.fall) return;
  const slip = P.slip || 0, sh = x => slip * (FACE === "r1" ? 4.4 * clamp((x + 3.8) / 10.4, 0, 1) : 3.4 * sm((x + 2.4) / 5.2));   // it slips down off the cat eye, pivoting at her human brow
  const x0 = 6.5, y0 = FACE === "r1" ? -52.2 : -50.5, x1 = -6.5, y1 = FACE === "r1" ? -59.2 : -59.0, BW = FACE === "r1" ? 1.3 : 1.45;
  // round 2: the band follows the head, flat across the cat eye and rising over the bridge to the human temple
  const yc = x => (FACE === "r1" ? lerp(y0, y1, (x - x0) / (x1 - x0)) : -53.1 - 0.07 * (x - 2.8) - 0.43 * Math.pow(Math.max(0, 1.2 - x), 1.2)) + sh(x);
  part([-7.2, -60.5, 8.5, -48], (x, y) => {
    if (x < -6.9 || x > 7.2) return -1;
    const d = Math.abs(y - yc(x)); if (d > BW) return -(d - BW) * 2;
    return 6 + 0.5 * Math.cos(d / BW * Math.PI / 2) + (D.satin ? 0.15 * Math.sin(x * 1.6) : 0) + 1.6 * Math.sqrt(Math.max(0, 1 - (x / 7.4) ** 2));
  }, info => {
    let c = tone(CRIM, info, 0.02, D.satin ? 0.7 : 0.3, D.satin ? 14 : 10, [255, 220, 220]);
    if (D.plateTrim === "suits" && Math.abs(Math.abs(info.ly - yc(info.lx)) - 0.98) < 0.18) c = D.gold[1];
    if (D.rough && hash(Math.floor(info.lx * 4), Math.floor(info.ly * 4), 41) > 0.9) c = mixc(c, CRIM.at(0.8), 0.5);
    return c;
  }, { k: 1.6 });
  // the knot at her cat-side temple, two tails hanging
  const kx = 6.8, ky = (FACE === "r1" ? -51.5 : -53.0) + sh(6.8);
  fillEll(body, kx, ky, 1.15, 0.95, (u, v) => CRIM.at(clamp(0.3 + (u + v) * 0.3, 0, 1)));
  for (let j = 0; j < 2; j++) {
    const tp = []; for (let i = 0; i <= 7; i++) tp.push([kx + 0.6 + i * 0.5 + j * 0.7, ky + 0.8 + i * 1.05 + Math.sin(P.t * 3 + i * 0.7 + j * 1.6) * i * 0.18 + j * 0.5]);
    stroke(body, tp, u => lerp(1.6, 1.0, u), (u, sx) => CRIM.at(u > 0.86 ? 0.8 : sx > 0 ? 0.55 : 0.3));
    if (D.plateTrim === "suits") dot(body, tp[7][0], tp[7][1] + 0.6, D.gold[1]);
  }
}
function bandFloor(D, P) {
  const pts = []; for (let i = 0; i <= 12; i++) pts.push([-6 + i * 1.1, -0.2 + Math.sin(i * 1.3) * 0.45]);
  stroke(front, pts, 1.3, (u, sx, sy) => CRIM.at(sy < -0.3 ? 0.25 : 0.55));
  stroke(front, [[6.6, 0], [8.4, 0.5], [10, 0.2]], 0.9, () => CRIM.at(0.5));
}
function mask(D, P) {
  const cx = 0, cy = -60.6, size = 2.55, swap = P.tell === "mask" ? -1 : 1;
  part([cx - size - 0.3, cy - size - 0.3, cx + size + 0.3, cy + size + 0.3], (x, y) => {
    const u = (x - cx) / size, v = (y - cy) / size, d = u * u + v * v * 1.1; if (d > 1) return -(Math.sqrt(d) - 1) * 3;
    let h = 1.4 * Math.sqrt(1 - d) + 7;
    for (const s of [-1, 1]) h -= 0.6 * Math.exp(-(((Math.abs(u) - 0.45) / 0.18) ** 2) - (((v + 0.2) / 0.12) ** 2)) * (s > 0 ? 1 : 0);
    return h;
  }, info => {
    const u = (info.lx - cx) / size * swap, v = (info.ly - cy) / size, L2 = u < 0;
    if ((Math.abs(u) - 0.45) ** 2 / 0.03 + (v + 0.2) ** 2 / 0.012 < 1) return OUT;   // the eye holes
    if (Math.abs(u) < 0.07) return D.gold[2];
    if (L2 && u < -0.12 && u > -0.8 && Math.abs(v - (0.55 - 1.5 * (u + 0.45) ** 2)) < 0.09) return D.gold[3];   // the smile
    if (!L2 && u > 0.12 && u < 0.8 && Math.abs(v - (0.42 + 1.5 * (u - 0.45) ** 2)) < 0.09) return [160, 156, 176];   // the frown
    if (!L2 && (u - 0.52) ** 2 / 0.008 + (v - 0.12) ** 2 / 0.02 < 1) return [154, 208, 255];   // the tear
    if (D.mask === "porcelain") return L2 ? tone(ramp("ffffff", "f4f0ec", "d8d0cc", "9a9090"), info, 0, 0.8, 20) : tone(ramp("6a6478", "2c2838", "16141e", "08070c"), info, 0, 1, 30);
    if (D.mask === "cracked") { const cr = Math.abs(vn(info.lx * 2, info.ly * 2, 5) - 0.5) < 0.04; if (cr) return OUT; }
    return L2 ? goldTone(D, info) : tone(D.plate, info, 0.1, 0.9, 26);
  }, { k: 1.4 });
  for (const s of [-1, 1]) line(body, [[s * 2.2, -59], [s * 3.6, -57.6]], 1.4, () => CRIM.at(0.5));   // the ties into her hair
  if (swap < 0) glint(front, cx + 1.6, cy - 1.7, 1, 5);
}

// ---------- the enrage breaks the plate: holes through to the fur, chipped edges ----------
function tatter(D, P) {
  // mark plate texels by colour distance to the plate ramp, then break them
  const isPlate = i => { const r = body.c[i * 3], g = body.c[i * 3 + 1], b = body.c[i * 3 + 2]; for (let v = 0; v <= 1; v += 0.1) { const p = D.plate.at(v); if (Math.abs(p[0] - r) + Math.abs(p[1] - g) + Math.abs(p[2] - b) < 14) return true; } return false; };
  for (let i = 0; i < NPX; i++) {
    if (body.a[i] < 0.5 || !isPlate(i)) continue;
    const x = i % W, y = i / W | 0, h2 = vn(x * 0.09, y * 0.09, 13), h = hash(x >> 1, y >> 1, 13);
    if (h2 > 1 - P.tatter * 0.42 || h > 1 - P.tatter * 0.05) { const c = D.fur.at(0.7); body.c[i * 3] = c[0]; body.c[i * 3 + 1] = c[1]; body.c[i * 3 + 2] = c[2]; }
    else if (h2 > 1 - P.tatter * 0.5) { const c = D.plate.at(0.98); body.c[i * 3] = c[0]; body.c[i * 3 + 1] = c[1]; body.c[i * 3 + 2] = c[2]; }
  }
}
