// ---------- round 6's page: the settled look in its other moments; the pick cards ----------
const BG = [19, 20, 24];
const holderD = document.getElementById("designs");
const GROUPS = [["Asleep", ["asleep"]], ["The wear", ["wear0", "wear1", "wear2", "wear3"]], ["The clench", ["clench"]], ["The swat", ["swat"]], ["The death", ["dying", "ruins"]]];
for (const [title, keys] of GROUPS) {
  const sec = document.createElement("section"); sec.className = "design";
  const h = document.createElement("h3"); h.textContent = title; sec.append(h);
  for (const k of keys) {
    const m = MOMENTS6.find(x => x[0] === k), f = document.createElement("figure"); f.className = "moment" + (k === "swat" ? " narrow" : "");
    const c = document.createElement("canvas"); c.id = "c-" + k; c.setAttribute("aria-label", m[1] + ": " + m[2]);
    const cap = document.createElement("figcaption"); const b = document.createElement("b"); b.textContent = m[1]; const t = document.createElement("span"); t.textContent = m[2]; cap.append(b, t);
    f.append(cap, c); sec.append(f);
  }
  holderD.append(sec);
}
const jobs = MOMENTS6.map(m => m[0]);
function run() {
  const k = jobs.shift(); const s = document.getElementById("painting");
  if (!k) { s.textContent = ""; return; }
  s.textContent = `Painting ${MOMENTS6.find(x => x[0] === k)[1].toLowerCase()}… (${jobs.length} more after this, a few seconds each)`;
  setTimeout(() => { const P = paint6(k), c = document.getElementById("c-" + k); c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P, BG), P.W, P.H), 0, 0); setTimeout(run, 30); }, 30);
}
run();
function drawThumbs() {}
const YN = [["yes", "Right", "", ""], ["change", "Change something", "Say what in the notes", ""]];
const QUESTIONS = [
  { id: "r6-asleep", title: "Asleep", text: "Does it pass for ruins until it wakes?", opts: YN },
  { id: "r6-wear", title: "The wear", text: "Four tiers as it loses health: cracks, more plate broken away, bigger crystal, the moss thinning, teal leaking past half.", opts: YN },
  { id: "r6-clench", title: "The clench", text: "Mended (pale new plate sealed over, power) and split (burst open with lit crystal, speed).", opts: YN },
  { id: "r6-swat", title: "The swat", text: "The arm the game swings in the last stand.", opts: YN },
  { id: "r6-death", title: "The death", text: "Drained on its knees, then the heaps and the propped helm.", opts: YN },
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
const ROUND = "redesign6", ROUND_NAME = "Colossus redesign 6 (its other moments)";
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
