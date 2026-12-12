// ---------- round 22: the bust follows her movement on a spring ----------
// Each breast is a damped spring hung from the chest: the body's acceleration drives it, it lags, overshoots and settles.
// f: its frequency (Hz), z: damping (0 = rings forever, 1 = no overshoot), g: how far it is thrown. The two sides differ by
// a few percent so they never move as one block.
const JIG = { soft: { f: 4.4, z: 0.42, g: 0.5 }, medium: { f: 3.2, z: 0.26, g: 0.6 }, bouncy: { f: 2.5, z: 0.15, g: 0.85 } };
const JLOOP = 2.6, JFPS = 15, JNF = Math.round(JLOOP * JFPS), JDT = 1 / 480;
// her movement in the mock (units; y down): a walk, a dash that stops hard, the lash, a walk back
function jigVel(t) {
  if (t < 0.8) return [0, 0];
  if (t < 1.02) { const u = (t - 0.8) / 0.22, v = 34 * Math.min(1, u / 0.25, (1 - u) / 0.12); return [Math.max(0, v), 0]; }
  if (t < 1.6) return [0, 0];
  return [-(34 * 0.22 * (1 - 0.25 / 2 - 0.12 / 2)) / (JLOOP - 1.6), 0];   // back at a walk to where she started
}
function jigBob(t) {
  if (t < 0.8) return -0.45 * Math.abs(Math.sin(Math.PI * t / 0.4));                     // footfalls
  if (t >= 1.12 && t < 1.42) { const u = (t - 1.12) / 0.3; return u < 0.25 ? 0.35 * Math.sin(Math.PI * u / 0.25) : -1.0 * Math.sin(Math.PI * (u - 0.25) / 0.75); }   // the lash: a dip, then up onto her toes
  if (t >= 1.6) return -0.3 * Math.abs(Math.sin(Math.PI * (t - 1.6) / 0.5));
  return 0;
}
const jigPhase = t => t < 0.8 ? "WALK" : t < 1.1 ? "DASH · STOP" : t < 1.6 ? "THE LASH" : "WALK BACK";
function jigFrames(kind) {   // per frame: { x, y, t, phase, jig: { -1: [dx, dy, squash], 1: [...] } }
  const K = JIG[kind], N = Math.round(JLOOP / JDT);
  const X = new Float64Array(N + 1), Y = new Float64Array(N + 1);
  for (let i = 1; i <= N; i++) { const t = i * JDT; X[i] = X[i - 1] + jigVel(t)[0] * JDT; Y[i] = jigBob(t); }
  const acc = (A, i) => { const a = A[(i + 1) % N], b = A[i % N], c = A[(i - 1 + N) % N]; return (a - 2 * b + c) / (JDT * JDT); };
  const st = { "-1": [0, 0, 0, 0], "1": [0, 0, 0, 0] }, out = [];
  for (let lap = 0; lap < 3; lap++) for (let i = 0; i < N; i++) {
    const ax = acc(X, i + 1), ay = acc(Y, i + 1);
    for (const s of [-1, 1]) {
      const w = 2 * Math.PI * K.f * (1 + s * 0.05), q = st[s];   // q: ox, vx, oy, vy
      q[1] += (-w * w * q[0] - 2 * K.z * w * q[1] - K.g * 0.55 * ax) * JDT; q[0] += q[1] * JDT;
      q[3] += (-w * w * q[2] - 2 * K.z * w * q[3] - K.g * ay) * JDT; q[2] += q[3] * JDT;
      q[0] = Math.max(-0.45, Math.min(0.45, q[0])); q[2] = Math.max(-0.95, Math.min(0.95, q[2]));
    }
    if (lap === 2 && i % Math.round(1 / (JFPS * JDT)) === 0 && out.length < JNF) {
      const t = i * JDT, jig = {};
      for (const s of [-1, 1]) jig[s] = [st[s][0], st[s][2], st[s][2] * 0.12];
      out.push({ x: X[i] - 3.5, y: Y[i], t, phase: jigPhase(t), jig });
    }
  }
  return out;
}
