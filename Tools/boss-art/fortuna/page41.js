// ---------- the page (round 24) ----------
function blit(ctx, B, ox, oy) {
  const id = ctx.getImageData(ox, oy, W, H), d = id.data;
  for (let i = 0; i < NPX; i++) { const a = B.a[i]; if (!a) continue; const k = i * 4; d[k] += (B.c[i * 3] - d[k]) * a; d[k + 1] += (B.c[i * 3 + 1] - d[k + 1]) * a; d[k + 2] += (B.c[i * 3 + 2] - d[k + 2]) * a; d[k + 3] = 255; }
  ctx.putImageData(id, ox, oy);
}
const fillBg = ctx => { ctx.fillStyle = "#0b0c10"; ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height); };
const jobs = [], thumbs = {};
const scratch = document.createElement("canvas"); scratch.width = W; scratch.height = H; const sg = scratch.getContext("2d");
const paint = (P, D, view = "front") => { DESIGNS.pv = D; fillBg(sg); blit(sg, figureView("pv", { ...P }, view), 0, 0); };
const FIG = [50, 40, 200, 300];
const thumb = (name, r) => { const c = document.createElement("canvas"); c.width = r[2]; c.height = r[3]; c.getContext("2d").drawImage(scratch, r[0], r[1], r[2], r[3], 0, 0, r[2], r[3]); thumbs[name] = c; drawThumbs(); };
const label = (g, t, t2, x, y0 = 0) => { g.font = "700 13px 'Pixelify Sans', monospace"; g.fillStyle = "#9a978e"; g.fillText(t, x + 10, y0 + 20); if (t2) { g.font = "12px 'Pixelify Sans', monospace"; g.fillStyle = "#c9b98a"; g.fillText(t2, x + 10, y0 + 37); } };
for (const k of []) {
  const f = FIGHTS[k], g = document.getElementById("st-" + k).getContext("2d"); fillBg(g);
  f.st.forEach((P, i) => jobs.push(() => { paint({ ...P }, DESIGNS[f.design]); g.drawImage(scratch, i * W, 0); label(g, f.lab[i][0], f.lab[i][1], i * W); }));
}
const crop = r => { const c = document.createElement("canvas"); c.width = r[2]; c.height = r[3]; c.getContext("2d").drawImage(scratch, r[0], r[1], r[2], r[3], 0, 0, r[2], r[3]); return c; };
// round 26: the Court in four views, calm and at 15%
const VC = [10, 25, 300, 300], TC = [20, 25, 280, 300];
const VIEWS = [["right", "FACING RIGHT", "her right: the human half"], ["front", "FACE ON", "as signed off"], ["left", "FACING LEFT", "her left: the cat half"], ["back", "FROM BEHIND", "her right on the right"]];
const END = { off: POOL.drapeF, tear: 0.9, holes: 0.5, fall: 1, mood: "lash" };   // round 31: the Drape at 15%, every breakable piece gone, the cloth torn
const STATES = [["vc", { bz: 0.65 }, "CALM · DEALING"], ["ve", { ...END, bz: 0.65 }, "15% · PLATE AND CORSET GONE, THE CLOTH TORN"]];
// round 41: the Mail - the hip as signed off, or the tailbone like the Drape, in every view
[["left", 0, "FACING LEFT", "the hip, as signed off"], ["left", 1, "FACING LEFT", "the tailbone"], ["right", 1, "FACING RIGHT", "the tailbone"], ["front", 1, "FACE ON", "the tailbone"], ["back", 1, "FROM BEHIND", "the tailbone"]].forEach(([v, tbm, t1, t2], i) => jobs.push(() => {
  paint({ bz: 0.65, tbm }, DESIGNS.mailF, v);
  const g = document.getElementById("tb").getContext("2d");
  g.drawImage(scratch, 40, 60, 240, 280, i * 240, 0, 240, 280); label(g, t1, t2, i * 240);
  if (v === "left") { thumbs["tb:mail" + tbm] = crop([60, 60, 160, 240]); drawThumbs(); }
}));
const turnF = { vc: [], ve: [] };
for (const [cv, P, nm] of STATES) VIEWS.forEach(([v, t1, t2], i) => jobs.push(() => {
  paint({ ...P, ...(v === "front" && P.off ? { floor: P.off } : {}) }, DESIGNS.drapeF, v);
  const g = document.getElementById(cv).getContext("2d"); g.drawImage(scratch, VC[0], VC[1], VC[2], VC[3], i * VC[2], 0, VC[2], VC[3]); label(g, t1, t2, i * VC[2]);
  turnF[cv][i] = crop(TC); thumbs[cv + ":" + v] = crop([VC[0] + 40, VC[1], 220, 300]); drawThumbs();
}));
// the turn: right, face on, left, behind, round and round
const ORDERV = [0, 1, 2, 3];
let turnK = 0;
setInterval(() => {
  turnK++;
  for (const cv of ["vc", "ve"]) {
    const fs = turnF[cv]; if (fs.filter(Boolean).length < 4) continue;
    const i = ORDERV[turnK % 4], g = document.getElementById("t" + cv).getContext("2d");
    g.imageSmoothingEnabled = false; fillBg(g); g.drawImage(fs[i], 0, 0, TC[2], TC[3], 0, 0, TC[2] * 2, TC[3] * 2);
    label(g, VIEWS[i][1], cv === "vc" ? "calm" : "at 15%", 0);
  }
}, 700);
const paintMix = () => {};
let mixQueued = false, running = false;
const queueMix = () => { if (mixQueued) return; mixQueued = true; jobs.push(() => { mixQueued = false; paintMix(); }); if (!running) run(); };
function run() { running = true; const j = jobs.shift(); if (!j) { running = false; document.getElementById("painting").textContent = ""; return; } j(); setTimeout(run, 0); }
queueMix();
function drawThumbs() {
  document.querySelectorAll("canvas[data-pic]").forEach(c => {
    const t = thumbs[c.dataset.pic]; if (!t) return;
    const g = c.getContext("2d"); g.imageSmoothingEnabled = false; fillBg(g); g.drawImage(t, 0, 0, t.width, t.height, 0, 0, c.width, c.height);
  });
}

const QUESTIONS = [
  { id: "r41-tail", title: "The Drape: the tail from her tailbone in every view", text: "Facing left (your pick) and facing right, it leaves the back of her hips just above the seat, growing out of her outline. Face on, its root is on her centre line hidden behind her hips, so it swings out from behind her cat side. From behind it leaves the centre just above the brief, as before. Check the four views and the turn, calm and at 15%.", opts: [["right", "Right", "", "vc:left"], ["change", "Change something", "Say which view in the notes", "vc:front"]] },
  { id: "r41-mail", title: "The Mail: the tailbone too?", text: "The Mail's views were signed off with the tail at the side hip. It has no cape over its back either, so the same fix applies: the tail leaves from under the back of the plate in profile and from behind her hips face on. The Court keeps the hip, because its cape covers her back and the tail comes out past the cape's front edge (round 26).", opts: [["tailbone", "The tailbone", "Like the Drape, every view", "tb:mail1"], ["hip", "Keep the hip", "As signed off", "tb:mail0"]] },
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
function choose(q, v, persist) { picks[q.id] = { ...(picks[q.id] || {}), choice: v }; show(q.id); queueMix(); if (persist) save(q.id); }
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
const ROUND = "redesign41", ROUND_NAME = "Fortuna redesign 41";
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
      queueMix();
    }, e => { clearTimeout(timer); setStatus("Couldn't read saved picks (" + (e && e.code || "error") + ")."); });
  } catch (e) { clearTimeout(timer); setStatus("Picks aren't saved in this view."); }
})();
