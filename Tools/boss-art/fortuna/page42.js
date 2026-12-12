// ---------- round 42: the walk ----------
const fillBg = ctx => { ctx.fillStyle = "#0b0c10"; ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height); };
const NF = 8, GAITS = ["strut", "prowl"];
const OUTS = [["courtF", "THE COURT"], ["mailF", "THE MAIL"], ["drapeF", "THE DRAPE"]];
const VIEWS4 = [["right", "WALKING RIGHT"], ["back", "WALKING AWAY"], ["left", "WALKING LEFT"], ["front", "WALKING TOWARD YOU"]];
const PACES = { now: 2.73, mid: 1.9, slow: 1.4 };   // game units a second; one unit = 112.5 texels = 28.125 of her body units
const FR = {}, STAND = {}, thumbs = {}, jobs = [];
// a painting as a transparent canvas
function toCanvas(B) {
  const c = document.createElement("canvas"); c.width = W; c.height = H;
  const g = c.getContext("2d"), id = g.createImageData(W, H), d = id.data;
  for (let i = 0; i < NPX; i++) { const a = B.a[i]; if (!a) continue; const k = i * 4; d[k] = B.c[i * 3]; d[k + 1] = B.c[i * 3 + 1]; d[k + 2] = B.c[i * 3 + 2]; d[k + 3] = Math.round(Math.min(1, a) * 255); }
  g.putImageData(id, 0, 0); return c;
}
for (const [o] of OUTS) jobs.push(() => { DESIGNS.pv = DESIGNS[o]; STAND[o] = toCanvas(figureView("pv", { bz: 0.65 }, "front")); });
for (const gait of GAITS) for (const [o] of OUTS) for (const [v] of VIEWS4) for (let f = 0; f < NF; f++) jobs.push(() => {
  DESIGNS.pv = DESIGNS[o];
  const Q = { walk: f / NF, gait }; walkPose(Q, v);   // the bob, read apart (the painter copies its pose)
  const c = toCanvas(figureView("pv", { bz: 0.65, walk: f / NF, gait }, v));
  (((FR[gait] ??= {})[o] ??= {})[v] ??= [])[f] = { c, bob: Q.bob };
  if (o === "courtF" && v === "right" && f === 2) { thumbs[gait] = c; drawThumbs(); }
  document.getElementById("painting").textContent = "Painting " + (jobs.length) + " frames to go…";
});
function run() { const j = jobs.shift(); if (!j) { document.getElementById("painting").textContent = ""; return; } j(); setTimeout(run, 0); }
run();

const pace = () => PACES[picks["r42-pace"]?.choice] || PACES.now;
const PX_U = 112.5;
const label = (g, t, t2, x, y) => { g.font = "700 13px 'Pixelify Sans', monospace"; g.fillStyle = "#9a978e"; g.fillText(t, x, y); if (t2) { g.font = "12px 'Pixelify Sans', monospace"; g.fillStyle = "#c9b98a"; g.fillText(t2, x, y + 16); } };
const frameOf = (gait, o, v, dist) => { const L = WALKS[gait].L, ph = ((dist / (8 * L)) % 1 + 1) % 1, fr = FR[gait]?.[o]?.[v]; return fr && fr[Math.floor(ph * NF) % NF]; };
// draw a frame with her feet at (x, y) on the canvas, bobbing
const put = (g, F, x, y) => { if (F) g.drawImage(F.c, Math.round(x - CX), Math.round(y - TOP + F.bob * S)); };
const st = {};   // per gait: the travel and the vertical walk's state
for (const gait of GAITS) st[gait] = { x: 160, dir: 1, pause: 0, y: 700, vdir: -1, vpause: 0 };
let dist = 0, last = performance.now();
function frame(now) {
  const dt = Math.min(0.05, (now - last) / 1000); last = now;
  const v = pace() * PX_U; dist += v * dt;
  for (const gait of GAITS) {
    const s = st[gait];
    // across the room: right, stop and turn face on, left, stop
    { const g = document.getElementById("tr-" + gait).getContext("2d"); fillBg(g); g.fillStyle = "#2a2c36"; for (let x = 0; x < 1200; x += 32) g.fillRect(x, 312, 2, 6);
      if (s.pause > 0) { s.pause -= dt; if (s.pause <= 0) s.dir = -s.dir; put(g, { c: STAND.courtF, bob: 0 }, s.x, 310); }
      else { s.x += s.dir * v * dt; if (s.x > 1040 || s.x < 160) { s.x = Math.max(160, Math.min(1040, s.x)); s.pause = 0.7; }
        put(g, frameOf(gait, "courtF", s.dir > 0 ? "right" : "left", dist), s.x, 310); }
      label(g, "ACROSS THE ROOM", (pace()).toFixed(2) + " units/s · the floor marks show a planted foot holding still", 12, 22); }
    // up the screen away from you, turn, back down toward you
    { const g = document.getElementById("vt-" + gait).getContext("2d"); fillBg(g); g.fillStyle = "#2a2c36"; for (let y = 0; y < 760; y += 32) { g.fillRect(40, y, 8, 2); g.fillRect(472, y, 8, 2); }
      if (s.vpause > 0) { s.vpause -= dt; if (s.vpause <= 0) s.vdir = -s.vdir; put(g, { c: STAND.courtF, bob: 0 }, 260, s.y); }
      else { s.y += s.vdir * v * dt; if (s.y > 730 || s.y < 360) { s.y = Math.max(360, Math.min(730, s.y)); s.vpause = 0.7; }
        put(g, frameOf(gait, "courtF", s.vdir < 0 ? "back" : "front", dist), 260, s.y); }
      label(g, "AWAY AND BACK", "", 12, 22); }
    // every outfit in every view, walking in place over a moving floor
    { const g = document.getElementById("tm-" + gait).getContext("2d"); fillBg(g);
      OUTS.forEach(([o, on], r) => VIEWS4.forEach(([vw, vn], c) => {
        const x0 = c * 300, y0 = r * 330, fx = x0 + 150, fy = y0 + 312, m = ((dist % 32) + 32) % 32;
        g.save(); g.beginPath(); g.rect(x0, y0, 300, 330); g.clip(); g.fillStyle = "#2a2c36";
        if (vw === "right" || vw === "left") for (let x = x0 - 32; x < x0 + 332; x += 32) g.fillRect(x + (vw === "right" ? -m : m), fy + 2, 2, 6);
        else for (let y = y0 - 32; y < y0 + 362; y += 32) { const yy = y + (vw === "back" ? m : -m); g.fillRect(x0 + 40, yy, 8, 2); g.fillRect(x0 + 252, yy, 8, 2); }
        put(g, frameOf(gait, o, vw, dist), fx, fy);
        if (c === 0) label(g, on, "", x0 + 10, y0 + 20); if (r === 0) label(g, vn, "", x0 + 10, y0 + 38);
        g.restore();
      })); }
  }
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);
function drawThumbs() {
  document.querySelectorAll("canvas[data-pic]").forEach(c => {
    const t = thumbs[c.dataset.pic]; if (!t) return;
    const g = c.getContext("2d"); g.imageSmoothingEnabled = false; fillBg(g); g.drawImage(t, 40, 30, 240, 300, 0, 0, c.width, c.height);
  });
}
const steps = (u, gait) => (u * 28.125 / WALKS[gait].L).toFixed(1);
const QUESTIONS = [
  { id: "r42-gait", title: "How she walks", text: "STRUT: the catwalk. Short placed steps, each foot landing on one line in front of the other, her hips swinging over the planted foot, upright, the arms loose. PROWL: a cat's prowl. Longer reaching steps on soft knees, a little lower, the feet on two lines, the arms swinging wider. Both use the same leg drawing as her standing views; the heel strikes first and peels up off the toe.", opts: [["strut", "Strut", "The catwalk", "strut"], ["prowl", "Prowl", "Soft knees, longer steps", "prowl"], ["change", "Change something", "Say what in the notes", ""]] },
  { id: "r42-pace", title: "Her pace (the walks above play the picked pace)", text: "She walks to the dealer's spot and in to you before each Bluff at " + PACES.now + " units a second, about 1.2 of her own heights a second. At that pace her legs need " + steps(PACES.now, "strut") + " steps a second strutting, " + steps(PACES.now, "prowl") + " prowling, which reads as hurrying. A slower pace changes the fight: she takes longer to reach the dealer's spot and to close in on you.", opts: [["now", "As now: " + PACES.now + " units/s", steps(PACES.now, "strut") + " steps/s strutting, " + steps(PACES.now, "prowl") + " prowling", ""], ["mid", PACES.mid + " units/s", steps(PACES.mid, "strut") + " steps/s strutting, " + steps(PACES.mid, "prowl") + " prowling", ""], ["slow", PACES.slow + " units/s, unhurried", steps(PACES.slow, "strut") + " steps/s strutting, " + steps(PACES.slow, "prowl") + " prowling", ""]] },
  { id: "r42-turn", title: "Which view, when", text: "Moving mostly sideways she shows her profile facing the way she goes; mostly up the screen, her back; mostly down it, face on. A diagonal takes whichever way is larger. When she stops she turns face on again (your call from the port plan), as she does at each end of the walks above.", opts: [["right", "Right", "", ""], ["change", "Change something", "Say what in the notes", ""]] },
];
const holder = document.getElementById("picks");
for (const q of QUESTIONS) {
  const card = document.createElement("div"); card.className = "card" + (q.wide ? " wide" : "");
  const h = document.createElement("h3"); h.textContent = q.title;
  const p = document.createElement("p"); p.textContent = q.text;
  const opts = document.createElement("div"); opts.className = "opts";
  for (const [v, label, small, pic] of q.opts) {
    const b = document.createElement("button"); b.className = "opt"; b.type = "button"; b.dataset.q = q.id; b.dataset.v = v; b.setAttribute("aria-pressed", "false");
    if (pic) { const c = document.createElement("canvas"); c.width = 128; c.height = 192; c.dataset.pic = pic; c.setAttribute("aria-hidden", "true"); b.append(c); }
    const l = document.createElement("span"); l.textContent = label; b.append(l);
    if (small) { const s = document.createElement("small"); s.textContent = small; b.append(s); }
    b.addEventListener("click", () => choose(q, v, true)); opts.append(b);
  }
  const ta = document.createElement("textarea"); ta.id = "note-" + q.id; ta.placeholder = "Notes (optional)"; ta.setAttribute("aria-label", q.title + " notes");
  ta.addEventListener("change", () => save(q.id));
  card.append(h, p, opts, ta); holder.append(card);
}
drawThumbs();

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
const ROUND = "redesign42", ROUND_NAME = "Fortuna redesign 42 (the walk)";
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
