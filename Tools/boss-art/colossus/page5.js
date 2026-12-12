// ---------- round 5's page: the breaking foot, three veins, five stages each; the pick cards ----------
const BG = [19, 20, 24], DONE = {};
const holderD = document.getElementById("designs");
const VLIST = Object.values(VEINS);
for (const v of VLIST) {
  const sec = document.createElement("section"); sec.className = "design"; sec.id = "v-" + v.key;
  const h = document.createElement("h3"); h.textContent = v.name;
  const p = document.createElement("p"); p.textContent = v.blurb;
  const row = document.createElement("div"); row.className = "stages";
  STAGES.forEach(([name, text], i) => { const f = document.createElement("figure"); const c = document.createElement("canvas"); c.id = `c-${v.key}-${i}`; c.setAttribute("aria-label", `${v.name}: the right foot, ${name}`); const cap = document.createElement("figcaption"); const b = document.createElement("b"); b.textContent = (i + 1) + " · " + name; const t = document.createElement("span"); t.textContent = text; cap.append(b, t); f.append(c, cap); row.append(f); });
  const whole = document.createElement("canvas"); whole.id = `c-${v.key}-stand`; whole.setAttribute("aria-label", `${v.name}: standing, the left foot closed, the right foot broken off`);
  const wcap = document.createElement("p"); wcap.className = "small"; wcap.textContent = "Standing: the left foot closed, the right broken off and lit.";
  sec.append(h, p, row, wcap, whole); holderD.append(sec);
}
function put(c, P) { c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P, BG), P.W, P.H), 0, 0); }
const jobs = [];
for (const v of VLIST) jobs.push([v, 3]);
for (const v of VLIST) for (const i of [0, 1, 2, 4]) jobs.push([v, i]);
for (const v of VLIST) jobs.push([v, "stand"]);
function run() {
  const j = jobs.shift(); const s = document.getElementById("painting");
  if (!j) { s.textContent = ""; return; }
  s.textContent = `Painting ${j[0].name}, ${j[1] === "stand" ? "standing" : STAGES[j[1]][0].toLowerCase()}… (${jobs.length} more after this, a few seconds each)`;
  setTimeout(() => { const [v, i] = j, P = i === "stand" ? paint5Stand(v) : paint5Foot(v, i), c = document.getElementById(`c-${v.key}-${i}`); put(c, P); DONE[v.key + i] = c; drawThumbs(); setTimeout(run, 30); }, 30);
}
run();
function drawThumbs() {
  document.querySelectorAll("canvas[data-pic]").forEach(c => {
    const d = DONE[c.dataset.pic]; if (!d) return;
    const g = c.getContext("2d"); g.imageSmoothingEnabled = true; g.fillStyle = "#131418"; g.fillRect(0, 0, c.width, c.height);
    const k = Math.min(c.width / d.width, c.height / d.height); g.drawImage(d, 0, 0, d.width, d.height, (c.width - d.width * k) / 2, (c.height - d.height * k) / 2, d.width * k, d.height * k);
  });
}
const QUESTIONS = [
  { id: "r5-vein", title: "The vein", text: "Which vein, with the glyph worked into it, shows when the plate breaks off?", wide: true, opts: [["seam", "A · The seam", "A band with a crystal boss", "seam3"], ["traced", "B · The traced glyph", "The vein draws the glyph", "traced3"], ["node", "C · The heart-stone", "A crystal node, the glyph dark in it", "node3"], ["mix", "A mix", "Say what in the notes", ""]] },
  { id: "r5-stages", title: "The stages", text: "Closed, cracked, crumbling, broken off, plating over: does the breaking read right?", opts: [["yes", "Yes", "", ""], ["change", "Change something", "Say what in the notes", ""]] },
  { id: "r5-rule", title: "When it breaks", text: "The fight now opens a foot for 1.8 s after each stamp. With the plate breaking, which rule?", wide: true, opts: [
    ["cut", "At the cuts", "Hits on an open foot crack, then crumble its plate; the blow that reaches a cut (70%, 40%) breaks it off. After the kneel it stands on the bare foot, which can be hurt at any time (no waiting for a stamp) for a while, then the plate grows back and shuts it.", ""],
    ["plate", "Its own count", "Each foot's plate takes a number of hits on open feet (cracked, crumbling, gone); broken off, the foot can be hurt at any time for a while, then plates over. The cuts and kneels stay as they are.", ""],
    ["looks", "Looks only", "The plate wears with health as a picture only; the foot still opens 1.8 s after a stamp.", ""]] },
];
const holder = document.getElementById("picks");
for (const q of QUESTIONS) {
  const card = document.createElement("div"); card.className = "card" + (q.wide ? " wide" : "");
  const h = document.createElement("h3"); h.textContent = q.title;
  const p = document.createElement("p"); p.textContent = q.text;
  const opts = document.createElement("div"); opts.className = "opts";
  for (const [v, lab, small, pic] of q.opts) {
    const b = document.createElement("button"); b.className = "opt"; b.type = "button"; b.dataset.q = q.id; b.dataset.v = v; b.setAttribute("aria-pressed", "false");
    if (pic) { const c = document.createElement("canvas"); c.width = 360; c.height = 200; c.dataset.pic = pic; c.setAttribute("aria-hidden", "true"); c.style.imageRendering = "auto"; b.append(c); }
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
const ROUND = "redesign5", ROUND_NAME = "Colossus redesign 5 (the breaking foot)";
function summary(all) {
  const lines = [ROUND_NAME + " submitted (the Colossus). Picks:"];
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
