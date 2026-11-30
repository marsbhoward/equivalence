// GOLD in eight directions (RIG.md "Eight directions"; art order Bronze -> Silver -> Gold): Sol, Cataphract and Wingward
// as 3D shapes in the body's frame, adapted piece by piece from their approved front art (sets.js) - its ramps, tones and
// outline, not redrawn (the user's no-drift rule). The conventions and helpers are views.js's and views-silver.js's
// (loaded first): x the character's left, y up from the soles, z forward; front-art rows above the hips at Y(r), below
// them at legY(r).
// sheet: { cat body.js kit.js sets.js; sed '/^\/\/ -* sheet/,$d' views.js; cat views-silver.js; } with views-gold.js
//   spliced in before views-silver's sheet (regen8g.sh shows how) - or render with the snippet in RIG.md.

// a flattened capsule: thin along `flat` (a unit axis), for feathers and fins
const sdBlade = (p, a, b, r, flat, k = 2.6) => {
  const d = (p.x - a.x) * flat.x + (p.y - a.y) * flat.y + (p.z - a.z) * flat.z;
  const q = v3(p.x + flat.x * d * (k - 1), p.y + flat.y * d * (k - 1), p.z + flat.z * d * (k - 1));
  return sdCapsule(q, a, b, r) / k;
};
const goldLit = (n, bias = 0) => tone(M.gold, Math.max(2, Math.min(5, ltn(n) + bias)));

// ================================================================ GOLD I - SOL
// a Corinthian helm closed round the head, its eye slits in deep shadow and the mouth showing under pointed cheek guards, a fan of gold
// feathers on a stem; tiered gold-and-white pauldrons; a sun-rayed breastplate with a boss; flared lamed gauntlets; a white
// sash with a gold disc; gold tassets at the hips and a white tabard edged in gold at the front; gold greaves; a white
// cape edged in gold
function sol3d(helm = 'galea') {   // the galea (the user's pick, 2026-11-29); 'corinthian' the helm it replaced
  // the front art's Corinthian: a dome flush with the shell below it (no ledge); the cheek guards come to points below the
  // chin either side of an opening that narrows up to the mouth; the lower edge rises toward the sides and back
  const shell = p => {
    const dome = Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(20.8, 15.4, 20)), 119 - p.y);
    const lower = sdRoundBox(p, v3(0, 113.5, -0.3), v3(19.3, 12.5, 18.6), 6);   // flush with the dome where they meet (y 119), all round
    const ax = Math.abs(p.x), edge = (ax < 5.5 ? 104.5 : 104.5 + (ax - 5.5) * 0.45) + Math.max(0, -p.z) * 0.2;   // the points at the chin's level
    return Math.max(Math.min(dome, lower), edge - p.y);
  };
  const mouth = p => Math.max(Math.abs(p.x) - (2.4 + Math.max(0, 113.5 - p.y) * 0.35), p.y - 113.5, 6 - p.z);   // the opening shows the mouth and chin
  // the eye slits are NOT holes: in the front art the eyes sit in the helm's shadow, so the slits are painted deep shadow with
  // the eyes dim inside them; a slash cuts through the far slit (+x), as drawn
  const SLIT = p => p.z > 8 && Math.abs(p.y - 116.8) < 2.9 && Math.abs(p.x) > 2.4 && Math.abs(p.x) < 11.6;
  const SLASH = p => p.z > 8 && Math.abs(p.x - 8.5) < 0.55 && p.y > 113 && p.y < 124.5;
  const FEATHERS = [-24, -12, 0, 12, 24].map(d => { const a = d * Math.PI / 180, len = 15 - Math.abs(d) * 0.1; return [v3(Math.sin(a) * 2, 140, -1), v3(Math.sin(a) * len, 140 + Math.cos(a) * len, -1)]; });
  const crest = p => Math.min(sdCapsule(p, v3(0, 135, -1), v3(0, 141, -1), 1.3), ...FEATHERS.map(([a, b]) => sdBlade(p, a, b, 2.1, v3(0, 0, 1))));
  const tabard = p => {
    const zc = 11.2 + Math.max(0, Y(61) - p.y) * 0.07, bottom = legY(92) - (1 - Math.min(1, Math.abs(p.x) / 7.5)) * (legY(92) - legY(98));
    return 0.8 * Math.max(Math.abs(p.z - 0.3 - zc) - 0.8, Math.abs(p.x) - 7.5, p.y - Y(61), bottom - p.y);   // the front only, as the front art (a back panel came through the cape)
  };
  const SUN = v3(0.5, Y(45), 0);
  return [
    ...(helm === 'corinthian' ? [{ piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(Math.max(shell(p), -mouth(p)), crest(p)),
      color: (p, n) => {
        if (p.y > 135.5 && crest(p) < 0.35) {
          if (p.y < 141.5 && Math.abs(p.x) < 1.5) return tone(M.goldDk, p.x < 0 ? 4 : 2);
          if (FEATHERS.some(([a, b]) => { const t = Math.max(0, Math.min(1, ((p.x - a.x) * (b.x - a.x) + (p.y - a.y) * (b.y - a.y)) / ((b.x - a.x) ** 2 + (b.y - a.y) ** 2)));
            return Math.hypot(p.x - a.x - (b.x - a.x) * t, p.y - a.y - (b.y - a.y) * t) < 0.45 && t > 0.15 && t < 0.85; })) return tone(M.gold, 2);   // each feather's quill
          return goldLit(n, 0);
        }
        if (SLIT(p) || SLASH(p)) {
          const ex = Math.abs(Math.abs(p.x) - 6.8), ey = Math.abs(p.y - 116.8);
          if (SLIT(p) && ex < 1.1 && ey < 1.5) return tone(M.lacquer, 0);                     // the eye, in shadow
          if (SLIT(p) && ex < 2.6 && ey < 1.1) return scale(tone(M.white, 3), 0.42);          // its white, dimmed as the front art's
          return tone(M.goldDk, 0);                                                           // the socket's shadow
        }
        if (p.z > 12 && Math.abs(p.x) < 1.1 && p.y > 111 && p.y < 131) return tone(M.gold, p.x < 0 ? 5 : 2);   // the nasal ridge
        // the brow ridge: a V from each temple up to the crown's front, lit above, dark below
        if (p.z > 4) { const ry = 123.4 + 7 * Math.max(0, 1 - Math.abs(p.x) / 17); if (Math.abs(p.y - ry) < 0.5) return tone(M.gold, 5); if (Math.abs(p.y - (ry - 1)) < 0.5) return tone(M.gold, 2); }
        if (((Math.round(arcOf(p)) % 7) + 7) % 7 === 0 && ((Math.round(p.y) % 8) + 8) % 8 === 0 && p.y > 108) return tone(M.gold, 2);   // rivets
        if (p.y < 104.6) return tone(M.gold, 4);                                                             // the rim, lit
        return goldLit(n, 0);
      } }] : SOL_HELMS[helm]()),
    // tiered pauldrons: a gold cap, a white tier, a gold tier
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * 15.8, Y(33), 0), v3(9, 6, 9.4)),
        sdEllipsoid(p, v3(s * 16.6, Y(39), 0), v3(8.4, 3.5, 9)), sdEllipsoid(p, v3(s * 17, Y(43), 0), v3(7.4, 3, 8.4))),
      color: (p, n) => {
        if (p.y < Y(41.2)) return goldLit(n, s > 0 ? -1 : 0);
        if (p.y < Y(36.6)) return tone(M.white, Math.max(2, Math.min(4, ltn(n) + (s > 0 ? -1 : 0))));
        if (p.y < Y(36)) return tone(M.gold, 1);                                     // the cap's dark lower edge
        return goldLit(n, s > 0 ? -1 : 0);
      } })),
    // the breastplate: a sun of eight rays round a boss, a white collar
    { piece: 'torso', outR: 4, sdf: torsoTube(1.6), color: (p, n) => {
        if (p.y > Y(30.2)) return tone(M.white, p.y > Y(29.6) ? 5 : 3);
        if (p.z > 6) { const dx = p.x - SUN.x, dy = p.y - SUN.y, r = Math.hypot(dx, dy), a = (Math.atan2(dy, dx) * 180 / Math.PI - 22.5 + 360) % 45;
          if (r > 4 && r < 9 && (a < 4 || a > 41)) return tone(M.gold, 2); }
        return goldLit(n, 0);
      } },
    { piece: 'boss', outR: 1, layerBias: 4, sdf: p => sdEllipsoid(p, v3(SUN.x, SUN.y, 10.2), v3(2.6, 2.6, 1.2)), color: (p, n) => goldLit(n, 1) },
    // flared gauntlets, a white band at the cuff, lames over the fist
    // the cuff flares wide at the elbow, as the front art's trapezoid, narrowing to the wrist
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.08), lerp3(A.el, A.wr, 0.16), 7.6), sdCapsule(p, lerp3(A.el, A.wr, 0.16), lerp3(A.el, A.wr, 0.34), 6.8), sdCapsule(p, lerp3(A.el, A.wr, 0.34), lerp3(A.el, A.wr, 0.52), 6.0), sdCapsule(p, lerp3(A.el, A.wr, 0.52), A.wr, 5.0)),
      color: (p, n) => { const t = alongFore(p, A); if (t < 0.16) return tone(M.white, 4); if ([0.7, 0.8, 0.9].some(k => Math.abs(t - k) < 0.025)) return tone(M.gold, 1); return goldLit(n, 0); } }; }),
    // the white sash, a gold disc at the front
    { piece: 'belt', outR: 2, layerBias: 20, sdf: p => Math.min(sdTube(p, 0, 0.3, Y(62), Y(57), 14.4, 11.2, 1.5), sdEllipsoid(p, v3(0.5, Y(59.5), 11.9), v3(4, 4, 1.3))),
      color: (p, n) => (p.z > 11 && Math.hypot(p.x - 0.5, p.y - Y(59.5)) < 4.2) ? goldLit(n, 1) : tone(M.white, p.y > Y(57.6) ? 5 : p.y < Y(61.4) ? 2 : 3) },
    // gold tassets at the sides of the hips, lamed; the white tabard before and behind, edged in gold
    { piece: 'tassets', outR: 4, sdf: p => Math.max(sdTube(p, 0, 0.3, legY(79), Y(62) + 1, y => 15 + (Y(62) - y) * 0.12, y => 11.6 + (Y(62) - y) * 0.09, 1.5), 6.5 - Math.abs(p.x)),
      color: (p, n) => { for (const r of [67, 72]) { const k = lameAt(p, legY(r)); if (k) return tone(M.gold, k); } return goldLit(n, 0); } },
    { piece: 'tabard', outR: 2, layerBias: 3, sdf: tabard,
      color: (p, n) => (Math.abs(p.x) > 6.4 || p.y < legY(92) + 0.8) ? tone(M.gold, 4) : tone(M.white, Math.max(2, Math.min(4, ltn(n)))) },
    // gold greaves, a knee cop, lamed sabatons
    ...bothSides('boot', s => ({ outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * LEG_X, legY(96), 1.2), v3(5.2, 4.2, 5)), sdCapsule(p, v3(s * LEG_X, legY(97), 0.4), v3(s * LEG_X, 9, 0.4), 4.9), shoe3(s)(p)),
      color: (p, n) => { const k = lameAt(p, legY(115)); return k ? tone(M.gold, k) : goldLit(n, s > 0 ? -1 : 0); } })),
    // the white cape, edged in gold
    { piece: 'cape', outR: 4, sdf: plainCape({ bottom: legY(112), w0: 19, w1: 28, sweep: 3.5 }).sdf,
      color: (p, n, nb) => {
        if (nb.z > 0) return tone(M.white, 2);
        const half = 19 + 9 * Math.max(0, Math.min(1, (SHOULDER_Y + 2 - p.y) / (SHOULDER_Y + 2 - legY(112))));
        if ((Math.abs(p.x) > half - 2.2 && p.y < Y(40)) || p.y < legY(108)) return tone(M.gold, p.y < legY(108) ? 3 : 4);
        return tone(M.white, Math.max(2, Math.min(4, ltn(n))));
      } },
  ];
}

// ================================================================ GOLD II - CATAPHRACT
// a crimson hood closed round the head, a solid gold mask on its face (engraved, eyes closed), a gold band round the brow;
// lamellar wings at the shoulders; gold lamellar with a crimson cord tied high across the chest; vambraces of gold splints
// on leather; a crimson belt of gold plaques; a crimson skirt hung with gold lamellae; crimson boots with gold shin plates
// and toes; a crimson cloak pinned at the right shoulder
function cataphract3d() {
  const MASK = p => p.z > 8.5 && Math.abs(p.x) < 12.6 && p.y > 105.5 && p.y < 126.5 && Math.abs(p.x) < 12.6 - Math.max(0, 110 - p.y) * 0.9;
  const goldLam = (p, n, bias = 0) => {
    const ry = ((p.y % 4) + 4) % 4, c = Math.floor(arcOf(p) / 1.6 + (Math.floor(p.y / 4) % 2) * 0.5);
    if (ry < 0.8) return tone(M.gold, 0);
    if (((c % 2) + 2) % 2) return tone(M.gold, Math.max(1, Math.min(4, ltn(n) - 1 + bias)));
    return tone(M.gold, Math.max(2, Math.min(5, ltn(n) + (ry > 3 ? 1 : 0) + bias)));
  };
  const wing = (p, s) => { const cx = s * 16.2, ring = (Math.hypot((p.x - cx) / 9.4, (p.z - 0.3) / 9.6) - 1) * 9.4;
    const a = Math.atan2(p.z, (p.x - cx) * s), bot = Y(46) + Math.abs(a) * 2.2;
    return 0.8 * Math.max(Math.abs(ring) - 0.9, p.y - Y(31.5), bot - p.y, -(p.x - cx) * s - 2); };
  return [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(sdEllipsoid(p, v3(0, 124.2, -0.4), v3(21.2, 16.6, 20.4)), sdRoundBox(p, v3(0, 117, 0.2), v3(17.2, 11, 15.6), 6),
        sdTube(p, 0, -0.5, 100.5, 114, y => 16.5 + Math.max(0, 112 - y) * 0.3, y => 15 + Math.max(0, 112 - y) * 0.25, 3)),
      color: (p, n) => {
        if (MASK(p)) {
          const ax = Math.abs(p.x);
          if (Math.abs(p.y - 117.4) < 0.55 && ax > 2.6 && ax < 9) return tone(M.goldDk, 1);           // the closed eyes, engraved
          if (Math.abs(p.y - 116.6) < 0.5 && ax > 3 && ax < 8.4) return tone(M.gold, 5);
          if (Math.abs(p.y - 121.2) < 0.5 && ax > 2.4 && ax < 10) return tone(M.gold, p.x < 0 ? 5 : 4);  // the brows
          if (ax < 0.9 && p.y > 111 && p.y < 118) return tone(M.gold, p.x < 0 ? 5 : 2);                 // the nose
          if (Math.abs(p.y - 118) < 0.55 && (Math.abs(ax - 2.1) < 0.5 || Math.abs(ax - 9.5) < 0.5)) return tone(M.goldDk, 2);   // the eyes' corners
          if (Math.abs(p.y - 110.6) < 0.45 && ax < 2.2) return tone(M.gold, 1);                           // the mouth
          if (Math.abs(p.y - 107.6) < 0.45 && ax < 3.6) return tone(M.goldDk, 1);                         // the chin's line
          return goldLit(n, 1);
        }
        if (Math.abs(p.y - 128.6) < 1.1) return (Math.abs(p.y - 128.6) < 0.4 && ((Math.round(arcOf(p)) % 4) + 4) % 4 === 1) ? tone(M.gold, 5) : tone(M.goldDk, p.y > 129 ? 4 : 3);
        return tone(M.crimson, Math.max(1, Math.min(4, ltn(n))));
      } },
    // the lamellar wings: a gold cap on each shoulder, a skirt of upright gold strips round the outside of the arm
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * 15.8, Y(31), 0), v3(8.8, 4, 9.2)), wing(p, s)),
      color: (p, n) => {
        if (p.y > Y(32.4)) return Math.abs(p.y - (Y(32.4) + 0.5)) < 0.5 ? tone(M.goldDk, 1) : goldLit(n, s > 0 ? -1 : 0);
        const a = Math.atan2(p.z, (p.x - s * 16.2) * s) * 9.4, u = ((a % 3) + 3) % 3;
        const bot = Y(46) + Math.abs(Math.atan2(p.z, (p.x - s * 16.2) * s)) * 2.2;
        if (p.y < bot + 1.2) return tone(M.goldDk, 2);
        return u < 0.9 ? tone(M.gold, 2) : goldLit(n, (s > 0 ? -1 : 0) + (u < 1.8 ? 1 : 0));
      } })),
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => {
        if (p.y > SHOULDER_Y + 1.2) return tone(M.goldDk, 4);
        if (Math.abs(p.y - Y(44)) < 1.2) return tone(M.crimson, p.y > Y(43.6) ? 4 : p.y < Y(44.6) ? 2 : 3);
        return goldLam(p, n);
      } },
    { piece: 'knot', outR: 1, layerBias: 4, sdf: p => sdEllipsoid(p, v3(0.5, Y(44), 10.2), v3(3, 2.5, 1.3)), color: (p, n) => tone(M.crimson, Math.max(2, Math.min(4, ltn(n) + 1))) },
    // vambraces: gold splints on dark leather, crimson at each end
    // (the vambrace only: the front art leaves the hand bare)
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => sdCapsule(p, lerp3(A.el, A.wr, -0.04), lerp3(A.el, A.wr, 0.66), 5.4),
      color: (p, n) => {
        const t = alongFore(p, A);
        if (t < 0.02 || t > 0.6) return tone(M.crimson, t < 0.02 ? 3 : 2);
        const c = lerp3(A.el, A.wr, t), a = Math.atan2(p.z - c.z, (p.x - c.x) * s), u = ((a * 5.4 % 3) + 3) % 3;
        if (p.z > c.z - 1 && u < 1.6) return tone(M.gold, u < 0.8 ? 5 : 3);
        return tone(M.leatherDk, Math.max(2, Math.min(4, ltn(n))));
      } }; }),
    { piece: 'belt', outR: 2, layerBias: 20, sdf: p => sdTube(p, 0, 0.3, Y(62), Y(57), 14.4, 11.2, 1.5),
      color: (p, n) => { const u = ((arcOf(p) % 4) + 4) % 4; if (u < 2) return tone(M.gold, u < 1 ? (p.y > Y(57.8) ? 5 : 4) : 2); return tone(M.crimson, p.y > Y(57.6) ? 4 : p.y < Y(61.4) ? 2 : 3); } },
    // the crimson skirt, gold lamellae hanging from the belt over its upper half
    { piece: 'skirt', outR: 4, sdf: p => sdTube(p, 0, 0.3, legY(88), Y(61) + 1, y => 14.6 + (Y(61) - y) * 0.14, y => 11.2 + (Y(61) - y) * 0.1, 2),
      color: (p, n) => {
        if (p.y > legY(77)) { const u = ((arcOf(p) % 3) + 3) % 3; if (u < 2) return p.y < legY(76) + 0.5 ? tone(M.gold, 2) : tone(M.gold, u < 1 ? 4 : 3); }
        return tone(M.crimson, Math.max(2, Math.min(4, ltn(n))));
      } },
    // crimson boots, a gold plate down the shin, a gold toe
    ...bothSides('boot', s => ({ outR: 4, sdf: p => Math.min(sdCapsule(p, v3(s * LEG_X, legY(90), 0.3), v3(s * LEG_X, 9, 0.3), 5.0), shoe3(s)(p)),
      color: (p, n) => {
        if (p.y < legY(116) + 0.6) return tone(M.gold, p.y > legY(116) ? 5 : 3);
        if (p.z > 2.4 && Math.abs(p.x - s * LEG_X) < 2.4 && p.y < legY(92) && p.y > legY(108)) return goldLit(n, 0);
        return tone(M.crimson, Math.max(2, Math.min(4, ltn(n) + (s > 0 ? -1 : 0))));
      } })),
    // the crimson cloak, its hem longer on the left, pinned with a gold brooch at the right shoulder
    { piece: 'cape', outR: 4, sdf: plainCape({ bottom: legY(114), w0: 19, w1: 27, sweep: 3.5, hem: x => legY(114) + Math.max(0, -x) * 0.35 }).sdf,
      color: (p, n, nb) => {
        if (nb.z > 0) return tone(M.crimson, 2);
        const fold = Math.abs(((p.x + 40) % 12) - 6) < 0.7 && p.y < 66;
        return tone(M.crimson, Math.max(1, Math.min(4, ltn(n) - (fold ? 1 : 0))));
      } },
    { piece: 'clasps', outR: 1, sdf: p => sdEllipsoid(p, v3(-7.5, Y(33), 10.6), v3(2.5, 2.5, 1.3)), color: (p, n) => goldLit(n, 1) },
  ];
}

// ================================================================ GOLD III - WINGWARD
// a circlet of two gold wings round the head (worn round it, not on it: the hair shows above - KeepsHair), the feathers
// saw-teeth pointing forward to where the two tips meet; gold caps with three feathers falling off each shoulder; gold
// scale with a teal collar; gold vambraces with a fin feather, teal fists; a teal belt with a gold feather buckle; a teal
// skirt hung with gold feather plates, longest at the front; gold greaves with an ankle fin; a teal mantle hemmed in gold
// feathers
function wingward3d() {
  const band = p => Math.abs(sdRoundBox(p, HEAD, v3(16.7, 15.2, 14.7), 6.5)) - 0.9;
  const circlet = p => {
    const th = Math.atan2(p.x, p.z), seg = Math.abs(th) / (Math.PI / 5), u = 1 - (seg - Math.floor(seg));   // u 1 at each feather's forward tip
    const top = 123.4 + 1.6 * u, bottom = 120.6 - (Math.abs(p.x) > 12 ? 2.2 : 0);
    return 0.75 * Math.max(band(p), p.y - top, bottom - p.y, Math.abs(th) < 0.07 ? 0.6 : -1);
  };
  const plateR = 12, plates = p => {
    const th = Math.atan2(p.x, p.z), w = 2 * Math.PI / plateR, k = Math.floor((th + Math.PI) / w), u = (th + Math.PI) / w - k, thc = (k + 0.5) * w - Math.PI;
    const len = 20 + 8 * Math.max(0, Math.cos(thc)), tipRow = 61 + len - 4 + 4 * (1 - Math.abs(u - 0.5) * 2);
    const tube = sdTube(p, 0, 0.3, legY(90), Y(61) + 1, y => 15.2 + (Y(61) - y) * 0.15, y => 11.8 + (Y(61) - y) * 0.11, 2);
    return Math.max(tube, legY(tipRow) - p.y, (0.06 - Math.min(u, 1 - u)) * 12);
  };
  const featherAt = (a, b, r = 1.9) => p => sdBlade(p, a, b, r, v3(0, 0, 1));
  const SHOULDER_QUILLS = s => [[v3(s * 18, Y(36), 0.5), v3(s * 21.5, Y(46), 0.5)], [v3(s * 18.4, Y(35), -0.5), v3(s * 23, Y(43), -0.5)], [v3(s * 18.8, Y(34), 0), v3(s * 24, Y(39.5), 0)]];
  const shoulderFeathers = s => SHOULDER_QUILLS(s).map(([a, b]) => featherAt(a, b, 2));
  const hemAt = x => legY(109) + Math.abs(((x + 40) % 4.5) - 2.25) * 1.6;
  return [
    // outlined thin (2), as the hair is: with four the outline alone covered the hair and the circlet read as a brim
    { piece: 'helm', outR: 2, sdf: circlet,
      color: (p, n) => {
        const th = Math.atan2(p.x, p.z), seg = Math.abs(th) / (Math.PI / 5), f = Math.floor(seg), u = 1 - (seg - f);
        const r = f % 2 ? M.goldDk : M.gold;
        if (u < 0.16) return tone(r, 1);
        return tone(r, Math.max(2, Math.min(5, ltn(n) + 1)));
      } },
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * 15.8, Y(32), 0), v3(8.8, 4.6, 9.2)), ...shoulderFeathers(s).map(f => f(p))),
      color: (p, n) => {
        if (p.y > Y(33.6)) return Math.abs(p.y - (Y(33.6) + 0.5)) < 0.5 ? tone(M.gold, 1) : goldLit(n, s > 0 ? -1 : 0);   // the cap, its dark lower edge
        const quill = SHOULDER_QUILLS(s).some(([a, b]) => { const t = Math.max(0, Math.min(1, ((p.x - a.x) * (b.x - a.x) + (p.y - a.y) * (b.y - a.y)) / ((b.x - a.x) ** 2 + (b.y - a.y) ** 2)));
          return Math.hypot(p.x - a.x - (b.x - a.x) * t, p.y - a.y - (b.y - a.y) * t) < 0.45 && t > 0.1 && t < 0.85; });
        return quill ? tone(M.gold, 2) : goldLit(n, s > 0 ? -1 : 0);
      } })),
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => {
        if (p.y > Y(31.2)) return tone(M.teal, p.y > SHOULDER_Y + 1.6 ? 4 : 3);
        const row = Math.floor(p.y / 4.2), ry = ((p.y % 4.2) + 4.2) % 4.2, c = ((arcOf(p) / 3.2 + (row % 2) * 0.5) % 1 + 1) % 1;
        if (ry < 0.8 && Math.abs(c - 0.5) > 0.2) return tone(M.gold, 0);                // each scale's rounded lower edge
        return tone(M.gold, Math.max(1, Math.min(5, ltn(n) + (ry > 3.2 ? 1 : 0) + (c < 0.25 ? 1 : c > 0.75 ? -1 : 0))));
      } },
    // gold vambraces with a lame and a fin feather on the outside, teal over the fist
    ...bothSides('glove', s => { const A = arm(s); const fin = featherAt(lerp3(A.el, A.wr, 0.55), v3(lerp3(A.el, A.wr, 0.1).x + s * 6.5, lerp3(A.el, A.wr, 0.1).y + 2, lerp3(A.el, A.wr, 0.1).z - 1), 1.5);   // out to the side, as the front art
      return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.02), lerp3(A.el, A.wr, 0.62), 5.4), sdCapsule(p, lerp3(A.el, A.wr, 0.62), A.wr, 4.9), fin(p)),
        color: (p, n) => { const t = alongFore(p, A); if (fin(p) < 0.3 && t < 0.6) return goldLit(n, 0); if (t > 0.64) return tone(M.teal, Math.max(2, Math.min(4, ltn(n)))); if (Math.abs(t - 0.34) < 0.025) return tone(M.gold, 1); return goldLit(n, 0); } }; }),
    // the teal belt, a gold feather pointing down at the front
    { piece: 'belt', outR: 2, layerBias: 20, sdf: p => Math.min(sdTube(p, 0, 0.3, Y(62), Y(57), 14.4, 11.2, 1.5), sdBlade(p, v3(0.5, Y(56.5), 11.9), v3(0.5, Y(63), 11.9), 2.4, v3(0, 0, 1))),
      color: (p, n) => (p.z > 11.2 && Math.abs(p.x - 0.5) < 3) ? goldLit(n, 1) : tone(M.teal, p.y > Y(57.6) ? 4 : p.y < Y(61.4) ? 2 : 3) },
    // the teal skirt under gold feather plates, longest at the front, each pointed
    { piece: 'skirt', outR: 4, sdf: p => sdTube(p, 0, 0.3, legY(80), Y(61) + 1, y => 14.4 + (Y(61) - y) * 0.12, y => 11 + (Y(61) - y) * 0.09, 2),
      color: (p, n) => tone(M.teal, Math.max(2, Math.min(4, ltn(n)))) },
    { piece: 'plates', outR: 2, layerBias: 3, sdf: plates,
      color: (p, n) => {
        const th = Math.atan2(p.x, p.z), w = 2 * Math.PI / plateR, u = (th + Math.PI) / w - Math.floor((th + Math.PI) / w);
        if (Math.abs(u - 0.5) < 0.06 && p.y < Y(63)) return tone(M.gold, 2);           // the quill
        return goldLit(n, u < 0.3 ? 1 : u > 0.7 ? -1 : 0);
      } },
    // gold greaves, a knee cop, an ankle fin, lamed sabatons
    ...bothSides('boot', s => { const fin = featherAt(v3(s * (LEG_X + 3.5), 12, -0.5), v3(s * (LEG_X + 8), 19, -2), 1.4);   // out from the ankle, as the front art
      return { outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * LEG_X, legY(92), 1.2), v3(5.2, 4.2, 5)), sdCapsule(p, v3(s * LEG_X, legY(93), 0.4), v3(s * LEG_X, 9, 0.4), 4.9), shoe3(s)(p), fin(p)),
        color: (p, n) => { const k = lameAt(p, legY(115)); return k ? tone(M.gold, k) : goldLit(n, s > 0 ? -1 : 0); } }; }),
    // the teal mantle, hemmed in gold feathers
    // (swept out further than the other capes: the skirt's feather plates behind came through it)
    { piece: 'cape', outR: 4, sdf: plainCape({ bottom: legY(109), w0: 19, w1: 27, sweep: 6.5, hem: hemAt }).sdf,
      color: (p, n, nb) => {
        if (nb.z > 0) return tone(M.teal, 2);
        if (p.y < legY(97)) { const u = ((p.x + 40) % 4.5) / 4.5; return Math.abs(u - 0.5) < 0.08 ? tone(M.gold, 2) : tone(M.gold, u < 0.4 ? 4 : 3); }
        return tone(M.teal, Math.max(1, Math.min(4, ltn(n))));
      } },
  ];
}

// ---------------------------------------------------------------- SOL HELM MOCK (the user, 2026-11-29: "Sol helmet still
// doesn't carry over correctly - let's mock 3 new helmets, Roman inspired, with the battle scar on the eye"). Sheet rows
// 'sol:galea|centurion|cavalry' (not baked). Each is drawn once in 3D and once as front art FROM THE SAME COORDINATES
// (front-art column = x + 20.5, row = 136 - y on the turned head), so every detail lands in every view.
// The SCAR: one gash from (1.5, 129) to (16, 106) - across the far eye - cut through whatever helm lies on that line.
const SCAR = [v3(1.5, 129, 0), v3(16, 106, 0)];   // over the brow, across the far eye's outer corner, through the middle of the cheek guard
const scarAt = p => { const a = SCAR[0], b = SCAR[1], t = Math.max(0, Math.min(1, ((p.x - a.x) * (b.x - a.x) + (p.y - a.y) * (b.y - a.y)) / ((b.x - a.x) ** 2 + (b.y - a.y) ** 2)));
  const dx = p.x - a.x - (b.x - a.x) * t, dy = p.y - a.y - (b.y - a.y) * t; return { d: Math.hypot(dx, dy), side: dx * (b.y - a.y) - dy * (b.x - a.x) }; };
// the gash: dark in its groove, its lower-left lip catching the light; null off it (front-facing surfaces only)
const scarTone = p => { if (p.z < 4) return null; const q = scarAt(p); if (q.d < 0.6) return tone(M.goldDk, 0); if (q.d < 1.2 && q.side > 0) return tone(M.gold, 5); return null; };
const solBowl = p => Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(20.8, 15.4, 20)), 121.4 - p.y);
const solBrow = p => Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(22, 16.2, 21.2)), 121 - p.y, p.y - 123.6, -6 - p.z);   // the projecting brow ridge
// the cheek guards from |x| > x0: clear of the game's eyes (at 9.4 they hid them in the game's front view)
const solCheeks = (x0 = 11.8, bottom = 106.5) => facePlate(p => Math.abs(p.x) > x0 && p.y < 121.6 && p.y > bottom + Math.max(0, Math.abs(p.x) - 12) * 0.5 && p.z > -3, 0.4);
const bowlColor = (p, n) => { const sc = scarTone(p); if (sc) return sc;
  if (solBrow(p) < 0.35 && p.y < 123.8) return tone(M.gold, p.y > 123 ? 5 : p.y < 121.6 ? 1 : 3);              // the brow ridge
  if (p.y < 122 && p.z < -2) return tone(M.gold, Math.max(2, Math.min(4, ltn(n))));                           // the neck guard
  if (((Math.round(arcOf(p)) % 6) + 6) % 6 === 0 && Math.abs(p.y - 127) < 0.5) return tone(M.gold, 2);        // rivets round the bowl
  return goldLit(n, 0); };
const cheekColor = (p, n) => { const sc = scarTone(p); if (sc) return sc;
  if (Math.abs(Math.abs(p.x) - 14) < 0.6 && Math.abs(p.y - 113) < 0.6) return tone(M.gold, 5);             // the hinge rivet
  return goldLit(n, 1); };
const SOL_HELMS = {
  // A: GALEA - the legionary helm: a bowl, a projecting brow ridge, broad cheek guards, a flared neck guard, a crest of
  // gold feathers running front to back
  galea: () => {
    const crest = p => Math.min(sdCapsule(p, v3(0, 140, -9), v3(0, 140, 9), 1.3), ...[-9, -4.5, 0, 4.5, 9].map(z => sdBlade(p, v3(0, 139, z), v3(0, 152 - Math.abs(z) * 0.35, z + 1.5), 2.2, v3(1, 0, 0), 1.4)));   // thick enough to read end-on, as the front art's tuft
    return [
      { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(solBowl(p), solBrow(p), neckGuard(p, 111, 122, 3, 6.5, -3), crest(p)),
        color: (p, n) => crest(p) < 0.35 ? (Math.abs(p.x) < 0.5 && p.y > 141 ? tone(M.gold, 2) : goldLit(n, 0)) : bowlColor(p, n) },
      { piece: 'guard', outR: 1, sdf: solCheeks(), color: cheekColor },
    ];
  },
  // B: CENTURION - the galea crowned with a broad fan of gold feathers side to side; smaller cheek guards
  centurion: () => {
    const fan = [-60, -40, -20, 0, 20, 40, 60].map(d => { const a = d * Math.PI / 180, len = 15 - Math.abs(d) * 0.04; return [v3(Math.sin(a) * 2, 139.5, -1), v3(Math.sin(a) * len, 139.5 + Math.cos(a) * len, -1)]; });
    const crest = p => Math.min(sdCapsule(p, v3(-2.5, 140, -1), v3(2.5, 140, -1), 1.5), ...fan.map(([a, b]) => sdBlade(p, a, b, 2.2, v3(0, 0, 1))));
    return [
      { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(solBowl(p), solBrow(p), neckGuard(p, 111, 122, 3, 6.5, -3), crest(p)),
        color: (p, n) => {
          if (crest(p) < 0.35) { const quill = fan.some(([a, b]) => { const t = Math.max(0, Math.min(1, ((p.x - a.x) * (b.x - a.x) + (p.y - a.y) * (b.y - a.y)) / ((b.x - a.x) ** 2 + (b.y - a.y) ** 2))); return t > 0.15 && t < 0.85 && Math.hypot(p.x - a.x - (b.x - a.x) * t, p.y - a.y - (b.y - a.y) * t) < 0.45; });
            return quill ? tone(M.gold, 2) : goldLit(n, 0); }
          return bowlColor(p, n);
        } },
      { piece: 'guard', outR: 1, sdf: solCheeks(11, 108.5), color: cheekColor },
    ];
  },
  // C: CAVALRY MASK - the parade helm: a bowl embossed with curls, a full gold face mask (the eye holes in shadow, a nose,
  // lips), a small plume at the back; the scar cracks the mask through the far eye
  cavalry: () => {
    const plume = p => sdBlade(p, v3(0, 137, -6), v3(0, 147, -15), 2.6, v3(1, 0, 0));
    const mask = facePlate(p => p.z > -2 && p.y > 104.5 && p.y < 125 && Math.abs(p.x) < 17 - Math.max(0, 109 - p.y) * 0.9);   // round the sides of the face, as the front art's (no skin beside it)
    return [
      { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(solBowl(p), neckGuard(p, 111, 122, 3, 5.5, -3), plume(p)),
        color: (p, n) => {
          if (plume(p) < 0.35) return goldLit(n, (Math.round(p.y) % 2) ? 0 : -1);
          const sc = scarTone(p); if (sc) return sc;
          if (p.y > 121.4 && ((Math.round(arcOf(p) * 0.8) + Math.round(p.y * 0.8)) % 3 + 3) % 3 === 0) return tone(M.gold, 2);   // the curls
          return goldLit(n, 0);
        } },
      { piece: 'guard', outR: 1, sdf: mask,
        color: (p, n) => {
          const sc = scarTone(p); if (sc) return sc;
          const ax = Math.abs(p.x), ex = Math.abs(ax - 6.8), ey = Math.abs(p.y - 116.8);
          if (ey < 2 && ax > 3 && ax < 10.4) { if (ex < 1.1 && ey < 1.4) return tone(M.lacquer, 0); return tone(M.goldDk, 0); }   // the eye holes, in shadow
          if (ax < 0.9 && p.y > 110 && p.y < 116) return tone(M.gold, p.x < 0 ? 5 : 2);                                             // the nose
          if (Math.abs(p.y - 108.4) < 0.45 && ax < 3) return tone(M.goldDk, 1);                                                     // the lips
          return goldLit(n, 1);
        } },
    ];
  },
};
const GOLD_ROWS = Object.fromEntries([...Object.keys(SOL_HELMS), 'corinthian'].map(h => ['sol:' + h, () => sol3d(h)]));

// their front art helpers (scarFront, frontBowl, frontCheeks) live in sets.js, with sol.Head (the galea, picked 2026-11-29)
Object.assign(FRONT_HELMS, {
  // the Corinthian the galea replaced (kept as a mock row)
  'sol:corinthian'() {
    const back = L(DEPTH.helmBack), helm = L(DEPTH.helm), eyes = L(DEPTH.helm + 0.05);
    eyes.outline = false;
    const fx = 20.5;   // the face's centre on the turned head
    for (const deg of [-24, -12, 0, 12, 24]) {
      const a = deg * Math.PI / 180, len = 11 - Math.abs(deg) * 0.1, bx = 19.5, by = -8;
      feather(back, bx + Math.sin(a) * len, by - Math.cos(a) * len, 2.4, len, deg, M.gold);
    }
    back.fill(rect(18, -9, 21, -1), (x) => tone(M.goldDk, x < 19 ? 4 : 2));
    // a size down from round 3, and turned with the head: the near side wider than the far
    const shell = U(ell(18.5, 10, 18, 13.5).clip(rect(-30, -30, 60, 12)),
      poly([[-2, 8], [37, 8], [37.5, 19], [35, 27], [26, 34], [23, 24], [18, 24], [15, 34], [0, 27], [-2.5, 19]]));
    // rectangular slits, as in the reference (a cross-cut through the far one) - the wearer's
    // eyes show through them
    const holes = U(rect(8, 15, 18, 20), rect(24, 15, 32, 20), rect(29, 12, 29, 23));
    shell.minus(holes);
    helm.fill(shell, dome(M.gold, 15, 8, 20, 20));
    helm.over(band(shell, 1).clip(rect(-40, 22, 80, 40)), tone(M.gold, 4));
    helm.line(-1, 9, fx - 0.5, 2, tone(M.gold, 5)); helm.line(-1, 10, fx - 0.5, 3, tone(M.gold, 2));
    helm.line(fx + 0.5, 2, 36, 9, tone(M.gold, 4)); helm.line(fx + 0.5, 3, 36, 10, tone(M.gold, 1));
    helm.line(fx - 0.5, 3, fx - 0.5, 23, tone(M.gold, 5)); helm.line(fx + 0.5, 3, fx + 0.5, 23, tone(M.gold, 2));
    for (const [x, y] of [[5, 4], [11, 1], [26, 2], [31, 6], [2, 21], [5, 25], [33, 20], [32, 25], [9, 9], [28, 10], [12, 28], [27, 29]]) helm.dot(x, y, tone(M.gold, 2));
    // the wearer's eyes, seen through the openings
    for (let y = 16; y <= 20; y++) for (const [x0, x1] of [[11, 16], [26, 30]]) for (let x = x0; x <= x1; x++) {
      const ch = BODY_ROWS[y][x]; if (ch !== '.') eyes.set(x, y, scale(BODY_PAL[ch], 0.42));   // in the helm's shadow
    }
    return [back, helm, eyes];
  },

  'sol:galea'() { return sol.Head(); },
  'sol:centurion'() {
    const back = L(DEPTH.helmBack), helm = L(DEPTH.helm), face = L(DEPTH.helm + 0.1); face.outR = 1;
    for (const deg of [-60, -40, -20, 0, 20, 40, 60]) { const a = deg * Math.PI / 180, len = 15 - Math.abs(deg) * 0.04;
      feather(back, 17.5 + Math.sin(a) * len * 0.55, -4 - Math.cos(a) * len * 0.55, 2.2, len * 0.5, deg, M.gold); }
    back.fill(rect(15, -5, 20, -3), (x) => tone(M.goldDk, x < 17 ? 4 : 2));
    frontBowl(helm, back); frontCheeks(face, 11, 26); scarFront(helm, face);
    return [back, helm, face];
  },
  'sol:cavalry'() {
    const back = L(DEPTH.helmBack), helm = L(DEPTH.helm), face = L(DEPTH.helm + 0.1); face.outR = 1;
    feather(back, 9, -1, 2.4, 6, -40, M.gold);                                                                  // the plume, behind
    back.fill(poly([[-2, 10], [37, 10], [38, 20], [-3, 20]]), dome(M.gold, 14, 12, 26, 14));
    const bowl = ell(17.5, 9, 18.5, 14).clip(rect(-30, -30, 60, 10));
    helm.fill(bowl, (x, y) => (((x + y) % 3 + 3) % 3 === 0 && y < 9) ? tone(M.gold, 2) : dome(M.gold, 14, 1, 19, 14)(x, y));   // the curls
    const mask = poly([[4, 10], [36, 10], [37, 18], [35, 26], [29, 31], [12, 31], [6, 26], [4, 18]]);
    face.fill(mask, dome(M.gold, 18, 14, 20, 18, 0.1));
    for (const [x0, x1] of [[11, 16], [25, 30]]) { face.over(rect(x0, 15, x1, 19), tone(M.goldDk, 0)); face.over(rect(x0 + 2, 16, x0 + 3, 18), tone(M.lacquer, 0)); }
    face.over(rect(20, 17, 21, 24), (x) => tone(M.gold, x === 20 ? 5 : 2));
    face.over(rect(17, 27, 23, 27), tone(M.goldDk, 1));
    scarFront(helm, face);
    return [back, helm, face];
  },
});

const GOLD3D = { sol: sol3d, cataphract: cataphract3d, wingward: wingward3d };
