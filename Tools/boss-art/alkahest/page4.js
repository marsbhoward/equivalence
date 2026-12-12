// ---------- round 4's page: the other flourishes and the late moments; the pick cards ----------
const GROUPS3 = [
  ...TRANS4.map(([a, b, t]) => ["Flourish: " + a.toLowerCase() + " to " + b.toLowerCase(), t, [0.25, 0.5, 0.75].map(k => ["trans-" + a + "-" + b + "-" + k, Math.round(k * 100) + "%", ""])]),
  ["The burst and the spill", "After the dissolve (round 3): the clear gel bursts, and the spill stays on the floor.", [["burst-fly", "The burst", ""], ["burst-spill", "The spill that stays", ""]]],
  ["The split", "At half health in band 4: two halves of 1.44, opposite elements.", [["split", "The two halves", ""]]],
  ["Splintering", "Band 4, water: two spikes burst into shards fanned at the player (low right), one cracking white, the rest still whole.", [["splinter-Water", "Mid-splinter", ""]]],
  ["The false flourish", "Band 3+: turning from fire toward a false air, it cracks white before it shows its real element.", [["feint", "The crack", ""]]],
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
  setTimeout(() => { const P = paint4(key), c = document.getElementById("c-" + key); c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P), P.W, P.H), 0, 0); setTimeout(run, 20); }, 20);
}
run();
function drawThumbs() {}
const YN = [["yes", "Right", "", ""], ["change", "Change something", "Say what in the notes", ""]];
const QUESTIONS = [
  { id: "r4-trans", title: "The other eight flourishes", text: "Ash caking to stone, smoke spun into wind, steam catching fire, evaporating into wind, stone melting into flame, stone dissolving into water, wind condensing to rain, dust packing to stone.", opts: YN },
  { id: "r4-burst", title: "The burst and the spill", text: "The cleared gel breaks into curved shards with a splash of droplets; the spill that stays is a flat clear pool with a faint tint.", opts: YN },
  { id: "r4-split", title: "The split halves", text: "Two smaller drops, opposite elements.", opts: YN },
  { id: "r4-splinter", title: "Splintering", text: "Band 4: the spikes crack white in turn and burst into three shards of the worked matter, fanned at the player.", opts: YN },
  { id: "r4-feint", title: "The false flourish", text: "Band 3+: it starts turning into a false element, cracks white, then shows its real one.", opts: YN },
  { id: "r4-signoff", title: "Sign-off", text: "Is the Alkahest's look settled, so the port into the game can start?", opts: [["yes", "Settled: port it", "", ""], ["no", "Not yet", "Say what in the notes", ""]] },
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
const ROUND = "redesign4", ROUND_NAME = "Alkahest redesign 4 (sign-off)";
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
