// ---------- round 42: the walk (never mocked before). P.walk = the cycle's phase 0..1 (two steps); P.gait = a WALKS key.
// Each foot runs a path under the hip: planted on the floor and sliding back at the ground's speed (stance), then lifted
// and swung forward (swing). The knee is solved from hip to ankle, bending forward. The hip drops as far as the planted
// feet need it to, so she bobs on her own legs; P.bob (body units, down) shifts the whole picture and the feet are drawn
// back up by it, so they stay on the floor. Standing (no P.walk) nothing here runs: the signed-off views are unchanged. ----------
const WALKS = {
  // the catwalk: short placed steps, the feet landing on one line, the hips swinging over the planted foot, upright
  // round 43 ("the side walk looks completely different from the head on"): face on she glides, so in profile too - the legs
  // near straight, the foot skimming low and set down flat off a pointed toe, a small peel; the tail sways with her steps
  strut: { L: 13, beta: 0.6, lift: 1.0, reach: 0.997, cross: 0.85, sway: 1.15, arm: 1.5, toe: 0.2, heel: -0.08, tail: 0.16 },
  // the cat's prowl: longer reaching steps on soft knees, lower, the feet on two lines, the shoulders rolling
  prowl: { L: 17, beta: 0.62, lift: 2.8, reach: 0.93, cross: 0.1, sway: 0.45, arm: 2.6, toe: 0.55, heel: -0.25, tail: 0.2 },
};
const LTH = 11.0, LSH = 10.9, ANKY = -2.4, WHIPX = 0.4, TOEL = 3.4;
// the knee: the two-bone solution that bends forward (+x, the way she faces in profile)
function ikFwd(a, b, l1, l2) {
  let dx = b[0] - a[0], dy = b[1] - a[1], m = Math.hypot(dx, dy); const reach = l1 + l2 - 0.01;
  if (m > reach) { b = [a[0] + dx / m * reach, a[1] + dy / m * reach]; dx = b[0] - a[0]; dy = b[1] - a[1]; m = reach; }
  const ca = (l1 * l1 + m * m - l2 * l2) / (2 * l1 * m), bs = Math.atan2(dy, dx), o = Math.acos(clamp(ca, -1, 1));
  const e1 = [a[0] + Math.cos(bs + o) * l1, a[1] + Math.sin(bs + o) * l1], e2 = [a[0] + Math.cos(bs - o) * l1, a[1] + Math.sin(bs - o) * l1];
  return [e1[0] > e2[0] ? e1 : e2, b];
}
// one foot at phase f: dx from under the hip (+ forward), lift off the floor, tilt (+ heel up), planted or not
function footPath(W, f) {
  f = ((f % 1) + 1) % 1;
  if (f < W.beta) {
    const u = f / W.beta; let tilt = 0;
    if (u < 0.15) tilt = W.heel * (1 - u / 0.15);                  // the heel strikes, the toe still up
    if (u > 0.72) tilt = W.toe * sm((u - 0.72) / 0.28);            // the heel peels up, the toe stays down
    return { dx: W.L * W.beta * (1 - 2 * u), lift: 0, tilt, stance: true };   // planted: back at the ground's speed (2L a cycle)
  }
  const u = (f - W.beta) / (1 - W.beta);
  return { dx: W.L * W.beta * (2 * sm(u) - 1), lift: W.lift * Math.sin(Math.PI * u), tilt: lerp(W.toe, W.heel, sm(u)), stance: false };
}
// the ankle in the world (y down, the floor's ankle height ANKY): a lifted heel pivots on the toe
const ankleOf = (F) => {
  const heel = F.tilt > 0 ? F.tilt : 0;
  return [F.dx - TOEL * (1 - Math.cos(heel)) * (F.stance ? 1 : 0.5), ANKY - F.lift - TOEL * Math.sin(heel) * (F.stance ? 1 : 0.5)];
};
const rotPt = (p, c, a) => { const dx = p[0] - c[0], dy = p[1] - c[1]; return [c[0] + dx * Math.cos(a) - dy * Math.sin(a), c[1] + dx * Math.sin(a) + dy * Math.cos(a)]; };
// the foot's polygon (drawn at the walking ankle's x, the standing floor height) lifted to the ankle and turned by the tilt
const footXf = (fp, W2) => W2 ? fp.map(p => rotPt([p[0], p[1] - ANKY + W2.ay], [W2.ax - 0.1, W2.ay], W2.tilt)) : fp;

function walkPose(P, view) {
  const W = WALKS[P.gait || "strut"], ph = P.walk;
  const F = [footPath(W, ph), footPath(W, ph + 0.5)];   // [0] her right leg, [1] her left
  const R = W.reach * (LTH + LSH);
  let hipY = -99;
  for (const f of F) { const a = ankleOf(f); if (f.stance || f.tilt > 0 && a[1] > ANKY - 1) hipY = Math.max(hipY, a[1] - Math.sqrt(Math.max(0, R * R - (a[0]) ** 2))); }
  const bob = hipY + 24.2; P.bob = bob;                      // down, in body units
  P.asw = [-F[0].dx / (W.L * W.beta), -F[1].dx / (W.L * W.beta)];       // each arm swings against its own side's leg
  P.walkW = W;
  if (view === "right" || view === "left") {
    P.wl = F.map(f => {
      const a = ankleOf(f), ax = WHIPX + a[0], ay = a[1] - bob;   // the figure's coordinates: hip fixed at -24.2
      const [k, A] = ikFwd([WHIPX, -24.2], [ax, ay], LTH, LSH);
      const th = Math.atan2(k[0] - WHIPX, k[1] + 24.2), sh = Math.atan2(A[0] - k[0], A[1] - k[1]);
      return { hx: WHIPX, kx: k[0], ky: k[1], ax: A[0] + 0.1, ay: A[1], tilt: f.tilt, th, sh };
    });
    return;
  }
  // face on (walking toward us) and from behind (away): in the top-down view, ahead of her body is down the screen face on
  // and up it from behind; the hips swing over the planted foot; strut lands the feet on one line
  const persp = view === "front" ? 0.4 : -0.4, sd = [-1, 1];   // a planted foot moves with the floor (0.4 of it: more stretches the shin)
  const hipX = -W.sway * Math.cos(2 * Math.PI * (ph - 0.3));
  P.hipX = hipX;
  P.hip = [[-3.9 * Hp + hipX, -24], [3.9 * Hp + hipX, -24]];
  P.foot = F.map((f, i) => [sd[i] * lerp(2.9, 0.7, W.cross) * Hp + hipX * 0.25, -1 - bob - f.lift - (f.tilt > 0 ? 0.6 * f.tilt : 0) + persp * f.dx]);
  P.knee = F.map((f, i) => [lerp(P.hip[i][0], P.foot[i][0], 0.55) + sd[i] * 0.3, -13.1 - bob * 0.5 - f.lift * 0.45 + persp * f.dx * 0.55]);
}

// the profile leg's tube for a walking leg (the standing tube's six points, laid along the turned thigh and shin)
function sideChain(Wk) {
  const H = [Wk.hx, -24.2], K = [Wk.kx, Wk.ky], A = [Wk.ax - 0.1, Wk.ay];
  const nT = [Math.cos(Wk.th), -Math.sin(Wk.th)], nS = [Math.cos(Wk.sh), -Math.sin(Wk.sh)];   // forward across each bone
  const at = (a, b, t, n, o) => [lerp(a[0], b[0], t) + n[0] * o, lerp(a[1], b[1], t) + n[1] * o];
  return [[H[0], H[1], 3.6 * Limb], [...at(H, K, 0.45, nT, 0.4), 2.4 * Limb], [K[0] + nS[0] * 0.1, K[1] + nS[1] * 0.1, 1.6 * Limb], [...at(K, A, 0.278, nS, -0.25), 1.85 * Limb], [...at(K, A, 0.713, nS, 0.1), 1.2 * Limb], [A[0], A[1], 0.85 * Limb]];
}
// a strap round the walking thigh at standing height y0, square across the bone: [left end, right end, centre]
function thighBand(Wk, y0) {
  const t = clamp((y0 + 24.2) / (Wk.ky + 24.2), 0, 1), c = [lerp(Wk.hx, Wk.kx, t), lerp(-24.2, Wk.ky, t)], w = 2.4 * Limb + 0.2;
  const ax = [Math.cos(Wk.th), -Math.sin(Wk.th)];
  return [[c[0] - ax[0] * w, c[1] - ax[1] * w], [c[0] + ax[0] * w, c[1] + ax[1] * w], c];
}
// the knee cop turned with the knee (half the bend)
const copXf = (poly, Wk) => Wk ? poly.map(p => rotPt(p, [Wk.kx, Wk.ky], -(Wk.th + Wk.sh) / 2)) : poly;
