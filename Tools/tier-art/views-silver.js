// SILVER in eight directions (RIG.md "Eight directions"; art order Bronze -> Silver -> Gold): Hauberk, Kettle and
// Sentinel as 3D shapes in the body's frame, adapted piece by piece from their approved front art (sets.js) - its
// ramps, its tones, its outline - not redrawn (the user's no-drift rule). Same conventions as views.js: x the
// character's left, y up from the soles, z forward; the front art's columns map to x = col + 0.5 - 19 (its near side,
// the low columns, is the character's RIGHT, -x), its rows above the hips to Y(r) and below them to legY(r).
// sheet: cat body.js kit.js sets.js views.js(no sheet) views-silver.js | node - <out.png> [scale] [ids,comma]
const legY = r => (120 - r) * 1.254;   // front-art rows 61..120 (hip to sole) onto the 62-texel legs + seat
const ltn = n => litTone(n.x, -n.y, n.z);
// mail on any surface: rings in a staggered weave, lit by the surface (the front art's ring 3 / gap 1, lit +-1)
const mail3 = (r, p, n, bias = 0) => {
  const ring = ((Math.round(p.x * 0.7 + p.z * 0.7) + Math.round(p.y)) % 2 + 2) % 2 === 0;
  return tone(r, Math.max(1, ltn(n) + (ring ? 0 : -2)) + bias);
};
// a seam round an upright surface at height y: a dark row with a lit row under it (sets.js lame)
const lameAt = (p, y) => Math.abs(p.y - y) < 0.5 ? 1 : Math.abs(p.y - (y - 1)) < 0.5 ? 4 : 0;
// a plain cape down the back from the shoulders: half-width w0 -> w1, top to bottom, wrapping a little round the
// shoulders, hem cut by hem(x)
function plainCape(o) {
  const top = o.top ?? SHOULDER_Y + 2, bottom = o.bottom, w0 = o.w0 ?? 18, w1 = o.w1 ?? 25;
  const tOf = y => Math.max(0, Math.min(1, (top - y) / (top - bottom)));
  const half = y => w0 + (w1 - w0) * tOf(y);
  const zc = (x, y) => -11 - (o.sweep ?? 3) * tOf(y) + 0.011 * x * x + (o.wrap ?? 0.7) * Math.max(0, y - (SHOULDER_Y - 7));
  const topAt = x => { const ax = Math.abs(x); return ax < 7 ? top - 4 + ax * 4 / 7 : ax <= 18 ? top : top - (ax - 18) * 1.2; };
  const hemAt = x => (o.hem ? o.hem(x) : bottom);
  return { half, sdf: p => {
    if (p.y > top + 3 || p.y < bottom - 6) return Math.max(p.y - top - 2, bottom - 6 - p.y, 0.5);
    return Math.max((Math.abs(p.z - zc(p.x, p.y)) - 1.2) / 1.5, Math.abs(p.x) - half(p.y), p.y - topAt(p.x), hemAt(p.x) - p.y);
  } };
}
const torsoTube = (out = 1.5, y0 = 73, y1 = SHOULDER_Y + 4) => p => sdTube(p, 0, 0.3, y0, y1, y => 11 + out + 2.5 * smooth((y - 70) / 30), 8 + out, 4);

// ================================================================ SILVER I - HAUBERK
// the mail spreading from the neck onto the shoulders, under any of the helms
const coifSpread = p => sdTube(p, 0, 0, 99, 110, y => 14.5 + Math.max(0, 108 - y) * 0.55, y => 12 + Math.max(0, 108 - y) * 0.4, 2);
// HELM MOCKS (2026-11-28, the user: "something a bit more medieval"): drop-in helms over the hauberk's mail
const HAUBERK_HELMS = {
  // A: a GREAT HELM - a flat-topped barrel over the whole head, a cross of eye slits and breaths, a brass cross down the face
  // no mail spreading below it (the user, 2026-11-28: tucked in under the armour) - its rim overlaps the hauberk's collar
  great: () => [{ piece: 'helm', outR: 4, sdf: p => 0.75 *
      Math.max(sdRoundBox(p, v3(0, 120.5, 0.4), v3(18.8, 17.5, 17.4), 6), 103 - p.y),   // a rounded box: an elliptic barrel let the boxy head's corners through
    color: (p, n) => {
      if (p.y < 105.5) return mail3(M.steel, p, n);
      const front = p.z > 6;
      if (front && Math.abs(p.y - 119) < 1.1 && Math.abs(p.x) > 1.4 && Math.abs(p.x) < 13) return tone(M.steelDk, 0);   // the eye slits
      if (front && Math.abs(p.x) < 1.4 && p.y > 106 && p.y < 131) return tone(M.gold, p.x < 0 ? 4 : 2);                // the brass cross, upright
      if (front && Math.abs(p.y - 121.3) < 0.7 && Math.abs(p.x) < 13.5) return tone(M.gold, 3);                          // and across over the slits
      if (front && p.x > 4 && p.x < 11 && p.y > 108 && p.y < 114 && (Math.round(p.x) + Math.round(p.y)) % 3 === 0) return tone(M.steelDk, 0);   // breaths
      if (Math.abs(p.y - 134.5) < 0.6) return tone(M.steel, 1);                                                            // the crown plate's seam
      return tone(M.steel, Math.max(2, ltn(n)));   // never the darkest tone: the barrel's back corners read as black bars
    } }],
  // B: a NORMAN NASAL HELM - a conical helm with a brow band and a nasal bar, worn over the coif
  nasal: () => [...coifHelm(15.5), { piece: 'helm', outR: 4, sdf: p => {
      const t = Math.max(0, Math.min(1, (p.y - 125) / 20)), rx = 19.6 * (1 - t) + 1.2 * t, rz = 18.4 * (1 - t) + 1.2 * t;
      const cone = Math.max((Math.hypot(p.x / rx, (p.z - 0.3) / rz) - 1) * Math.min(rx, rz) * 0.7, 125 - p.y, p.y - 145);
      const nasal = sdRoundBox(p, v3(0, 118.5, 17.4), v3(1.0, 7, 1), 0.5);
      return 0.75 * Math.min(cone, nasal);
    },
    color: (p, n) => {
      if (p.y < 125.5 && p.z > 15) return tone(M.steel, p.x < 0 ? 4 : 2);                                                 // the nasal
      if (p.y < 128) { const a = Math.atan2(p.z, p.x) * 19; return Math.abs(((a % 6) + 6) % 6 - 3) < 0.6 && p.y > 126.4 ? tone(M.steel, 5) : tone(M.steelDk, p.y > 127 ? 4 : 2); }
      if (Math.abs(p.x) < 0.8 && p.z > 0) return tone(M.steel, 5);                                                         // the ridge to the point
      return lit(M.steel, n, 0);
    } }],
  // C: a BASCINET WITH AVENTAIL - a skull rising to a point at the back, open at the face, a mail curtain from its rim to
  // the shoulders round the face and neck
  bascinet: () => [{ piece: 'helm', outR: 4, sdf: p => {
      // the face opening: an ARCH across the front, its brow at the hairline (124.5) falling to 123 at the temples - a flat
      // cut through the front showed a straight brow with notched corners and the hair above the eyes (the user, 2026-11-28)
      const browAt = x => 124.5 - x * x * 0.0095;
      const open = p.z > 2 && Math.abs(p.x) < 12.8 && p.y < browAt(p.x) ? Math.min(12.8 - Math.abs(p.x), browAt(p.x) - p.y, p.z - 2) : -99;
      const skull = Math.max(sdEllipsoid(p, v3(0, 125.5, -0.8), v3(21, 17 + Math.max(0, -p.z) * 0.12, 19.8)), 120 - p.y, open);
      const aventail = Math.max(Math.abs(sdTube(p, 0, 0.3, 99, 124, y => 19.1 + Math.max(0, 115 - y) * 0.35, y => 17.6 + Math.max(0, 115 - y) * 0.25, 2)) - 1.2,
        p.z > 0 && p.y > 106.5 && Math.abs(p.x) < 12.5 ? 0.8 : -99, p.y - 124);
      return 0.75 * Math.min(skull, aventail, Math.max(coifSpread(p), 99 - p.y, p.y - 106));
    },
    color: (p, n) => {
      if (p.y < 122.6) return mail3(M.steel, p, n);
      if (Math.abs(p.y - 123.2) < 0.7) { const a = Math.atan2(p.z, p.x) * 19; return Math.abs(((a % 4) + 4) % 4 - 2) < 0.6 ? tone(M.gold, 4) : tone(M.leatherDk, 3); }   // the vervelles on a leather band
      if (Math.abs(p.x) < 0.8 && p.y > 130) return tone(M.steel, 5);
      return lit(M.steel, n, 0);
    } }],
};
// today's helm: the coif and its riveted skullcap
const coifHelm = (open = 12.5) => [
    // the coif: mail over the head and neck, opening on the face, spreading onto the shoulders
    { piece: 'helm', outR: 4, sdf: p => {
        const hood = sdRoundBox(p, v3(0, 121, 0.3), v3(18.5, 16.5, 16.5), 9);
        const spread = sdTube(p, 0, 0, 99, 110, y => 14.5 + Math.max(0, 108 - y) * 0.55, y => 12 + Math.max(0, 108 - y) * 0.4, 2);
        const face = p.z > 0 && p.y > 106.5 && p.y < 127 && Math.abs(p.x) < open ? 0.8 : -99;
        return 0.75 * Math.max(Math.min(hood, spread), 99 - p.y, face);
      },
      color: (p, n) => mail3(M.steel, p, n) },
    // the skullcap riveted over it, a dark band at its rim
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.max(sdEllipsoid(p, v3(0, 126.5, 0.3), v3(21, 14.5, 19)), 128.5 - p.y),
      color: (p, n) => {
        if (p.y < 130.5) { const a = Math.atan2(p.z, p.x) * 19; return Math.abs(((a % 6) + 6) % 6 - 3) < 0.6 && p.y > 129.4 ? tone(M.steel, 5) : tone(M.steelDk, p.y > 129.5 ? 4 : 2); }
        return lit(M.steel, n, 0);
      } }];
// the GREAT HELM is the hauberk's (the user's pick, 2026-11-28); the others stay as the mock's rows
function hauberk3d(helm = 'great') {
  return [
    ...(helm === 'coif' ? coifHelm() : HAUBERK_HELMS[helm]()),
    // pauldrons: a domed cap over a lower lame
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * 16.8, Y(39), 0), v3(8.2, 4, 8.6)), sdEllipsoid(p, v3(s * 16.2, Y(33), 0), v3(8.8, 5.4, 9.2))),
      color: (p, n) => {
        if (p.y < Y(33) - 3.6 && p.y > Y(39) + 1) return tone(M.steel, 1);                      // the cap's lower edge over the lame
        if (Math.abs(p.z) < 1 && Math.abs(p.y - Y(32)) < 0.8 && Math.abs(p.x - s * 20.5) < 1.2) return tone(M.steel, 5);   // the rivet
        return lit(M.steel, n, 0);
      } })),
    // the hauberk: mail round the torso
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => mail3(M.steel, p, n) },
    // the surcoat over it, front and back (a tabard, open at the sides), its top edge white
    { piece: 'surcoat', outR: 4, sdf: p => Math.max(torsoTube(2.6, 73.5, SHOULDER_Y + 1)(p), Math.abs(p.x) - 9.5),
      color: (p, n) => p.y > SHOULDER_Y - 0.5 ? tone(M.white, 4) : tone(M.blue, Math.max(2, Math.min(4, ltn(n)))) },
    // the belt, its steel buckle, the strap end hanging at the far side of the buckle
    // laid on after the surcoat and the panels (layerBias): their outlines buried the thin belt in the game's front view
    { piece: 'belt', outR: 4, layerBias: 20, sdf: p => Math.min(sdTube(p, 0, 0.3, Y(62), Y(57), 14.3, 11, 1.5), sdRoundBox(p, v3(4.2, Y(66), 11.3), v3(1.4, 4.4, 0.8), 0.5)),
      color: (p, n) => {
        if (p.z > 9 && Math.abs(p.x - 0) < 2.6 && p.y > Y(63) && p.y < Y(56)) return Math.abs(p.x) < 1 && Math.abs(p.y - Y(59.5)) < 1.6 ? tone(M.leatherDk, 2) : tone(M.steel, p.x < -1.5 || p.y > Y(57) ? 5 : 3);
        return tone(M.leatherDk, p.y > Y(57.5) ? 4 : p.y < Y(61.5) ? 2 : 3);
      } },
    { piece: 'buckle', outR: 3, layerBias: 21, sdf: p => sdRoundBox(p, v3(0, Y(59.5), 11.6), v3(2.6, 3.3, 0.9), 0.5),
      color: (p, n) => Math.abs(p.x) < 1 && Math.abs(p.y - Y(59.5)) < 1.6 ? tone(M.leatherDk, 2) : tone(M.steel, p.x < -1.5 || p.y > Y(57) ? 5 : 3) },
    // below the belt: the hauberk's mail skirt to mid-thigh, and the surcoat's four panels, split front, back and sides
    { piece: 'skirt', outR: 4, sdf: p => sdTube(p, 0, 0.3, legY(80), Y(61) + 1, y => 13.6 + (Y(61) - y) * 0.06, y => 10.2 + (Y(61) - y) * 0.05, 2),
      color: (p, n) => mail3(M.steel, p, n) },
    { piece: 'panels', outR: 4, sdf: p => {
        const r = y => 1 + (Y(61) - y) * 0.035;
        const shell = Math.abs(sdTube(p, 0, 0.3, legY(91), Y(61) + 1, y => 14.6 + r(y), y => 11.2 + r(y), 1)) - 0.9;
        const split = 1.2 - Math.abs(p.x), sides = Math.abs(p.x) - 10.5;
        return Math.max(shell, split, sides, legY(91) - p.y, p.y - Y(61) - 1);
      },
      color: (p, n) => tone(M.blue, Math.max(2, Math.min(4, ltn(n) + (Math.abs(p.x) < 2.4 ? -1 : 0)))) },
    // the grey cloak on a chain: two clasps at the collar bones, the chain sagging across the chest
    { piece: 'cape', outR: 4, sdf: plainCape({ bottom: legY(110), w0: 18.5, w1: 25.5, sweep: 5.5 }).sdf,
      color: (p, n, nb) => {
        if (nb.z > 0) return tone(M.wool, p.x < 0 ? 3 : 2);   // the lining, lit on the near flank as the front art's
        const fold = Math.abs(((p.x + 40) % 11) - 5.5) < 0.7 && p.y < 70;
        return tone(M.wool, Math.max(1, Math.min(3, ltn(n) - (fold ? 1 : 0))));
      } },
    { piece: 'clasps', outR: 3, sdf: p => {
        const discs = Math.min(...[-1, 1].map(s => sdEllipsoid(p, v3(s * 9, Y(33), 9.8), v3(2.6, 2.6, 1.4))));
        const sag = x => Y(33) - Math.sin(Math.max(0, Math.min(1, (x + 7.5) / 15)) * Math.PI) * 3.4;
        const chain = Math.max(Math.hypot(p.y - sag(p.x), p.z - (10.2 + 0.4 * Math.cos(p.x / 9))) - 0.9, Math.abs(p.x) - 7.5);
        return Math.min(discs, chain);
      },
      color: (p, n) => Math.abs(p.x) < 7 ? tone(M.steel, Math.round(p.x) % 2 ? 4 : 2) : lit(M.steel, n, 1) },
    // gloves: mail from the elbow to the fist, a leather band at the wrist's start
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => sdCapsule(p, lerp3(A.el, A.wr, 0.02), A.wr, 5.0),
      color: (p, n) => { const t = alongFore(p, A); return Math.abs(t - 0.2) < 0.045 ? tone(M.leather, t < 0.2 ? 4 : 2) : mail3(M.steel, p, n); } }; }),
    // chausses: mail down the shin, a domed knee cap; leather shoes
    ...bothSides('chausse', s => ({ outR: 4, sdf: p => Math.min(sdCapsule(p, v3(s * LEG_X, 33, 0.4), v3(s * LEG_X, 9, 0.4), 5.0), sdEllipsoid(p, v3(s * LEG_X, 33.5, 1.6), v3(5.6, 4.6, 5.2))),
      color: (p, n) => p.y > 29.5 && p.z > -2 ? lit(M.steel, n, 0) : mail3(M.steel, p, n) })),
    ...bothSides('shoe', s => ({ outR: 4, sdf: p => Math.min(sdRoundBox(p, v3(s * LEG_X, 4, 2.2), v3(5.4, 4, 7.2), 2), sdCapsule(p, v3(s * LEG_X, 9, 0.4), v3(s * LEG_X, 6, 0.4), 5.4)),
      color: (p, n) => tone(M.leatherDk, p.y > 8.4 ? 4 : Math.max(2, Math.min(3, ltn(n)))) })),
  ];
}

// ================================================================ SILVER II - KETTLE
function kettle3d() {
  const brimY = r => 128.2 - Math.max(0, r - 16) * 0.12;   // the brim's height at radius r: drooping a little outward
  return [
    // the kettle hat: a dome with a comb, a broad brim all round, leather chin straps
    { piece: 'helm', outR: 4, sdf: p => {
        const dome = Math.max(sdEllipsoid(p, v3(0, 128.4, 0.3), v3(17.6, 13, 16.8)), 128.6 - p.y);
        const r = Math.hypot(p.x, (p.z - 0.3) * 1.05);
        const brim = 0.8 * Math.max(Math.abs(p.y - brimY(r)) - 1.3, r - 28.5, 14 - r);
        return 0.75 * Math.min(dome, brim);
      },
      color: (p, n) => {
        const r = Math.hypot(p.x, (p.z - 0.3) * 1.05);
        if (r > 15.5 && p.y < 130.5) return tone(M.steel, n.y > 0.4 ? 5 : n.y < -0.4 ? 1 : 3);              // the brim: lit above, dark under
        if (Math.abs(p.x) < 0.9 && p.y > 131) return tone(M.steel, p.x < 0 ? 5 : 2);                     // the comb
        return lit(M.steel, n, 0);
      } },
    ...[1, -1].map(s => ({ piece: 'helm', outR: 3, sdf: p => sdCapsule(p, v3(s * 16.2, 126.5, -0.5), v3(s * 15.4, 109, -1.5), 0.9),
      color: (p, n) => tone(M.leatherDk, s < 0 ? 3 : 2) })),
    // stepped spaulders: three lames down the arm, each a rivet
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(...[0, 1, 2].map(i => sdEllipsoid(p, v3(s * (16.5 + i * 0.6), Y(31 + i * 4.5), 0), v3(8.4 - i * 0.3, 4, 8.8 - i * 0.3)))),
      color: (p, n) => {
        const i = Math.max(0, Math.min(2, Math.round((Y(31) - p.y) / 4.5))), yc = Y(31 + i * 4.5);
        if (p.y < yc - 2.7) return tone(M.steel, 1);
        if (Math.abs(p.z) < 1 && Math.abs(p.y - (yc + 1.6)) < 0.8 && Math.abs(p.x - s * (19 + i * 0.6)) < 1) return tone(M.steel, 5);
        return lit(M.steel, n, 0);
      } })),
    // the brigandine: green, a seam every 6 round it, steel rivets between in staggered rows; a mail collar at the neck
    { piece: 'torso', outR: 4, sdf: torsoTube(1.6, 73, SHOULDER_Y + 2),
      color: (p, n) => {
        const arc = Math.atan2(p.z, p.x) * 13, u = ((arc % 6) + 6) % 6;
        if (u < 0.8) return tone(M.forest, 1);
        const row = Math.round((p.y - 75) / 3.1), ru = ((arc + (row % 2 ? 1.5 : 0)) % 3 + 3) % 3;
        if (Math.abs(p.y - (75 + row * 3.1)) < 0.6 && ru > 1.1 && ru < 2.1 && p.y < 103) return tone(M.steel, 5);
        return tone(M.forest, Math.max(2, Math.min(4, ltn(n))));
      } },
    { piece: 'collar', outR: 4, sdf: p => sdTube(p, 0, 0.3, SHOULDER_Y + 1, Y(26), 11.5, 9.6, 1.5), color: (p, n) => mail3(M.steel, p, n) },
    // the belt, the buckle, the dagger on the far hip (the character's left): its grip, guard and sheath
    { piece: 'belt', outR: 4, sdf: p => sdTube(p, 0, 0.3, Y(61), Y(57), 14.4, 11.1, 1.5),
      color: (p, n) => p.z > 9 && Math.abs(p.x) < 2.4 && p.y > Y(62) && p.y < Y(56) ? tone(M.steel, p.x < -1 || p.y > Y(57) ? 5 : 3) : tone(M.leatherDk, p.y > Y(57.5) ? 4 : p.y < Y(60.5) ? 2 : 3) },
    { piece: 'dagger', outR: 3, sdf: p => {
        const x = 11.2, z = 10.8;
        const grip = sdCapsule(p, v3(x, Y(54), z), v3(x, Y(62), z), 1.1);
        const guard = sdEllipsoid(p, v3(x, Y(63), z), v3(3, 1.4, 1.6));
        const sheath = sdCapsule(p, v3(x, Y(64) - 1, z - 0.2), v3(x + 0.6, legY(78), z - 1.2), 1.2);
        return Math.min(grip, guard, sheath);
      },
      color: (p, n) => {
        if (p.y > Y(62.5)) return tone(M.leatherDk, p.x < 11.2 ? 4 : 2);
        if (p.y > Y(63.8)) return lit(M.steel, n, 1);
        if (p.y < legY(77.5)) return tone(M.steel, 4);
        return tone(M.leather, p.x < 11.4 ? 4 : 2);
      } },
    // the skirt below the belt, split at the front, studded
    { piece: 'skirt', outR: 4, sdf: p => Math.max(sdTube(p, 0, 0.3, legY(71), Y(61) + 1, y => 14 + (Y(61) - y) * 0.08, y => 10.8 + (Y(61) - y) * 0.06, 1.5), 1 - Math.abs(p.x) + (p.z < 0 ? 9 : 0)),
      color: (p, n) => {
        const arc = Math.atan2(p.z, p.x) * 13, row = [legY(64), legY(67)].findIndex(y => Math.abs(p.y - y) < 0.6);
        if (row >= 0 && ((arc + row * 1.5) % 3 + 3) % 3 < 0.9) return tone(M.steel, 5);
        return tone(M.forest, Math.max(2, Math.min(4, ltn(n))));
      } },
    // padded hose over the thighs, quilted, a small steel cop at the knee with a wing to the outside
    ...bothSides('hose', s => ({ outR: 4, sdf: p => Math.min(sdCapsule(p, v3(s * LEG_X, HIP_Y + 6, 0), v3(s * LEG_X, 36, 0.3), 5.4),
        sdEllipsoid(p, v3(s * LEG_X, 34.5, 1.8), v3(5, 4.2, 4.8)), sdEllipsoid(p, v3(s * (LEG_X + 4.2), 34.5, 0.6), v3(1.8, 3.4, 3))),
      color: (p, n) => {
        if (p.y < 38.8) return lit(M.steel, n, 0);
        const u = ((Math.atan2(p.z, p.x - s * LEG_X) * 5.5) % 3 + 3) % 3;
        return u < 0.8 ? tone(M.forest, 1) : tone(M.forest, Math.max(2, Math.min(4, ltn(n) + (s > 0 ? -1 : 0) + (Math.round(p.y) % 6 === 0 ? -1 : 0))));
      } })),
    // tall riding boots: a turned-down linen cuff, dagged; two buckled straps
    ...bothSides('boot', s => ({ outR: 4, sdf: p => Math.min(sdCapsule(p, v3(s * LEG_X, legY(98), 0.3), v3(s * LEG_X, 7, 0.3), 5.0),
        sdRoundBox(p, v3(s * LEG_X, 3.6, 2.2), v3(5.4, 3.6, 7.3), 2), sdTube(p, s * LEG_X, 0.3, legY(101.5), legY(97), 6, 6, 1)),
      color: (p, n) => {
        if (p.y > legY(101) + ((Math.round(Math.atan2(p.z, p.x - s * LEG_X) * 3) % 2) ? -1.2 : 0)) return tone(M.linen, p.y > legY(97.6) ? 4 : 3);
        if ([106, 112].some(r => Math.abs(p.y - legY(r)) < 0.9)) return Math.abs(p.x - s * LEG_X - 1) < 0.8 && p.z > 3 ? tone(M.steel, 5) : tone(M.leatherDk, 3);
        if (p.y < 3.8) return tone(M.leatherDk, 2);
        return tone(M.leather, Math.max(2, Math.min(4, ltn(n))));
      } })),
    // half gauntlets: a flared steel cuff on the forearm, lamed steel over the fist
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.38), lerp3(A.el, A.wr, 0.66), 5.6), sdCapsule(p, lerp3(A.el, A.wr, 0.66), A.wr, 5.0)),
      color: (p, n) => { const t = alongFore(p, A); if ([0.5, 0.74, 0.86].some(k => Math.abs(t - k) < 0.025)) return tone(M.steel, 1); return lit(M.steel, n, 0); } }; }),
    // the dagged capelet: over the shoulders to the hips, its hem cut into rounded dags
    { piece: 'cape', outR: 4, sdf: plainCape({ bottom: 58, w0: 19.5, w1: 24.5, sweep: 2, wrap: 0.9,
        hem: x => 58 + 4 * (1 - Math.abs(Math.sin((x + 24) * Math.PI / 7))) }).sdf,
      color: (p, n, nb) => nb.z > 0 ? tone(M.forest, 1) : tone(M.forest, Math.max(1, Math.min(3, ltn(n)))) },
  ];
}

// ================================================================ SILVER III - SENTINEL
function sentinel3d() {
  return [
    // the sallet: a dome with a comb, its tail flaring out behind past the shoulders; a bevor up to the mouth, closed
    // round the neck as a gorget (the helm is baked against the head alone: an open bevor showed through the neck)
    { piece: 'helm', outR: 4, sdf: p => {
        const dome = Math.max(sdEllipsoid(p, v3(0, 124.6, 0.3), v3(20.6, 15.2, 19.4)), 124.4 - p.y);
        // the tail: a flaring shell from the rim down and out, round the back and the sides
        const t = Math.max(0, Math.min(1, (125 - p.y) / 12)), rx = 19.6 + t * 5.5, rz = 18.2 + t * 4;
        const ring = (Math.hypot(p.x / rx, (p.z - 0.3) / rz) - 1) * Math.min(rx, rz);
        const tail = Math.max(Math.abs(ring) - 1.1, p.y - 125.5, 112.5 - p.y, p.z - (-1 + (125 - p.y) * -0.35));
        return 0.75 * Math.min(dome, 0.8 * tail);
      },
      color: (p, n) => {
        if (Math.abs(p.x) < 0.9 && p.y > 129) return tone(M.steel, p.x < 0 ? 5 : 1);   // the comb
        if (p.y > 124.4 && p.y < 126 && p.z > -2) return tone(M.steel, 1);           // the rim's shadow
        return lit(M.steel, n, 0);
      } },
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.max(Math.abs(sdEllipsoid(p, v3(0, 104, 1.0), v3(16.5, 9.5, 14.5))) - 1.3, p.y - 110.5, 99.5 - p.y),
      color: (p, n) => { const s = lameAt(p, 105.5); return s ? tone(M.steel, s) : lit(M.steel, n, 0); } },
    // big lamed pauldrons: a main plate, three lames below, a raised guard at the neck
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(
        sdEllipsoid(p, v3(s * 16, Y(35), 0), v3(10.2, 6.6, 10.4)),
        ...[1, 2, 3].map(i => sdEllipsoid(p, v3(s * (16.6 + 0.6 * i), Y(39 + i * 3.5), 0), v3(8.4 - i * 0.4, 3, 8.8 - i * 0.4))),
        sdRoundBox(p, v3(s * 11.5, Y(27.5), 0), v3(1.1, 3.4, 6.5), 0.8)),
      color: (p, n) => {
        if (p.y > Y(31) && Math.abs(p.x - s * 11.5) < 1.6) return tone(M.steel, s < 0 ? 4 : 3);   // the neck guard, bevelled
        for (const i of [0, 1, 2, 3]) { const y = i ? Y(39 + i * 3.5) - 2.4 : Y(35) - 5.6; if (Math.abs(p.y - y) < 0.6) return tone(M.steel, 1); }
        return lit(M.steel, n, 0);
      } })),
    // the breastplate: a ridge down the middle, a plackart rising to a point over its lower half, a lit collar
    { piece: 'torso', outR: 4, sdf: p => Math.min(torsoTube(1.8, 73.5, SHOULDER_Y + 3)(p), sdEllipsoid(p, v3(0, 92, 7.6), v3(11.5, 10, 3.6))),
      color: (p, n) => {
        if (p.y > SHOULDER_Y + 1.5) return tone(M.steel, p.y > SHOULDER_Y + 2.4 ? 5 : 3);
        const plackTop = Y(51) + Math.max(0, 1 - Math.abs(p.x) / 11) * (Y(45) - Y(51));
        if (p.z > 2 && Math.abs(p.y - plackTop) < 0.6) return tone(M.steel, 1);
        if (p.z > 6 && Math.abs(p.x) < 1.1 && p.y > plackTop + 1 && p.y < Y(31)) return tone(M.steel, p.x < 0 ? 5 : 2);   // the ridge
        return lit(M.steel, n, p.z > 2 && p.y < plackTop ? -0.0 : 0);
      } },
    // the belt with steel studs round it
    { piece: 'belt', outR: 4, sdf: p => sdTube(p, 0, 0.3, Y(61), Y(58), 14.4, 11.1, 1.2),
      color: (p, n) => { const u = ((Math.atan2(p.z, p.x) * 13 % 5) + 5) % 5; return u < 1.4 ? tone(M.steel, u < 0.7 ? 5 : 2) : tone(M.leatherDk, p.y > Y(58.5) ? 4 : 2); } },
    // the faulds below it, and two tassets over the thighs, lamed
    { piece: 'faulds', outR: 4, sdf: p => sdTube(p, 0, 0.3, legY(68), Y(61) + 1, y => 14.2 + (Y(61) - y) * 0.1, y => 11 + (Y(61) - y) * 0.08, 1.5),
      color: (p, n) => { const s = lameAt(p, legY(64)); return s ? tone(M.steel, s) : lit(M.steel, n, 0); } },
    ...bothSides('tasset', s => ({ outR: 4, sdf: p => {
        const zc = 10.4 + (legY(67) - p.y) * 0.12 - Math.max(0, Math.abs(p.x - s * 7) - 3) * 0.6;
        return 0.7 * Math.max(Math.abs(p.z - zc) - 1.1, Math.abs(p.x - s * 7.5) - 6, p.y - legY(67), legY(83) + Math.max(0, Math.abs(p.x - s * 7.5) - 2) * 0.9 - p.y);
      },
      color: (p, n) => { for (const r of [71, 75, 79]) { const k = lameAt(p, legY(r)); if (k) return tone(M.steel, k); } return lit(M.steel, n, 0); } })),
    // cuisses on the thighs below the tassets, the knee cop with its fan wing to the outside
    ...bothSides('cuisse', s => ({ outR: 4, sdf: p => Math.min(sdCapsule(p, v3(s * LEG_X, legY(80), 0.3), v3(s * LEG_X, 37, 0.3), 5.3),
        sdEllipsoid(p, v3(s * LEG_X, 34.6, 1.8), v3(5.2, 4.4, 5)), sdEllipsoid(p, v3(s * (LEG_X + 4.4), 34.6, 0.4), v3(2.4, 4.6, 3.8))),
      color: (p, n) => lit(M.steel, n, 0) })),
    // greaves, and lamed sabatons
    ...bothSides('greave', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, 30, 0.4), v3(s * LEG_X, 9, 0.4), 5.1),
      color: (p, n) => Math.abs(p.x - s * LEG_X + 0.5) < 0.6 && p.z > 3 && p.y < 28 ? tone(M.steel, 5) : lit(M.steel, n, 0) })),
    ...bothSides('sabaton', s => ({ outR: 4, sdf: p => Math.min(sdRoundBox(p, v3(s * LEG_X, 4, 2.2), v3(5.6, 4, 7.4), 2), sdCapsule(p, v3(s * LEG_X, 9, 0.4), v3(s * LEG_X, 6, 0.4), 5.6)),
      color: (p, n) => { for (const y of [legY(114), legY(117)]) { const k = lameAt(p, y); if (k) return tone(M.steel, k); } return lit(M.steel, n, 0); } })),
    // gauntlets: a flared cuff, lamed over the fist
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.18), lerp3(A.el, A.wr, 0.6), 5.9), sdCapsule(p, lerp3(A.el, A.wr, 0.6), A.wr, 5.0)),
      color: (p, n) => { const t = alongFore(p, A); if ([0.22, 0.68, 0.8, 0.92].some(k => Math.abs(t - k) < 0.025)) return tone(M.steel, 1); return lit(M.steel, n, 0); } }; }),
    // the long navy cape
    { piece: 'cape', outR: 4, sdf: plainCape({ bottom: legY(116), w0: 19, w1: 27, sweep: 3.5 }).sdf,
      color: (p, n, nb) => {
        if (nb.z > 0) return tone(M.navy, 2);
        const fold = Math.abs(((p.x + 40) % 12) - 6) < 0.7 && p.y < 66;
        return tone(M.navy, Math.max(1, Math.min(4, ltn(n) - (fold ? 1 : 0))));
      } },
  ];
}

// ================================================================ SILVER IV - VARANGIAN (a mock, 2026-11-28)
// Viking, NO back piece (the user: worn under any cloak). sets.js varangian is its front art.
const furOn = (r, p, n, bias = 0) => {
  const h = ((Math.round(p.x * 1.3) * 7 + Math.round((p.y + Math.round(p.x) % 3) / 2.2) * 13 + Math.round(p.z) * 3) % 5 + 5) % 5;
  return tone(r, Math.max(1, Math.min(4, ltn(n) + (h === 0 ? -2 : h === 4 ? 1 : 0) + bias)));
};
const furLump = p => 0.9 * Math.abs(Math.sin(p.x * 1.3 + p.z * 0.9) * Math.cos(p.y * 1.1));
// the Varangian's helms: the spectacle helm (the mock's first), and four more (the user, 2026-11-28: "3-4 more helmet options")
const eyeRing = p => Math.hypot((Math.abs(p.x) - 6.5) / 4.9, (p.y - 117.2) / 4.3);
// a plate a little proud of the face, kept where keep(p) says (spectacles, masks, cheek plates)
const facePlate = (keep, grow = 0) => p => 0.75 * Math.max(Math.abs(sdRoundBox(p, HEAD, v3(16.7 + grow, 15.2 + grow, 14.7 + grow), 6.5)) - 0.8, keep(p) ? -1 : 0.8);
// the rounded cap every Varangian helm but the nasal shares: to the brow, clear of the head's back corners; a band round its rim
const varangianCap = p => Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(20.8, 15.4, 20)), 121.4 - p.y);
const browBand = (r, p) => { const a = Math.atan2(p.z, p.x) * 19; return Math.abs(((a % 5) + 5) % 5 - 2.5) < 0.6 && Math.abs(p.y - 122.8) < 0.7 ? tone(r, 5) : tone(r, p.y > 123.6 ? 5 : p.y < 122 ? 1 : 3); };
const VARANGIAN_HELMS = {
  // A: SPECTACLES - the cap with bands crossing over the top and a knob; a ring round each eye joined at the nasal
  spectacle: () => [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(varangianCap(p), sdEllipsoid(p, v3(0, 140.2, 0.3), v3(1.8, 1.6, 1.8))),
      color: (p, n) => {
        if (p.y > 139) return tone(M.steel, p.x < 0 ? 5 : 3);
        if (p.y < 124.3) return browBand(M.steel, p);
        if (Math.abs(p.x) < 1.1 || Math.abs(p.z - 0.3) < 1.1) return tone(M.steel, (p.x < 0 || p.z > 0.3) && n.y > -0.2 ? 5 : 2);
        return lit(M.steel, n, 0);
      } },
    // outlined thin (1): a 4-texel outline swallowed the face round it
    { piece: 'guard', outR: 1, sdf: p => Math.max(facePlate(p => { const r = eyeRing(p); return (r < 1.0 && r > 0.66) || (Math.abs(p.x) < 1.5 && p.y > 110.5 && p.y < 123) || (p.y > 120.6 && p.y < 123 && Math.abs(p.x) < 11.5); })(p), 0.75 * (4 - p.z)),
      color: (p, n) => tone(M.steel, Math.max(2, Math.min(4, ltn(n) + (p.y > 120.6 ? 1 : 0)))) },
  ],
  // B: NASAL - a pointed helm of four riveted plates, a brow band and a nasal; no mail
  nasal: () => [
    { piece: 'helm', outR: 4, sdf: p => {
        const u = Math.max(0, (p.y - 121) / 24), r = 21.6 * Math.min(Math.sqrt(Math.max(0, 1 - u * u)), 1.75 * (1 - u));
        const cone = Math.max((Math.hypot(p.x, (p.z + 0.6) / 0.97) - r) * 0.55, 121.4 - p.y, p.y - 145);
        return 0.75 * Math.min(cone, sdRoundBox(p, v3(0, 116.8, 15.4), v3(1.2, 6.2, 0.9), 0.5));
      },
      color: (p, n) => {
        if (p.y < 121.4) return tone(M.steel, p.x < 0 ? 4 : 2);                             // the nasal
        if (p.y < 124.3) return browBand(M.steel, p);
        const a = Math.atan2(p.z + 0.3, p.x) * 180 / Math.PI, k = ((a - 45) % 90 + 90) % 90;
        if (k < 4 || k > 86) return tone(M.steel, Math.round(p.y) % 3 ? 1 : 5);           // the seams between the plates, riveted
        return lit(M.steel, n, 0);
      } },
  ],
  // C: WOLF - a wolf's pelt worn over the head: the upper jaw over the brow, its teeth, the ears up, the hide down the neck
  wolf: () => [
    { piece: 'helm', outR: 4, sdf: p => {
        const pelt = sdEllipsoid(p, v3(0, 123.5, -1.2), v3(21, 18.6, 20.6));   // rounded: a box read as a fur crate
        const open = p.z > 3 && Math.abs(p.x) < 13.2 && p.y < 124.5 ? Math.min(13.2 - Math.abs(p.x), 124.5 - p.y, p.z - 3) : -99;
        const hide = Math.max(pelt, 106 + Math.max(0, p.z) * 0.35 - p.y, open) - furLump(p);
        const ears = Math.min(...[-1, 1].map(s => sdEllipsoid(p, v3(s * 9.4, 140.5, -2), v3(3.8, 6.4, 2.4))));
        return 0.75 * Math.min(hide, ears, sdCapsule(p, v3(0, 129, 12), v3(0, 126.8, 22), 3.6));
      },
      color: (p, n) => {
        if (p.z > 15.5 && p.y > 122 && Math.abs(p.x) < 5) {                                // the muzzle, lighter than the pelt
          if (p.z > 23.6 || (p.z > 21.6 && p.y > 127.4)) return tone(M.leatherDk, 1);       // its nose
          if (p.y < 125.4) return tone(M.white, (Math.round(p.z * 0.9 + p.x) % 2) ? 5 : 3); // the teeth
          return tone(M.fur, Math.max(3, Math.min(5, ltn(n) + 1)));
        }
        if (p.y > 135 && Math.abs(Math.abs(p.x) - 9.6) < 1.6 && p.z > -1) return tone(M.fur, 1);   // inside the ears
        return furOn(M.fur, p, n);
      } },
  ],
  // D: MASK - the cap with a crest front to back, a full face mask with eye holes, inlaid brows and a carved nose
  mask: () => [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(varangianCap(p), Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(22.4, 17, 21.6)), Math.abs(p.x) - 1.3, 121.4 - p.y)),
      color: (p, n) => {
        if (p.y < 124.3) return browBand(M.steel, p);
        if (Math.abs(p.x) < 1.4) return tone(M.steel, n.y > -0.2 ? 5 : 3);                   // the crest
        return lit(M.steel, n, 0);
      } },
    { piece: 'guard', outR: 1, sdf: facePlate(p => p.z > 3 && p.y > 107.5 && p.y < 123 && Math.abs(p.x) < 13 - Math.max(0, 112 - p.y) * 0.6
        && Math.hypot((Math.abs(p.x) - 6.5) / 3, (p.y - 117.2) / 2.4) > 1),
      color: (p, n) => {
        if (Math.abs(p.y - 121.1) < 0.7 && Math.abs(Math.abs(p.x) - 6.5) < 4.2) return tone(M.gold, 4);   // the brows
        if (Math.abs(p.x) < 1.2 && p.y > 111 && p.y < 121) return tone(M.steel, p.x < 0 ? 5 : 3);         // the nose
        if (Math.abs(p.y - 109.8) < 0.6 && Math.abs(p.x) < 4.5 && Math.round(p.x) % 2 === 0) return tone(M.steelDk, 0);   // the breaths
        return tone(M.steel, Math.max(2, Math.min(4, ltn(n))));
      } },
  ],
  // E: CHEEK GUARDS - the cap's bands and brow in brass, a short nasal, a plate down each cheek and one over the nape
  cheek: () => [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(varangianCap(p),
        facePlate(p => p.z < -6 && Math.abs(p.x) < 13 && p.y > 112 + Math.pow(p.x / 13, 2) * 4 && p.y < 123, 0.4)(p) / 0.75),
      color: (p, n) => {
        if (p.y < 121.4) return Math.abs(p.y - 114.5) < 0.6 && Math.round(p.x) % 4 === 0 ? tone(M.gold, 4) : lit(M.steel, n, 0);   // the nape guard
        if (p.y < 124.3) return browBand(M.gold, p);
        if (Math.abs(p.x) < 1.1 || Math.abs(p.z - 0.3) < 1.1) return tone(M.gold, (p.x < 0 || p.z > 0.3) && n.y > -0.2 ? 4 : 2);
        return lit(M.steel, n, 0);
      } },
    { piece: 'guard', outR: 1, sdf: facePlate(p => (Math.abs(p.x) < 1.4 && p.z > 4 && p.y > 113 && p.y < 123)
        || (Math.abs(p.x) > 8.6 && p.z > -4.5 && p.z < 12.5 && p.y < 123 && p.y > 106.5 + Math.pow(Math.max(0, p.z - 2) / 9.5, 2) * 7)),
      color: (p, n) => {
        if (Math.abs(p.x) < 1.5) return tone(M.gold, p.x < 0 ? 4 : 2);
        if (Math.abs(p.y - 118) < 0.7 && Math.abs(p.z - 3) < 0.8) return tone(M.gold, 4);      // a rivet on each cheek
        return tone(M.steel, Math.max(2, Math.min(4, ltn(n))));
      } },
  ],
};
// the inner pieces (mantle, sleeves, belt, seax, baldric, mail skirt) take a thin outline: Body8 inks each part's ring over
// everything behind it, and at 4 the chest's mail was all ink in the game
function varangian3d(helm = 'cheek') {
  return [
    ...VARANGIAN_HELMS[helm](),
    // the wolf-fur mantle: a ring of fur round the neck and over the shoulders, ragged
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => 0.75 * (sdEllipsoid(p, v3(s * 15.8, Y(33), -0.2), v3(9.4, 6.2, 10)) - furLump(p)),
      color: (p, n) => furOn(M.fur, p, n, s > 0 ? -1 : 0) })),
    { piece: 'mantle', outR: 2, sdf: p => 0.75 * (Math.max(Math.abs(sdTube(p, 0, -0.4, SHOULDER_Y - 3, SHOULDER_Y + 2, 13.6, 11.2, 3)) - 2.6, p.y - SHOULDER_Y - 3) - furLump(p)),
      color: (p, n) => furOn(M.fur, p, n, p.z > 0 ? 0 : -1) },
    // the byrnie: mail round the torso; the red tunic at the neck, its woven trim; the baldric over the right shoulder
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => {
        if (p.z > 6 && p.y > Y(35) - (Math.abs(p.x) * 1.1) && p.y < SHOULDER_Y + 2) return p.y > SHOULDER_Y + 0.6 ? tone((Math.round(p.x) % 2) ? M.linen : M.red, 4) : tone(M.red, Math.max(2, Math.min(4, ltn(n))));
        return mail3(M.steel, p, n);
      } },
    { piece: 'baldric', outR: 1, layerBias: 6, sdf: p => {
        // a band from over the right shoulder (-x) down to the left hip, round the body front and back
        const d = (p.y - 100) + (p.x + 11) * 1.25;   // the band's plane, sloping down to +x
        return 0.75 * Math.max(Math.abs(d) - 1.6, Math.abs(sdTube(p, 0, 0.3, 66, SHOULDER_Y + 6, y => 13.2 + 2.5 * smooth((y - 70) / 30), 9.9, 4)) - 0.8);
      },
      color: (p, n) => {
        if (p.z > 8 && Math.abs(p.x - 0.5) < 1.9 && Math.abs(p.y - Y(44.5)) < 1.9) return tone(M.steel, p.x < 0 ? 5 : 3);   // the silver fitting
        return tone(M.leatherDk, Math.max(2, Math.min(4, ltn(n))));
      } },
    // short mail sleeves on the upper arm, the red tunic sleeve below to the elbow
    ...bothSides('sleeve', s => { const A = arm(s); return { outR: 2, sdf: p => sdCapsule(p, A.sh, lerp3(A.sh, A.el, 0.98), 5.2),
      color: (p, n) => p.y > A.sh.y - 7 ? mail3(M.steel, p, n) : tone(M.red, Math.max(2, Math.min(4, ltn(n)))) }; }),
    // the broad belt, its round silver buckle; the seax across the front below it, the grip to the left
    { piece: 'belt', outR: 2, layerBias: 20, sdf: p => sdTube(p, 0, 0.3, Y(61), Y(56), 14.3, 11.1, 1.5),
      color: (p, n) => {
        if (p.z > 9 && Math.hypot(p.x - 0.5, p.y - Y(58.5)) < 3.1) return Math.hypot(p.x - 0.5, p.y - Y(58.5)) < 1 ? tone(M.steel, 1) : tone(M.steel, p.x < 0 || p.y > Y(58) ? 5 : 3);
        return tone(M.leatherDk, p.y > Y(56.5) ? 4 : p.y < Y(60.5) ? 2 : 3);
      } },
    { piece: 'seax', outR: 1, layerBias: 21, sdf: p => {
        const zc = 11.9 - p.x * p.x * 0.012;   // the sheath lies along the belly's curve
        return Math.min(sdRoundBox(v3(p.x, p.y, p.z - zc), v3(-3.5, Y(63), 0), v3(8.6, 1.5, 0.9), 0.6), sdRoundBox(v3(p.x, p.y, p.z - zc), v3(8.3, Y(63), 0), v3(3.2, 1.3, 0.9), 0.5));
      },
      color: (p, n) => {
        if (p.x > 5) return p.x > 11 ? tone(M.steel, 4) : tone(M.leather, p.y > Y(62.6) ? 4 : 2);   // the grip, its pommel
        if (p.x > 4.2) return tone(M.steel, 3);
        if (p.x < -11.4 || [-8.5, -2.5].some(x => Math.abs(p.x - x) < 0.5)) return tone(M.steel, 4);
        return tone(M.leatherDk, p.y > Y(62.6) ? 4 : p.y < Y(63.6) ? 2 : 3);
      } },
    // below the belt: the byrnie's mail to mid-thigh over the red tunic's skirt to above the knee, its woven hem
    { piece: 'skirt', outR: 2, layerBias: 3, sdf: p => sdTube(p, 0, 0.3, legY(73), Y(61) + 1, y => 14.9 + (Y(61) - y) * 0.1, y => 11.2 + (Y(61) - y) * 0.07, 2),
      color: (p, n) => Math.abs(p.y - legY(73) - 0.5) < 0.6 ? tone(M.steel, 1) : mail3(M.steel, p, n) },
    { piece: 'tunic', outR: 4, sdf: p => sdTube(p, 0, 0.3, legY(82), Y(61) + 1, y => 14.2 + (Y(61) - y) * 0.13, y => 10.8 + (Y(61) - y) * 0.1, 2),
      color: (p, n) => {
        if (p.y < legY(81) + 0.5) return p.y < legY(81.6) ? tone(M.red, 1) : tone((Math.round(Math.atan2(p.z, p.x) * 9) % 2) ? M.linen : M.red, 4);
        return tone(M.red, Math.max(2, Math.min(4, ltn(n))));
      } },
    // wool trousers on the thigh and knee
    ...bothSides('trousers', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, HIP_Y + 2, 0), v3(s * LEG_X, 31, 0.3), 5.4),
      color: (p, n) => tone(M.wool, Math.max(1, Math.min(4, ltn(n) + (s > 0 ? -1 : 0)))) })),
    // leg wraps from the knee to the ankle, wound on a slant, a garter crossing them; soft turnshoes
    ...bothSides('wraps', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, 32, 0.3), v3(s * LEG_X, 9, 0.3), 5.0),
      color: (p, n) => {
        const lx = p.x - s * LEG_X, a = Math.atan2(p.z, lx) * 4.8;
        const g = ((p.y + a) % 8.8 + 8.8) % 8.8, h = ((p.y - a) % 8.8 + 8.8) % 8.8;
        if (g < 0.9 || h < 0.9) return tone(M.leatherDk, ltn(n) > 3 ? 3 : 2);
        return ((p.y - lx * 0.5 - p.z * 0.5) % 3 + 3) % 3 < 1 ? tone(M.linen, 1) : tone(M.linen, Math.max(2, Math.min(4, ltn(n))));
      } })),
    ...bothSides('shoe', s => ({ outR: 4, sdf: p => Math.min(sdRoundBox(p, v3(s * LEG_X, 4, 2.2), v3(5.4, 4, 7.2), 2), sdCapsule(p, v3(s * LEG_X, 9, 0.4), v3(s * LEG_X, 6, 0.4), 5.4)),
      color: (p, n) => p.y > 8.6 ? tone(M.leatherDk, 3) : tone(M.leather, Math.max(2, Math.min(4, ltn(n)))) })),
    // leather bracers from the elbow, two twisted silver arm rings, dark leather over the fist
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.02), lerp3(A.el, A.wr, 0.62), 5.2), sdCapsule(p, lerp3(A.el, A.wr, 0.62), A.wr, 4.9)),
      color: (p, n) => {
        const t = alongFore(p, A);
        if ([0.16, 0.34].some(k => Math.abs(t - k) < 0.035)) return tone(M.steel, ((Math.round(Math.atan2(p.z, p.x - A.el.x) * 3) + Math.round(t * 60)) % 2) ? 5 : 2);
        return t > 0.62 ? tone(M.leatherDk, Math.max(2, Math.min(4, ltn(n)))) : tone(M.leather, Math.max(2, Math.min(4, ltn(n))));
      } }; }),
  ];
}

// FRONT ART for a helm mock (sets.js style, the turned head: face centre x 20.5, skull 17.5), shown in the sheet's first column
const FRONT_HELMS = {
  // the Varangian's helms (sets.js varangian.Head is the cheek guards, option E): the cap over the turned head (skull 17.5, face 20.5), the
  // parts over the face on their own thin-outlined layer, as the spectacles
  'varangian:nasal'() {
    const helm = L(DEPTH.helm), face = L(DEPTH.helm + 0.1); face.outR = 1;
    helm.fill(poly([[-2, 12], [38, 12], [35, 1], [28, -8], [21, -14], [17, -14], [9, -8], [1, 1]]), dome(M.steel, 14, -2, 19, 14));
    helm.line(19, -13, 8, 8, tone(M.steel, 1)); helm.line(19, -13, 31, 8, tone(M.steel, 1));   // the plates' seams
    for (let y = -10; y <= 6; y += 4) { helm.dot(19 - Math.round((y + 13) * 0.52), y, tone(M.steel, 5)); helm.dot(19 + Math.round((y + 13) * 0.57), y, tone(M.steel, 5)); }
    helm.over(rect(-30, 9, 60, 12), (x, y) => tone(M.steel, y === 9 ? 5 : y === 12 ? 1 : 3));
    for (let x = 1; x <= 35; x += 5) rivet(helm, x, 10, M.steel);
    face.fill(rect(20, 12, 21, 22), (x) => tone(M.steel, x === 20 ? 4 : 2));
    return [helm, face];
  },
  'varangian:wolf'() {
    const helm = L(DEPTH.helm), face = L(DEPTH.helm + 0.1); face.outR = 1;
    const pelt = U(ell(17.5, 9, 21, 15).clip(rect(-30, -30, 60, 12)), rect(-4, 8, 2, 27), rect(34, 8, 40, 27),
      poly([[3, -4], [6, -16], [11, -6]]), poly([[25, -6], [30, -16], [33, -4]]));
    helm.fill(shag(pelt, 2), furTex(M.fur));
    for (const [x0, x1] of [[6, 8], [29, 30]]) helm.over(rect(x0, -11, x1, -6), tone(M.fur, 1));   // inside the ears
    // the upper jaw over the brow, pointing out at us: its nose on top, its teeth along the bottom
    const muzzle = poly([[12, 4], [29, 4], [30, 11], [27, 14], [14, 14], [11, 11]]);
    face.fill(muzzle, furTex(M.fur, 1));
    face.fill(rect(18, 4, 23, 6), (x, y) => tone(M.leatherDk, y === 4 ? 2 : 1));
    face.fill(rect(14, 13, 27, 14), (x, y) => tone(M.white, y === 14 ? (x % 2 ? 5 : 2) : 4));
    return [helm, face];
  },
  'varangian:mask'() {
    const helm = L(DEPTH.helm), face = L(DEPTH.helm + 0.1); face.outR = 1;
    helm.fill(ell(17.5, 10, 19, 15).clip(rect(-30, -30, 60, 11)), dome(M.steel, 14, 2, 19, 14));
    helm.fill(rect(19, -8, 22, 10), (x) => tone(M.steel, x === 19 ? 5 : x === 22 ? 2 : 4));   // the crest
    helm.over(rect(-30, 9, 60, 11), (x, y) => tone(M.steel, y === 9 ? 5 : y === 11 ? 1 : 3));
    for (let x = 1; x <= 35; x += 5) rivet(helm, x, 10, M.steel);
    const mask = poly([[6, 12], [35, 12], [35, 20], [31, 26], [10, 26], [6, 20]]).minus(U(ell(14.5, 16, 3, 1.8), ell(26.5, 16, 3, 1.8)));
    face.fill(mask, grad(M.steel));
    for (const cx of [14.5, 26.5]) face.over(rect(cx - 4, 13, cx + 4, 13), tone(M.gold, 4));   // the inlaid brows
    face.over(rect(20, 14, 21, 22), (x) => tone(M.steel, x === 20 ? 5 : 2));                     // the nose
    for (let x = 16; x <= 25; x += 2) face.dot(x, 24, tone(M.steelDk, 0));                       // the breaths
    return [helm, face];
  },
  'varangian:cheek'() { return varangian.Head(); },
  'varangian:spectacle'() {
    const helm = L(DEPTH.helm);
    // the cap: a rounded dome down to the brow, its bands crossing at the top
    helm.fill(ell(17.5, 10, 19, 15).clip(rect(-30, -30, 60, 11)), dome(M.steel, 14, 2, 19, 14));
    helm.over(rect(20, -5, 21, 10), (x) => tone(M.steel, x === 20 ? 5 : 2));          // the band front to back, over the face's centre
    helm.over(rect(-30, 9, 60, 11), (x, y) => tone(M.steel, y === 9 ? 5 : y === 11 ? 1 : 3));   // the brow band
    for (let x = 1; x <= 35; x += 5) rivet(helm, x, 10, M.steel);
    helm.fill(rect(19, -7, 22, -5), (x) => tone(M.steel, x === 19 ? 5 : 3));          // the knob
    // the spectacle guard: a ring round each eye, joined at the nasal (the turned face: eyes either side of x 20.5)
    // its own layer, outlined thin (1): the helm's 4-texel outline swallowed the face round it
    const face = L(DEPTH.helm + 0.1); face.outR = 1;
    const ring = (cx) => ell(cx, 15, 4.5, 4).minus(ell(cx, 15, 3, 2.5));
    const guard = U(ring(14.5), ring(26.5), rect(20, 11, 21, 21));
    face.fill(guard, (x, y) => tone(M.steel, x === 20 || y <= 12 ? 4 : y >= 18 ? 2 : 3));
    return [helm, face];
  },
  bascinet() {
    const helm = L(DEPTH.helm);
    // the aventail: the coif's own mail outline from the skull's rim down, open on the face
    helm.fill(ell(17.5, 13, 20, 18).clip(rect(-30, 9, 60, 34)).minus(poly([[7, 11], [34, 11], [34, 28], [7, 28]])), mail(M.steel));
    // the skull over the head to the brow, lit as a dome, its ridge front to back
    helm.fill(ell(17.5, 9, 19, 15).clip(rect(-30, -30, 60, 10)), dome(M.steel, 14, 1, 19, 14));
    helm.line(17, -5, 17, 9, tone(M.steel, 5)); helm.line(18, -5, 18, 9, tone(M.steel, 2));
    // the leather band at the rim, its gold vervelles
    helm.over(rect(-30, 10, 60, 10), (x) => (x % 4 === 0 ? tone(M.gold, 4) : tone(M.leatherDk, 3)));
    return [helm];
  },
};
// ================================================================ SILVER V-VII - MIRRORGUARD, DAIMYO, RONIN
// (the user, 2026-11-29: "add all 3" from the East Asian mock; sets.js mirrorguard / daimyo / ronin are their front art).
// None has a back piece: each is worn under the Silver cloaks.
const arcOf = p => Math.atan2(p.z, p.x) * 13;   // texels round the body
// lamellar on any surface: rows 3.2 tall with a dark seam, plates 1.6 across in two tones, a lace every fourth plate
const lamOn = (r, p, n, lace = M.red, bias = 0) => {
  const ry = ((p.y % 3.2) + 3.2) % 3.2, row = Math.floor(p.y / 3.2), c = Math.floor(arcOf(p) / 1.6 + (row % 2) * 0.5);
  if (ry < 0.7) return tone(r, 1);
  if (ry > 1.4 && ry < 2.2 && ((c % 4) + 4) % 4 === 0) return tone(lace, 3);
  return tone(r, Math.max(2, Math.min(5, ltn(n) + (((c % 2) + 2) % 2 ? -1 : 0) + bias)));
};
// odoshi on any surface: rows 3.2 tall, a dark seam under each, a lace every 2.4 texels across (u: the across coordinate)
const odoOn = (plate, lace, p, n, u = arcOf(p), bias = 0) => {
  const ry = ((p.y % 3.2) + 3.2) % 3.2;
  if (ry < 0.7) return tone(plate, 1);
  if (((u % 2.4) + 2.4) % 2.4 < 0.8) return tone(lace, Math.max(2, Math.min(4, ltn(n) + bias)));
  return tone(plate, Math.max(2, Math.min(5, ltn(n) + (ry > 2.5 ? 1 : 0) + bias)));
};
// a shell round the head below the rim, flaring out by fx/fz over its height, open in front of z0 (neck guards)
const neckGuard = (p, y0, y1, fx, fz, z0) => {
  const t = Math.max(0, Math.min(1, (y1 - p.y) / (y1 - y0))), rx = 20.2 + t * fx, rz = 19 + t * fz;
  const ring = (Math.hypot(p.x / rx, (p.z - 0.3) / rz) - 1) * Math.min(rx, rz);
  return Math.max(Math.abs(ring) - 1.1, p.y - y1, y0 - p.y, p.z - z0);
};
const shoe3 = s => p => Math.min(sdRoundBox(p, v3(s * LEG_X, 4, 2.2), v3(5.4, 4, 7.2), 2), sdCapsule(p, v3(s * LEG_X, 9, 0.4), v3(s * LEG_X, 6, 0.4), 5.4));
const clampT = (r, n, bias = 0) => tone(r, Math.max(2, Math.min(4, ltn(n) + bias)));

// ---------------------------------------------------------------- V: MIRRORGUARD (Tang mirrorguard)
function mirrorguard3d() {
  const plume = p => Math.min(sdCapsule(p, v3(0, 140, -2), v3(0, 135, -13), 3), sdCapsule(p, v3(0, 135, -13), v3(0, 127, -21.5), 2.7), sdCapsule(p, v3(0, 127, -21.5), v3(0, 121, -23), 2.2)) - 0.3 * furLump(p);
  const finial = p => Math.min(sdEllipsoid(p, v3(0, 139.6, -0.3), v3(3.2, 1.4, 3.2)), sdCapsule(p, v3(0, 139, -0.3), v3(0, 146, -0.3), 0.9), sdEllipsoid(p, v3(0, 147.2, -0.3), v3(1.7, 1.6, 1.7)));
  // the wing flaps: plates facing forward beside the face (the front art shows them broad; side-on they were a sliver
  // from the front), flaring out as they rise
  const flapX = (p, s) => { const fl = Math.max(0, p.y - 121); return [16.6 + fl * 0.45, 21.6 + fl * 0.75]; };
  const flap = (p, s) => { const [x0, x1] = flapX(p, s), ax = p.x * s;
    return 0.7 * Math.max(Math.abs(p.z - 7.5) - 0.85, x0 - ax, ax - x1, p.y - 133, 111 - p.y); };
  const LION = s => v3(s * 17.6, Y(33) - 0.3, 6.6);
  return [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(varangianCap(p), finial(p), plume(p)),
      color: (p, n) => {
        if (plume(p) < 0.4) return tone(M.red, ((Math.round(p.x * 2) + Math.round(p.y)) % 4 === 0) ? 1 : Math.max(2, Math.min(4, ltn(n))));
        if (p.y > 140.4) return tone(M.gold, p.x < 0 ? 4 : 2);
        if (p.y > 138.4 && Math.hypot(p.x, p.z + 0.3) > 1.2) return tone(M.gold, p.x < 0 ? 4 : 3);
        if (p.y > 138.4) return tone(M.steel, p.x < 0 ? 5 : 2);
        if (p.y < 123.2) return tone(M.gold, p.y > 122.6 ? 4 : p.y < 121.9 ? 1 : 3);
        const a = Math.atan2(p.z, p.x) * 6 / Math.PI; if (Math.abs(((a % 1) + 1) % 1 - 0.5) < 0.06) return tone(M.steel, 1);   // the ribs
        return lit(M.steel, n, 0);
      } },
    // outlined thin (1): the wing flaps beside the face and the gold point on the brow
    { piece: 'guard', outR: 1, sdf: p => Math.min(flap(p, 1), flap(p, -1), 0.75 * Math.max(sdRoundBox(p, v3(0, 120.8, 15.2), v3(2.8, 1.6, 1.0), 0.4), Math.abs(p.x) - (p.y - 119.2) * 1.75)),
      color: (p, n) => {
        if (p.z > 13.5) return tone(M.gold, p.x < 0 ? 4 : 2);
        { const s = p.x < 0 ? -1 : 1, [x0, x1] = flapX(p, s), ax = Math.abs(p.x); if (p.y > 131.6 || p.y < 112.2 || ax < x0 + 0.9 || ax > x1 - 0.9) return tone(M.gold, 3); }
        return lit(M.steel, n, 0);
      } },
    // a lion's head on each shoulder, its face to the front and out
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => 0.75 * (sdEllipsoid(p, v3(s * 15.8, Y(33), 0.2), v3(8.6, 6.6, 9.4)) - 0.5 * furLump(p)),
      color: (p, n) => {
        const L0 = LION(s), d = Math.hypot(p.x - L0.x, p.y - L0.y, p.z - L0.z);
        if (d < 4.8) {
          const ex = Math.abs(p.x * s - 17.6);
          if (Math.abs(p.y - (L0.y + 1.6)) < 0.7 && ex > 1.2 && ex < 2.8) return tone(M.lacquer, 0);   // the eyes
          if (Math.abs(p.y - (L0.y - 2.3)) < 0.7 && ex < 2.6) return tone(M.lacquer, 1);                // the mouth
          return tone(M.gold, Math.max(3, Math.min(5, ltn(n) + 1)));
        }
        return furOn(M.goldDk, p, n, 0);
      } })),
    // red-laced lamellar; a high collar of black lacquer edged in gold; the red cord down the middle and round below
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => {
        if (p.y > SHOULDER_Y + 1.3) return tone(M.gold, 4);
        if (p.y > Y(31)) return tone(M.lacquer, Math.max(2, Math.min(4, ltn(n))));
        if (p.z > 6 && Math.abs(p.x) < 0.9 && p.y > Y(47) && p.y < Y(31)) return tone(M.red, p.x < 0 ? 4 : 2);
        if (Math.abs(p.y - Y(50.5)) < 0.8) return tone(M.red, p.y > Y(50.5) ? 4 : 2);
        return lamOn(M.steel, p, n);
      } },
    // the two mirrors, rimmed in gold, and the cord's knot beneath them
    { piece: 'mirrors', outR: 1, layerBias: 4, sdf: p => Math.min(...[-4.4, 4.4].map(x => sdEllipsoid(p, v3(x, Y(44.5), 9.9), v3(3.4, 3.6, 1.1))), sdEllipsoid(p, v3(0, Y(49), 10.2), v3(1.9, 1.5, 1.2))),
      color: (p, n) => {
        if (p.y < Y(47.5)) return tone(M.red, p.x < 0 ? 4 : 2);
        const x0 = p.x < 0 ? -4.4 : 4.4, r = Math.hypot((p.x - x0) / 3.4, (p.y - Y(44.5)) / 3.6);
        if (r > 0.74) return tone(M.gold, p.y > Y(44.5) ? 4 : 2);
        return tone(M.steel, p.x - x0 < -0.6 && p.y > Y(44.5) ? 5 : 4);
      } },
    // jade silk sleeves from under the lions, flaring to the elbow
    ...bothSides('sleeve', s => { const A = arm(s); return { outR: 2, sdf: p => Math.min(sdCapsule(p, A.sh, lerp3(A.sh, A.el, 0.7), 5.4), sdCapsule(p, lerp3(A.sh, A.el, 0.7), A.el, 6.4)),
      color: (p, n) => clampT(M.jade, n, s > 0 ? -1 : 0) }; }),
    // the belt: black lacquer, gold plaques round it, a gold lion's face at the front; a jade sash at the far hip
    { piece: 'belt', outR: 2, layerBias: 20, sdf: p => sdTube(p, 0, 0.3, Y(60), Y(55), 14.4, 11.2, 1.5),
      color: (p, n) => {
        const fd = Math.hypot(p.x - 0.5, p.y - Y(58.5));
        if (p.z > 9 && fd < 3) {
          if (Math.abs(p.y - (Y(58.5) + 0.9)) < 0.5 && Math.abs(Math.abs(p.x - 0.5) - 1.2) < 0.5) return tone(M.lacquer, 0);
          if (Math.abs(p.y - (Y(58.5) - 1.3)) < 0.5 && Math.abs(p.x - 0.5) < 1.6) return tone(M.lacquer, 1);
          return tone(M.gold, p.x < 0 ? 5 : 3);
        }
        const u = ((arcOf(p) % 4) + 4) % 4;
        if (u < 1.6 && Math.abs(p.y - Y(57.5)) < 1) return tone(M.gold, u < 0.8 ? 4 : 2);
        return tone(M.lacquer, p.y > Y(55.6) ? 4 : p.y < Y(59.6) ? 2 : 3);
      } },
    { piece: 'sash', outR: 1, layerBias: 21, sdf: p => sdRoundBox(p, v3(6.2, Y(66), 11.6 + (Y(60) - p.y) * 0.04), v3(1.7, 6, 0.7), 0.4),
      color: (p, n) => clampT(M.jade, n, -1) },
    // the jade robe to the shin, a gold hem; the lamellar thigh panels over it, a half each side, edged in gold
    { piece: 'robe', outR: 4, sdf: p => sdTube(p, 0, 0.3, legY(90), Y(61) + 1, y => 14.2 + (Y(61) - y) * 0.14, y => 10.8 + (Y(61) - y) * 0.1, 2),
      color: (p, n) => p.y < legY(89) + 0.6 ? tone(M.gold, p.y < legY(89.5) ? 2 : 4) : clampT(M.jade, n) },
    ...bothSides('panel', s => ({ outR: 2, layerBias: 3, sdf: p => Math.max(sdTube(p, 0, 0.3, legY(84), Y(61) + 1, y => 15 + (Y(61) - y) * 0.15, y => 11.6 + (Y(61) - y) * 0.11, 2), 0.6 - p.x * s),
      color: (p, n) => p.y < legY(83) + 0.6 ? tone(M.gold, 3) : lamOn(M.steel, p, n) })),
    // tall black lacquered boots, a gold band at the top, a steel plate down the shin
    ...bothSides('boot', s => ({ outR: 4, sdf: p => Math.min(sdCapsule(p, v3(s * LEG_X, legY(91), 0.3), v3(s * LEG_X, 9, 0.3), 5.2), shoe3(s)(p)),
      color: (p, n) => {
        if (p.y > legY(91.8)) return tone(M.gold, p.y > legY(91.2) ? 4 : 2);
        if (p.z > 2.6 && p.y < legY(93) && p.y > legY(109)) return lit(M.steel, n, 0);
        return clampT(M.lacquer, n, s > 0 ? -1 : 0);
      } })),
    // lamellar vambraces from the elbow, a gold band at the top; black lacquer over the fist
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.02), lerp3(A.el, A.wr, 0.62), 5.2), sdCapsule(p, lerp3(A.el, A.wr, 0.62), A.wr, 4.9)),
      color: (p, n) => { const t = alongFore(p, A); if (t < 0.08) return tone(M.gold, 4); return t > 0.62 ? clampT(M.lacquer, n) : lamOn(M.steel, p, n); } }; }),
  ];
}

// ---------------------------------------------------------------- VI: DAIMYO (o-yoroi)
function daimyo3d() {
  const horn = s => p => Math.min(sdCapsule(p, v3(s * 1.6, 125.5, 20.6), v3(s * 4.8, 131.5, 20.9), 0.95), sdCapsule(p, v3(s * 4.8, 131.5, 20.9), v3(s * 8.5, 139, 20.6), 0.85), sdCapsule(p, v3(s * 8.5, 139, 20.6), v3(s * 10.5, 146.5, 20.2), 0.7));
  const plate = p => sdRoundBox(p, v3(0, 124.4, 20.4), v3(2.4, 1.9, 0.8), 0.4);
  const wing = (p, s) => sdRoundBox(p, v3(s * 19.6, 120, 8), v3(3, 4.2, 0.9), 0.4);
  // a shell round the outer half of the upper arm (from the front it is the front art's broad board), flaring a little down
  const sode = (p, s) => { const fl = (Y(30) - p.y) * 0.08, cx = s * (15.6 + fl);
    const ring = (Math.hypot((p.x - cx) / (8.4 + fl), (p.z - 0.4) / (8.6 + fl)) - 1) * 8.4;
    return 0.8 * Math.max(Math.abs(ring) - 0.9, p.y - Y(30), Y(52) - p.y, -(p.x - cx) * s - 1.5); };
  const kusa = p => {
    const tube = sdTube(p, 0, 0.3, legY(84), Y(61) + 1, y => 14.8 + (Y(61) - y) * 0.16, y => 11.4 + (Y(61) - y) * 0.12, 2);
    const a = Math.atan2(p.z, p.x), g = Math.abs(((a % (Math.PI / 2)) + Math.PI / 2) % (Math.PI / 2) - Math.PI / 4);
    return Math.max(tube, (0.06 - g) * 14);   // four panels: a gap at each diagonal
  };
  return [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(varangianCap(p), neckGuard(p, 110.5, 122.5, 7.5, 5.5, 5), plate(p), horn(1)(p), horn(-1)(p)),
      color: (p, n) => {
        if (p.z > 19.5 && (horn(1)(p) < 0.3 || horn(-1)(p) < 0.3 || plate(p) < 0.3)) return tone(M.gold, p.x < 0 ? 4 : 3);
        if (p.y < 123.6 && varangianCap(p) < 0.5) return tone(M.gold, p.y > 122.8 ? 4 : 2);   // the bowl's gold rim
        if (p.y < 122.6) return odoOn(M.steel, M.navy, p, n);
        const a = Math.atan2(p.z, p.x) * 12 / Math.PI; if (Math.abs(((a % 1) + 1) % 1 - 0.5) < 0.12 && ((Math.round(p.y) % 3) === 0)) return tone(M.steel, 5);   // rivets
        return lit(M.steel, n, 0);
      } },
    // the turned-back wings, outlined thin beside the face
    { piece: 'guard', outR: 1, sdf: p => Math.min(wing(p, 1), wing(p, -1)),
      color: (p, n) => (p.y > 123 || p.y < 117 || Math.abs(Math.abs(p.x) - 19.6) > 2) ? tone(M.gold, 3) : odoOn(M.steel, M.navy, p, n, p.x) },
    // the great shoulder boards, flat and laced, hanging out from the arm
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => sode(p, s),
      color: (p, n) => p.y > Y(31.4) ? tone(M.lacquer, 3) : odoOn(M.steel, M.navy, p, n, Math.atan2(p.z, p.x * s) * 8.4, s > 0 ? -1 : 0) })),
    // laced plates; the breastplate's black top edged in gold; the stencilled leather panel on the chest
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => {
        if (p.y > SHOULDER_Y + 1.3) return tone(M.gold, 4);
        if (p.y > Y(33.5) && p.z > 2) return clampT(M.lacquer, n);
        if (p.z > 7 && Math.abs(p.x) < 7.5 && p.y < Y(35) && p.y > Y(50)) {
          if (Math.abs(p.y - Y(35)) < 0.6 || Math.abs(p.y - Y(50)) < 0.6) return tone(M.leatherDk, 2);
          const a = Math.round(p.x), b = Math.round(p.y);
          return (((a + b) % 4 + 4) % 4 === 0 || ((a - b) % 4 + 4) % 4 === 0) ? tone(M.navy, 3) : tone(M.linen, p.x < -4 ? 4 : 3);
        }
        return odoOn(M.steel, M.navy, p, n);
      } },
    ...bothSides('sleeve', s => { const A = arm(s); return { outR: 2, sdf: p => sdCapsule(p, A.sh, lerp3(A.sh, A.el, 0.98), 5.2),
      color: (p, n) => clampT(M.navy, n, s > 0 ? -1 : 0) }; }),
    // a white cord sash, knotted at the front, its two ends hanging
    { piece: 'belt', outR: 1, layerBias: 20, sdf: p => Math.min(sdTube(p, 0, 0.3, Y(59), Y(57), 14.3, 11.1, 0.8), sdEllipsoid(p, v3(0.5, Y(58), 12), v3(2.2, 1.8, 1.2)),
        sdRoundBox(p, v3(-0.8, Y(62), 11.9), v3(0.7, 3, 0.6), 0.3), sdRoundBox(p, v3(2, Y(62), 11.9), v3(0.7, 3, 0.6), 0.3)),
      color: (p, n) => tone(M.white, p.y > Y(57.6) || p.x < 0 ? 4 : 2) },
    // four big laced skirt panels, a gap at each diagonal, a black edge at the hem
    { piece: 'kusazuri', outR: 2, sdf: kusa, color: (p, n) => p.y < legY(83.4) ? tone(M.lacquer, 2) : odoOn(M.steel, M.navy, p, n) },
    ...bothSides('trousers', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, HIP_Y + 2, 0), v3(s * LEG_X, 31, 0.3), 5.4),
      color: (p, n) => tone(M.navy, Math.max(1, Math.min(4, ltn(n) + (s > 0 ? -1 : 0)))) })),
    // splinted shin guards on indigo, a gold band; fur boots
    ...bothSides('suneate', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, legY(92.4), 0.3), v3(s * LEG_X, 10, 0.3), 5.1),
      color: (p, n) => {
        if (p.y > legY(93.2)) return tone(M.gold, 3);
        if (p.z > 1.5) return tone(M.steel, (Math.round(p.x * 1.4) % 2) ? 4 : 2);
        return clampT(M.navy, n);
      } })),
    ...bothSides('shoe', s => ({ outR: 4, sdf: p => 0.8 * (shoe3(s)(p) - 0.4 * furLump(p)), color: (p, n) => furOn(M.fur, p, n, 0) })),
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.02), lerp3(A.el, A.wr, 0.62), 5.2), sdCapsule(p, lerp3(A.el, A.wr, 0.62), A.wr, 4.9)),
      color: (p, n) => { const t = alongFore(p, A); if (t > 0.62) return clampT(M.lacquer, n); if ([[0.06, 0.16], [0.3, 0.4], [0.47, 0.56]].some(([a, b]) => t > a && t < b)) return tone(M.steel, t < 0.11 || (t > 0.3 && t < 0.35) || (t > 0.47 && t < 0.51) ? 5 : 3); return clampT(M.navy, n); } }; }),
  ];
}

// ---------------------------------------------------------------- VII: RONIN (tosei-gusoku)
function ronin3d() {
  const peak = p => { let d = 1e9; for (let i = 0; i <= 6; i++) { const t = i / 6, r = 10 * (1 - t) + 2; d = Math.min(d, sdEllipsoid(p, v3(0, 131 + 9 * t, -18 * t), v3(r * 0.85, r, r))); } return d; };
  const crest = p => sdEllipsoid(p, v3(0, 126.8, 20.2), v3(2.6, 2.6, 0.9));
  const mask = facePlate(p => p.y < 112.6 && p.y > 104.5 && p.z > 3);   // below the eyes by the helm's ink: the bowl's 4-texel outline comes down over their top
  const nose = p => sdRoundBox(p, v3(0, 113.6, 15.6), v3(1.1, 2, 1.4), 0.5);
  const throat = p => sdRoundBox(p, v3(0, 104.2, 10), v3(9.5, 2.4, 4.5), 1);
  const kusa = p => {
    const tube = sdTube(p, 0, 0.3, legY(76), Y(61) + 1, y => 14.6 + (Y(61) - y) * 0.18, y => 11.3 + (Y(61) - y) * 0.14, 2);
    const a = Math.atan2(p.z, p.x), w = Math.PI / 5, g = Math.abs(((a % w) + w) % w - w / 2);
    return Math.max(tube, (0.05 - g) * 14);   // ten panels round
  };
  return [
    { piece: 'helm', outR: 4, sdf: p => 0.75 * Math.min(Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(20.8, 15.4, 20)), 121.4 - p.y), peak(p), crest(p), neckGuard(p, 111.5, 122.5, 2.5, 2, 4)),
      color: (p, n) => {
        if (crest(p) < 0.3 && p.z > 19.4) return Math.hypot(p.x, p.y - 126.8) < 1.1 ? tone(M.goldDk, 1) : tone(M.gold, p.x < 0 ? 5 : 3);
        if (p.y < 123.6 && Math.max(sdEllipsoid(p, v3(0, 124.8, -0.3), v3(20.8, 15.4, 20)), 121.4 - p.y) < 0.5) return tone(M.gold, p.y > 122.8 ? 4 : 2);   // the bowl's gold rim
        if (p.y < 122.6) return odoOn(M.steel, M.purple, p, n);
        if (Math.abs(p.x) < 0.6) return tone(M.steel, 1);   // the seam up the front and over the peak
        return lit(M.steel, n, 0);
      } },
    // outlined thin: the iron half-mask below the eyes, its nose and mouth slit, the laced throat guard under it
    { piece: 'guard', outR: 1, sdf: p => Math.min(mask(p), 0.75 * nose(p), 0.75 * throat(p)),
      color: (p, n) => {
        if (p.y < 106.8) return odoOn(M.steel, M.purple, p, n, p.x);
        if (Math.abs(p.y - 108.8) < 0.5 && Math.abs(p.x) < 6) return tone(M.lacquer, 1);
        return clampT(M.steelDk, n, 1);
      } },
    // small curved shoulder plates: a cap and a short laced plate at the outside of the arm
    ...bothSides('pauldron', s => ({ outR: 4, sdf: p => Math.min(sdEllipsoid(p, v3(s * 15.6, Y(32.5), 0), v3(8.2, 4.4, 9.2)),
        0.8 * Math.max(Math.abs(p.x * s - (18.6 + (Y(32) - p.y) * 0.15)) - 0.8, p.y - Y(32), Y(38) - p.y, Math.abs(p.z - 0.4) - 6.2)),
      color: (p, n) => odoOn(M.steel, M.purple, p, n, p.x * s < 18 ? arcOf(p) : p.z, s > 0 ? -1 : 0) })),
    // smooth steel plates riveted across, purple lacing at the sides, a round gold crest on the chest
    { piece: 'torso', outR: 4, sdf: torsoTube(1.5), color: (p, n) => {
        if (p.z > 8 && Math.hypot(p.x, p.y - Y(40)) < 3.2) { const r = Math.hypot(p.x, p.y - Y(40)); return r > 1.2 && r < 2.2 ? tone(M.goldDk, 1) : tone(M.gold, p.x < 0 ? 5 : 3); }
        if (Math.abs(p.x) > 10.2 && p.z > -2 && p.z < 6) return tone(M.purple, (Math.round(p.y) % 3) ? 3 : 1);
        const ry = (((Y(30) - p.y) % 5) + 5) % 5;
        if (ry > 4.2) return tone(M.steel, 1);
        if (ry > 0.9 && ry < 1.8 && ((arcOf(p) % 3.2) + 3.2) % 3.2 < 0.8) return tone(M.steelDk, 2);
        return lit(M.steel, n, 0);
      } },
    ...bothSides('sleeve', s => { const A = arm(s); return { outR: 2, sdf: p => sdCapsule(p, A.sh, lerp3(A.sh, A.el, 0.98), 5.1),
      color: (p, n) => mail3(M.steel, p, n) }; }),
    { piece: 'belt', outR: 2, layerBias: 20, sdf: p => sdTube(p, 0, 0.3, Y(59), Y(56), 14.3, 11.1, 1.2),
      color: (p, n) => tone(M.purple, p.y > Y(56.6) ? 4 : p.y < Y(58.6) ? 1 : 3) },
    { piece: 'kusazuri', outR: 2, sdf: kusa, color: (p, n) => odoOn(M.steel, M.purple, p, n) },
    // the thigh guards: small lacquered plates on cloth
    ...bothSides('haidate', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, HIP_Y + 1, 0.3), v3(s * LEG_X, 32, 0.4), 5.6),
      color: (p, n) => ((Math.round(p.y) % 3) === 0 ? tone(M.lacquer, 1) : clampT(M.lacquer, n, s > 0 ? -1 : 0)) })),
    ...bothSides('suneate', s => ({ outR: 4, sdf: p => sdCapsule(p, v3(s * LEG_X, legY(93.4), 0.3), v3(s * LEG_X, 10, 0.3), 5.0),
      color: (p, n) => p.y > legY(94.2) ? tone(M.purple, 3) : tone(M.steel, (Math.round(Math.atan2(p.z, p.x - s * LEG_X) * 4) % 2) ? 4 : 2) })),
    // dark split-toe socks and straw sandals (white socks read as two white blobs in the game)
    ...bothSides('shoe', s => ({ outR: 4, sdf: shoe3(s), color: (p, n) => p.y < 2.4 ? tone(M.linen, (Math.round(p.z) % 2) ? 4 : 2) : clampT(M.wool, n) })),
    ...bothSides('glove', s => { const A = arm(s); return { outR: 4, sdf: p => Math.min(sdCapsule(p, lerp3(A.el, A.wr, 0.02), lerp3(A.el, A.wr, 0.62), 5.1), sdCapsule(p, lerp3(A.el, A.wr, 0.62), A.wr, 4.9)),
      color: (p, n) => { const t = alongFore(p, A); if (t > 0.62) return clampT(M.lacquer, n); if (p.z > A.el.z + 2) return tone(M.steel, (Math.round(p.x * 1.5) % 2) ? 4 : 2); return clampT(M.purple, n); } }; }),
  ];
}

const SILVER3D = { hauberk: () => hauberk3d(), kettle: kettle3d, sentinel: sentinel3d, varangian: varangian3d, mirrorguard: mirrorguard3d, daimyo: daimyo3d, ronin: ronin3d };
// the helm mock's rows (sheet only, not baked): today's coif, then each proposal
// the Varangian under the other Silver sets' cloaks (sheet only): 'varangian:<set>' wears that set's back piece too
const backOf3d = id => SILVER3D[id]().filter(q => q.piece === 'cape' || q.piece === 'clasps');
const CLOAK_ROWS = Object.fromEntries(['hauberk', 'kettle', 'sentinel'].map(id => ['varangian:' + id, () => [...varangian3d(), ...backOf3d(id)]]));
const VARANGIAN_ROWS = Object.fromEntries(Object.keys(VARANGIAN_HELMS).map(h => ['varangian:' + h, () => varangian3d(h)]));
const HELM_ROWS = { 'hauberk:coif': () => hauberk3d('coif'), 'hauberk:great': () => hauberk3d('great'), 'hauberk:nasal': () => hauberk3d('nasal'), 'hauberk:bascinet': () => hauberk3d('bascinet') };

// ---------------------------------------------------------------- sheet
if (require.main === module || typeof module === 'undefined' || !module.parent) {
  const fs = require('fs'), zlib = require('zlib');
  const out = process.argv[2] || 'silver.png', S = +(process.argv[3] || 4);
  const want = (process.argv[4] || '').split(',').filter(Boolean);
  const ids = want.length ? want : Object.keys(SILVER3D);
  const make = id => (HELM_ROWS[id] || CLOAK_ROWS[id] || VARANGIAN_ROWS[id] || SILVER3D[id] || (typeof GOLD_ROWS !== 'undefined' && GOLD_ROWS[id]) || (typeof GOLD3D !== 'undefined' && GOLD3D[id]));   // Gold: views-gold.js spliced in before this sheet
  const CW = 100, CH = TOP + 12, OXC = CW / 2;
  const cols = VIEWS.length + 1, W = cols * CW * S, H = ids.length * CH * S;
  const buf = Buffer.alloc(W * H * 4);
  for (let i = 0; i < W * H; i++) { buf[i * 4] = 0x4b; buf[i * 4 + 1] = 0x4e; buf[i * 4 + 2] = 0x57; buf[i * 4 + 3] = 255; }
  const draw = (grid, col, row, ox, oy) => { for (const [k, c] of grid) { const x = KX(k) + ox + col * CW, y = KY(k) + oy + row * CH; const [r, g, b] = hex2rgb(c);
    for (let dy = 0; dy < S; dy++) for (let dx = 0; dx < S; dx++) { const px = x * S + dx, py = y * S + dy; if (px < 0 || py < 0 || px >= W || py >= H) continue; const i = (py * W + px) * 4; buf[i] = r; buf[i + 1] = g; buf[i + 2] = b; } } };
  ids.forEach((id, r) => {
    const [setId, helmId] = id.split(':'), base = SETS.find(s => s.id === setId);
    const fh = FRONT_HELMS[id] || FRONT_HELMS[helmId];
    let front = helmId && fh ? { ...base, Head: fh } : base;   // a helm mock wears its own front art
    if (CLOAK_ROWS[id]) front = { ...base, Back: SETS.find(s => s.id === helmId).Back };          // a cloak row wears that set's back
    const frontLayers = [...Object.values(bodyLayers()), ...SLOTS.flatMap(k => (front[k] ? front[k]() : []))];
    draw(compose(frontLayers), 0, r, 31, TOP + 4 - 122);   // the approved front art (a helm mock's own), soles on the same line
    VIEWS.forEach(([v, yaw], c) => { POSE.hands = {}; CARDS = []; draw(compose(renderView([...body3d(), ...make(id)()], yaw)), c + 1, r, OXC, 4); process.stderr.write(id + ' ' + v + '\n'); });
  });
  const crcT = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crcT[n] = c >>> 0; }
  const crc = b => { let c = 0xffffffff; for (const x of b) c = crcT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
  const ih = Buffer.alloc(13); ih.writeUInt32BE(W, 0); ih.writeUInt32BE(H, 4); ih[8] = 8; ih[9] = 6;
  const raw = Buffer.alloc((W * 4 + 1) * H); for (let y = 0; y < H; y++) buf.copy(raw, y * (W * 4 + 1) + 1, y * W * 4, (y + 1) * W * 4);
  fs.writeFileSync(out, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
  console.log(out, W + 'x' + H);
}
