// ---------- round 2's page: the Drop's insides as it attacks; the pick cards ----------
const holderD = document.getElementById("designs");
for (const el of ELS2) {
  const sec = document.createElement("section"); sec.className = "design";
  const h = document.createElement("h3"); h.textContent = el; const p = document.createElement("p"); p.textContent = NOTES2[el]; sec.append(h, p);
  const big = document.createElement("div"); big.className = "big3";
  for (const [st, , cap] of STEPS2) { const f = document.createElement("figure"); f.className = "moment";
    const c = document.createElement("canvas"); c.id = "c-" + el + "-" + st; c.setAttribute("aria-label", el + ", " + cap);
    const fc = document.createElement("figcaption"); const b = document.createElement("b"); b.textContent = cap; fc.append(b); f.append(fc, c); big.append(f); }
  sec.append(big); holderD.append(sec);
}
const jobs = []; for (const el of ELS2) for (const [st] of STEPS2) jobs.push([el, st]);
const total = jobs.length;
function run() {
  const j = jobs.shift(), s = document.getElementById("painting");
  if (!j) { s.textContent = ""; return; }
  s.textContent = `Painting ${j[0].toLowerCase()}, ${j[1]}… (${total - jobs.length} of ${total})`;
  setTimeout(() => { const P = paint2(j[0], j[1]), c = document.getElementById("c-" + j[0] + "-" + j[1]); c.width = P.W; c.height = P.H; c.getContext("2d").putImageData(new ImageData(toImage(P), P.W, P.H), 0, 0); setTimeout(run, 20); }, 20);
}
run();
function drawThumbs() {}
const YN = [["yes", "Right", "", ""], ["change", "Change something", "Say what in the notes", ""]];
const QUESTIONS = [
  { id: "r2-earth", title: "Earth", text: "The rocks draw together and a wall of dressed stone closes across it.", opts: YN },
  { id: "r2-water", title: "Water", text: "It freezes from the walls in; bubbles caught; long fractures in clear ice.", opts: YN },
  { id: "r2-air", title: "Air", text: "The gusts die; leaves and dust fall and settle on the bottom.", opts: YN },
  { id: "r2-fire", title: "Fire", text: "It flares, the flame climbs and runs hotter, the smoke goes black.", opts: YN },
  { id: "r2-when", title: "When it starts", text: "When does the change begin?", opts: [
    ["chase", "Through the chase", "Builds while it floats after the player, whole at the lock (as drawn)", ""],
    ["lock", "At the lock", "Snaps over when the disc goes down", ""],
    ["gather", "As it gathers", "Whole before it leaves the floor", ""]] },
  { id: "r2-after", title: "When it lets go", text: "After the last slam of a set, while it lies open:", opts: [
    ["landing", "At the landing", "The ice melts, the wall falls apart, the gusts and flame settle as it lands", ""],
    ["window", "Through the window", "Holds while it lies open and lets go as the window closes", ""],
    ["tell", "Lets go as the window opens", "The release is the tell that it can be hurt now", ""]] },
];

const IDEA = [["mock", "Mock it", "", ""], ["no", "No", "", ""]];
const IDEAS = [
  { id: "r2-idea-open", title: "The window shows its weakness", text: "While it lies open, the matter goes to the state its opposite quarter would bring: fire smothered to embers, water boiling off to steam, the wall crumbling to sand, the air sucked into a dead vacuum (the leaves pressed flat to the gel). What the inside looks like then says it can be hurt.", opts: IDEA },
  { id: "r2-idea-feed", title: "Feeding shows", text: "A blow from a wrong quarter visibly adds matter: the water level jumps, the flame swells, a new rock drops in, a fresh gust. The heal reads in the body, not only the bar.", opts: IDEA },
  { id: "r2-idea-wear", title: "Wear thins the matter", text: "As it loses health its element runs low: the water level falls, rocks go missing, the flame shrinks to a bed, fewer leaves. With the body's shrink, or in place of it.", opts: IDEA },
  { id: "r2-idea-transmute", title: "The flourish transmutes", text: "Instead of draining and filling, the old element turns into the next one in place, round the square: fire to steam that condenses to rain, water's silt settling and hardening to stone, stone crumbling to dust that the wind takes up, the gusts kindling into flame.", opts: IDEA },
  { id: "r2-idea-spikes", title: "Spikes of the worked matter", text: "The spikes are made of the attack state: icicles, stone shards broken off the wall, dust-glass needles, molten glass with a flame at the tip. Shards at band 4 shatter the same way.", opts: IDEA },
  { id: "r2-idea-puddle", title: "Puddles in the attack state", text: "What it leaves where it lands matches: a skin of ice on the floor, a ring of rubble, a scorched burning patch, a settling dust cloud. Looks only; the puddle hurts as it does now.", opts: IDEA },
  { id: "r2-idea-hits", title: "Blows break the matter", text: "In the window, blows that land show in the inside: the ice cracks, stones knocked out of the wall, the settled dust kicked up, the flame guttering. Each hit visibly undoes the attack state.", opts: IDEA },
  { id: "r2-idea-wrong", title: "The wrong quarter pushes it further", text: "Locked on a player in a wrong quarter (the wider, harder slam), the change goes past whole: the ice presses out against the skin, the wall stones bulge the gel, black smoke fills it, the dust lifts into a storm. A warning you are standing in the wrong place.", opts: IDEA },
  { id: "r2-idea-death", title: "It dissolves itself", text: "The universal solvent: as it dies the matter dissolves into the gel, the colour bleeding out until the body is clear, then it cracks and bursts as now. The spill carries the last state.", opts: IDEA },
];
for (const q of IDEAS) QUESTIONS.push(q);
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
  if (q.id === IDEAS[0].id) { const hh = document.createElement("h2"); hh.className = "ideas"; hh.textContent = "More ideas for the matter"; const sp = document.createElement("p"); sp.className = "sub ideas"; sp.textContent = "Mine, on top of your note. Pick the ones worth mocking next round."; holder.append(hh, sp); }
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
const ROUND = "redesign2", ROUND_NAME = "Alkahest redesign 2 (the insides when it attacks)";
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
