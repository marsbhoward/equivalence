// ---------- round 3's page: the matter's other moments on the Drop; the pick cards ----------
const GROUPS3 = [
  ["The window", "At the landing it lets go and falls into the state its opposite forces.", ELS3.map(e => ["open-" + e, e, OPEN3[e]])],
  ["Feeding", "Struck from the left, from a wrong quarter.", ["Water", "Fire", "Earth", "Air"].map(e => ["feed-" + e, e, FEED3[e]])],
  ["Wear", "At 30% health: the matter run low, the body shrunk.", ELS3.map(e => ["wear-" + e, e, ""])],
  ...TRANS3.map(([a, b, t]) => ["Flourish: " + a.toLowerCase() + " to " + b.toLowerCase(), t, [0.25, 0.5, 0.75].map(k => ["trans-" + a + "-" + b + "-" + k, Math.round(k * 100) + "%", ""])]),
  ["Spikes of the worked matter", "On the stamp, in the attack state.", ELS3.map(e => ["spike-" + e, e, ""])],
  ["It dissolves itself", "The colour bleeds into the gel until it is clear, then it cracks as now.", [["death-0.35", "Bleeding", ""], ["death-0.75", "Almost clear", ""], ["death-1.2", "Clear, cracking", ""]]],
  ["Fire in the attack (again)", NOTES2.Fire, STEPS2.map(([st, , cap]) => ["fire-" + st, cap, ""])],
];
const holderD = document.getElementById("designs"), jobs = [];
for (const [title, text, items] of GROUPS3) {
  const sec = document.createElement("section"); sec.className = "design";
  const h = document.createElement("h3"); h.textContent = title; const p = document.createElement("p"); p.textContent = text; sec.append(h, p);
  const grid = document.createElement("div"); grid.className = items.length === 4 ? "rest4" : "big3";
  for (const [key, cap, sub] of items) { const f = document.createElement("figure"); f.className = "moment";
    const c = document.createElement("canvas"); c.id = "c-" + key; c.setAttribute("aria-label", title + ", " + cap + (sub ? ": " + sub : ""));
    const fc = document.createElement("figcaption"); const b = document.createElement("b"); b.textContent = cap; fc.append(b);
    if (sub) { const t = document.createElement("span"); t.textContent = sub; fc.append(t); }
    f.append(fc, c); grid.append(f); jobs.push(key); }
  sec.append(grid); holderD.append(sec);
}
const total = jobs.length;
function run() {
  const key = jobs.shift(), s = document.getElementById("painting");
  if (!key) { s.textContent = ""; return; }
  s.textContent = `Painting ${total - jobs.length} of ${total}…`;
  setTimeout(() => { const P = paint3(key), c = document.getElementById("c-" + key); c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P), P.W, P.H), 0, 0); setTimeout(run, 20); }, 20);
}
run();
function drawThumbs() {}
const YN = [["yes", "Right", "", ""], ["change", "Change something", "Say what in the notes", ""]];
const QUESTIONS = [
  { id: "r3-open", title: "The window", text: "At the landing the attack state lets go and the matter falls into the state its opposite forces: embers, steam, sand, drawn out. It shows it can be hurt.", opts: YN },
  { id: "r3-feed", title: "Feeding", text: "A wrong-quarter blow adds matter, most on the side it was struck, with the gel's ripple as now.", opts: YN },
  { id: "r3-wear", title: "Wear", text: "Drawn at 30% health: the matter run low and the body shrunk as it is now.", opts: [
    ["both", "Thin and shrink", "As drawn", ""], ["thin", "Thin only", "Keep its full size", ""], ["shrink", "Shrink only", "As now; the matter stays full", ""]] },
  { id: "r3-trans", title: "The transmuting flourish", text: "The old element turns into the new in place, instead of draining and filling.", opts: YN },
  { id: "r3-order", title: "Its order", text: "The next element is rolled now from the other three, so any of twelve pairs can happen: the four drawn here are a sample.", opts: [
    ["random", "Keep the roll", "I draw the other eight pairs the same way; the fight is unchanged", ""],
    ["cycle", "A fixed cycle", "Fire, water, earth, air, round: a FIGHT RULE change, the next element always known", ""]] },
  { id: "r3-spikes", title: "Spikes of the worked matter", text: "Icicles, stone shards, dust-glass needles, molten glass flame-tipped.", opts: YN },
  { id: "r3-death", title: "It dissolves itself", text: "The colour bleeds out into the gel until it is clear, then it cracks and bursts as now.", opts: YN },
  { id: "r3-fire", title: "Fire in the attack (again)", text: "It flares as if fuel were thrown on: the flame climbs and runs hotter, more sparks, the smoke thickens and goes black.", opts: YN },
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
const ROUND = "redesign3", ROUND_NAME = "Alkahest redesign 3 (what the matter does)";
function summary(all) {
  const lines = [ROUND_NAME + " submitted (the Alkahest). Picks:"];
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
