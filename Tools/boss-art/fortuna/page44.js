// ---------- round 44: her death, "the house folds" ----------
// From her stripped state (every piece off, the band and cape down, the cloth torn) she drops to her knees; her deck
// spills from her hand into a fan on the floor; the mask falls from her crown spinning like a coin and lands on one face
// (good luck or bad, from the run's seed); she comes apart into cards that fly into the spread; the cards turn face down
// one by one. The engine is untouched: the page composes the floor (painted once, unmoved), her figure (painted once,
// lowered as she kneels and taken apart cell by cell), the cards and the mask.
const fillBg = ctx => { ctx.fillStyle = "#0b0c10"; ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height); };
const OUTS = [["courtF", "THE COURT"], ["mailF", "THE MAIL"], ["drapeF", "THE DRAPE"]];
function toCanvas(B) {
  const c = document.createElement("canvas"); c.width = W; c.height = H;
  const g = c.getContext("2d"), id = g.createImageData(W, H), d = id.data;
  for (let i = 0; i < NPX; i++) { const a = B.a[i]; if (!a) continue; const k = i * 4; d[k] = B.c[i * 3]; d[k + 1] = B.c[i * 3 + 1]; d[k + 2] = B.c[i * 3 + 2]; d[k + 3] = Math.round(Math.min(1, a) * 255); }
  g.putImageData(id, 0, 0); return c;
}
function crop(c, x, y, w, h) { const o = document.createElement("canvas"); o.width = w; o.height = h; o.getContext("2d").drawImage(c, x, y, w, h, 0, 0, w, h); return o; }
function begin(P) { back.clear(); body.clear(); front.clear(); comp.clear(); HOLE.fill(0); NEXT = 10; TAT = P.crack ?? P.tatter ?? 0; HOLES = P.holes || 0; HOLEAT = []; FAKE = false; }
// the floor as she leaves it: her shadow, the pieces where they fell, the band and the cape down
function floorOnly(D, P) {
  P = { t: 1.3, mood: "low", ...P }; begin(P);
  for (let y = -1.6; y <= 1.6; y += 0.25) for (let x = -16; x <= 16; x += 0.25) if (x * x / 256 + y * y / 2.6 <= 1) back.at(x, y, OUT, 0.3);
  if (P.floor) floorPieces(D, P);
  if (!D.noCape && P.capeDrop) capeFloor(D, P);
  if (P.fall) bandFloor(D, P);
  return finish(D);
}
// her figure alone (the mock's figure() without the floor), standing; the page lowers it to her knees
// k 0 standing .. 1 on her knees: the legs re-posed in the picture (the page lowers the whole picture by the shin)
function kneelLegs(k) {
  const e = sm(k);
  return { knee: [[lerp(-3.6, -4.6, e) * Hp, -13], [lerp(2.1, 4.4, e) * Hp, lerp(-13.3, -13, e)]],
           foot: [[lerp(-3.4, -11.5, e) * Hp, lerp(-1, -14.1, Math.pow(k, 0.8))], [lerp(1.8, 11.2, e) * Hp, lerp(-1, -14, Math.pow(k, 0.8))]] };   // the shins fold back and splay out beside her
}
function figureAlone(D, P, kn = 0) {
  P = { t: 1.3, mood: "low", ...P }; begin(P);
  const KL = kneelLegs(kn);
  P.hipX = 0; P.hip = [[-3.9 * Hp, -24], [3.9 * Hp, -24]]; P.knee = KL.knee; P.foot = KL.foot;
  { const bw = WP.on; const pts = tailPts({ ...P, ...(tailbone(D) ? { tailX: 0 } : {}) }); WP.on = 0; tail(D, P, pts); WP.on = bw; }
  hairBack(D, P); legs(D, P); torso(D, P);
  if (D.outfit === "mail") { skirt(D, P); corset(D, P); cuirass(D, P); if (D.collar && !off(P, "collar")) broadCollar(D); }
  else if (D.outfit === "drape" && D.accurate) { briefR(D, P); if (D.highCollar) { drapeBodice(D, P); if (!off(P, "corset")) corsetR(D, P); drapeTopR(D, P); } else { drapeTopR(D, P); corsetR(D, P); } panelR(D, P); if (!off(P, "cord")) cordR(D, P); }
  else { waist(D, P); topWear(D, P); }
  head(D, P); if (D.highCollar) highCollar(D, P);
  { const bw = WP.on; WP.on = 0; arms(D, P); WP.on = bw; }
  return finish(D);
}
function maskAlone(D, swapped) { begin({}); mask(D, swapped ? { tell: "mask" } : {}); return crop(toCanvas(finish(D)), PX(-3.2), PY(-63.6), 26, 24); }
function cardAlone(D, faceUp) { begin({}); card(D, 0, 0, faceUp, 0); return crop(toCanvas(finish(D)), PX(-1.4), PY(-2), 12, 16); }

// the scene, in texels at the game's density (shown at twice that); her feet at (FX, FY)
const SW = 360, SH = 290, FX = 176, FY = 212, U = S;
// kneeling: she drops onto her knees - the picture comes down by the shin's length while the legs are re-posed in it,
// the shins folding back and out so her feet show either side of her
const DROP = 12 * U, KNEEL_N = 8;
function kneelMap(p) { return { y: y => y - TOP + FY + DROP * Math.min(1, p) }; }
function drawKneel(g, frames, p, cut) {
  const i = Math.round(clamp(p, 0, 1) * (KNEEL_N - 1)), src = i === KNEEL_N - 1 ? cut : frames[i];
  g.drawImage(src, FX - CX, FY - TOP + DROP * p);
}
const T_SINK = [0.45, 0.95], T_SPILL = 1.0, T_MASK = [1.05, 1.75], T_APART = [1.75, 3.35], T_FOLD = 3.5, T_END = 6.0;
const SLOTS = 26;
const slotAt = k => { const u = k / (SLOTS - 1) * 2 - 1; return { x: FX + u * 14 * U, y: FY + (5.6 - 2.2 * (1 - u * u)) * U, a: u * 0.55 + (hash(k, 4, 7) - 0.5) * 0.3 }; };   // a fan in front of her knees, its middle nearest her
const SC = {};
function prepare(o) {
  const D = DESIGNS[o], P = { ...ALLOFF[o] };
  const floor = toCanvas(floorOnly(D, P)), frames = [];
  for (let i = 0; i < KNEEL_N; i++) frames.push(toCanvas(figureAlone(D, P, i / (KNEEL_N - 1))));
  const fig = frames[KNEEL_N - 1];
  const handR = { x: FX - 8.2 * U, y: FY - 28.5 * U };   // her right hand at her waist, standing
  // her figure's card-sized cells, top first: each comes away as a card
  const g = fig.getContext("2d"), px = g.getImageData(0, 0, W, H).data, cells = [], CW = 8, CH = 12;
  for (let y = 0; y < H; y += CH) for (let x = 0; x < W; x += CW) {
    let n = 0; for (let yy = y; yy < Math.min(H, y + CH); yy++) for (let xx = x; xx < Math.min(W, x + CW); xx++) if (px[(yy * W + xx) * 4 + 3] > 128) n++;
    if (n > 0) cells.push({ x, y, card: n > CW * CH * 0.15, key: y + hash(x, y, 3) * 30 });   // sparse bits go without a card
  }
  cells.sort((a, b) => a.key - b.key);
  cells.forEach((c, i) => { c.t = T_APART[0] + (T_APART[1] - T_APART[0]) * i / cells.length; c.slot = 12 + (i * 5) % (SLOTS - 12); });
  SC[o] = { D, floor, fig, frames, cells, handR, maskA: maskAlone(D, false), maskB: maskAlone(D, true), face: cardAlone(D, true), backC: cardAlone(D, false) };
}
// one card: at (x, y), turned a, its width squeezed by w (a flip), face or back
function drawCard(g, s, x, y, a, w, faceUp) {
  g.save(); g.translate(Math.round(x), Math.round(y)); g.rotate(a); g.scale(Math.max(0.08, w), 1);
  g.drawImage(faceUp ? s.face : s.backC, -6, -8); g.restore();
}
function drawMask(g, s, x, y, flat, lean) {   // lean -1..1: which half lies up (the good-luck half is the white, on the left)
  const m = s.maskA, w = m.width, h = m.height;
  g.save(); g.translate(Math.round(x), Math.round(y)); g.scale(1, flat);
  const lw = lean < 0 ? 0.35 : 1, rw = lean > 0 ? 0.35 : 1;
  g.drawImage(m, 0, 0, w / 2, h, -w / 2 * lw, -h / 2, w / 2 * lw, h);
  g.drawImage(m, w / 2, 0, w / 2, h, 0, -h / 2, w / 2 * rw, h);
  g.restore();
}
function scene(g, o, t, good) {
  const s = SC[o]; if (!s) return;
  fillBg(g); g.fillStyle = "#17191f"; g.fillRect(0, FY - 30, SW, SH);
  g.drawImage(s.floor, FX - CX, FY - TOP);
  const p = Math.min(1, Math.pow(sm((t - T_SINK[0]) / (T_SINK[1] - T_SINK[0])), 1.6) + (t > T_SINK[1] && t < T_SINK[1] + 0.15 ? Math.sin((t - T_SINK[1]) / 0.15 * Math.PI) * 0.04 : 0));
  const KM = kneelMap(p);
  // the knees on the floor
  if (p > 0.7) { g.fillStyle = "rgba(13,11,14,0.45)"; g.beginPath(); g.ellipse(FX, FY - 2, 11 * U * 0.5, 5, 0, 0, Math.PI * 2); g.fill(); }
  // the spread already down (drawn before her: it lies in front, but low cards under the flying ones)
  const landed = [];
  // her figure, lowered, the cells gone that have come away
  const k = document.createElement("canvas"); k.width = W; k.height = H; const kg = k.getContext("2d");
  kg.drawImage(s.fig, 0, 0);
  for (const c of s.cells) if (t >= c.t) kg.clearRect(c.x, c.y, 8, 12);
  drawKneel(g, s.frames, p, k);
  // the mask, still on her crown until it goes
  const crown = { x: FX, y: KM.y(TOP + (-60.6) * U) };
  if (t < T_MASK[0]) drawMask(g, s, crown.x, crown.y, 1, 0);
  // cards: the spilled deck (12, from her hand) and the cards she comes apart into
  const flights = [];
  for (let i = 0; i < 12; i++) flights.push({ t0: T_SPILL + i * 0.045, dur: 0.42, from: { x: s.handR.x, y: KM.y(s.handR.y - FY + TOP) }, slot: i });
  for (const c of s.cells) if (c.card) flights.push({ t0: c.t, dur: 0.4, from: { x: FX - CX + c.x + 4, y: KM.y(c.y + 6) }, slot: c.slot });
  for (const f of flights) {
    if (t < f.t0) continue;
    const S2 = slotAt(f.slot), u = Math.min(1, (t - f.t0) / f.dur);
    if (u < 1) { const x = f.from.x + (S2.x - f.from.x) * u, y = f.from.y + (S2.y - f.from.y) * u - Math.sin(Math.PI * u) * 26, spin = Math.cos(u * Math.PI * 3);
      flights.flying = (flights.flying || []).concat([[x, y, S2.a * u + (1 - u) * 0.4, Math.abs(spin), spin > 0]]); }
    else landed.push(f);
  }
  landed.sort((a, b) => slotAt(a.slot).y - slotAt(b.slot).y);
  for (const f of landed) {
    const S2 = slotAt(f.slot), tf = T_FOLD + f.slot * 0.07, v = clamp((t - tf) / 0.14, 0, 1);
    drawCard(g, s, S2.x, S2.y, S2.a, Math.abs(Math.cos(v * Math.PI)), v < 0.5);
  }
  // the mask falling, spinning like a coin, landing on one face
  if (t >= T_MASK[0]) {
    const u = clamp((t - T_MASK[0]) / (T_MASK[1] - T_MASK[0]), 0, 1), land = { x: FX + 18 * U, y: FY + 1.5 * U };   // clear of the spread, by her cat side
    if (u < 1) {
      const x = crown.x + (land.x - crown.x) * u, y = crown.y + (land.y - crown.y) * u * u - Math.sin(Math.PI * u) * 10, ph = u * 4.5 * Math.PI;
      const m = Math.cos(ph) > 0 ? s.maskA : s.maskB, w = Math.max(0.1, Math.abs(Math.cos(ph)));
      g.save(); g.translate(Math.round(x), Math.round(y)); g.scale(w, 1); g.drawImage(m, -m.width / 2, -m.height / 2); g.restore();
    } else {
      const r = t - T_MASK[1], rock = r < 0.35 ? Math.sin(r / 0.35 * Math.PI * 2) * (1 - r / 0.35) * 0.5 : 0;
      drawMask(g, s, land.x, land.y, 0.72, (good ? -1 : 1) * Math.max(0.3, 1 - Math.abs(rock)));
      if (r > 0.35) { const gx = land.x + (good ? -5 : 5), gy = land.y - 6, a = Math.max(0, 1 - Math.abs(r - 0.6) / 0.4); if (a > 0) { g.fillStyle = `rgba(255,244,200,${a})`; g.fillRect(gx - 3, gy, 7, 1); g.fillRect(gx, gy - 3, 1, 7); } }
    }
  }
  for (const [x, y, a, w, face] of flights.flying || []) drawCard(g, s, x, y, a, w, face);
}

const jobs = OUTS.map(([o]) => () => prepare(o));
function run() { const j = jobs.shift(); if (!j) { document.getElementById("painting").textContent = ""; drawThumbs(); return; } j(); document.getElementById("painting").textContent = "Painting " + jobs.length + " more…"; setTimeout(run, 0); }
run();

const label = (g, t, t2, x, y) => { g.font = "700 13px 'Pixelify Sans', monospace"; g.fillStyle = "#9a978e"; g.fillText(t, x, y); if (t2) { g.font = "12px 'Pixelify Sans', monospace"; g.fillStyle = "#c9b98a"; g.fillText(t2, x, y + 16); } };
const buf = document.createElement("canvas"); buf.width = SW; buf.height = SH; const bg = buf.getContext("2d");
let t0 = performance.now();
const FIXT = typeof location !== "undefined" && /t=([\d.]+)/.exec(location.hash || "");   // checking: #t=2.4 holds that moment
function frame(now) {
  const T = FIXT ? +FIXT[1] : (now - t0) / 1000;
  OUTS.forEach(([o, name], i) => {
    const loop = Math.floor((T + i * 0.4) / T_END), t = (T + i * 0.4) % T_END, good = (loop + i) % 2 === 0;
    scene(bg, o, t, good);
    const c = document.getElementById("d-" + o); if (!c) return; const g = c.getContext("2d"); g.imageSmoothingEnabled = false;
    g.drawImage(buf, 0, 0, SW * 2, SH * 2);
    label(g, name, "the mask lands on " + (good ? "good luck (the white smile)" : "bad luck (the dark frown)"), 12, 22);
  });
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);

// the pick cards' own pictures: the mask landed each way
function drawThumbs() {
  document.querySelectorAll("canvas[data-pic]").forEach(c => {
    const s = SC.courtF; if (!s) return; const g = c.getContext("2d"); g.imageSmoothingEnabled = false; fillBg(g);
    const pic = c.dataset.pic;
    if (pic === "good" || pic === "bad" || pic === "seed") {
      const one = document.createElement("canvas"); one.width = 40; one.height = 30; const og = one.getContext("2d"); og.imageSmoothingEnabled = false;
      if (pic === "seed") { drawMask(og, s, 11, 16, 0.72, -1); drawMask(og, s, 29, 16, 0.72, 1); } else drawMask(og, s, 20, 16, 0.72, pic === "good" ? -1 : 1);
      g.drawImage(one, 0, 0, 40, 30, 4, 30, 120, 90);
    } else { scene(bg, "courtF", pic === "spread" ? 5.5 : 1.6, true); g.drawImage(buf, FX - 64, FY - 150, 128, 192, 0, 0, c.width, c.height); }
  });
}
const QUESTIONS = [
  { id: "r45-kneel", title: "On her knees", text: "She drops onto her knees instead of sinking: the thighs stay their length, the shins fold back and splay out either side of her so her boots show on the floor. The rest is as you picked it: the mask by the run's seed, about 4.5 seconds, the spread and mask stay.", opts: [["right", "Right", "", "mid"], ["change", "Change something", "Say what in the notes", ""]] },
];
const holder = document.getElementById("picks");
for (const q of QUESTIONS) {
  const card = document.createElement("div"); card.className = "card";
  const h = document.createElement("h3"); h.textContent = q.title;
  const p = document.createElement("p"); p.textContent = q.text;
  const opts = document.createElement("div"); opts.className = "opts";
  for (const [v, lab, small, pic] of q.opts) {
    const b = document.createElement("button"); b.className = "opt"; b.type = "button"; b.dataset.q = q.id; b.dataset.v = v; b.setAttribute("aria-pressed", "false");
    if (pic) { const c = document.createElement("canvas"); c.width = 128; c.height = 192; c.dataset.pic = pic; c.setAttribute("aria-hidden", "true"); b.append(c); }
    const l = document.createElement("span"); l.textContent = lab; b.append(l);
    if (small) { const s2 = document.createElement("small"); s2.textContent = small; b.append(s2); }
    b.addEventListener("click", () => choose(q, v, true)); opts.append(b);
  }
  const ta = document.createElement("textarea"); ta.id = "note-" + q.id; ta.placeholder = "Notes (optional)"; ta.setAttribute("aria-label", q.title + " notes");
  ta.addEventListener("change", () => save(q.id));
  card.append(h, p, opts, ta); holder.append(card);
}

const picks = {}; let db = null;
function show(qid) { const v = picks[qid]?.choice; document.querySelectorAll(`.opt[data-q="${qid}"]`).forEach(b => b.setAttribute("aria-pressed", String(b.dataset.v === v))); }
function choose(q, v, persist) { picks[q.id] = { ...(picks[q.id] || {}), choice: v }; show(q.id); if (persist) save(q.id); }
function setStatus(t) { document.getElementById("dbstatus").textContent = t; }
async function save(qid) {
  const note = document.getElementById("note-" + qid).value;
  picks[qid] = { ...(picks[qid] || {}), note };
  if (!db) return;
  try { await db.doc("picks/" + qid).set({ choice: picks[qid].choice || null, note, at: new Date().toISOString() }); setStatus("Saved."); }
  catch (e) { setStatus("Couldn't save that pick (" + (e && e.code || "error") + "). Your choice still shows here."); }
}
let comments = null;
(async () => { try { comments = await window.claude?.use?.("comments") ?? null; } catch (e) { comments = null; } })();
const ROUND = "redesign45", ROUND_NAME = "Fortuna redesign 45 (her death: on her knees)";
function summary(all) {
  const lines = [ROUND_NAME + " submitted (Fortuna). Picks:"];
  for (const q of QUESTIONS) { const v = all[q.id]; if (!v) continue; const o = q.opts.find(x => x[0] === v.choice); lines.push("- " + q.title + ": " + (o ? o[1] : "(no pick)") + (v.note ? " | note: " + v.note : "")); }
  let t = lines.join("\n"); while (new TextEncoder().encode(t).length > 4000) t = t.slice(0, -50);
  return t;
}
document.getElementById("submit").addEventListener("click", async e => {
  const btn = e.currentTarget, out = document.getElementById("submitted");
  for (const q of QUESTIONS) { const ta = document.getElementById("note-" + q.id); picks[q.id] = { ...(picks[q.id] || {}), note: ta.value }; }
  const at = new Date(), all = {};
  for (const q of QUESTIONS) if (picks[q.id] && (picks[q.id].choice || picks[q.id].note)) all[q.id] = { choice: picks[q.id].choice || null, note: picks[q.id].note || "" };
  let told = " Claude can't be reached from the page in this view. Say \"submitted\" in your chat and it reads them from the pick store.";
  if (comments) {
    try {
      const can = await comments.canSendToClaude();
      if (can === "available") { await comments.sendToClaude({ anchor: await comments.anchorFor(btn), text: summary(all) }); told = " Sent to Claude: its reply comes in the comment thread."; }
      else told = " Claude can't be reached from the page right now (" + can + "). Say \"submitted\" in your chat and it reads them from the pick store.";
    } catch (err) { told = " Claude wasn't told (" + (err && err.code || "error") + "). Say \"submitted\" in your chat and it reads them from the pick store."; }
  }
  if (!db) { out.textContent = "Picks can't be saved from this view." + told; return; }
  try {
    for (const [id, v] of Object.entries(all)) await db.doc("picks/" + id).set({ ...v, at: at.toISOString() });
    await db.doc("submitted/" + ROUND).set({ at: at.toISOString(), picks: all });
    out.textContent = `Saved ${Object.keys(all).length} picks at ${at.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}. ${ROUND_NAME} is final; send again to replace it.` + told;
  } catch (err) { out.textContent = "Couldn't save (" + (err && err.code || "error") + "). Try again." + told; }
});
(async () => {
  const timer = setTimeout(() => setStatus("The pick store didn't answer. Picks won't be saved."), 60000);
  try {
    db = await window.claude?.use?.("db") ?? null;
    if (!db) { clearTimeout(timer); setStatus("Picks aren't saved in this view."); return; }
    db.collection("picks").onSnapshot(snap => {
      clearTimeout(timer); setStatus("Picks save as you choose.");
      for (const d of snap.docs) {
        const data = d.data() || {}, q = QUESTIONS.find(x => x.id === d.id); if (!q) continue;
        picks[d.id] = { choice: data.choice, note: data.note || "" };
        const ta = document.getElementById("note-" + d.id); if (document.activeElement !== ta) ta.value = String(data.note || "");
        show(d.id);
      }
    }, e => { clearTimeout(timer); setStatus("Couldn't read saved picks (" + (e && e.code || "error") + ")."); });
  } catch (e) { clearTimeout(timer); setStatus("Picks aren't saved in this view."); }
})();
