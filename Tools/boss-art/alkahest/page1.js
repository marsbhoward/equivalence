// ---------- round 1's page: the Alkahest now, three designs in the fight's shapes; the pick cards ----------
const holderN = document.getElementById("now");
for (const [k, cap] of NOW) { const f = document.createElement("figure"); f.className = "moment"; const im = new Image(); im.className = "nowimg"; im.alt = "The Alkahest now: " + cap;
  im.onload = () => { im.style.width = (im.naturalWidth * 1.5) + "px"; }; im.src = NOWIMG[k];
  const c = document.createElement("figcaption"); c.textContent = cap; f.append(c, im); holderN.append(f); }
const holderD = document.getElementById("designs");
for (const [dk, D] of Object.entries(DESIGNS1)) {
  const sec = document.createElement("section"); sec.className = "design";
  const h = document.createElement("h3"); h.textContent = D.name; const p = document.createElement("p"); p.textContent = D.text; sec.append(h, p);
  const rest = document.createElement("div"); rest.className = "rest4"; const big = document.createElement("div"); big.className = "big3";
  for (const [mk, title, cap] of MOMENTS1) {
    const f = document.createElement("figure"); f.className = "moment";
    const c = document.createElement("canvas"); c.id = "c-" + dk + "-" + mk; c.setAttribute("aria-label", D.name + ", " + title + ": " + cap);
    const fc = document.createElement("figcaption"); const b = document.createElement("b"); b.textContent = title; const t = document.createElement("span"); t.textContent = cap; fc.append(b, t);
    f.append(fc, c); (mk.startsWith("rest") ? rest : big).append(f);
  }
  sec.append(rest, big); holderD.append(sec);
}
const jobs = [];
for (const [mk] of MOMENTS1) for (const dk of Object.keys(DESIGNS1)) jobs.push([dk, mk]);
const total = jobs.length;
function run() {
  const j = jobs.shift(), s = document.getElementById("painting");
  if (!j) { s.textContent = ""; drawThumbs(); return; }
  s.textContent = `Painting ${DESIGNS1[j[0]].name}, ${j[1].replace("rest-", "at rest, ")}… (${total - jobs.length} of ${total})`;
  setTimeout(() => { const P = paint1(j[0], j[1]), c = document.getElementById("c-" + j[0] + "-" + j[1]); c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P), P.W, P.H), 0, 0); setTimeout(run, 20); }, 20);
}
run();
function drawThumbs() {
  document.querySelectorAll("canvas[data-pic]").forEach(c => { const src = document.getElementById("c-" + c.dataset.pic + "-rest-Water"); if (!src || !src.width) return;
    c.width = src.width; c.height = src.height; c.getContext("2d").drawImage(src, 0, 0); });
}
const YN = [["yes", "Right", "", ""], ["change", "Change something", "Say what in the notes", ""]];
const QUESTIONS = [
  { id: "r1-desc", title: "What it is", text: "Is the description at the top the Alkahest?", opts: YN },
  { id: "r1-design", title: "The design", wide: true, text: "Which body? A mix works too: say which parts in the notes.", opts: [
    ["drop", "The Drop", "The look-3 dome: clear gel, beads on its skin, a wet foot", "drop"],
    ["cell", "The Cell", "A lobed membrane on pseudopods, the element in a nucleus", "cell"],
    ["bell", "The Bell", "A jellyfish bell, canals and horseshoes, tentacles coiled", "bell"],
    ["mix", "A mix", "Say which parts from which in the notes", ""]] },
  { id: "r1-inside", title: "The insides", text: "The four elements redrawn at density (the same in every design): cut rocks in silt, water with its surface seen from above and light netting the bottom, flame on a continuous ramp under lit smoke, a vortex with leaves.", opts: YN },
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
const ROUND = "redesign1", ROUND_NAME = "Alkahest redesign 1";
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
