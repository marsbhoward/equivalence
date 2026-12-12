// ---------- round 3: free shapes - signed distances (units, < 0 inside) raised into rounded solids ----------
const sdEll = (x, s, cx, cs, rx, rs) => (Math.hypot((x - cx) / rx, (s - cs) / rs) - 1) * Math.min(rx, rs);
function sdCaps(x, s, ax, as, ar, bx, bs, br) {   // a tapered capsule
  const dx = bx - ax, ds = bs - as, L2 = dx * dx + ds * ds || 1e-6, t = clamp(((x - ax) * dx + (s - as) * ds) / L2, 0, 1);
  return Math.hypot(x - ax - dx * t, s - as - ds * t) - (ar + (br - ar) * t);
}
function sdPoly(x, s, P) {
  let d = 1e9, inside = false;
  for (let i = 0, j = P.length - 1; i < P.length; j = i++) {
    const [ax, ay] = P[j], [bx, by] = P[i], ex = bx - ax, ey = by - ay, t = clamp(((x - ax) * ex + (s - ay) * ey) / (ex * ex + ey * ey || 1e-6), 0, 1);
    d = Math.min(d, Math.hypot(x - ax - ex * t, s - ay - ey * t));
    if ((ay > s) !== (by > s) && x < ax + (s - ay) * ex / (ey || 1e-6)) inside = !inside;
  }
  return inside ? -d : d;
}
const smin = (a, b, k) => { const h = clamp(0.5 + 0.5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h); };
const sminAll = (k, ...v) => v.reduce((a, b) => smin(a, b, k));

// a solid: its outline from sd, raised round its edge (R units: big for flesh, small for plate), with an optional swell
function solidShape(sd, R, swell = null) {
  const hAt = (x, s) => { const d = sd(x, s); if (d >= 0) return -1; let h = R * Math.sqrt(clamp(-d / R, 0, 1)); if (swell) h += swell(x, s); return h; };
  const e = 0.9 / G;
  return (x, s) => {
    const d = sd(x, s); if (d >= 0) return null;
    const h = hAt(x, s), hx = Math.max(0, hAt(x + e, s)) - Math.max(0, hAt(x - e, s)), hs = Math.max(0, hAt(x, s + e)) - Math.max(0, hAt(x, s - e));
    const n = [-hx / (2 * e) * 0.9, -hs / (2 * e) * 0.9 - 0.12, 1];
    return { face: 0, n, de: -d, dl: 9, dr: 9, dt: 9, db: 9, h };
  };
}
function solid(P, box, sd, st, part = {}, R = 0.4, swell = null) { return piece(P, box, solidShape(sd, R, swell), st, part); }
