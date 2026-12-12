// ---------- round 1's page: paint each design (a moment at a time), the close-ups, the pick cards ----------
const BG = [19, 20, 24], DONE = {};
const holderD = document.getElementById("designs");
// close-ups (screen units): the face (x2), the open palm and the open foot (x1)
const CLOSE = [["kneel", [-1.6, 1.6, 2.6, 5.1], 2, "The face, x2"], ["kneel", [5.1, 9.6, -3.9, 0.9], 1, "The open palm"], ["stand", [2.2, 6.3, 1.9, 4.9], 1, "The open foot"]];
for (const d2 of DESIGNS2) {
  const st = d2.st;
  const sec = document.createElement("section"); sec.className = "design"; sec.id = "d-" + st.key;
  const h = document.createElement("h3"); h.textContent = st.name;
  const p = document.createElement("p"); p.textContent = d2.blurb;
  sec.append(h, p);
  for (const m of ["stand", "kneel"]) { const c = document.createElement("canvas"); c.id = `c-${st.key}-${m}`; c.setAttribute("aria-label", `${st.name}, ${m === "stand" ? "standing, the right foot open" : "kneeling, a fist and an open palm"}`); sec.append(c); }
  const row = document.createElement("div"); row.className = "closeups";
  for (const [m, , k, label] of CLOSE) { const f = document.createElement("figure"); const c = document.createElement("canvas"); c.dataset.close = st.key + "|" + label; c.setAttribute("aria-label", st.name + ": " + label); const cap = document.createElement("figcaption"); cap.textContent = label; f.append(c, cap); row.append(f); }
  sec.append(row); holderD.append(sec);
}
function draw(d2, m) {
  const st = d2.st, P = paint2(d2, m), c = document.getElementById(`c-${st.key}-${m}`);
  c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P, BG), P.W, P.H), 0, 0);
  DONE[st.key + m] = { c, P };
  for (const [mm, box, k, label] of CLOSE) {
    if (mm !== m) continue;
    const t = document.querySelector(`canvas[data-close="${st.key}|${label}"]`), x0 = Math.round(P.px(box[0])), y0 = Math.round(P.py(box[3])), w = Math.round((box[1] - box[0]) * G), hh = Math.round((box[3] - box[2]) * G);
    t.width = w * k; t.height = hh * k; const g = t.getContext("2d"); g.imageSmoothingEnabled = false; g.drawImage(c, x0, y0, w, hh, 0, 0, w * k, hh * k);
  }
  drawThumbs();
}
const jobs = []; for (const m of ["stand", "kneel"]) for (const d2 of DESIGNS2) jobs.push([d2, m]);
function run() {
  const j = jobs.shift(); const s = document.getElementById("painting");
  if (!j) { s.textContent = ""; return; }
  s.textContent = `Painting ${j[0].st.name}, ${j[1] === "stand" ? "standing" : "kneeling"}… (${jobs.length} more after this; the kneeling pictures take a few seconds each)`;
  setTimeout(() => { draw(...j); setTimeout(run, 30); }, 30);
}
run();
// each design's option carries its own picture: its kneeling figure, small
function drawThumbs() {
  document.querySelectorAll("canvas[data-pic]").forEach(c => {
    const d = DONE[c.dataset.pic + "kneel"] || DONE[c.dataset.pic + "stand"]; if (!d) return;
    const g = c.getContext("2d"); g.imageSmoothingEnabled = true; g.fillStyle = "#131418"; g.fillRect(0, 0, c.width, c.height);
    const k = Math.min(c.width / d.c.width, c.height / d.c.height); g.drawImage(d.c, 0, 0, d.c.width, d.c.height, (c.width - d.c.width * k) / 2, (c.height - d.c.height * k) / 2, d.c.width * k, d.c.height * k);
  });
}
const QUESTIONS = [
  { id: "r2-design", title: "The design", text: "Which Colossus goes forward? Pick one, or Mix and say which parts from which in the notes (the Warden's carving with the Geode's crystal, say).", wide: true, opts: [["warden", "A · The Warden", "Carved guardian, friezes, bronze", "warden"], ["overgrowth", "B · The Overgrowth", "Roots, glowing fungi, ferns", "overgrowth"], ["geode", "C · The Geode", "Cracked shell, crystal core", "geode"], ["mix", "A mix", "Say which parts from which", ""]] },
  { id: "r2-stone", title: "Its stone", text: "Round 1's stones can go under any of these. Keep the stone as drawn here, or take one from round 1.", opts: [["drawn", "As drawn", "", ""], ["hewn", "Round 1's Hewn granite", "", ""], ["weathered", "Round 1's Weathered sandstone", "", ""], ["basalt", "Round 1's Basalt columns", "", ""]] },
  { id: "r2-more", title: "Anything else", text: "Details to add, drop or change on the one you picked (toes, the anklet's sigil, the beard of roots, the crystal eyes...).", opts: [["none", "Nothing more", "", ""], ["notes", "See my notes", "", ""]] },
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
const ROUND = "redesign2", ROUND_NAME = "Colossus redesign 2 (three Colossi)";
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
